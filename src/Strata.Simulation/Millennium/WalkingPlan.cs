using System.Numerics;

namespace Strata.Simulation.Millennium;

public enum AccessKind { Private, Footpath, Alley, CartLane, Track, Street, Main, Bridge, Forecourt }
public enum StreetFront { Open, House, Garden }
public readonly record struct WalkEdge(Vector2 A,Vector2 B,AccessKind Kind,int Road,float Width,int Site=-1)
{
    public float Length=>Vector2.Distance(A,B);
    public bool Cart=>Kind is AccessKind.CartLane or AccessKind.Track or AccessKind.Street or AccessKind.Main or AccessKind.Bridge;
}
public readonly record struct Entrance(int Plot,int First,int Last,int Site,Vector2 Point,Vector2 Gate,float Radius)
{
    public StreetFront Frontage {get;init;}
    public float RoadHalfWidth {get;init;}
    public bool Home=>Site<0;
    public string Address=>Home?$"Ward {Plot+1} · home {First}":$"Ward {Plot+1} · site {Site}";
}
public sealed record Walk(Entrance Start,Entrance Finish,WalkEdge[] Steps,float Distance,float Cost);

public sealed partial class EmpireHistory
{
    public WalkingPlan Walks(int city,int year)=>new(this,city,year);
}

// Build the survey only for the city and year being inspected. The annual
// model records roads, alleys and gathering demand, not millions of polylines.
public sealed partial class WalkingPlan
{
    public int City {get;}
    public int Year {get;}
    public EmpireHistory History {get;}
    public TransportYear Traffic {get;}
    public Building[] Sites {get;}
    public readonly List<Entrance> Doors=[];
    public readonly List<WalkEdge> Ways=[];
    private readonly CityValley valley;
    private readonly DistrictView view;
    private readonly Dictionary<Vector2,List<int>> graph=[];
    private readonly Dictionary<int,Entrance> civic=[];
    private readonly List<Entrance>[] homes=new List<Entrance>[EmpireHistory.Plots];
    private readonly Dictionary<int,Assembly> events=[];
    private readonly List<Segment>[] nearby=new List<Segment>[EmpireHistory.Plots];
    private readonly List<Segment> segments=[];
    private sealed class Segment(WalkEdge edge)
    {
        internal readonly WalkEdge Edge=edge;
        internal readonly List<Vector2> Cuts=[edge.A,edge.B];
        internal Vector2 Nearest(Vector2 p)
        {
            var d=Edge.B-Edge.A;
            float u=Math.Clamp(Vector2.Dot(p-Edge.A,d)/Math.Max(.000001f,d.LengthSquared()),0,1);
            return u<=0?Edge.A:u>=1?Edge.B:Edge.A+u*d;
        }
        internal Vector2 Tap(Vector2 p)
        {
            var q=Nearest(p);
            foreach(var cut in Cuts)if(Vector2.DistanceSquared(cut,q)<.000001f)return cut;
            Cuts.Add(q);return q;
        }
    }
    public IReadOnlyList<Entrance> Frontages(int plot)=>homes[plot];
    internal int StreetOf(Entrance door)
    {
        var line=Closest(door.Plot,door.Gate);
        return line.Edge.Road>=0?line.Edge.Road:-1-nearby[door.Plot].IndexOf(line);
    }
    public Assembly Gathering(int id)=>events.GetValueOrDefault(id,new(id,0,0,0,0));
    public Entrance Venue(int site)=>civic[site];
    public Entrance Home(int plot,int number)
    {
        if(number<=0 || number>(view.People[plot]+3)/4)throw new ArgumentOutOfRangeException(nameof(number));
        var door=homes[plot].First(d=>d.Last>=number);
        return door with {First=number,Last=number};
    }
    public WalkingPlan(EmpireHistory history,int city,int year)
    {
        if(!history.WalkingEnabled)throw new InvalidOperationException("Enable walking when generating the history.");
        History=history;City=city;Year=year;
        valley=history.Valley(city);view=history.View(city,year);
        Traffic=history.Years[year-1].Cities[city].Transport!;
        Sites=history.Buildings(city,year);
        foreach(var e in Traffic.Gatherings)events.Add(e.Site,e);
        for(int p=0;p<nearby.Length;p++){nearby[p]=[];homes[p]=[];}
        SurveyHeadlands();
        for(int i=0;i<Traffic.Roads.Length;i++)Road(i);
        var wards=Sites.ToLookup(b=>b.Plot);
        for(int p=0;p<nearby.Length;p++)
        {
            if(view.Blocks[p].Founded==0)continue;
            foreach(var lane in history.Alleys(city,p))
            {
                if(lane.Since>year)break;
                var gate=Closest(p,lane.Gate).Tap(lane.Gate);
                var kind=lane.Cart?AccessKind.CartLane:AccessKind.Alley;
                float width=WidthFor(kind);
                var turn=Dry(p,lane.Turn);
                Add(p,gate,turn,kind,-1,width);
                Add(p,turn,Dry(p,lane.End),kind,-1,width);
            }
            Frontage(p,wards[p]);
        }
        foreach(var line in segments)
        {
            var edge=line.Edge;
            line.Cuts.Sort((a,b)=>Vector2.DistanceSquared(a,edge.A).CompareTo(Vector2.DistanceSquared(b,edge.A)));
            for(int i=1;i<line.Cuts.Count;i++)
                Connect(edge with {A=line.Cuts[i-1],B=line.Cuts[i]});
        }
        LayOutFields();
    }
    private Vector2 Dry(int p,Vector2 q)
    {
        float side=valley.Wards[p].South?1:-1;
        float margin=side*(q.Y-valley.River(q.X))-valley.HalfWidth(q.X);
        const float clearance=3.6f;
        return margin>=clearance?q:q+new Vector2(0,side*(clearance-margin));
    }
    private void Add(int p,Vector2 a,Vector2 b,AccessKind kind,int road,float width)
    {
        if(a==b)return;
        if(p>=0 && MathF.Abs(a.X-b.X)>4)
        {
            var mid=(a+b)/2;
            var dry=Dry(p,mid);
            if(mid!=dry || MathF.Abs(mid.Y-valley.River(mid.X))-valley.HalfWidth(mid.X)<5)
            {
                Add(p,a,dry,kind,road,width);Add(p,dry,b,kind,road,width);return;
            }
        }
        var s=new Segment(new(a,b,kind,road,width));
        segments.Add(s);
        if(p>=0)nearby[p].Add(s);
    }
    private void Road(int i)
    {
        var r=Traffic.Roads[i];var flow=Traffic.Crowds[i];
        var a=valley.Wards[r.A];var b=valley.Wards[r.B];
        var start=Dry(r.A,hubs[r.A]);var end=Dry(r.B,hubs[r.B]);
        var kind=r.Grade==Way.Main?AccessKind.Main:r.Grade==Way.Street?AccessKind.Street:
            flow.Footway?AccessKind.Footpath:AccessKind.Track;
        float width=WidthFor(kind);
        if(r.Crossing>0)
        {
            var cross=valley.Crossings[r.Crossing-1];
            float x=cross.X,y=valley.River(x),span=valley.HalfWidth(x)+3;
            Vector2 north=new(x,y-span),south=new(x,y+span);
            Add(r.A,start,a.South?south:north,kind,i,width);
            Add(r.B,end,b.South?south:north,kind,i,width);
            Add(-1,north,south,AccessKind.Bridge,i,width);
            return;
        }
        var bend=Dry(r.A,EmpireHistory.Bend(hubs[r.A],hubs[r.B],r.A,r.B));
        Add(r.A,start,bend,kind,i,width);Add(r.B,end,bend,kind,i,width);
    }
    private Segment Closest(int plot,Vector2 pos)
    {
        Segment? found=null;float best=float.MaxValue;
        foreach(var s in nearby[plot])
        {
            float gap=Vector2.DistanceSquared(pos,s.Nearest(pos));
            if(gap<best){best=gap;found=s;}
        }
        return found??throw new InvalidOperationException($"Ward {plot} has no public way in year {Year}");
    }
    private void Connect(WalkEdge edge)
    {
        if(edge.A==edge.B)return;
        if(!graph.TryGetValue(edge.A,out var a))graph.Add(edge.A,a=[]);
        if(!graph.TryGetValue(edge.B,out var b))graph.Add(edge.B,b=[]);
        a.Add(Ways.Count);b.Add(Ways.Count);Ways.Add(edge);
    }
    private void Frontage(int p,IEnumerable<Building> buildings)
    {
        var ward=valley.Wards[p];var hub=Dry(p,ward.Point);
        // The founding settlement can have just a market green and no approach.
        if(nearby[p].Count==0 && p==EmpireHistory.Centre)
            Add(p,hub,Dry(p,hub+new Vector2(6,0)),AccessKind.Street,-1,WidthFor(AccessKind.Street));
        var occupied=new List<Entrance>();
        var lines=nearby[p];
        float density=Math.Clamp((float)view.Blocks[p].Places/Math.Max(1,ward.Area*3),0,1);
        var block=view.Blocks[p];
        bool urban=p==EmpireHistory.Centre || block.Kind is QuarterKind.Market or QuarterKind.Guild or QuarterKind.Docks ||
            block.Kind!=QuarterKind.Hamlet && (block.Height>=2 || density>=.22f ||
            Year-block.Founded>=24 && lines.Any(l=>l.Edge.Kind is AccessKind.Main or AccessKind.Street));
        int addresses=(view.People[p]+3)/4;
        int goal=Math.Min(addresses,Math.Clamp((int)(ward.Area*(.004f+.03f*density)),5,110));
        var rng=new Random(unchecked(History.Seed*371+City*33+p*13579));
        var frontage=new Queue<(Segment line,float fraction,int side)>();
        // Reserve public gates before filling smaller private frontages.
        foreach(var b in buildings)
        {
            var court=Gathering(b.Id);
            float radius=3.4f+b.Size*.85f+Math.Min(2,MathF.Sqrt(court.Court)*.04f);
            var gate=Place(b.Id,radius,96,new Random(unchecked(b.Id*997+p*31)));
            civic.Add(b.Id,gate);
        }
        float houseRadius=2.7f-.82f*density;
        if(urban)
        {
            // Lay successive narrow plots along both sides of the busiest
            // streets, leaving room to turn at junctions. Private courts
            // are already reserved. Back lanes take the remaining addresses.
            foreach(var line in lines.OrderByDescending(l=>l.Edge.Width).ThenByDescending(l=>l.Edge.Length))
            {
                int n=(int)(line.Edge.Length/(2*houseRadius+.15f));
                if(n==0)continue;
                float spacing=line.Edge.Length/n;
                for(int j=0;j<n;j++)
                for(int side=-1;side<=1;side+=2)
                {
                    float shift=(rng.NextSingle()-.5f)*(spacing-houseRadius*2-.055f);
                    frontage.Enqueue((line,((j+.5f)*spacing+shift)/line.Edge.Length,side));
                }
            }
        }
        for(int i=0,misses=0;i<goal && misses<6;i++)
        {
            var home=Place(-1,houseRadius,12,rng);
            if(home==default){misses++;continue;}
            misses=0;
            homes[p].Add(home);
        }
        if(addresses==0)return;
        var row=homes[p];
        for(int k=0;k<row.Count;k++)
        {
            int first=1+addresses*k/row.Count,last=addresses*(k+1)/row.Count;
            row[k]=row[k] with {First=first,Last=last};
            Doors.Add(row[k]);
        }

        Entrance Place(int id,float radius,int tries,Random random)
        {
            bool home=id<0;
            Segment? road=null;
            Vector2 at=default;
            StreetFront face=StreetFront.Open;
            float best=float.NegativeInfinity;
            for(int step=0;step<tries || home && frontage.Count>0;)
            {
                bool rowPlot=home && frontage.Count!=0;
                var slot=rowPlot?frontage.Dequeue():default;
                if(!rowPlot)step++;
                var s=slot.line??lines[random.Next(lines.Count)];
                var e=s.Edge;
                var d=Vector2.Normalize(e.B-e.A);
                float side=rowPlot?slot.side:random.Next(2)==0?-1:1;
                var q=Vector2.Lerp(e.A,e.B,rowPlot?slot.fraction:random.NextSingle());
                bool street=urban && home;
                bool garden=street && random.NextSingle()<(block.Kind==QuarterKind.Gardens?.58f:.15f-.09f*density);
                float setback=radius+e.Width*.5f+(street?(garden?2.1f+random.NextSingle()*1.9f:.025f):
                    1+random.NextSingle()*(home?6:9));
                var point=q+new Vector2(d.Y,-d.X)*side*setback;
                if(!EmpireHistory.Contains(ward.Outline,point) ||
                    MathF.Abs(point.Y-valley.River(point.X))<valley.HalfWidth(point.X)+radius+1)continue;
                float gap=float.MaxValue;
                Segment closest=s;
                foreach(var l in lines)
                {
                    float distance=Vector2.Distance(point,l.Nearest(point))-l.Edge.Width*.5f;
                    if(distance<gap){gap=distance;closest=l;}
                }
                var foot=closest.Nearest(point);
                if(street && (closest!=s || Vector2.DistanceSquared(foot,q)>.0001f))continue;
                if(Dry(p,foot)!=foot)continue;
                foreach(var other in occupied)
                {
                    gap=Math.Min(gap,Distance(other.Point,point,foot)-other.Radius);
                    gap=Math.Min(gap,Distance(point,other.Point,other.Gate)-(other.Home?.4f:1.4f));
                    if(home && gap<radius)break;
                }
                if(home && gap<radius)continue;
                float score=Math.Min(radius+1,gap)+Math.Min(2,closest.Edge.Width)*.4f;
                if(score>best)
                {
                    best=score;road=closest;at=point;
                    face=!street?StreetFront.Open:garden?StreetFront.Garden:StreetFront.House;
                }
                if(home)break;
            }
            if(road==null)
            {
                if(home && homes[p].Count>0)return default;
                // Constrained plots share a street entrance at the ward green.
                road=Closest(p,hub);at=road.Nearest(hub);radius=1;
            }
            var gate=road.Tap(at);
            var access=home?AccessKind.Private:AccessKind.Forecourt;
            float width=home?.78f:1.4f+Math.Min(4.2f,MathF.Sqrt(Gathering(id).Court)*.08f);
            if(!home)radius=Math.Clamp(best-.7f,1.8f,radius);
            var result=new Entrance(p,0,0,id,at,gate,radius){Frontage=face,RoadHalfWidth=road.Edge.Width*.5f};
            occupied.Add(result);
            if(!home)Doors.Add(result);
            Connect(new(at,gate,access,-1,width,id));
            return result;
        }
    }
    private static float Distance(Vector2 p,Vector2 a,Vector2 b)
    {
        var d=b-a;
        return Vector2.Distance(p,a+d*Math.Clamp(Vector2.Dot(p-a,d)/Math.Max(.000001f,d.LengthSquared()),0,1));
    }

    // Outlying hamlets can have their own tracks before there is a bridge
    // to town. Determine reachability once, without crossing private land.
    private Dictionary<Vector2,int>? publicNetworks;
    public bool Connected(Vector2 gate,Vector2 other)
    {
        if(publicNetworks==null)
        {
            var parts=new Dictionary<Vector2,int>();
            var pending=new Queue<Vector2>();
            int id=0;
            foreach(var start in graph.Keys)
            {
                if(parts.ContainsKey(start))continue;
                parts.Add(start,++id);pending.Enqueue(start);
                while(pending.TryDequeue(out var at))
                foreach(int index in graph[at])
                {
                    var way=Ways[index];
                    if(way.Kind is AccessKind.Private or AccessKind.Forecourt)continue;
                    var next=at==way.A?way.B:way.A;
                    if(parts.TryAdd(next,id))pending.Enqueue(next);
                }
            }
            publicNetworks=parts;
        }
        return publicNetworks.TryGetValue(gate,out int part) && publicNetworks.GetValueOrDefault(other)==part;
    }
    public int ReachableDoors()
    {
        if(Doors.Count==0)return 0;
        var seen=new HashSet<Vector2>();var pending=new Queue<Vector2>();
        pending.Enqueue(Doors[0].Point);
        while(pending.TryDequeue(out var at))
        {
            if(!seen.Add(at))continue;
            foreach(int i in graph[at])
            {
                var e=Ways[i];
                pending.Enqueue(e.A==at?e.B:e.A);
            }
        }
        return Doors.Count(d=>seen.Contains(d.Point));
    }

    // Private spurs are usable only by the departing or arriving household.
    // Use a common entrance for a group of addresses on the city-scale plan.
    public Walk Route(Entrance from,Entrance to,bool gathering=false)
    {
        if(!graph.ContainsKey(from.Point) || !graph.ContainsKey(to.Point))
            throw new ArgumentException("Unknown entrance in this survey");
        var queue=new PriorityQueue<Vector2,float>();
        var cost=new Dictionary<Vector2,float>{{from.Point,0}};
        var via=new Dictionary<Vector2,WalkEdge>();
        queue.Enqueue(from.Point,0);
        while(queue.TryDequeue(out var here,out float distance))
        {
            if(distance>cost[here])continue;
            if(here==to.Point)break;
            foreach(var i in graph[here])
            {
                var e=Ways[i];
                if(e.A!=here)e=e with {A=e.B,B=e.A};
                if(e.Kind is AccessKind.Private or AccessKind.Forecourt && here!=from.Point && e.B!=to.Point)continue;
                float penalty=e.Kind switch {AccessKind.Track=>1.18f,AccessKind.Alley=>1.12f,AccessKind.Footpath=>1.08f,_=>1};
                if(e.Road>=0)
                {
                    var road=Traffic.Roads[e.Road];var traffic=Traffic.Crowds[e.Road];
                    int trips=road.Trips+(gathering?traffic.Surge:0);
                    penalty+=Math.Min(2,(float)trips/road.Capacity*.32f)+(traffic.Overgrown?.8f:0);
                }
                float next=distance+e.Length*penalty;
                if(cost.TryGetValue(e.B,out float prev) && prev<=next)continue;
                cost[e.B]=next;via[e.B]=e;queue.Enqueue(e.B,next);
            }
        }
        if(!cost.ContainsKey(to.Point))throw new InvalidOperationException("Disconnected street network");
        var steps=new List<WalkEdge>();
        for(var p=to.Point;p!=from.Point;p=via[p].A)steps.Add(via[p]);
        steps.Reverse();
        return new(from,to,steps.ToArray(),steps.Sum(e=>e.Length),cost[to.Point]);
    }
}
