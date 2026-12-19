namespace Strata.Simulation.Millennium;

public enum Descent { EldestSon, EqualChildren, CommonEstate }
public enum HouseholdPower { Father, Council }
public enum Worship { HighSee, Assemblies, Retreats, TempleEstates, Civic }
public enum Tradition { Continuity, Negotiated, Experimental }
public enum Motive { Access, Kin, Devotion, Status, Familiarity, Speculation }
public sealed record Customs(Descent Succession=Descent.EqualChildren,
    HouseholdPower Authority=HouseholdPower.Council,Worship Faith=Worship.Assemblies,
    Tradition Change=Tradition.Negotiated,bool Evolve=true,bool Academies=false,bool FieldTrials=false)
{
    public void Validate()
    {
        if(FieldTrials && !Academies)throw new ArgumentException("Field trials need an academy budget");
        if(!Enum.IsDefined(Succession) || !Enum.IsDefined(Authority) ||
            !Enum.IsDefined(Faith) || !Enum.IsDefined(Change))throw new ArgumentOutOfRangeException();
    }
}
public readonly record struct Estate(Descent Rule,HouseholdPower Power,int Since,int Children,
    int FirstSon,int Senior,int Branches,int SeniorLand,int Separated,int Votes,Descent LastRule);
public readonly record struct Sanctuary(int Plot,int Year,int Cost);
public readonly record struct Settlement(int House,int Since,Motive Why,int Offers,int Refused);

public sealed partial class CityLedger
{
    public Estate[] Estates=[];
    public int SuccessionCount,Disinherited,Divisions,FamilyVotes,Offices,RuleChanges,LawChanges;
    public int Levy,Alms,Schools,Endowment,Shrines,Construction,Mandate,Petitions,Interventions;
    public int Ideas,Applied,Imported,Openness,Trials,Discoveries,Delays,AcademyCost,TrialCost,DecreeTransfer;
    public int Hydraulics,Granaries,Printing,Craft,NewTechnique;
    public int Refusals,Offers,Projects,InheritedRent;
    public bool Dispute,Override;
}

public sealed partial class EmpireHistory
{
    public Customs? Society {get;}
    private sealed class Line
    {
        internal Descent Rule,LastRule;
        internal HouseholdPower Power;
        internal int Since,Children,FirstSon,Senior,Separated;
        // The first entry belongs to the operating line. The other entries
        // are vested interests of cadet branches in the same charter.
        internal readonly List<int> Titles=[];
        internal int Votes=>Power==HouseholdPower.Father?1:Math.Max(2,Children);
        internal int Controlled=>Rule==Descent.CommonEstate?Titles.Sum()*3/5:Power==HouseholdPower.Council?
            Titles[0]+(Titles.Sum()-Titles[0])*2/3:Titles[0];
        internal void Exchange(int delta)
        {
            if(delta>=0){Titles[0]+=delta;return;}
            for(int j=Titles.Count-1;j>=0 && delta<0;j--)
            {
                int take=Math.Min(-delta,Titles[j]);
                delta+=take;Titles[j]-=take;
                if(j>0 && Titles[j]==0)Titles.RemoveAt(j);
            }
            if(delta!=0)throw new InvalidOperationException("Excess sale of land");
        }
        internal Estate Snapshot()=>new(Rule,Power,Since,Children,FirstSon,Senior,Titles.Count,Titles[0],Separated,Votes,LastRule);
    }
    private sealed partial class Town
    {
        internal readonly HashSet<int> Archive=[];
        internal readonly Queue<int> Pending=new();
        internal readonly List<int> Taught=[];
        internal readonly int[] Practice=new int[4];
        internal readonly Line[] Families=new Line[8];
        internal readonly List<Sanctuary> Temples=[];
        internal readonly Settlement[] Origins=new Settlement[Plots];
        internal readonly int[] AvoidUntil=new int[Plots],Sacred=new int[Plots];
        internal int Freedom,Fund,Rulings,Challenges,Schooling,Originals,Applications,Adopted,
            Trials,Delays,Transitions,Successions,Splits,Excluded,Promotions;
    }
    public IReadOnlyList<Sanctuary> Sanctuaries(int city)=>towns[city].Temples;
    public Settlement OriginsOf(int city,int plot,int date)
    {
        var origin=towns[city].Origins[plot];
        return origin.Since<=date?origin:default;
    }
    public static int[] Divide(int property,int children,int firstSon,Descent rule)
    {
        if(children<1 || property<0 || firstSon<0 || firstSon>children || !Enum.IsDefined(rule))
            throw new ArgumentOutOfRangeException();
        if(rule==Descent.CommonEstate)return [property];
        var result=new int[children];
        if(rule==Descent.EldestSon)result[Math.Max(0,firstSon-1)]=property;
        else for(int k=0;k<children;k++)result[k]=property/children+(k<property%children?1:0);
        return result;
    }
    private void FoundFamilies(Town t,int city)
    {
        if(Society is not {} s)return;
        t.Freedom=(int)s.Change*32+16;
        t.Origins[Centre]=new(0,1,Motive.Access,1,0);
        for(int j=0;j<8;j++)
        {
            var line=t.Families[j]=new Line{Rule=s.Succession,LastRule=s.Succession,Power=s.Authority,Since=1};
            line.Titles.Add(t.Books[j].Land);
            Children(city,1,j,line);
        }
    }
    private void Children(int city,int date,int j,Line line)
    {
        line.Children=1+Roll(date,city,6000+j,5);
        line.FirstSon=0;
        for(int child=1;child<=line.Children;child++)
            if(Roll(date,city,6030+child*10+j,2)==0){line.FirstSon=child;break;}
        line.Senior=line.Rule==Descent.EldestSon?Math.Max(1,line.FirstSon):1;
    }
    private void Kinship(Town t,int date,int city)
    {
        if(Society is not {} s)return;
        var c=t.Row;
        c.Estates=new Estate[8];
        if(date%25==0 && s.Evolve)
        {
            int news=c.Transit>c.People?3:0;
            int pressure=(t.Unrest>28?5:0)+news+Math.Min(4,t.Schooling/10);
            int anchor=16+32*(int)s.Change;
            t.Freedom=Math.Clamp(t.Freedom+(anchor-t.Freedom)/4+pressure-3+Roll(date,city,6110,7)-3,4,96);
        }
        for(int j=0;j<8;j++)
        {
            var line=t.Families[j];
            if((date+3*j)%28!=0)continue;
            t.Successions++;
            Children(city,date,j,line);
            line.LastRule=line.Rule;
            int lot=line.Titles[0];
            var parts=Divide(lot,line.Children,line.FirstSon,line.Rule);
            line.Separated=lot-parts[line.Senior-1];
            line.Titles[0]=parts[line.Senior-1];
            for(int p=0;p<parts.Length;p++)
                if(p!=line.Senior-1 && parts[p]>0)line.Titles.Add(parts[p]);
            if(line.Separated>0)t.Splits++;
            if(line.Rule==Descent.EldestSon)t.Excluded+=line.Children-1;
            line.Since=date;
            // Changes govern the NEXT transfer, leaving the existing division intact.
            if(s.Evolve && Roll(date,city,6140+j,100)<t.Freedom/5+(t.Unrest>35?12:0))
            {
                if(Roll(date,city,6160+j,2)==0)
                    line.Power=line.Power==HouseholdPower.Father?HouseholdPower.Council:HouseholdPower.Father;
                else line.Rule=(Descent)(((int)line.Rule+1+Roll(date,city,6170+j,2))%3);
                c.RuleChanges++;t.Transitions++;
            }
        }
        c.Openness=t.Freedom;c.LawChanges=t.Transitions;
        c.SuccessionCount=t.Successions;c.Divisions=t.Splits;c.Disinherited=t.Excluded;
    }

    private int FamilyVoice(Town t,int j,int date,int city,int land,int power)
    {
        if(Society==null)return power;
        var family=t.Families[j];
        family.Exchange(land-t.Books[j].Land);
        if(family.Titles.Sum()!=land || family.Titles.Any(a=>a<0))throw new InvalidOperationException("Estate mismatch");
        t.Row.Estates[j]=family.Snapshot();
        int votes=family.Votes;
        t.Row.FamilyVotes+=votes;
        if(votes>1)
        {
            int yes=0;
            for(int k=0;k<votes;k++)
                if(Roll(date,city,6300+j*12+k,100)<61+t.Freedom/8)yes++;
            if(yes*2<votes)power=power*2/3;
        }
        return power*(family.Controlled+100)/(land+100);
    }
    // The levy is part of the existing municipal budget. The separate
    // endowment can only fund alms, schools and completed foundations.
    private bool SeeWins(int date)
    {
        int crown=Policy==ImperialPolicy.FreeCities && date>=ChangeYear?32:55;
        return date%12==0 && 73+Math.Min(9,(date-1)/100)+Roll(date,Seat,6201,61)-30>crown;
    }

    private void Patronage(int date)
    {
        if(Society?.Faith!=Worship.HighSee || !SeeWins(date))return;
        // A successful national decree takes part of the royal grant and
        // redistributes it to the other cities. Reconcile to the last coin.
        var court=towns[Seat].Row;
        int stipend=court.Grant/(8*(Count-1));
        foreach(var v in towns)
        {
            if(v.Row==court)continue;
            v.Row.Grant+=stipend;v.Row.DecreeTransfer=stipend;
            court.Grant-=stipend;court.DecreeTransfer-=stipend;
        }
    }

    private void Institutions(Town t,int date,int city,ref int cash,ref int crews)
    {
        if(Society is not {} s)return;
        var c=t.Row;
        int n=c.People;
        int scale=Math.Min(12,t.Temples.Count);
        int council=t.Families.Count(f=>f.Power==HouseholdPower.Council);
        int mandate=s.Faith switch {
            Worship.HighSee=>73+Math.Min(9,(date-1)/100),
            Worship.Assemblies=>29+council*4+scale,
            Worship.TempleEstates=>47+scale,
            _=>0};
        c.Mandate=mandate;
        // National decrees use the same draw across all provinces. An
        // assembly bargains locally, while estate holders act as landlords.
        bool see=s.Faith==Worship.HighSee;
        if(mandate>0 && (see || t.Temples.Count>0) && date%12==0)
        {
            c.Dispute=true;t.Challenges++;
            c.Override=see?SeeWins(date):mandate+Roll(date,city,6201,61)-30>48;
            if(c.Override)t.Rulings++;
        }
        c.Petitions=t.Challenges;c.Interventions=t.Rulings;
        int rate=s.Faith switch {
            Worship.HighSee=>30,Worship.Assemblies=>15,Worship.Retreats=>9,
            Worship.TempleEstates=>23,_=>0};
        int opening=t.Fund;
        c.Levy=Math.Min(cash,n*(rate+(c.Override?24:0))/1000);
        cash-=c.Levy;
        c.Alms=c.Levy*(s.Faith==Worship.Assemblies?42:s.Faith==Worship.Retreats?50:16)/100;
        c.Schools=c.Levy*(s.Faith==Worship.Assemblies?38:s.Faith==Worship.Retreats?28:16)/100;
        t.Fund+=c.Levy-c.Alms-c.Schools;
        // A fully endowed institution redirects new maintenance surpluses.
        int surplus=Math.Min(c.Levy-c.Alms-c.Schools,Math.Max(0,t.Fund-Math.Max(12000,n/4)));
        c.Alms+=surplus;t.Fund-=surplus;
        t.Schooling=(t.Schooling*9+c.Schools*3000/Math.Max(1,n))/10;
        int interval=s.Faith switch {
            Worship.HighSee=>38000,Worship.Assemblies=>16000,Worship.Retreats=>50000,_=>30000};
        int price=s.Faith switch {Worship.HighSee=>4000,Worship.Assemblies=>480,Worship.Retreats=>950,_=>2200};
        int desired=(n+interval/4)/interval;
        if(t.Fund>=price && t.Temples.Count<desired && crews>=price/18 && c.Shortage==0)
        {
            int plot=-1,best=int.MinValue;
            for(int p=0;p<Plots;p++)
            {
                var b=t.Streetscape[p];var g=t.Valley.Wards[p].Soil;
                if(b.Founded==0 || t.Sacred[p]>0 || b.Kind is QuarterKind.Palace or QuarterKind.Docks)continue;
                int score=Roll(0,city,6900+p,32);
                score+=s.Faith switch {
                    Worship.HighSee=>(b.Centre?60:0)+(g.Trunk?40:0)+b.Height*6,
                    Worship.Assemblies=>Math.Min(48,b.Places/80)+(g.Hamlet!=0?20:0),
                    _=>g.Grade*3+t.Journey[p]/3+(b.Kind==QuarterKind.Gardens?45:0)};
                foreach(var edge in t.Valley.Wards[p].Links)if(t.Sacred[edge.To]>0)score-=45;
                if(score>best){best=score;plot=p;}
            }
            if(plot>=0)
            {
                t.Fund-=price;c.Construction=price;crews-=price/18;
                t.Sacred[plot]=date;t.Temples.Add(new(plot,date,price));
            }
        }
        if(opening+c.Levy!=t.Fund+c.Alms+c.Schools+c.Construction || t.Fund<0)
            throw new InvalidOperationException("Endowment mismatch");
        c.Endowment=t.Fund;c.Shrines=t.Temples.Count;
        if(c.Override)
        {
            // A successful petition reserves money for the institution.
            // A crown appointment loses patronage to the town or clergy.
            t.Unrest=Math.Clamp(t.Unrest+(see?4:-3),0,100);
        }
    }
    private void Learn(Town t,int date,int city)
    {
        var c=t.Row;
        if(Society==null)
        {
            if(c.Scholars>0)t.Knowledge+=1+c.Scholars/80;
            return;
        }
        void Archive(int id)
        {
            t.Archive.Add(id);t.Pending.Enqueue(id);
        }
        if(Society.FieldTrials)c.TrialCost=c.AcademyCost/2;
        if(c.Scholars>0)
        {
            int chance=(c.TrialCost>0?28:c.AcademyCost>0?39:17)+t.Freedom/3+t.Schooling/3+Math.Min(19,c.Scholars/25);
            if(c.Services is {} services)
                chance+=Math.Min(9,(services.Readers*100+services.Pupils*65)/c.People)
                    +Math.Min(3,services.RuralPupils*40/Math.Max(1,t.Rural));
            if(Roll(date,city,6600,100)<chance)
            {
                t.Originals++;c.Discoveries=1;
                int topic=Roll(date,city,6675,4);
                Archive(4*(city*Duration+date)+topic);
            }
        }
        // Copies retain the originating city, year and subject. Only
        // techniques already in use last year travel out on active routes.
        if(date>1)
        {
            var last=Years[date-2];
            for(int r=0;r<Routes.Length;r++)
            {
                var route=Routes[r];
                if(route.From!=city && route.To!=city || last.Edges[r].Load==0)continue;
                int other=route.From+route.To-city;
                int size=last.Cities[other].Applied;
                if(size==0 || Roll(date,city,6700+r,100)>=5+t.Freedom/9)continue;
                int id=towns[other].Taught[Roll(date,city,6780+r,size)];
                if(t.Archive.Contains(id))continue;
                Archive(id);t.Adopted++;break;
            }
        }
        if(t.Pending.Count>0 && c.Shortage==0 && (date%3==0 || c.TrialCost>0))
        {
            t.Trials++;
            int acceptance=8+t.Freedom*3/4+t.Schooling/2+(c.FamilyVotes>10?6:0);
            if(Roll(date,city,6601,100)<acceptance)
            {
                int id=t.Pending.Dequeue();t.Taught.Add(id);t.Applications++;
                t.Practice[id%4]++;c.NewTechnique=id;
            }
            else t.Delays++;
        }
        c.Trials=t.Trials;c.Delays=t.Delays;c.Ideas=t.Originals;c.Imported=t.Adopted;c.Applied=t.Applications;
        c.Hydraulics=t.Practice[0];c.Granaries=t.Practice[1];c.Printing=t.Practice[2];c.Craft=t.Practice[3];
        t.Knowledge=c.Hydraulics*24;
        if(c.Scholars>0 && Roll(date,city,6610,100)<t.Freedom/2+c.FamilyVotes+Math.Min(12,c.Printing))
            t.Promotions+=Math.Min(c.Scholars,1+t.Schooling/5);
        c.Offices=t.Promotions;
    }
    private (int Line,Motive Want,int Start) Commission(int city,int date,Town t,int serial)
    {
        int j=Roll(date,city,8100+serial,8);
        var line=t.Families[j];
        int draw=Roll(date,city,8300+serial,100);
        Motive goal=draw switch {
            <22=>Motive.Kin,<41=>Motive.Familiarity,<58=>Motive.Devotion,
            <72=>Motive.Speculation,<88=>Motive.Status,_=>Motive.Access};
        if(goal==Motive.Devotion && t.Temples.Count==0)goal=Motive.Kin;
        if(line.Rule==Descent.CommonEstate && draw<44)goal=Motive.Kin;
        if(line.Power==HouseholdPower.Council && draw>=72)goal=Motive.Kin;
        return (j,goal,Roll(date,city,8500+serial,Plots));
    }

    private int Preference(int city,int date,Town t,int p,int j,Motive want,int serial)
    {
        var block=t.Streetscape[p];
        var site=t.Valley.Wards[p];
        var line=t.Families[j];
        var host=t.Origins[p];
        if(host.Since!=0 && host.House!=j)
        {
            var owner=t.Families[host.House];
            int resistance=owner.Power==HouseholdPower.Father?25:12+owner.Votes*7;
            if(owner.Rule==Descent.CommonEstate)resistance+=Math.Min(30,owner.Children*6);
            if(t.Sacred[p]>0)resistance+=22;
            if(Roll(date/5,city,10000+p*8+j,100)<resistance)
            {
                t.Row.Refusals++;return int.MinValue;
            }
        }
        int kin=0;
        bool sacred=t.Sacred[p]>0;
        foreach(var edge in site.Links)
        {
            if(edge.Crossing>t.Bridges)continue;
            var next=t.Origins[edge.To];
            if(next.Since!=0 && next.House==j)kin++;
            if(t.Sacred[edge.To]!=0)sacred=true;
        }
        int custom=want switch {
            Motive.Kin=>Math.Min(3,kin)*(line.Rule==Descent.CommonEstate?44:line.Power==HouseholdPower.Father?21:28),
            Motive.Devotion=>sacred?65:0,
            Motive.Status=>block.Kind is QuarterKind.Gardens or QuarterKind.Market?51:site.Soil.Trunk?24:0,
            Motive.Familiarity=>host.Since>0 && host.House==j?57:site.Soil.Hamlet>0?32:0,
            Motive.Speculation=>block.Founded==0 && site.Soil.Trunk?48:0,
            _=>site.Soil.Access/5};
        int caution=t.AvoidUntil[p]>date?48:0;
        return custom-caution+Roll(date,city,20000+p+serial*Plots,23)-11;
    }
}
