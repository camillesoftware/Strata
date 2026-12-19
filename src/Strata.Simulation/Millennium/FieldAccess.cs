using System.Numerics;

namespace Strata.Simulation.Millennium;

public enum FieldBorder { Earth, Rails, DryStone }
public sealed record Tillage(int Plot,Vector2[] Boundary,float Area)
{
    public FieldBorder Border {get;init;}
    public int GateEdge {get;init;}
    public Vector2 Gate {get;init;}
    public Vector2 Approach {get;init;}
}

public sealed partial class WalkingPlan
{
    // One survey unit spans 1.55 m in the street client. Width is the full
    // running surface, before the verge. Door paths remain pedestrian.
    public const float MetresPerUnit=1.55f;
    public static float WidthFor(AccessKind kind)=>kind switch
    {
        AccessKind.Main=>5.2f,AccessKind.Street=>3.6f,AccessKind.Bridge=>3.6f,
        AccessKind.Track=>2.7f,AccessKind.CartLane=>2.4f,
        AccessKind.Alley=>1.15f,AccessKind.Footpath=>1,AccessKind.Private=>.78f,
        _=>throw new ArgumentOutOfRangeException(nameof(kind))
    };
    public IReadOnlyDictionary<int,Tillage> Fields=>fields;
    private readonly Dictionary<int,Tillage> fields=[];
    private readonly List<int> arable=[];
    private readonly Vector2[] hubs=new Vector2[EmpireHistory.Plots];

    internal static bool IsArable(WardSite[] wards,int p,int city,int used)
    {
        var soil=wards[p].Soil;
        float distance=Vector2.Distance(wards[p].Point,wards[EmpireHistory.Centre].Point);
        float quality=93-soil.Grade*3-soil.Wet+Math.Min(72,used*.42f)-distance*.105f;
        uint hash=unchecked((uint)p*2654435761u+(uint)city*2246822519u);
        hash=unchecked((hash^(hash>>15))*0x7feb352d);
        return soil.Hamlet!=0 || quality>54+((hash^(hash>>14))&0x7fffffff)%42;
    }

    // Keep urban junctions, hamlet greens and bridge landings fixed. On open
    // arable ground choose a headland close to the through route. This is a
    // single junction per ward so that all arms still meet at exactly one node.
    private void SurveyHeadlands()
    {
        var roads=Traffic.Roads.SelectMany(r=>new[]{(From:r.A,To:r.B),(From:r.B,To:r.A)}).ToLookup(e=>e.From,e=>e.To);
        var reserved=Traffic.Yards.Where(y=>y.Kind==YardKind.Pasture && y.Stalls>0).Select(y=>y.Plot).ToHashSet();
        var landings=Traffic.Roads.Where(r=>r.Crossing>0).SelectMany(r=>new[]{r.A,r.B}).ToHashSet();
        int used=History.Years[Year-1].Cities[City].Districts;
        var wards=valley.Wards;
        for(int p=0;p<wards.Length;p++)
        {
            var ward=wards[p];var soil=ward.Soil;
            var centre=hubs[p]=ward.Point;
            if(view.Blocks[p].Founded>0 || ward.Protected || reserved.Contains(p))continue;
            if(!IsArable(wards,p,City,used))continue;
            arable.Add(p);
            if(soil.Hamlet!=0 || landings.Contains(p) || !roads.Contains(p))continue;
            var neighbours=roads[p].Select(j=>wards[j].Point).ToArray();
            float best=float.PositiveInfinity;
            foreach(var corner in ward.Outline)
            {
                var q=Vector2.Lerp(centre,corner,.91f);
                if(Math.Abs(q.Y-valley.River(q.X))<valley.HalfWidth(q.X)+5)continue;
                // Avoid a doubled-back turn even when one edge is very short.
                float cost=neighbours.Sum(n=>Vector2.Distance(n,q))+
                    Math.Abs(valley.Relief(q)-valley.Relief(centre))*2;
                if(cost>=best)continue;
                best=cost;hubs[p]=q;
            }
        }
    }

    // A way occupies a capsule, including its ends. The supporting line at
    // the point nearest the seed leaves the entire cultivated polygon outside
    // that capsule. Try both sides of an established right of way and keep
    // the largest viable continuous holding, with room to turn a plough.
    public const float Headland=1.65f;
    private void LayOutFields()
    {
        const int span=64;
        var index=new Dictionary<(int,int),List<int>>();
        for(int k=0;k<Ways.Count;k++)
        {
            var e=Ways[k];
            var pad=new Vector2(e.Width*.5f+Headland);
            var lo=(Vector2.Min(e.A,e.B)-pad)/span;var hi=(Vector2.Max(e.A,e.B)+pad)/span;
            for(int x=(int)MathF.Floor(lo.X);x<=hi.X;x++)
            for(int y=(int)MathF.Floor(lo.Y);y<=hi.Y;y++)
            {
                if(!index.TryGetValue((x,y),out var entry))index[(x,y)]=entry=[];
                entry.Add(k);
            }
        }
        foreach(int p in arable)
        {
            var ward=valley.Wards[p];var centre=ward.Point;
            var ring=ward.Outline.Select(v=>Vector2.Lerp(centre,v,.88f)).ToArray();
            var min=ring.Aggregate(Vector2.Min);var max=ring.Aggregate(Vector2.Max);
            var nearbyWays=new SortedSet<int>();
            for(int x=(int)MathF.Floor(min.X/span);x<=max.X/span;x++)
            for(int y=(int)MathF.Floor(min.Y/span);y<=max.Y/span;y++)
                if(index.TryGetValue((x,y),out var row))nearbyWays.UnionWith(row);
            var roads=nearbyWays.Select(i=>Ways[i]).Where(e=>
            {
                float gap=e.Width*.5f+Headland;
                return Math.Max(e.A.X,e.B.X)+gap>=min.X && Math.Min(e.A.X,e.B.X)-gap<=max.X &&
                    Math.Max(e.A.Y,e.B.Y)+gap>=min.Y && Math.Min(e.A.Y,e.B.Y)-gap<=max.Y;
            }).ToArray();
            float best=60;
            foreach(var seed in ring.Select(v=>Vector2.Lerp(centre,v,.63f)).Prepend(centre))
            {
                var patch=ring;
                if(ward.Soil.Hamlet>0)
                {
                    var away=seed-centre;
                    if(away.LengthSquared()<1)continue;
                    patch=Clip(patch,centre,Vector2.Normalize(away),11);
                }
                foreach(var e in roads)
                {
                    if(patch.Length<3)break;
                    var axis=e.B-e.A;
                    var closest=e.A+axis*Math.Clamp(Vector2.Dot(seed-e.A,axis)/axis.LengthSquared(),0,1);
                    var away=seed-closest;
                    if(away.LengthSquared()<.0001f){patch=[];break;}
                    patch=Clip(patch,closest,Vector2.Normalize(away),Headland+e.Width*.5f);
                }
                if(patch.Length<3)continue;
                float area=0;
                var prev=patch[^1]-centre;
                foreach(var point in patch)
                {
                    var v=point-centre;area+=prev.X*v.Y-prev.Y*v.X;prev=v;
                }
                area=Math.Abs(area)*.5f;
                if(area<=best || patch.Any(v=>Math.Abs(v.Y-valley.River(v.X))<valley.HalfWidth(v.X)+4))continue;
                best=area;fields[p]=new(p,patch,area);
                if(roads.Length==0 && ward.Soil.Hamlet==0)break;
            }
        }
        ConnectFields();
    }
    private static Vector2[] Clip(Vector2[] poly,Vector2 origin,Vector2 normal,float margin)
    {
        if(poly.All(v=>Vector2.Dot(v-origin,normal)>=margin))return poly;
        var result=new List<Vector2>();
        var a=poly[^1];float start=Vector2.Dot(a-origin,normal)-margin;
        foreach(var b in poly)
        {
            float end=Vector2.Dot(b-origin,normal)-margin;
            if((start<0)!=(end<0) && start!=0 && end!=0)result.Add(Vector2.Lerp(a,b,start/(start-end)));
            if(end>=0)result.Add(b);
            a=b;start=end;
        }
        return result.ToArray();
    }
}
