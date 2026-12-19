namespace Strata.Simulation.Millennium;

public enum QuarterKind : byte { Homes, Market, Docks, Kilns, Gardens, Guild, Palace, Hamlet }
public readonly record struct CityGround(int Grade,int Wet,int Access,int Hamlet,bool Trunk,bool Bank);
public readonly record struct Quarter(int Places,int Founded,int Rebuilt,int Height,QuarterKind Kind)
{
    public bool Centre=>Kind is QuarterKind.Market or QuarterKind.Hamlet or QuarterKind.Docks;
}
public sealed partial class CityLedger
{
    public int Districts,Added,Rebuilt,Annexations,Bridges,Sanitation,Overload,Unmaintained,Damage;
    public int RentPressure,Investment;
    public int Displaced=>Math.Max(0,Next-Seats);
    public int Served=>Math.Min(People,Math.Min(Water,Sanitation));
}

public sealed partial class EmpireHistory
{
    public const int Plots=816,Centre=390;
    private sealed partial class Town
    {
        internal CityValley Valley=null!;
        internal readonly int[] Journey=new int[Plots];
        internal readonly int[] Bridgehead=new int[Plots];
        internal readonly Quarter[] Streetscape=new Quarter[Plots];
        internal readonly List<(int Year,int Index,Quarter Block)> Changes=[];
        internal readonly int[] Neighbours=new int[Plots],MarketDistance=new int[Plots];
        internal int Bridges,Drainage,Markets,Administration,Undone,Expansion,Lost;
    }
    public CityValley Valley(int city)=>towns[city].Valley;
    public CityGround Ground(int city,int plot)=>Valley(city).Wards[plot].Soil;
    public Quarter[] Districts(int city,int year)
    {
        if(year<1 || year>Duration)throw new ArgumentOutOfRangeException(nameof(year));
        var blocks=new Quarter[Plots];
        foreach(var change in towns[city].Changes)
        {
            if(change.Year>year)break;
            blocks[change.Index]=change.Block;
        }
        return blocks;
    }
    public static int Residents(Quarter[] blocks,CityLedger city,int index)
    {
        long prefix=0;
        for(int j=0;j<index;j++)prefix+=blocks[j].Places;
        int housed=Math.Min(city.Seats,city.Next);
        return (int)((prefix+blocks[index].Places)*housed/city.Seats-prefix*housed/city.Seats);
    }
    private static void Access(Town t)
    {
        for(int j=0;j<t.Bridges;j++)
        {
            var pair=t.Valley.Crossings[j];
            t.Bridgehead[pair.South]=pair.North+1;
            t.Bridgehead[pair.North]=pair.South+1;
        }
        Array.Fill(t.Journey,int.MaxValue);
        if(t.Haul is {} h)
        {
            Array.Fill(h.Parent,-1);
            h.Reroute=false;
            t.Valley.Relax(Centre,t.Bridges,t.Journey,h.Parent,h.Discount);
        }
        else t.Valley.Relax(Centre,t.Bridges,t.Journey);
        Array.Fill(t.MarketDistance,int.MaxValue);
        t.Valley.Relax(Centre,t.Bridges,t.MarketDistance);
        for(int i=0;i<Plots;i++)
            if(i!=Centre && t.Streetscape[i].Centre)t.Valley.Relax(i,t.Bridges,t.MarketDistance);
    }
    partial void Establish()
    {
        for(int i=0;i<Count;i++)
        {
            var t=towns[i];
            t.Seats=0;t.Administration=2;t.Drainage=t.People;
            t.Valley=new CityValley(Seed,i,Sites[i]);
            if(BuildingsEnabled)StartBuildings(t,i);
            if(TransportEnabled)StartHaul(t);
            Access(t);
            FoundFamilies(t,i);
            GrowBlock(1,i,t,Centre,t.People+100,QuarterKind.Market);
        }
    }
    private void GrowBlock(int date,int i,Town t,int j,int extra,QuarterKind use)
    {
        var b=t.Streetscape[j];
        int height=b.Height;
        if(b.Founded==0)
        {
            t.Row.Added++;
            t.Expansion++;
            t.Lost+=t.Valley.Wards[j].Soil.Wet>10?280:510;
            height=1;
            if(use is QuarterKind.Market or QuarterKind.Docks or QuarterKind.Hamlet)t.Markets++;
            foreach(var e in t.Valley.Wards[j].Links)
                if(e.Crossing==0)t.Neighbours[e.To]++;
            if(use is QuarterKind.Market or QuarterKind.Hamlet or QuarterKind.Docks)
                t.Valley.Relax(j,t.Bridges,t.MarketDistance);
        }
        else if(extra>0)
        {
            t.Row.Rebuilt++;
            height=Math.Max(height,1+(b.Places+extra)/Math.Max(1200,t.Valley.Wards[j].Area));
        }
        var q=new Quarter(b.Places+extra,b.Founded==0?date:b.Founded,date,height,use);
        t.Seats+=extra;t.Streetscape[j]=q;t.Changes.Add((date,j,q));
    }
    partial void Develop(int date,int i,Town t,int crews)
    {
        var c=t.Row;
        int n=c.People;
        int worn=t.Undone+Math.Max(0,(t.Streets+t.Water+t.Storage/4)/30-c.Maintenance);
        int service=Math.Min(crews/(c.Events.HasFlag(Crisis.War)?6:2),worn/4);
        t.Undone=Math.Max(0,worn-service*4);
        crews-=service;
        if(t.Bridges<4 && n>=(t.Bridges+1)*(t.Bridges+1)*27000 &&
            crews>=420 && c.Shortage==0){crews-=420;t.Bridges++;Access(t);}
        if(TransportEnabled)
        {
            if(t.Haul!.Reroute && date%8==0)Access(t);
            Streets(date,t,ref crews,WalkingEnabled);
            Subdivide(t,date,ref crews);
        }
        int offices=Math.Min(1+crews/1200,Math.Max(0,n/1700+2-t.Administration));
        t.Administration+=offices;
        if(TransportEnabled)BuildYards(date,i,t,ref crews);
        int effective=Math.Min(crews,160+t.Administration*130);
        int target=n+n/7;
        int Extend(int old,int loss,int output,int goal)=>Math.Max(0,old-old/loss+
            Math.Min(Math.Max(0,goal-old+old/loss),output));
        int wear=t.Undone>0?38:90;
        t.Streets=Extend(t.Streets,wear,effective*5/4,target);
        t.Water=Extend(t.Water,wear,effective*Sites[i].Water/82,target);
        t.Storage=Extend(t.Storage,wear,effective*5,target*4);
        t.Drainage=Extend(t.Drainage,wear,effective*(10+Math.Min(8,t.Knowledge/80))/12,target);
        c.Overload=Math.Max(0,n+c.Transit/45-t.Streets);
        c.Clerks=t.Administration;c.Bridges=t.Bridges;c.Unmaintained=t.Undone;
        t.Streets=Math.Max(100,t.Streets-c.Overload/30);
        if(t.Undone>0)t.Drainage-=t.Drainage/50;
        c.Sanitation=t.Drainage;
        if(c.Damage>0)
        {
            int hit=Roll(date,i,105,Plots);
            int destroyed=0;
            for(int tries=0;tries<Plots && destroyed<c.Damage;tries++)
            {
                int p=(hit+tries)%Plots;
                var b=t.Streetscape[p];
                int loss=Math.Min(b.Places/3,c.Damage-destroyed);
                if(loss<=0)continue;
                if(Society!=null)t.AvoidUntil[p]=date+18+Roll(date,i,7400+p,42);
                GrowBlock(date,i,t,p,-loss,b.Kind);destroyed+=loss;
            }
            c.Damage=destroyed;
        }
        // Dense courts need floors, access to a market and drainage. At the
        // edge, existing roads, neighbouring houses and dry land lower costs.
        int builders=Math.Max(0,effective+c.Investment/10);
        int budget=Math.Min(builders,Math.Max(0,n+n/12-t.Seats));
        if(c.Shortage>0)budget/=5;
        int serial=0;
        while(budget>0)
        {
            int pick=-1,best=int.MinValue;
            var bid=Society==null?default:Commission(i,date,t,++serial);
            int visited=0,denied=0;
            for(int step=0;step<Plots;step++)
            {
                int p=(bid.Start+step*137)%Plots;
                if(Society==null)p=step;
                var b=t.Streetscape[p];var site=t.Valley.Wards[p];var g=site.Soil;
                if(site.Protected || t.Journey[p]==int.MaxValue)continue;
                bool empty=b.Founded==0;
                if(!empty && date-b.Rebuilt<3)continue;
                int distance=t.MarketDistance[p];
                if(empty && t.Neighbours[p]==0 && !(g.Hamlet>0 && n>28000 && distance<142) &&
                    (t.Bridgehead[p]==0 || t.Streetscape[t.Bridgehead[p]-1].Founded==0))continue;
                int walk=t.Journey[p];
                // Extending public services beyond a short walk is costly.
                int access=g.Access-walk/3-distance/2-Math.Max(0,walk-98)*3/2;
                int area=Math.Clamp(site.Area,1050,3100);
                if(t.Services!=null && !empty)access-=t.Services.Lots[p]*3;
                if(g.Wet>10 && t.Drainage<n)access-=27;
                if(!empty && t.Haul is {} routes)
                {
                    // A rear passage opens interior land. Deep blocks without
                    // one are expensive to subdivide again.
                    access+=Math.Min(15,routes.Lanes[p].Count*4);
                    if(b.Places>1800 && routes.Lanes[p].Count==0)access-=22;
                }
                int score=access+(empty?Math.Min(5,t.Neighbours[p])*6+(g.Hamlet>0?18:0):
                    47+Math.Min(33,(date-b.Founded)/4)+c.RentPressure/5-b.Places*25/area-b.Height*g.Grade);
                if(Society!=null)
                {
                    visited++;
                    int bonus=Preference(i,date,t,p,bid.Line,bid.Want,serial);
                    if(bonus==int.MinValue){denied++;continue;}
                    score+=bonus;
                }
                if(score>best){best=score;pick=p;}
                if(Society!=null && (visited-denied>=12 || score>147 && visited>=3))break;
            }
            c.Offers+=visited;c.Refusals+=denied;
            if(pick<0)break;
            if(Society!=null)
            {
                c.Projects++;
                if(t.Origins[pick].Since==0)t.Origins[pick]=new(bid.Line,date,bid.Want,visited,denied);
            }
            var old=t.Streetscape[pick];var ground=t.Valley.Wards[pick].Soil;
            int places=Math.Min(budget,old.Founded==0?680:920);
            var use=old.Kind;
            if(old.Founded==0)
            {
                if(ground.Hamlet>0)
                {
                    int v=ground.Hamlet-1;
                    if(BuildingsEnabled)Absorb(t,v,pick,date);
                    t.Annexed+=t.Farmers[v];places+=t.Farmers[v];t.Farmers[v]=0;
                    use=QuarterKind.Hamlet;c.Annexations++;
                }
                else if(i==Seat && t.Expansion==1)use=QuarterKind.Palace;
                else if(ground.Bank && t.Expansion%4==0)use=QuarterKind.Docks;
                else if(t.MarketDistance[pick]>=37 && t.Expansion>t.Markets*6)use=QuarterKind.Market;
                else if(t.Expansion%13==0)use=QuarterKind.Gardens;
                else if(t.Valley.Wards[pick].Point.X>530 && ground.Bank)use=QuarterKind.Kilns;
                else if(ground.Trunk && t.Expansion%3==0)use=QuarterKind.Guild;
                else use=QuarterKind.Homes;
            }
            GrowBlock(date,i,t,pick,places,use);
            if(t.Haul is {} h && old.Founded==0)
                for(int p=pick;p!=Centre && h.Parent[p]>=0;p=h.Parent[p])h.Link(p,h.Parent[p],date);
            budget-=places;
        }
        if(TransportEnabled)CloseRoutes(t);
        c.Markets=t.Markets;c.Districts=t.Expansion;c.FieldsLost=t.Lost;
    }
}
