namespace Strata.Simulation.Millennium;

public readonly record struct Crowd(int Visits,int Surge,bool Footway,bool EventPressure,bool Overgrown,int PeakSite);
public readonly record struct RoadProject(int Road,int Site,int Year,int Ordinary,int Surge,int PreviousCapacity);
public readonly record struct Assembly(int Site,int Visits,int Expected,int Court,int Since)
{
    public int Waiting=>Math.Max(0,Expected-Court);
    public static string Occasion(Facility kind)=>kind switch {
        Facility.Church=>"Festival service",Facility.Cemetery=>"Funeral procession",
        Facility.Library=>"Public reading",Facility.Camp=>"Muster",
        Facility.School=>"School ceremony",Facility.Shop=>"Market fair",
        Facility.Tavern=>"Feast",Facility.Bank=>"Settlement day",_=>"Relief distribution"};
}
public sealed partial class TransportYear
{
    public Assembly[] Gatherings=[];
    public Crowd[] Crowds=[];
    public int EventWidenings,CourtWork;
    public RoadProject[] EventRoads=[];
}
public sealed partial class EmpireHistory
{
    public bool WalkingEnabled {get;}
    private sealed partial class Teamsters
    {
        internal readonly Dictionary<int,(int Places,int Since)> Courts=[];
        internal readonly Dictionary<int,int> Desire=[];
        internal readonly List<RoadProject> Projects=[];
        internal readonly List<Road>?[] StreetsByWard=new List<Road>?[Plots];
        internal readonly int[] Queue=new int[Plots],Seen=new int[Plots],Residents=new int[Plots],Weight=new int[Plots],Extra=new int[Plots];
        internal readonly Road?[] Inbound=new Road?[Plots];
        internal int Survey,Indexed;
    }

    // A different catchment for each venue. Use the nearest occupied wards
    // along existing rights of way, with smaller weights farther from the gate.
    private static void Gatherings(Town t,int date,ref int crews)
    {
        var h=t.Haul!;var year=t.Row.Transport!;var sites=t.Services!.Urban;
        var wards=t.Valley.Wards;
        int budget=t.Row.Shortage>0?0:crews/16;
        for(int p=0;p<Plots;p++)
            h.Residents[p]=(int)((long)t.Streetscape[p].Places*Math.Min(t.Seats,t.People)/t.Seats);

        // Regular local desire can open a pedestrian shortcut between adjacent
        // wards. A paved route keeps the right of way even if traffic declines.
        for(int p=0;p<Plots;p++)
        {
            if(h.Residents[p]==0)continue;
            foreach(var edge in wards[p].Links)
            {
                int j=edge.To;
                if(j<=p || edge.Crossing!=0 || h.Residents[j]==0)continue;
                int demand=Math.Min(h.Residents[p],h.Residents[j])/32;
                int key=Teamsters.Key(p,j);
                if(h.Network.TryGetValue(key,out var existing))
                {
                    if(existing.Shortcut)
                    {
                        existing.Trips+=demand;
                        existing.Footfall=demand>4?0:existing.Footfall+1;
                    }
                    continue;
                }
                int pressure=Math.Clamp(h.Desire.GetValueOrDefault(key)+(demand>8?1:-1),0,12);
                h.Desire[key]=pressure;
                int cost=2+edge.Cost/20;
                if(pressure<8 || cost>budget)continue;
                budget-=cost;crews-=cost;year.RoadWork+=cost;
                h.Link(p,j,date).Shortcut=true;
            }
        }
        for(int k=h.Indexed;k<h.Roads.Count;k++)
        {
            var r=h.Roads[k];
            (h.StreetsByWard[r.A]??=[]).Add(r);
            (h.StreetsByWard[r.B]??=[]).Add(r);
        }
        h.Indexed=h.Roads.Count;
        year.Crowds=new Crowd[h.Roads.Count];
        year.Gatherings=new Assembly[sites.Count];
        for(int i=0;i<sites.Count;i++)
        {
            var s=sites[i];int plot=s.Plot;
            int cap=s.Supply;
            var court=h.Courts.GetValueOrDefault(s.Id);
            // One peak arrival window. Worshippers can gather outdoors.
            // Graves and book volumes have different visitor turnover.
            (int daily,int peak)=s.Kind switch {
                Facility.Church=>(cap/28,cap*5/4),
                Facility.Cemetery=>(cap/400,cap/12),
                Facility.Library=>(cap/30,cap/3),
                Facility.School=>(cap*3/4,cap*2),
                Facility.Hospital=>(cap*2,cap*4),
                Facility.Shop=>(cap*5,cap*14),
                Facility.Tavern=>(cap*2,cap*3),
                Facility.Bank=>(cap/15,cap/6),
                _=>(cap/8,cap)};
            if(cap==0)
            {
                year.Gatherings[i]=new(s.Id,0,0,court.Places,court.Since);
                continue;
            }
            int stamp=++h.Survey;
            h.Queue[0]=plot;h.Seen[plot]=stamp;
            int count=1,limit=Math.Min(48,6+peak/120);
            for(int k=0;k<count && count<limit;k++)
            {
                int p=h.Queue[k];
                if(h.StreetsByWard[p] is not {} ways)continue;
                foreach(var way in ways)
                {
                    int j=way.A==p?way.B:way.A;
                    if(h.Seen[j]==stamp)continue;
                    h.Seen[j]=stamp;h.Inbound[j]=way;h.Queue[count++]=j;
                    if(count>=limit)break;
                }
            }
            int total=0,people=0;
            for(int k=0;k<count;k++)
            {
                int p=h.Queue[k],n=h.Residents[p];
                people+=n;
                total+=h.Weight[p]=n==0?0:Math.Max(1,n*8/(k+8));
            }
            peak=Math.Min(peak,people);daily=Math.Min(daily,peak);
            // Weighted cumulative rounding preserves every arrival even on
            // very small streets. Aggregate subtrees before taking maxima.
            int prefix=0,assigned=0,added=0;
            for(int k=0;k<count && total>0;k++)
            {
                int p=h.Queue[k];prefix+=h.Weight[p];
                int day=(int)((long)daily*prefix/total);
                int eventOnly=(int)((long)(peak-daily)*prefix/total);
                h.Weight[p]=day-assigned;h.Extra[p]=eventOnly-added;
                assigned=day;added=eventOnly;
            }
            for(int k=count-1;k>0 && total>0;k--)
            {
                int p=h.Queue[k];
                var road=h.Inbound[p]!;
                int parent=road.A==p?road.B:road.A;
                h.Weight[parent]+=h.Weight[p];h.Extra[parent]+=h.Extra[p];
                road.Visitors+=h.Weight[p];
                if(h.Extra[p]>road.Peak){road.Peak=h.Extra[p];road.PeakSite=s.Id;}
                h.Flow[p]+=h.Weight[p];
            }
            h.Flow[plot]+=daily;
            int target=Math.Min(peak,Math.Max(80,wards[plot].Area*2/Math.Max(1,t.Services.Lots[plot])));
            int extra=Math.Min(600,target-court.Places);
            int work=2+extra/65+wards[plot].Soil.Grade/6;
            if(extra>0 && budget>=work)
            {
                budget-=work;crews-=work;year.RoadWork+=work;year.CourtWork+=work;
                court=(court.Places+extra,court.Since==0?date:court.Since);
                h.Courts[s.Id]=court;
            }
            year.Gatherings[i]=new(s.Id,daily,peak,court.Places,court.Since);
        }
    }
}
