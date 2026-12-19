namespace Strata.Simulation.Millennium;

public enum YardKind { Pasture, Livery, House }
public readonly record struct Stable(int Plot,YardKind Kind,int Since,int Stalls,int Horses,int Oxen,int FirstDoor=0)
{
    public int Animals=>Horses+Oxen;
    // A household with a rear court reserves two stalls. Addresses are one-based.
    public int HomeCount=>Kind==YardKind.House?Stalls/2:0;
    public int Door(int index)=>index==0?FirstDoor:index*12+1+(Plot*17+index*7+Since*19+index*index)%12;
    public int HomeIndex(int door)
    {
        int i=(door-1)/12;
        return door>0 && i<HomeCount && Door(i)==door?i:-1;
    }
}
public enum Way { Track, Street, Main }
public readonly record struct Passage(int A,int B,int Since,int Improved,Way Grade,int Trips,int Crossing)
{
    public int Capacity=>Grade switch {Way.Main=>8500,Way.Street=>2100,_=>420};
}
public sealed partial class TransportYear
{
    public int LaneCount;
    public int MeadowHay,HayOpening,HayClosing,HaySpoiled,FeedEaten;
    public int Horses,Oxen,Needed,Fodder,PastureLoss,StableWork,RoadWork,Retired,Acquired,Relocated;
    public int HaulLimit,HaulUsed,ThroughRoad,ProvisionLoads,Delay,Upgrades;
    public int Animals=>Horses+Oxen;
    public Stable[] Yards=[];
    public Passage[] Roads=[];
}
public sealed partial class CityLedger
{
    public TransportYear? Transport;
}

public sealed partial class EmpireHistory
{
    public bool TransportEnabled {get;}
    private sealed partial class Town
    {
        internal Teamsters? Haul;
    }
    private sealed partial class Teamsters
    {
        internal readonly int[] Parent=new int[Plots],Flow=new int[Plots];
        internal int LaneCount;
        internal readonly List<BackLane>[] Lanes=Enumerable.Range(0,Plots).Select(_=>new List<BackLane>()).ToArray();
        internal readonly Dictionary<int,Road> Network=[];
        internal readonly List<Road> Roads=[];
        internal readonly List<Stable> Sites=[];
        internal readonly HashSet<int> Occupied=[];
        internal int Horses,Oxen,Target,Delay,PastureLoss,Hay,Rain;
        internal readonly int[] Disuse=new int[Plots];
        internal bool Reroute;
        internal sealed class Road(int a,int b,int date,int bridge)
        {
            internal readonly int A=a,B=b,Since=date,Crossing=bridge;
            internal int Improved=date,Trips,Pressure,Visitors,Peak,Footfall,PeakSite;
            internal bool Shortcut;
            internal Way Grade=bridge>0?Way.Street:Way.Track;
        }
        internal static int Key(int a,int b)=>Math.Min(a,b)*Plots+Math.Max(a,b);
        internal Road Link(int a,int b,int date,int bridge=0)
        {
            int key=Key(a,b);
            if(Network.TryGetValue(key,out var road))return road;
            road=new(a,b,date,bridge);Network.Add(key,road);Roads.Add(road);
            return road;
        }
        internal int Discount(int a,int b)=>Network.TryGetValue(Key(a,b),out var r)?(int)r.Grade:0;
    }

    private static void StartHaul(Town t)
    {
        int n=t.People;
        var h=t.Haul=new Teamsters{Target=n/70+6,Horses=n/150+2,Oxen=n/120+3};
        h.Sites.Add(new(Centre,YardKind.Livery,1,h.Target+4,0,0));
        h.Occupied.Add(Centre);
        for(int p=0;p<Plots;p++)
        {
            int j=t.Valley.Wards[p].Approach;
            if(j>=0)h.Link(p,j,1);
        }
    }
    // Opening stock serves this year's deliveries. Improvements ordered later
    // cannot retrospectively supply teams for this harvest.
    private static void Hitch(Town t)
    {
        var h=t.Haul!;
        var c=t.Row;
        var v=c.Transport=new(){Needed=h.Target,PastureLoss=h.PastureLoss};
        int stalls=0,outside=0;
        foreach(var yard in h.Sites){stalls+=yard.Stalls;if(yard.Kind==YardKind.Pasture)outside+=yard.Stalls;}
        int old=h.Horses+h.Oxen;
        int available=Math.Min(stalls,Math.Min(h.Target+Math.Max(0,old-h.Target)*4/5,old+Math.Max(3,old/9)));
        // Winter feed charged in grain-equivalent monthly rations, after the
        // village subsistence share. Feed may draw on the extra three-month
        // reserve before any of it can be exported.
        int spare=Math.Max(0,t.LocalGrain-t.Rural*12);
        v.HayOpening=h.Hay;v.HaySpoiled=h.Hay/12;
        // The grazing footprint displaces crops but produces a distinct
        // hay cut. It shares local rainfall and cannot feed the citizens.
        v.MeadowHay=h.PastureLoss*Math.Clamp(h.Rain,40,120)/100;
        int carry=h.Hay-v.HaySpoiled+v.MeadowHay;
        int fodderBudget=t.Surplus+spare+carry;
        int desired=available*(c.People<35000?56:40)/100;
        int ox=Math.Clamp(desired,Math.Min(available,Math.Max(0,h.Oxen-h.Oxen/8-1)),
            Math.Min(available,h.Oxen+Math.Max(2,old/12)));
        int grazed=Math.Min(ox,outside);
        int fed=Math.Min(grazed,fodderBudget/5);
        int feed=fed*5;
        int inside=Math.Min(ox-grazed,(fodderBudget-feed)/10);
        feed+=inside*10;v.Oxen=fed+inside;
        v.Horses=Math.Min(available-ox,(fodderBudget-feed)/15);
        v.FeedEaten=feed+15*v.Horses;
        // Keep up to one winter of fodder under cover. Only new grain
        // charged this year competes with this harvest's human rations.
        int fresh=Math.Max(0,v.FeedEaten-carry);
        int kept=Math.Max(0,carry-v.FeedEaten);
        int excess=Math.Max(0,kept-Math.Max(available*14,outside*6));
        kept-=excess;v.HaySpoiled+=excess;
        int store=Math.Min(Math.Max(0,v.FeedEaten-kept),Math.Max(0,fodderBudget-carry-fresh)/6);
        v.Fodder=fresh+store;
        h.Hay=v.HayClosing=kept+store;
        int reserve=Math.Max(0,v.Fodder-t.Surplus);
        t.LocalGrain-=reserve;t.Surplus-=v.Fodder-reserve;
        v.Acquired=Math.Max(0,v.Horses-h.Horses)+Math.Max(0,v.Oxen-h.Oxen);
        v.Retired=Math.Max(0,h.Horses-v.Horses)+Math.Max(0,h.Oxen-v.Oxen);
        h.Horses=v.Horses;h.Oxen=v.Oxen;
        // Porters carry a small independent load even after fodder failure.
        int relays=Math.Min(c.People/2,(t.Services?.RuralCarriers??0)*14);
        v.HaulLimit=(int)((long)(c.People*4+v.Horses*1050+v.Oxen*840+relays)*(100-h.Delay)/100);
        v.Yards=new Stable[h.Sites.Count];
        int horses=v.Horses,oxen=v.Oxen;
        // Keep private riding animals near their owners. Put draft oxen
        // onto grazing land first. Allocate occupied stalls across each class.
        foreach(var kind in new[]{YardKind.House,YardKind.Pasture,YardKind.Livery})
        {
            int left=0;
            foreach(var y in h.Sites)if(y.Kind==kind)left+=y.Stalls;
            int allotment=kind switch {
                YardKind.House=>Math.Min(left,Math.Max(v.Horses/5, horses+oxen-stalls+left)),
                YardKind.Pasture=>Math.Min(left,Math.Max(oxen,horses+oxen-h.Sites.Where(s=>s.Kind==YardKind.Livery).Sum(s=>s.Stalls))),
                _=>horses+oxen};
            for(int k=0;k<h.Sites.Count;k++)
            {
                var y=h.Sites[k];if(y.Kind!=kind)continue;
                int take=(int)((long)y.Stalls*allotment/left);
                int mounts=kind==YardKind.Pasture?Math.Max(0,take-oxen):Math.Min(take,horses);
                mounts=Math.Min(mounts,horses);
                allotment-=take;
                v.Yards[k]=y with {Horses=mounts,Oxen=take-mounts};
                horses-=mounts;oxen-=take-mounts;left-=y.Stalls;
            }
        }
        if(horses+oxen!=0)throw new InvalidOperationException("Unassigned team");
    }
    private static int CourtLimit(Town t,int p,int first)
    {
        var b=t.Streetscape[p];
        if(b.Kind is not (QuarterKind.Homes or QuarterKind.Palace or QuarterKind.Guild or QuarterKind.Hamlet))return 0;
        // Large lots have open ground. Crowded tenements lose rear courts.
        int area=t.Valley.Wards[p].Area;
        int homes=Math.Min(b.Places,(int)((long)Math.Min(t.People,t.Seats)*b.Places/Math.Max(1,t.Seats)))/4;
        int yards=Math.Min(area/(b.Kind==QuarterKind.Palace?85:135),homes<first?0:Math.Max(1,homes/12));
        return 2*Math.Min(yards,Math.Max(0,area/100-b.Height*2));
    }

    private void BuildYards(int date,int i,Town t,ref int crews)
    {
        var h=t.Haul!;var c=t.Row;var v=c.Transport!;
        // Demand persists through short interruptions. Road freight needs
        // teams at both ends. Water traffic needs fewer animals at the quay.
        int need=6+c.People/64+v.ThroughRoad/830+c.Transit/3500+c.Shortage/700;
        if(v.HaulUsed>=v.HaulLimit*9/10)need+=Math.Max(2,v.Animals/6);
        h.Target=Math.Max(8,(h.Target*2+need+2)/3);
        int[] stalls=new int[3];
        h.PastureLoss=0;
        for(int k=h.Sites.Count-1;k>=0;k--)
        {
            var y=h.Sites[k];int p=y.Plot;
            h.Disuse[p]=v.Yards[k].Animals*4<y.Stalls?h.Disuse[p]+1:0;
            int limit=y.Kind switch {
                YardKind.Pasture=>t.Streetscape[p].Founded>0?0:y.Stalls,
                YardKind.House=>CourtLimit(t,p,y.FirstDoor),_=>y.Stalls};
            if(h.Disuse[p]>=14 && p!=Centre)
            {
                limit=Math.Min(limit,y.Stalls/2);
                if(y.Kind==YardKind.House)limit-=limit%2;
                if(limit<4)limit=0;
                h.Disuse[p]=0;
            }
            if(limit<y.Stalls)
            {
                v.Relocated+=y.Stalls-limit;
                if(limit==0){h.Sites.RemoveAt(k);h.Occupied.Remove(p);continue;}
                h.Sites[k]=y=y with {Stalls=limit};
            }
            stalls[(int)y.Kind]+=y.Stalls;
        }
        int workforce=Math.Min(crews/7,Math.Max(1,h.Target/14+2));
        int reserve=h.Target+h.Target/8+2;
        foreach(var kind in new[]{YardKind.Pasture,YardKind.Livery,YardKind.House})
        {
            int target=kind switch {YardKind.Pasture=>reserve*52/100,
                YardKind.House=>reserve/10,_=>reserve*38/100};
            int wanted=target-stalls[(int)kind];
            if(wanted<=0 || workforce<=0)continue;
            int pick=-1,room=0,best=int.MinValue,door=0;
            int perCrew=kind==YardKind.Pasture?12:kind==YardKind.Livery?5:2;
            // Add bays on the original site first. Keep large cart yards
            // concentrated on market roads without filling every parcel.
            for(int k=0;k<h.Sites.Count && wanted>0 && workforce>0;k++)
            {
                var y=h.Sites[k];if(y.Kind!=kind)continue;
                int land=t.Valley.Wards[y.Plot].Area;
                int limit=kind switch {
                    YardKind.Pasture=>Math.Clamp(land/5,52,510),
                    YardKind.Livery=>Math.Clamp(land/10,38,260),
                    _=>CourtLimit(t,y.Plot,y.FirstDoor)};
                int extension=Math.Min(Math.Min(limit-y.Stalls,perCrew*workforce),Math.Max(6,wanted));
                if(kind==YardKind.House)extension-=extension%2;
                if(extension<=0)continue;
                int labor=(extension+perCrew-1)/perCrew;
                crews-=labor;v.StableWork+=labor;workforce-=labor;
                h.Sites[k]=y with {Stalls=y.Stalls+extension};
                stalls[(int)kind]+=extension;wanted-=extension;
            }
            if(wanted<=0 || workforce<=0)continue;
            for(int p=0;p<Plots;p++)
            {
                var b=t.Streetscape[p];var w=t.Valley.Wards[p];
                int walk=t.Journey[p];
                if(w.Protected || h.Occupied.Contains(p) || walk==int.MaxValue)continue;
                int score=0,cap=0,first=0;
                switch(kind)
                {
                    case YardKind.Pasture:
                        if(b.Founded!=0 || w.Soil.Hamlet!=0 || w.Soil.Wet>15 || w.Soil.Grade>=17)continue;
                        if(!w.Soil.Trunk && t.Neighbours[p]==0)continue;
                        score=(w.Soil.Trunk?22:0)+Math.Min(t.Neighbours[p],3)*9-Math.Abs(walk-65)/2-w.Soil.Wet-w.Soil.Grade*2;
                        cap=Math.Clamp(w.Area/5,52,510);
                        break;
                    case YardKind.Livery:
                        if(b.Founded==0 || b.Kind is QuarterKind.Gardens or QuarterKind.Palace)continue;
                        score=(b.Centre?75:0)+(w.Soil.Trunk?35:0)+Math.Min(55,h.Flow[p]/90)-w.Soil.Wet;
                        cap=Math.Clamp(w.Area/10,38,260);
                        break;
                    default:
                        first=1+Roll(0,i,p+85230,7);
                        cap=CourtLimit(t,p,first);
                        score=(b.Kind==QuarterKind.Palace?100:0)+cap-walk/5;
                        break;
                }
                if(cap>0 && score>best){pick=p;room=cap;best=score;door=first;}
            }
            if(pick<0)continue;
            h.Disuse[pick]=0;
            int built=Math.Min(room,Math.Min(workforce*perCrew,Math.Max(wanted,Math.Min(room,24))));
            if(kind==YardKind.House)built-=built%2;
            if(built<=0)continue;
            int cost=(built+perCrew-1)/perCrew;
            v.StableWork+=cost;workforce-=cost;crews-=cost;
            h.Sites.Add(new(pick,kind,date+1,built,0,0,door));
            stalls[(int)kind]+=built;
            h.Occupied.Add(pick);
        }
        h.PastureLoss=stalls[(int)YardKind.Pasture]*8;
    }

    private static void CloseRoutes(Town t)
    {
        var h=t.Haul!;var v=t.Row.Transport!;
        for(int k=h.Sites.Count-1;k>=0;k--)
        {
            var y=h.Sites[k];
            if(y.Kind!=YardKind.Pasture || t.Streetscape[y.Plot].Founded==0)continue;
            h.PastureLoss-=y.Stalls*8;v.Relocated+=y.Stalls;
            h.Occupied.Remove(y.Plot);h.Sites.RemoveAt(k);
        }
        // A new frontage connects at completion and starts drawing trips next year.
        int before=v.Roads.Length;
        if(before==h.Roads.Count)return;
        if(v.Crowds.Length>0)Array.Resize(ref v.Crowds,h.Roads.Count);
        Array.Resize(ref v.Roads,h.Roads.Count);
        for(int j=before;j<h.Roads.Count;j++)
        {
            var r=h.Roads[j];
            v.Roads[j]=new(r.A,r.B,r.Since,r.Improved,r.Grade,0,r.Crossing);
        }
    }

    private static void Streets(int date,Town t,ref int crews,bool walking)
    {
        var h=t.Haul!;var v=t.Row.Transport!;
        var blocks=t.Streetscape;var wards=t.Valley.Wards;
        Array.Clear(h.Flow);
        foreach(var road in h.Roads)road.Trips=road.Visitors=road.Peak=0;
        for(int k=0;k<t.Bridges;k++)
        {
            var b=t.Valley.Crossings[k];
            h.Link(b.North,b.South,date,k+1);
        }
        // Market trips and through-loads share rights of way. Retain old
        // paths after a new bridge or a paved shortcut changes the route.
        void Send(int plot,int trips)
        {
            for(int p=plot;p!=Centre && h.Parent[p]>=0;p=h.Parent[p])
            {
                int j=h.Parent[p];
                var road=h.Link(p,j,date);
                road.Trips+=trips;h.Flow[p]+=trips;
                if(blocks[j].Centre && j!=Centre)trips=(trips+1)/2;
            }
        }
        for(int p=0;p<Plots;p++)
        {
            var b=blocks[p];
            if(b.Founded==0)
            {
                int village=wards[p].Soil.Hamlet;
                if(village>0 && h.Parent[p]>=0)Send(p,t.Farmers[village-1]/20);
                continue;
            }
            int residents=(int)((long)b.Places*Math.Min(t.Seats,t.People)/t.Seats);
            int trade=b.Kind==QuarterKind.Docks?t.Row.Transit/(900*Math.Max(1,t.Markets)):0;
            // Established markets draw traffic away from the old centre.
            int errands=1+residents/(b.Centre?6:13);
            Send(p,errands+trade);
            foreach(var e in wards[p].Links)
            {
                int j=e.To;
                if(j<=p || e.Crossing!=0 || blocks[j].Founded==0)continue;
                if(!b.Centre && !blocks[j].Centre && (p*131+j*23)%5>=2)continue;
                int local=Math.Min(residents,blocks[j].Places)/(b.Centre || blocks[j].Centre?6:20);
                var link=h.Link(p,j,date);
                link.Trips+=local;
            }
        }
        foreach(var y in v.Yards)Send(y.Plot,y.Animals*(y.Kind==YardKind.House?1:2));
        if(walking)Gatherings(t,date,ref crews);
        // Several busy years precede widening. Neglected surfaces decay
        // without erasing the underlying right of way.
        int budget=crews/9;
        long excess=0,total=0;
        var ways=v.Roads=new Passage[h.Roads.Count];
        for(int k=0;k<ways.Length;k++)
        {
            var r=h.Roads[k];
            int threshold=r.Grade==Way.Track?120:1650;
            int work=(r.Grade==Way.Track?4:16)+(wards[r.A].Soil.Grade+wards[r.B].Soil.Grade)/3;
            if(r.Crossing!=0)work*=3;
            // Destination visits count every day. Size the road for the largest
            // single gathering, but never charge that surge to everyday freight.
            int regular=r.Trips+r.Visitors;
            int capacity=r.Grade==Way.Track?420:2100;
            bool occasion=walking && regular+r.Peak>capacity;
            r.Pressure=Math.Clamp(r.Pressure+(regular>=threshold?1:-1),-32,16);
            if(occasion)r.Pressure=Math.Max(5,r.Pressure);
            if(walking)v.Crowds[k]=new(r.Visitors,r.Peak,r.Shortcut,occasion && regular<threshold,
                r.Shortcut && r.Footfall>=15 && regular<5 && r.Peak==0 && r.Grade==Way.Track,r.Peak>0?r.PeakSite:-1);
            if(r.Grade!=Way.Main && r.Pressure>=5 && budget>=work && t.Row.Shortage==0)
            {
                if(walking && regular<threshold && occasion)
                {
                    v.EventWidenings++;
                    h.Projects.Add(new(k,r.PeakSite,date,regular,r.Peak,capacity));
                }
                r.Grade++;budget-=work;crews-=work;v.RoadWork+=work;v.Upgrades++;
                r.Improved=date;r.Pressure=0;h.Reroute=true;
            }
            else if(r.Pressure<=-30 && regular<threshold/8 && (!walking || regular+r.Peak<=(r.Grade==Way.Main?2100:420)) && t.Undone>0 && r.Grade>Way.Track)
            {
                r.Grade--;r.Pressure=0;r.Improved=date;h.Reroute=true;
            }
            var road=ways[k]=new(r.A,r.B,r.Since,r.Improved,r.Grade,regular,r.Crossing);
            total+=road.Trips;excess+=Math.Max(0,road.Trips-road.Capacity);
        }
        if(walking && v.EventWidenings>0)v.EventRoads=h.Projects.TakeLast(v.EventWidenings).ToArray();
        h.Delay=v.Delay=(int)(excess*35/Math.Max(1,total));
    }
}
