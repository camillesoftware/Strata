namespace Strata.Simulation.Millennium;

public enum BuildingFabric { Frame, Lime, Stone, Boards }
public enum Occupation { Weaver, Joiner, Baker, Merchant, Labourer, Scholar, Potter, Carrier, Farmer, Butcher }
public enum DeedKind { Built, Sale, Inherited, Divided, Repaired, Fire, Rebuilt, Extended, WarDamage, Flood, Earthquake, Ash, Storm, Landslide, Tsunami }
public readonly record struct Deed(int Year,DeedKind Action,string Owner,int Condition,int Timber,int Stone);
public readonly record struct Builder(int Company,int Master,int TrainedBy,int Skill,int WoodSource,int StoneSource);
public readonly record struct Resident(string Name,int Born,Occupation Job,int Kin,int Shift)
{
    public HumanGenome Genome {get;init;}
    public string Activity(int year,int hour)
    {
        int age=year-Born;
        if(hour<6 || hour>=21)return "Sleeping";
        if(hour is 7 or 12 or 18)return "Eating";
        if(age<6)return "Playing";
        if(hour>=8+Shift && hour<17+Shift)
            return age<13?"Learning":age<18?"Apprentice":Job.ToString();
        return "At home";
    }
}
public sealed record Property(int Plot,int Number,int Built,int LastWork,int Condition,int Means,
    BuildingFabric Fabric,Builder Builder,Occupation Trade,Deed[] Deeds,Resident[] Residents)
{
    public string Owner=>Deeds[^1].Owner;
}

public sealed partial class EmpireHistory
{
    public PropertyRegister Properties(int city,int year)=>new(this,city,year,
        towns[city].Changes.Where(c=>c.Year<=year).GroupBy(c=>c.Index)
        .ToDictionary(g=>g.Key,g=>g.Select(c=>c.Block).ToArray()));
    internal int PropertyRoll(int year,int city,int key,int limit)=>Roll(year,city,key,limit);
}

// A street entrance can group many addresses. Its first address represents the
// house on the street. The other deeds can be queried by permanent ward/number.
public sealed class PropertyRegister
{
    private readonly EmpireHistory world;
    private readonly int city,year;
    private readonly Dictionary<int,Quarter[]> changes;
    private readonly DistrictView view;
    private readonly Dictionary<(int Plot,int Year),Builder> companies=[];
    private static readonly string[] Given=["Alys","Edric","Tomas","Nell","Rowan","Isen","Matteo","Oren","Mae","Bran","Fenna","Tess","Yara","Elin","Soren","Bryn"];
    private static readonly string[] Family=["Brook","Dale","Wren","Sallow","Croft","Rush","Bell","Wick","Pike","Moss","West","Reed","Field","Ash","Lark","Wood"];
    internal PropertyRegister(EmpireHistory world,int city,int year,Dictionary<int,Quarter[]> changes)
    {
        if(year<1 || year>world.CompletedYears)throw new ArgumentOutOfRangeException(nameof(year));
        this.world=world;this.city=city;this.year=year;this.changes=changes;
        view=world.View(city,year);
    }
    public Builder Crew(int plot,int date)
    {
        if(companies.TryGetValue((plot,date),out var company))return company;
        var ward=world.Valley(city).Wards[plot];
        int guild=(int)MathF.Floor(ward.Point.X/64)*73+(int)MathF.Floor(ward.Point.Y/64);
        int generation=(date-1)/26;
        int Master(int g)=>world.PropertyRoll(g,city,guild+180,10000)+1;
        var ledger=world.Years[date-1].Cities[city];
        int trained=world.PropertyRoll(generation-1,city,guild+58,26);
        int technique=Math.Min(21,ledger.Craft+ledger.Houses[2].Staff/50);
        int skill=Math.Clamp(34+trained+world.PropertyRoll(generation,city,guild+58,20)+technique,20,98);
        return companies[(plot,date)]=new(guild,Master(generation),Master(generation-1),skill,ledger.Timber.Source,ledger.Stone.Source);
    }
    public Property At(int plot,int number)
    {
        if(number<1 || number>(view.People[plot]+3)/4)throw new ArgumentOutOfRangeException(nameof(number));
        var phases=changes[plot];
        int start=Array.FindIndex(phases,b=>b.Places>4*(number-1));
        if(start<0)throw new InvalidDataException("Missing construction phase");
        int key=unchecked(plot*73856093+number*19349663);
        int Draw(int date,int stream,int n)=>world.PropertyRoll(date,city,unchecked(key+stream*1387),n);
        string Name(int date,int role)=>Given[Draw(date,role,Given.Length)];
        int built=phases[start].Rebuilt;
        int family=Draw(built,2,Family.Length);
        int heir=0;
        int birth=built-20-Draw(built,4,19);
        string owner=Name(birth,5)+" "+Family[family];
        // Split the old food trade without rerolling everyone else's profession.
        Occupation Profession(int date,int stream)
        {
            var job=(Occupation)Draw(date,stream,8);
            return job==Occupation.Baker && Draw(date,stream+100,3)==0?Occupation.Butcher:job;
        }
        Occupation trade=Profession(built,6);
        int condition=100,last=built,means=0,phase=start;
        Builder crew=default;
        BuildingFabric material=default;
        var deeds=new List<Deed>();
        void Record(int t,DeedKind action,int wood=0,int stone=0)=>deeds.Add(new(t,action,owner,condition,wood,stone));
        for(int t=built;t<=year;t++)
        {
            var c=world.Years[t-1].Cities[city];
            bool expansion=false;
            while(phase+1<phases.Length && phases[phase+1].Rebuilt<=t){phase++;expansion=true;}
            var block=phases[phase];
            int income=block.Kind switch {QuarterKind.Palace=>86,QuarterKind.Gardens=>74,QuarterKind.Guild=>67,
                QuarterKind.Market=>60,QuarterKind.Homes=>43,QuarterKind.Docks=>31,_=>22};
            means=Math.Clamp(income+Draw(built,8,23)-11+(trade is Occupation.Merchant or Occupation.Scholar?8:0)
                -Math.Min(c.RentPressure/6,15),5,98);
            if(t>built)
            {
                bool transfer=t-birth>=54+Draw(birth,9,18);
                bool sold=!transfer && (Draw(t,10,113)==0 || c.Events.HasFlag(Crisis.Failure) && Draw(t,11,9)==0);
                if(transfer || sold)
                {
                    var rule=c.Estates.Length>0?c.Estates[family%c.Estates.Length].Rule:Descent.EqualChildren;
                    if(sold)family=(family+1+Draw(t,12,Family.Length-1))%Family.Length;
                    if(sold || Draw(t,13,4)==0)trade=Profession(t,14);
                    birth=t-20-Draw(t,15,17);heir++;
                    owner=Name(birth,5)+" "+Family[family];
                    Record(t,sold?DeedKind.Sale:rule==Descent.EqualChildren?DeedKind.Divided:DeedKind.Inherited);
                }
                condition=Math.Max(0,condition-Draw(t,16,4));
                bool fire=c.Events.HasFlag(Crisis.Fire) && Draw(t,17,12)==0;
                if(fire || c.Events.HasFlag(Crisis.War) && Draw(t,18,17)==0)
                {
                    condition=Math.Max(0,condition-(fire && material!=BuildingFabric.Stone?72:37));
                    Record(t,fire?DeedKind.Fire:DeedKind.WarDamage);
                }
                if(c.Climate is {DamagePerThousand:>0} weather)
                {
                    var ground=world.Ground(city,plot);
                    bool water=ground.Bank || ground.Wet>9;
                    var cause=weather.WaveMetres>0 && water?DeedKind.Tsunami:
                        weather.QuakeStrength>4.6?DeedKind.Earthquake:
                        weather.Events.HasFlag(Hazard.Eruption)?DeedKind.Ash:
                        weather.Events.HasFlag(Hazard.Landslide) && ground.Grade>9?DeedKind.Landslide:
                        weather.FloodDays>4 || weather.Events.HasFlag(Hazard.DamBreak)?DeedKind.Flood:DeedKind.Storm;
                    double exposure=cause switch {
                        DeedKind.Flood or DeedKind.Tsunami=>water?3:.23,
                        DeedKind.Earthquake=>(material==BuildingFabric.Stone?1.45:.85)*(ground.Wet>9?1.35:1),
                        DeedKind.Landslide=>1+ground.Grade/15d,
                        _=>material==BuildingFabric.Boards?1.45:.82};
                    double vulnerability=exposure*(1+(100-condition)/115d+(60-crew.Skill)/100d+.08*block.Height);
                    if(Draw(t,74,1000)<weather.DamagePerThousand*vulnerability)
                    {
                        condition=Math.Max(0,condition-Math.Clamp((int)((13+weather.DamagePerThousand*.24)*vulnerability),8,93));
                        Record(t,cause);
                    }
                }
            }
            bool newBuild=t==built || condition<24;
            bool extend=expansion && t>built && means>42 && Draw(t,22,5)==0;
            if(!newBuild && !extend && condition>=39+means/3)continue;
            var builder=Crew(plot,t);
            var haul=c.Transport;
            int delay=Math.Min(40,(haul?.Delay??0)/10);
            int transport=world.Ground(city,plot).Trunk?12:0;
            int wood=Math.Clamp(c.Timber.Availability+transport-delay,0,100);
            int rock=Math.Clamp(c.Stone.Availability*2/3+means/4+transport+world.Ground(city,plot).Grade-delay,0,100);
            if(t>built && Draw(t,19,100)>Math.Min(99,(wood+rock)/3+means/2+c.Maintenance/200))continue;
            crew=builder;last=t;
            if(newBuild)
            {
                int regional=world.PropertyRoll(0,city,crew.Company,100);
                material=regional+rock/2+means/4>128 && rock>38?BuildingFabric.Stone:
                    regional+means/3>72?BuildingFabric.Lime:wood>=45 && regional<25?BuildingFabric.Boards:BuildingFabric.Frame;
            }
            bool masonry=material==BuildingFabric.Stone;
            int batches=newBuild?4:extend?2:1;
            condition=Math.Min(100,condition+(newBuild?100:18+crew.Skill/3));
            if(newBuild)condition=Math.Min(condition,65+(masonry?rock:wood)*35/100);
            Record(t,t==built?DeedKind.Built:newBuild?DeedKind.Rebuilt:extend?DeedKind.Extended:DeedKind.Repaired,
                batches*(masonry?3:8),batches*(masonry?10:2));
        }
        int members=Math.Min(4,view.People[plot]-4*(number-1));
        var occupants=new Resident[members];
        // Reconstruct only this address's lineage. A sale starts a new family,
        // while a transfer passes the title to the first modelled child.
        var site=world.Sites[city];
        var point=world.Valley(city).Wards[plot].Point;
        int household=Origin.Hash(Origin.Hash(city,plot),number);
        int generation=Origin.Hash(household,built);
        HumanGenome Founder(int slot)=>HumanGenome.Founder(world.Seed,Origin.Hash(generation,slot),site,point);
        var head=Founder(0);
        var partner=Founder(1);
        HumanGenome Child(int slot)=>HumanGenome.Child(world.Seed,Origin.Hash(generation,slot),partner,head);
        foreach(var deed in deeds)
        {
            if(deed.Action is not (DeedKind.Inherited or DeedKind.Divided or DeedKind.Sale))continue;
            var successor=Child(2);
            generation=Origin.Hash(household,deed.Year);
            head=deed.Action==DeedKind.Sale?Founder(0):successor;
            partner=Founder(1);
        }
        for(int k=0;k<members;k++)
        {
            int born=k==0?birth:k==1?Math.Min(year-18,birth+Draw(birth,20,10)-4):
                Math.Min(year,birth+18+(k-2)*3+Draw(birth,24+k,4));
            var job=k==1?Profession(birth,21):trade;
            occupants[k]=new(k==0?owner:Name(born,40+k)+" "+Family[family],born,job,heir,Draw(birth,50+k,3))
                {Genome=k switch {0=>head,1=>partner,_=>Child(k)}};
        }
        return new(plot,number,built,last,condition,means,material,crew,trade,deeds.ToArray(),occupants);
    }
}
