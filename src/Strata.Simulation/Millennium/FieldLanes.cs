using System.Numerics;

namespace Strata.Simulation.Millennium;

public sealed partial class WalkingPlan
{
    public const float GateHalfWidth=1.65f;
    public const int FarmRoad=-2;
    public const float LaneVerge=.45f;
    public int UnservedPlots {get;private set;}

    // Grow short service lanes outwards from the existing wagon network.
    // Later holdings can branch from a neighbour's lane. Survey the whole
    // right of way before accepting it, including the turn through the gate.
    private void ConnectFields()
    {
        if(fields.Count==0)return;
        const float cell=60;
        float width=WidthFor(AccessKind.CartLane);
        float margin=width*.5f+LaneVerge;
        var network=new Dictionary<(int,int),List<Segment>>();
        var land=new Dictionary<(int,int),List<Tillage>>();
        var claims=new Dictionary<(int,int),List<Entrance>>();
        var lines=new List<Segment>();
        static IEnumerable<(int,int)> Tiles(Vector2 a,Vector2 b,float pad)
        {
            var lo=Vector2.Min(a,b)-new Vector2(pad);var hi=Vector2.Max(a,b)+new Vector2(pad);
            for(int x=(int)MathF.Floor(lo.X/cell);x<=MathF.Floor(hi.X/cell);x++)
            for(int y=(int)MathF.Floor(lo.Y/cell);y<=MathF.Floor(hi.Y/cell);y++)yield return (x,y);
        }
        static void Index<T>(Dictionary<(int,int),List<T>> table,T item,Vector2 a,Vector2 b,float pad)
        {
            foreach(var key in Tiles(a,b,pad))
            {
                if(!table.TryGetValue(key,out var row))table[key]=row=[];
                row.Add(item);
            }
        }
        void Register(WalkEdge e)
        {
            var s=new Segment(e);
            lines.Add(s);
            if(e.Cart && e.Kind!=AccessKind.Bridge && e.Road!=-1)
                Index(network,s,e.A,e.B,0);
        }
        foreach(var e in Ways)Register(e);
        foreach(var d in Doors)Index(claims,d,d.Point,d.Point,d.Radius+width*.5f+1.5f);
        foreach(var f in fields.Values)
            Index(land,f,f.Boundary.Aggregate(Vector2.Min),f.Boundary.Aggregate(Vector2.Max),margin);
        var checkedFields=new HashSet<int>();
        bool Free(int p,Vector2 a,Vector2 b)
        {
            int n=1+(int)(Vector2.Distance(a,b)/2);
            for(int j=0;j<=n;j++)
            {
                var q=Vector2.Lerp(a,b,j/(float)n);
                if(Math.Abs(q.Y-valley.River(q.X))<valley.HalfWidth(q.X)+3.55f)return false;
            }
            checkedFields.Clear();
            foreach(var key in Tiles(a,b,0))
            {
                if(claims.TryGetValue(key,out var lots))
                    foreach(var d in lots)if(Distance(d.Point,a,b)<d.Radius+width*.5f+1.5f)return false;
                if(!land.TryGetValue(key,out var plots))continue;
                foreach(var other in plots)
                {
                    if(other.Plot==p || !checkedFields.Add(other.Plot))continue;
                    var u=other.Boundary[^1];
                    foreach(var v in other.Boundary)
                    {
                        if(Distance(u,a,b)<margin || Distance(a,u,v)<margin || Distance(b,u,v)<margin)return false;
                        static float Side(Vector2 x,Vector2 y,Vector2 z)=>(y.X-x.X)*(z.Y-x.Y)-(y.Y-x.Y)*(z.X-x.X);
                        if(Side(a,b,u)*Side(a,b,v)<0 && Side(u,v,a)*Side(u,v,b)<0)return false;
                        u=v;
                    }
                }
            }
            return true;
        }
        var candidates=new HashSet<Segment>();
        bool Attach(Tillage f,float limit,bool detour=false)
        {
            var ring=f.Boundary;
            var interior=ring.Aggregate(Vector2.Zero,(u,v)=>u+v)/ring.Length;
            candidates.Clear();
            foreach(var key in Tiles(ring.Aggregate(Vector2.Min),ring.Aggregate(Vector2.Max),limit))
                if(network.TryGetValue(key,out var segments))candidates.UnionWith(segments);
            float best=float.PositiveInfinity;
            Segment? road=null;
            Vector2 gate=default,tap=default,turn=default;
            int edge=-1;
            if(candidates.Count==0)return false;
            var starts=new List<(Vector2 At,Vector2 Gate,int Edge)>();
            for(int i=0;i<ring.Length;i++)
            {
                var a=ring[i];var b=ring[(i+1)%ring.Length];
                float len=Vector2.Distance(a,b);
                const float end=GateHalfWidth+1;
                if(len<end*2)continue;
                var along=(b-a)/len;var outward=new Vector2(along.Y,-along.X);
                if(Vector2.Dot(interior-a,outward)>0)outward=-outward;
                if(detour)
                {
                    var entry=(a+b)*.5f;
                    var landing=entry+outward*3.45f;
                    if(Free(f.Plot,landing,entry) && Free(-1,landing,landing) &&
                        Enumerable.Range(0,ring.Length).All(j=>i==j ||
                            Distance(entry,ring[j],ring[(j+1)%ring.Length])>GateHalfWidth))
                        starts.Add((landing,entry,i));
                    continue;
                }
                foreach(var s in candidates)
                {
                    var near=s.Nearest((a+b)/2);
                    float offset=Math.Clamp(Vector2.Dot(near-a,along),end,len-end);
                    var entry=a+along*offset;
                    var q=s.Nearest(entry);
                    float length=Vector2.Distance(q,entry);
                    if(length>limit || length>=best || length<.1f)continue;
                    float cosine=Vector2.Dot(q-entry,outward)/length;
                    var elbow=q;
                    float cost=length*(2-cosine);
                    if(cosine<.82f)
                    {
                        // Turn along the headland first, then square up to the opening.
                        if(limit<35 || cosine<-.48f)continue;
                        elbow=entry+outward*3.45f;
                        q=s.Nearest(elbow);
                        cost=Vector2.Distance(q,elbow)+5;
                        if(cost>=best || !Free(-1,q,elbow))continue;
                    }
                    cost+=Math.Abs(valley.Relief(q)-valley.Relief(entry))*2;
                    if(cost>=best || !Free(f.Plot,elbow,entry))continue;
                    // Sharp corners or a concave parcel can obstruct the opening.
                    bool blocked=false;
                    for(int j=0;j<ring.Length;j++)
                    {
                        if(i==j)continue;
                        var c=ring[j];var d=ring[(j+1)%ring.Length];
                        if(Distance(c,elbow,entry)<GateHalfWidth || Distance(entry,c,d)<GateHalfWidth ||
                            Distance(elbow,c,d)<GateHalfWidth){blocked=true;break;}
                    }
                    if(blocked)continue;
                    best=cost;road=s;edge=i;gate=entry;tap=q;turn=elbow;
                }
            }
            if(detour)
            {
                // Search from all viable openings around obstacles. Only
                // accepted links enter the graph. Straighten the temporary
                // survey grid into the longest clear runs before paving.
                var pending=new PriorityQueue<Vector2,float>();
                var parent=new Dictionary<Vector2,Vector2>();
                var visited=new HashSet<Vector2>();
                const float step=6;
                foreach(var start in starts)pending.Enqueue(start.At,0);
                Vector2 last=default;
                while(visited.Count<140 && pending.TryDequeue(out var here,out float travelled))
                {
                    if(!visited.Add(here))continue;
                    foreach(var s in candidates)
                    {
                        var q=s.Nearest(here);
                        float d=Vector2.DistanceSquared(here,q);
                        if(d>36*36 || d>=best || !Free(-1,here,q))continue;
                        best=d;road=s;tap=q;last=here;
                    }
                    if(road!=null)break;
                    var grid=Vector2.Round(here/step)*step;
                    for(int dx=-1;dx<=1;dx++)
                    for(int dy=-1;dy<=1;dy++)
                    {
                        var v=grid+new Vector2(dx,dy)*step;
                        if(visited.Contains(v) || parent.ContainsKey(v) || !Free(-1,here,v))continue;
                        parent[v]=here;
                        pending.Enqueue(v,travelled+Vector2.Distance(here,v));
                    }
                }
                if(road==null)return false;
                var chain=new List<Vector2>{last};
                while(parent.TryGetValue(last,out var next)){chain.Add(next);last=next;}
                (turn,gate,edge)=starts.First(s=>s.At==last);
                var startPoint=road.Tap(tap);
                for(int j=0;j<chain.Count;)
                {
                    int end=chain.Count-1;
                    while(end>j && !Free(-1,startPoint,chain[end]))end--;
                    if(Vector2.DistanceSquared(startPoint,chain[end])>.000001f)
                        Register(new(startPoint,chain[end],AccessKind.CartLane,FarmRoad,width));
                    else chain[end]=startPoint;
                    startPoint=chain[end];j=end+1;
                }
                turn=startPoint;
            }
            else
            {
                if(road==null)return false;
                var joint=road.Tap(tap);
                if(Vector2.DistanceSquared(turn,tap)>.0001f)
                    Register(new(joint,turn,AccessKind.CartLane,FarmRoad,width));
                else turn=joint;
            }
            Register(new(turn,gate,AccessKind.CartLane,FarmRoad,width,f.Plot));
            var soil=valley.Wards[f.Plot].Soil;
            int texture=(int)(unchecked((uint)(History.Seed*433+City*613+f.Plot*173))*2654435761u%100);
            var border=texture<Math.Clamp(5+soil.Grade*2-soil.Wet,4,50)?FieldBorder.DryStone:
                texture<68 || soil.Hamlet!=0?FieldBorder.Rails:FieldBorder.Earth;
            fields[f.Plot]=f with {Gate=gate,Approach=turn,GateEdge=edge,Border=border};
            return true;
        }
        var remaining=fields.Values.ToList();
        foreach(int limit in new[]{12,35,80,155})
            while(remaining.RemoveAll(f=>Attach(f,limit))>0 && remaining.Count!=0){}
        remaining.RemoveAll(f=>Attach(f,100,true));
        // A surrounded or flooded parcel stays fallow until it can be reached.
        UnservedPlots=remaining.Count;
        foreach(var f in remaining)fields.Remove(f.Plot);
        Ways.Clear();graph.Clear();
        foreach(var line in lines)
        {
            var e=line.Edge;
            if(line.Cuts.Count>2)line.Cuts.Sort((a,b)=>Vector2.DistanceSquared(a,e.A).CompareTo(Vector2.DistanceSquared(b,e.A)));
            for(int i=1;i<line.Cuts.Count;i++)Connect(e with {A=line.Cuts[i-1],B=line.Cuts[i]});
        }
    }
}
