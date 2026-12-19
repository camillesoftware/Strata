using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class CityPlan
{
    internal bool Network=>Country?.Shared==true;
    internal sealed class Lane(int a,int b,float length)
    {
        internal readonly int A=a,B=b;
        internal readonly float Length=length;
        internal int Load,Opened=int.MaxValue;
        internal bool Trunk,Bridge;
        internal int Inner;
        internal int Other(int node)=>node==A?B:A;
    }
    private sealed class Junction(Vector2 p)
    {
        internal readonly Vector2 At=p;
        internal readonly List<Lane> Edges=[];
        internal Lane? Parent,MarketWay;
        internal float Effort;
        internal string Destination="";
        internal float Distance=float.PositiveInfinity;
        internal int Load;
    }
    private readonly List<Junction> nodes=[];
    internal readonly List<Lane> Lanes=[];
    private int[] upstream=[];
    private int centreNode;
    private float streetFrame=1;
    internal Vector2 Node(int i)=>nodes[i].At;
    internal int RampartYear=int.MaxValue;
    internal readonly List<Vector2> Gates=[];
    internal int BusyRoads=>Lanes.Count(l=>l.Load>=650);
    private int Closest(Vector2 p)=>Enumerable.Range(0,nodes.Count).MinBy(i=>nodes[i].At.DistanceSquaredTo(p));
    // Clip a catchment to the perpendicular bisector. Edges shared by two
    // catchments become a single street, with two independent frontages.
    private static List<Vector2> Clip(List<Vector2> pts,Vector2 mid,Vector2 normal)
    {
        var result=new List<Vector2>();
        var a=pts[^1];float da=(a-mid).Dot(normal);
        foreach(var b in pts)
        {
            float db=(b-mid).Dot(normal);
            if((da>0)!=(db>0))result.Add(a.Lerp(b,da/(da-db)));
            if(db<=0)result.Add(b);
            a=b;da=db;
        }
        return result;
    }
    private void LayStreets()
    {
        var random=new Random(Seed*319+7751+(int)Site);
        float R()=>random.NextSingle();
        bool delta=Site==Ground.Delta,ridge=Site==Ground.Ridge;
        var edges=new Dictionary<(int,int),Lane>();
        int JunctionAt(Vector2 p)
        {
            int i=nodes.FindIndex(n=>n.At.DistanceSquaredTo(p)<.16f);
            if(i>=0)return i;
            nodes.Add(new(p));return nodes.Count-1;
        }
        Lane Connect(int a,int b)
        {
            var key=(Math.Min(a,b),Math.Max(a,b));
            if(edges.TryGetValue(key,out var existing))return existing;
            var lane=new Lane(a,b,Node(a).DistanceTo(Node(b)));
            nodes[a].Edges.Add(lane);nodes[b].Edges.Add(lane);
            Lanes.Add(lane);edges[key]=lane;return lane;
        }
        var blocksToFill=new List<(Lane lane,Vector2 inward,Vector2[] poly,Courtyard yard)>();
        foreach(int side in delta?new[]{-1,1}:new[]{0})
        {
            float dx=ridge?101:delta?84:73,dy=ridge?57:delta?66:76;
            int nx=(int)(1050/dx),ny=(int)((delta?600:710)/dy);
            int top=delta?0:-ny;
            var seeds=new List<Vector2>();
            for(int i=-nx;i<nx;i++)
            for(int j=top;j<ny;j++)
                seeds.Add(new(i+.12f+R()*.76f,j+.12f+R()*.76f));
            Vector2 GroundPoint(Vector2 q)
            {
                float x=q.X*dx,h=q.Y*dy;
                if(delta)return Shore(x,side)+Vector2.Down*(side*(9+h));
                if(ridge)return new(x+24*MathF.Sin(h/103),h+Bend(x)*.56f+16*MathF.Sin(h/112+x/122));
                return new(x+26*MathF.Sin(h/132+Phase),h+25*MathF.Sin(x/191+h/137));
            }
            foreach(var s in seeds)
            {
                List<Vector2> poly=[new(-nx,top),new(nx,top),new(nx,ny),new(-nx,ny)];
                foreach(var b in seeds)
                    if(s!=b && s.DistanceSquaredTo(b)<10)poly=Clip(poly,(s+b)/2,b-s);
                var ids=poly.Select(t=>JunctionAt(GroundPoint(t))).Distinct().ToArray();
                var outline=ids.Select(Node).ToArray();
                var yard=new Courtyard(outline.Aggregate(Vector2.Zero,(a,b)=>a+b)/outline.Length);
                Yards.Add(yard);
                for(int j=0;j<ids.Length;j++)
                {
                    int a=ids[j],b=ids[(j+1)%ids.Length];
                    var lane=Connect(a,b);
                    var centre=yard.At-Centre;
                    float depth=delta?(Math.Abs(centre.Y)-86)*1.5f:ridge?(yard.At.Y-Bend(yard.At.X))*1.45f:centre.Y*1.19f;
                    if(new Vector2(centre.X,depth).Length()<(delta?242:214))lane.Inner++;
                    if(lane.Length<16)continue;
                    var normal=(Node(a)-Node(b)).Normalized().Orthogonal();
                    if(normal.Dot(GroundPoint(s)-Node(a))<0)normal=-normal;
                    blocksToFill.Add((lane,normal,outline,yard));
                }
            }
        }
        if(delta)
        {
            // The first bridge follows the gravel bar. Keep its approach free.
            centreNode=JunctionAt(Centre);
            foreach(int side in new[]{-1,1})
            {
                int landing=Closest(Shore(0,side));
                var end=JunctionAt(Shore(0,side));
                Connect(centreNode,end).Trunk=true;
                if(end!=landing)Connect(landing,end).Trunk=true;
            }
        }
        else centreNode=Closest(Centre);
        var queue=new PriorityQueue<int,float>();
        queue.Enqueue(centreNode,0);nodes[centreNode].Distance=0;
        while(queue.TryDequeue(out int i,out float distance))
        {
            if(distance>nodes[i].Distance)continue;
            foreach(var l in nodes[i].Edges)
            {
                int j=l.Other(i);
                float uphill=ridge?Math.Abs(Node(i).Y-Node(j).Y)*.54f:0;
                float cost=distance+l.Length+uphill;
                if(cost>=nodes[j].Distance)continue;
                nodes[j].Distance=cost;nodes[j].Parent=l;queue.Enqueue(j,cost);
            }
        }
        upstream=Enumerable.Range(0,nodes.Count).OrderByDescending(i=>nodes[i].Distance).ToArray();
        void Trace(int i,int year,bool trunk)
        {
            while(nodes[i].Parent is {} l)
            {
                l.Trunk|=trunk;l.Opened=Math.Min(l.Opened,year);i=l.Other(i);
            }
        }
        foreach(int side in new[]{-1,1})
        {
            foreach(var dest in new Vector2[]{delta?new(0,side*705):new(side*1040,0),
                delta?new(side*1010,side*132):new(145*side,680*side)})
            {
                int end=Closest(dest);
                Trace(end,1,true);
                Gates.Add(Node(end));
            }
        }
        if(delta)
        {
            foreach(int side in new[]{-1,1})
            {
                int a=Closest(Shore(410*side,-1)),b=Closest(Shore(410*side,1));
                if(a!=b)Connect(a,b).Bridge=true;
            }
        }
        foreach(var (lane,inward,poly,yard) in blocksToFill.OrderBy(_=>random.Next()))
        {
            Vector2 a=Node(lane.A),b=Node(lane.B),dir=a.DirectionTo(b);
            var axis=inward.Orthogonal();
            float step=13.6f+R()*2.7f;
            int lots=(int)(lane.Length/step);
            for(int k=0;k<lots;k++)
            {
                float along=(lane.Length-(lots-1)*step)*.5f+k*step+R()*1.4f-.7f;
                var at=a+dir*along+inward*((lane.Trunk?11.2f:8.7f)+R()*1.6f);
                float angle=MathF.Atan2(at.Y,at.X);
                float boundary=1+.10f*MathF.Sin(angle*3+Phase)+.06f*MathF.Cos(angle*7+Phase);
                float norm=new Vector2(at.X/949,(at.Y-(ridge?Bend(at.X)*.5f:0))/615).Length();
                if(norm>boundary || Math.Abs(at.X)>960 || Math.Abs(at.Y)>648 ||
                    delta && (at.Y-Shore(at.X,Math.Sign(at.Y)).Y)*Math.Sign(at.Y)<13)continue;
                bool clear=true;
                for(int j=0;j<poly.Length;j++)
                {
                    Vector2 u=poly[j],v=poly[(j+1)%poly.Length];
                    if(Geometry2D.GetClosestPointToSegment(at,u,v).DistanceSquaredTo(at)<8.25f*8.25f)
                    {clear=false;break;}
                }
                if(!clear || !Geometry2D.IsPointInPolygon(at,poly))continue;
                int borough=0;
                float best=334;
                for(int j=0;j<Boroughs.Count;j++)
                {
                    var centre=Boroughs[j].Centre.Bounds.GetCenter();
                    if(delta && Math.Sign(centre.Y)!=Math.Sign(at.Y))continue;
                    float d=at.DistanceTo(centre);
                    if(d<best && d<at.DistanceTo(Centre)*.95f){borough=j+1;best=d;}
                }
                bool wet=delta?Math.Abs(at.Y-Shore(at.X,Math.Sign(at.Y)).Y)<34:
                    !ridge && MathF.Sin(at.X/165+Phase)+MathF.Cos(at.Y/130)>1.53f;
                int start=Plots.Count;
                Home(at,axis.Angle(),wet,ridge && Math.Abs(at.Y-Bend(at.X))<290,borough);
                if(Plots.Count==start)continue;
                var p=Plots[^1];
                p.Frontage=lane;
                yard.Plots.Add(p);p.Yard=yard;
                p.DoorNode=nodes[lane.A].Distance+along<nodes[lane.B].Distance+lane.Length-along?lane.A:lane.B;
                p.Walk=nodes[p.DoorNode].Distance+at.DistanceTo(Node(p.DoorNode));
            }
        }
    }
    internal IEnumerable<Lane> Route(Plot plot)
    {
        if(plot.Frontage is not {} first)yield break;
        yield return first;
        int i=plot.Entrance;
        while(nodes[i].MarketWay is {} l)
        {
            if(l!=first)yield return l;
            i=l.Other(i);
        }
    }
    private void UseStreets()
    {
        streetFrame=1;
        RoutesToMarkets();
        foreach(var n in nodes)n.Load=0;
        foreach(var l in Lanes)l.Load=0;
        void Extent(Vector2 p)=>streetFrame=Math.Max(streetFrame,Math.Max((Math.Abs(p.X)+50)/478,(Math.Abs(p.Y)+50)/306));
        foreach(var w in Wards.Where(w=>w.Stage>0))
        {
            var pos=w.Footprint.GetCenter();
            Extent(pos);nodes[Closest(pos)].Load+=w.Stage*138;
        }
        foreach(var p in homes)
        {
            if(!p.Built)continue;
            Extent(p.At);
            var lane=p.Frontage!;
            p.Entrance=nodes[lane.A].Effort+Node(lane.A).DistanceTo(p.At)<nodes[lane.B].Effort+Node(lane.B).DistanceTo(p.At)?lane.A:lane.B;
            p.MarketWalk=nodes[p.Entrance].Effort+Node(p.Entrance).DistanceTo(p.At);
            p.Destination=nodes[p.Entrance].Destination;
            nodes[p.Entrance].Load+=p.Residents;
            p.Frontage!.Load+=p.Residents;
        }
        foreach(int i in upstream.OrderByDescending(i=>nodes[i].Effort))
        {
            if(nodes[i].MarketWay is not {} l)continue;
            l.Load+=nodes[i].Load;
            nodes[l.Other(i)].Load+=nodes[i].Load;
        }
        streetFrame=MathF.Ceiling(streetFrame*10)/10;
        ServeBlocks();
    }
    private void DateStreets()
    {
        foreach(var l in Lanes)l.Opened=l.Trunk?1:int.MaxValue;
        foreach(var p in homes)
            if(p.FirstYear>0)
            {
                var front=p.Frontage!;
                front.Opened=Math.Min(front.Opened,p.FirstYear);
                int node=p.DoorNode;
                while(nodes[node].Parent is {} road){road.Opened=Math.Min(road.Opened,p.FirstYear);node=road.Other(node);}
            }
        foreach(var bridge in Lanes.Where(l=>l.Bridge))
        {
            int index=Node(bridge.A).X<0?1:2;
            int date=Array.FindIndex(growthRegion!.Market,c=>c.Civic.Bridges>=index);
            if(date<0)continue;
            bridge.Opened=date+1;
            foreach(int start in new[]{bridge.A,bridge.B})
            {
                int j=start;
                while(nodes[j].Parent is {} road){road.Opened=Math.Min(road.Opened,date+1);j=road.Other(j);}
            }
        }
        int wall=Array.FindIndex(growthRegion!.Market,c=>c.Civic.Watch>=6800 && c.Builders>=48 &&
            c.Civic.Water>=c.People && c.Shortage==0 && c.Civic.Closing>=700);
        RampartYear=wall<0?int.MaxValue:wall+1;
        DateBlocks();
        foreach(var w in Wards.Where(w=>w.Opened>0))
        {
            int i=Closest(w.Bounds.GetCenter());
            while(nodes[i].Parent is {} l){l.Opened=Math.Min(l.Opened,w.Opened);i=l.Other(i);}
        }
    }
}
