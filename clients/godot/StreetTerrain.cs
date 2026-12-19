using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;
using static TownMesh;
using Point=System.Numerics.Vector2;

internal partial class StreetWorld
{
    private const float ScaleMetres=WalkingPlan.MetresPerUnit,Span=84;
    private static Vector2 V(Point p)=>new(p.X*ScaleMetres,p.Y*ScaleMetres);
    private static Vector3 Flat(Vector2 p)=>new(p.X,0,p.Y);
    private readonly record struct Path(Vector2 A,Vector2 B,float Width,AccessKind Kind,int Road)
    {
        internal Vector2 Nearest(Vector2 p)=>Geometry2D.GetClosestPointToSegment(p,A,B);
        internal float Overlap=>Kind==AccessKind.Bridge?0:Math.Min(Width*.19f,.36f);
    }
    // Each visible kerb runs in metres from the start of its road. The extra
    // overlap used to hide paving seams must never extend the stones.
    private readonly record struct Opening(float Start,float End);
    private readonly Dictionary<Path,(Opening[] Left,Opening[] Right)> junctions=[];

    private static Opening[] KerbOpenings(Path road,int side,IEnumerable<Path> neighbours)
    {
        var axis=(road.B-road.A).Normalized();
        var start=road.A+new Vector2(axis.Y,-axis.X)*(side*road.Width*.5f);
        float length=road.A.DistanceTo(road.B);
        var cuts=new List<Opening>();
        foreach(var other in neighbours)
        {
            if(other==road)continue;
            var along=other.B-other.A;
            float run=along.Length();
            if(run<.001f)continue;
            along/=run;
            var offset=start-other.A;
            float lo=0,hi=length;
            // Clip the kerb against both axes of the other paved rectangle.
            // This works at skew junctions and between independent road graphs.
            static bool Clip(float x,float speed,float min,float max,ref float lo,ref float hi)
            {
                if(Math.Abs(speed)<.000001f)return x>=min && x<=max;
                float a=(min-x)/speed,b=(max-x)/speed;
                lo=Math.Max(lo,Math.Min(a,b));hi=Math.Min(hi,Math.Max(a,b));
                return hi>lo;
            }
            float half=other.Width*.5f;
            // A street is split at every address. A continuation sharing the
            // same outer line must not erase its neighbour's kerb.
            float across=along.Cross(axis),distance=along.Cross(offset);
            if(Math.Abs(across)<.001f && Math.Abs(distance)>=half-.005f)continue;
            if(Clip(distance,across,-half,half,ref lo,ref hi) &&
               Clip(offset.Dot(along),axis.Dot(along),-other.Overlap,run+other.Overlap,ref lo,ref hi))
                cuts.Add(new(lo,hi));
        }
        if(cuts.Count<2)return cuts.ToArray();
        cuts.Sort((a,b)=>a.Start.CompareTo(b.Start));
        int last=0;
        for(int i=1;i<cuts.Count;i++)
        {
            var prev=cuts[last];var next=cuts[i];
            if(next.Start<=prev.End+.01f)cuts[last]=new(prev.Start,Math.Max(prev.End,next.End));
            else cuts[++last]=next;
        }
        return cuts.GetRange(0,last+1).ToArray();
    }

    private (Opening[] Left,Opening[] Right) Junctions(Path road)
    {
        if(junctions.TryGetValue(road,out var result))return result;
        // Long roads can cross several terrain cells. Include streets near
        // both ends even when their meshes are streamed in different frames.
        var margin=Vector2.One*(road.Width*.5f);
        var min=CellAt(road.A.Min(road.B)-margin);var max=CellAt(road.A.Max(road.B)+margin);
        if(min==max && cells.TryGetValue(min,out var single))
            return junctions[road]=(KerbOpenings(road,-1,single.Paths),KerbOpenings(road,1,single.Paths));
        var neighbours=new HashSet<Path>();
        for(int x=min.X;x<=max.X;x++)
        for(int y=min.Y;y<=max.Y;y++)
            if(cells.TryGetValue(new(x,y),out var area))neighbours.UnionWith(area.Paths);
        return junctions[road]=(KerbOpenings(road,-1,neighbours),KerbOpenings(road,1,neighbours));
    }
    private readonly List<Path> bridges=[];
    private readonly record struct Boundary(Vector2 A,Vector2 B)
    {
        internal Vector2 Nearest(Vector2 p)=>Geometry2D.GetClosestPointToSegment(p,A,B);
    }
    private sealed class Cell
    {
        internal readonly List<Lot> Lots=[];
        internal readonly List<Path> Paths=[];
        internal readonly List<StripField> Crops=[];
        internal readonly List<Boundary> Boundaries=[];
        internal readonly List<Vector2> Trunks=[];
        internal readonly Dictionary<Vector2,float> Girth=[];
        internal readonly List<(Vector3 Point,string Name,bool Tree)> Plants=[];
        internal MeshInstance3D? Geometry;
        internal bool Detailed;
    }
    private readonly Dictionary<Vector2I,Cell> cells=[];
    private readonly List<Lot> lots=[];
    private readonly Dictionary<int,Lot> sites=[];
    private readonly List<Lot> homeLots=[];
    private static Vector2I CellAt(Vector2 p)=>new(Mathf.FloorToInt(p.X/Span),Mathf.FloorToInt(p.Y/Span));
    private Cell Area(Vector2I key)
    {
        if(!cells.TryGetValue(key,out var c))cells.Add(key,c=new());
        return c;
    }
    private float Bank(Vector2 p)
    {
        float x=p.X/ScaleMetres;
        return MathF.Abs(p.Y-valley.River(x)*ScaleMetres)-valley.HalfWidth(x)*ScaleMetres;
    }
    private float Height(Vector2 p)
    {
        float bank=Bank(p);
        if(bank<0)return MathF.Max(-2,bank*.58f);
        float k=Math.Clamp((bank-5)/52,0,1);
        float slope=valley.Relief(new Point(p.X,p.Y)/ScaleMetres)*.58f;
        return MathF.Min(1.64f,.5f*bank)+k*(slope+1.7f+1.11f*MathF.Cos(p.Y*.043f)+.85f*MathF.Sin(p.X*.03f));
    }
    private Vector3 Ground(Vector2 p)=>new(p.X,Height(p),p.Y);
    private void Survey()
    {
        // Index roads first so plot fitting can respect both sides of ward borders.
        void Index(Path road)
        {
            var a=road.A;var b=road.B;
            if((a-b).LengthSquared()<.00001f)return;
            var margin=Vector2.One*Math.Max(6,road.Width*.5f+road.Overlap);
            var min=CellAt(a.Min(b)-margin);var max=CellAt(a.Max(b)+margin);
            for(int i=min.X;i<=max.X;i++)
            for(int j=min.Y;j<=max.Y;j++)Area(new(i,j)).Paths.Add(road);
        }
        var approaches=new Dictionary<(Point,Point),float>();
        foreach(var e in plan.Ways)
        {
            var road=new Path(V(e.A),V(e.B),e.Width*ScaleMetres,e.Kind,e.Road);
            if(e.Kind==AccessKind.Bridge)bridges.Add(road);
            if(e.Kind is AccessKind.Forecourt or AccessKind.Private)approaches[(e.A,e.B)]=road.Width;
            Index(road);
        }
        if(!restored)ParcelSurvey();
        foreach(var cell in cells.Values)cell.Paths.RemoveAll(p=>p.Kind is AccessKind.Forecourt or AccessKind.Private);
        foreach(var lot in lots)
        {
            if(lot.Direct)continue;
            var door=lot.Door;
            float width=approaches.GetValueOrDefault((door.Point,door.Gate),door.Home?1.2f:2.2f);
            var end=lot.Threshold;
            // A commercial forecourt is public paving across the frontage.
            // It should not look like a private drive through a front lawn.
            if(lot.Site?.Kind is Facility.Shop or Facility.Tavern or Facility.Bank)
            {
                width=Math.Max(width,2*lot.Width);
                var apron=end+lot.Front*(end.DistanceTo(V(door.Gate))-door.RoadHalfWidth*ScaleMetres);
                if((apron-end).Dot(lot.Front)>.03f)Index(new(end,apron,width,AccessKind.Forecourt,-1));
                continue;
            }
            if(lot.Site?.Kind==Facility.Cemetery)
            {
                Index(new(lot.At-lot.Front*(lot.Depth-.85f),end,1.36f,AccessKind.Forecourt,-1));
                width=Math.Min(width,1.76f);
            }
            var connection=lot.Garden>0?end+lot.Front*lot.Garden:V(door.Gate);
            Index(new(end,connection,width,door.Home?AccessKind.Private:AccessKind.Forecourt,-1));
        }
        JoinStreetEdges();
        IndexFields();
    }
    private void Stream(bool immediate,bool nearby=false)
    {
        var focus=CellAt(position);
        if(focus==lastCell && !pending)return;
        lastCell=focus;
        foreach(var (key,area) in cells)
        {
            if(area.Geometry==null || (key-focus).LengthSquared()<=33)continue;
            area.Geometry.QueueFree();area.Geometry=null;
        }
        int built=0;pending=false;
        for(int ring=0;ring<=5;ring++)
        for(int i=-ring;i<=ring;i++)
        for(int j=-ring;j<=ring;j++)
        {
            if(Math.Max(Math.Abs(i),Math.Abs(j))!=ring || i*i+j*j>33)continue;
            var key=focus+new Vector2I(i,j);
            var cell=Area(key);
            bool detail=ring<2;
            if(cell.Geometry!=null && cell.Detailed==detail)continue;
            if(!immediate && ring>(nearby?1:0) && built>=1){pending=true;return;}
            var mesh=new TownMesh();
            Landscape(key,cell,mesh,detail);
            foreach(var lot in cell.Lots)if(inside?.Door!=lot.Door)House(mesh,lot,detail);
            var obj=mesh.Bake(paints);
            cell.Geometry?.QueueFree();cell.Geometry=obj;cell.Detailed=detail;
            AddChild(obj);built++;
        }
    }
    private void Landscape(Vector2I key,Cell cell,TownMesh mesh,bool detail)
    {
        Vector2 root=new(key.X*Span,key.Y*Span);
        int salt=unchecked((key.X*1579+key.Y*41291)^plan.History.Seed);
        var rand=new Random(salt);
        bool town=cell.Lots.Count>0;
        const int resolution=36;
        const float step=Span/resolution;
        var points=new Vector3[resolution+1,resolution+1];
        for(int i=0;i<=resolution;i++)
        for(int j=0;j<=resolution;j++)points[i,j]=Ground(root+new Vector2(i*step,j*step));
        for(int i=0;i<resolution;i++)
        for(int j=0;j<resolution;j++)
        {
            var v=points[i,j];
            Color Soil(Vector3 a)
            {
                float cover=.46f+.16f*(MathF.Sin(a.X*.057f+a.Z*.036f)+MathF.Cos(a.Z*.083f)+.48f*MathF.Cos(a.X*.25f));
                float depth=WoodDepth(new(a.X,a.Z));
                if(depth>0 && a.Y>1.5f && observed is not {Snow:>3})
                    return new Color("AAD081").Lerp(new Color("574D32").Lerp(new("889348"),cover),depth);
                if(observed is {Snow:>3})return new Color("D6E6F0").Lerp(Colors.White,cover);
                if(observed is {Soil:<25})return new Color("BA9A5D").Lerp(new("D9C089"),cover);
                return a.Y<1.5f?new("D8C9B3"):town?new Color("A6CF82").Lerp(new("F9DEBE"),cover):
                    new Color("91CF74").Lerp(new("D2E486"),cover);
            }
            const float scale=5.4f;
            mesh.Face(v,points[i,j+1],points[i+1,j+1],points[i+1,j],Soil(v),Finish.Turf,scale,
                new Vector2(v.Z,v.X)/scale,Soil(points[i+1,j+1]));
        }
        var r=Flat(root)+Up*riverLift;
        mesh.Face(r,r+Vector3.Back*Span,r+new Vector3(Span,0,Span),r+Vector3.Right*Span,Colors.White,Finish.Water);
        var land=new Rect2(root,Vector2.One*Span);
        foreach(var wall in cell.Boundaries)
        {
            var a=Ground(wall.A);var b=Ground(wall.B);
            var along=(b-a)*.5f;var side=along.Cross(Up).Normalized();
            mesh.Box((a+b)*.5f+Up*.54f,along,Up*.87f,side*.11f,Masonry,Finish.Stone);
            mesh.Box((a+b)*.5f+Up*1.43f,along,Up*.075f,side*.145f,LightWood,Finish.Stone);
        }
        if(detail && land.HasPoint(river))RiverMooring(mesh);
        foreach(var path in cell.Paths)
        {
            var middle=(path.A+path.B)/2;
            if(land.HasPoint(middle))Pave(mesh,path);
        }
        foreach(var field in cell.Crops)
            if(CellAt(field.Centre)==key)Cultivate(mesh,field,detail);
        cell.Trunks.Clear();cell.Girth.Clear();
        cell.Plants.Clear();
        DrawPortals(key,mesh);
        OldGrowth(root,cell,mesh,detail);
        for(int k=0;k<56;k++)
        {
            var pt=root+new Vector2(rand.NextSingle(),rand.NextSingle())*Span;
            float h=3+rand.NextSingle()*7;
            if(WoodExtent(pt)>.15f || NearPortal(pt) || Bank(pt)<2 || cell.Crops.Any(c=>c.Contains(pt)) || cell.Paths.Any(w=>pt.DistanceTo(w.Nearest(pt))<w.Width*.5f+2.5f) ||
                cell.Lots.Any(l=>l.At.DistanceTo(pt)<l.Radius+1.6f))continue;
            if(town && k>19 || !town && k>12 && WildlifeYear.TreePatch(pt.X,pt.Y)<.49f)continue;
            float height=h*(.94f+.12f*rand.NextSingle());
            var tree=PlantAt(pt,true);
            if(tree==null)continue;
            Tree(mesh,pt,height,detail,tree);
            if(detail)cell.Plants.Add((Ground(pt)+Up*height*.48f,tree,true));
            cell.Trunks.Add(pt);
        }
        if(!detail)return;
        for(int i=0;i<1450;i++)
        {
            var a=root+new Vector2(rand.NextSingle(),rand.NextSingle())*Span;
            var bank=Bank(a);
            if(observed is {Snow:>3} && bank>3)continue;
            if(bank<-.35f || NearPortal(a) || cell.Crops.Any(c=>c.Contains(a)) || cell.Paths.Any(w=>a.DistanceTo(w.Nearest(a))<w.Width*.5f+.08f))continue;
            var v=Ground(a)-Up*.044f;
            bool reeds=bank<3;
            float patch=Local(LocalSeed,a,32,12);
            var ink=new Color("405828").Lerp(new("A3A549"),.32f+.36f*rand.NextSingle()+.31f*patch);
            float depth=WoodDepth(a);
            float opening=GladeOpening(a);
            ink=ink.Darkened(depth*.38f);
            if(depth>.36f && !reeds && !town && i%2==0)Litter(mesh,a,Local(LocalSeed,a,573,6));
            if(opening>.3f && !reeds && patch>-.35f)
                Meadow(mesh,a,ink,opening);
            int blades=reeds?24:patch>.25f?9:5;
            float h=reeds?1.27f+.48f*patch:(.09f+.22f*rand.NextSingle())*(1+.49f*patch);
            for(int j=0;j<blades;j++)
            {
                var e=Flat(Vector2.FromAngle(i+j*2.4f));
                var basePt=v+e*rand.NextSingle()*(reeds?.58f:.17f);
                var tip=basePt+e*(reeds?.25f:.095f)+Up*h*(.55f+rand.NextSingle()*.61f);
                var side=e.Cross(Up)*(reeds?.034f:.025f);
                mesh.Face(basePt-side,basePt+side,tip,tip,ink.Darkened(.44f),farTint:ink);
                if(reeds && j%6==0)mesh.Crown(tip,.035f,.145f,new("81502D"),4);
            }
            if(reeds && i%2==0)mesh.Crown(v,.52f,.32f,new("7E7764"),6);
            if(!reeds && i%(opening>.5f?2:6)==0 && patch>-.18f && !cell.Lots.Any(l=>l.At.DistanceTo(a)<l.Radius))
            {
                var flower=PlantAt(a,false);
                if(flower==null || !InBloom(flower))continue;
                var tip=Wildflower(mesh,a,v,h,flower);
                cell.Plants.Add((tip,flower,false));
                int seed=TreeSeed(a);
                int companions=2+(int)(Sample(seed,226)*1.9f);
                for(int n=0;n<companions;n++)
                {
                    var bud=a+Vector2.FromAngle(Sample(seed,230+n)*MathF.PI)*(.38f+.24f*Sample(seed,240+n));
                    if(CellAt(bud)!=key || Bank(bud)<3 || cell.Crops.Any(c=>c.Contains(bud)) ||
                        cell.Paths.Any(w=>bud.DistanceTo(w.Nearest(bud))<w.Width*.5f+.08f) ||
                        cell.Lots.Any(l=>l.At.DistanceTo(bud)<l.Radius))continue;
                    Wildflower(mesh,bud,Ground(bud)-Up*.044f,h,flower);
                }
            }
        }
    }
    private void Pave(TownMesh mesh,Path path)
    {
        var axis=(path.B-path.A).Normalized();
        float length=path.A.DistanceTo(path.B),w=path.Width*.5f;
        var right=new Vector2(axis.Y,-axis.X);
        if(path.Kind==AccessKind.Bridge)
        {
            var a=Flat(path.A)+Up*1.7f;var b=Flat(path.B)+Up*1.7f;
            var side=Flat(right)*w;
            mesh.Box((a+b)/2-Up*.24f,side,Up*.20f,(b-a)*.5f,DarkWood,Finish.Oak);
            var run=Flat(axis);
            int boards=Math.Max(1,(int)MathF.Ceiling(length/.36f));
            var planks=new Random(boards);
            for(int i=0;i<boards;i++)
            {
                var centre=a+run*((i+.5f)*length/boards);
                float reach=.5f*length/boards-.006f;
                var across=side+Flat(right)*(planks.NextSingle()*.055f);
                var timber=Timber.Lerp(LightWood,planks.NextSingle()*.74f);
                mesh.Face(centre-across-run*reach,centre+across-run*reach,
                    centre+across+run*reach,centre-across+run*reach,timber,Finish.Oak,2.4f,
                    new Vector2(planks.NextSingle(),planks.NextSingle()));
            }
            for(int s=-1;s<=1;s+=2)
            {
                var offset=side*s;
                mesh.Beam(a+offset+Up,b+offset+Up,.08f,Timber);
                mesh.Beam(a+offset+Up*.47f,b+offset+Up*.47f,.045f,Timber);
                for(int i=0;i<=length;i+=3)
                {
                    mesh.Beam(a+offset+Flat(axis)*i-Up*3,a+offset+Flat(axis)*i+Up*1.1f,.136f,DarkWood);
                    var post=a+offset+run*i;
                    mesh.Box(post+Up*1.1f,Flat(right)*.166f,Up*.05f,run*.166f,Timber,Finish.Oak);
                    if(i%15!=3)continue;
                    var mast=post+Flat(right)*s*.26f;
                    mesh.Beam(mast-Up*.35f,mast+Up*3.8f,.062f,Timber);
                    var top=mast+Up*3.62f;
                    var end=top+Flat(right)*s*.89f;
                    mesh.Beam(top,end,.042f,LightWood);
                    var tip=(top+end)*.5f-Up*1.65f;
                    mesh.Face(top,end,end-Up*1.26f,top-Up*1.26f,new("873525"),Finish.Canvas);
                    mesh.Face(top-Up*1.26f,end-Up*1.26f,tip,tip,new("DAAD62"));
                }
            }
            return;
        }
        bool stone=path.Kind is AccessKind.Street or AccessKind.Main or AccessKind.Forecourt;
        int n=Math.Max(1,(int)MathF.Ceiling(length/1.8f));
        int lanes=1+(int)w;
        float lift=.048f+(int)path.Kind*.007f+MathF.Abs(axis.X)*.009f;
        Color tint=stone?new("FFF4E8"):new("F9DEBC");
        float scale=stone?3.7f:3;
        bool kerbs=stone && w>=1.6f && path.Kind!=AccessKind.Forecourt;
        var gaps=kerbs?Junctions(path):default;
        bool track=path.Kind is AccessKind.CartLane or AccessKind.Track;
        Vector3 P(float f,float side)=>Ground(path.A+axis*f+right*side)+Up*lift;
        float Drift(float f)=>Local(LocalSeed,path.A+axis*f,72,6)*.33f;
        float Verge(float f,int side)=>w+.18f*(1+Local(LocalSeed,path.A+axis*f,75+side,3.7f));
        for(int i=0;i<n;i++)
        {
            float s=i*length/n,e=(i+1)*length/n;
            if(i==0)s-=path.Overlap;
            if(i==n-1)e+=path.Overlap;
            bool Border(int side,Opening[] openings)
            {
                float cursor=Math.Max(0,s),end=Math.Min(length,e);
                bool intact=true;
                void Stone(float to)
                {
                    if(to>cursor+.001f)mesh.Beam(P(cursor,w*side),P(to,w*side),.064f,new("B9A890"),Finish.Stone);
                }
                foreach(var gap in openings)
                {
                    if(gap.Start>=end)break;
                    if(gap.End<=cursor)continue;
                    intact=false;
                    Stone(gap.Start);
                    cursor=gap.End;
                    if(cursor>=end)break;
                }
                Stone(end);
                return intact;
            }
            bool left=!kerbs || Border(-1,gaps.Left),rightEdge=!kerbs || Border(1,gaps.Right);
            if(track)
            {
                // A pair of wheels wanders together. Wear fades where the
                // ground is firm and the grass edge creeps over the shoulder.
                float driftA=Drift(s),driftB=Drift(e);
                for(int side=-1;side<=1;side+=2)
                {
                    float a=side*.78f+driftA,b=side*.78f+driftB;
                    float wear=Local(LocalSeed,path.A+axis*s,88+side,3.4f);
                    bool farm=path.Road==WalkingPlan.FarmRoad;
                    float half=(farm?.15f:.108f)+.051f*wear;
                    var tone=tint.Darkened((farm?.31f:.135f)+.074f*wear);
                    var up=Up*.017f;
                    mesh.Face(P(s,a-half)+up,P(e,b-half)+up,P(e,b+half)+up,P(s,a+half)+up,
                        tone,Finish.Earth,scale,new Vector2(axis.Dot(path.A)+s,a-half)/scale);
                    mesh.Face(P(s,side*w),P(e,side*w),P(e,side*Verge(e,side))-Up*lift,P(s,side*Verge(s,side))-Up*lift,
                        tint.Darkened(.19f),Finish.Earth,scale,new Vector2(axis.Dot(path.A)+s,w)/scale,new Color("A29963"));
                }
            }
            for(int j=0;j<lanes;j++)
            {
                float a=(j*2f/lanes-1)*w,b=((j+1)*2f/lanes-1)*w;
                Color Wear(float u)=>(u<0?left:rightEdge)?tint.Darkened(.19f*MathF.Pow(Math.Abs(u/w),4)):tint;
                mesh.Face(P(s,a),P(e,a),P(e,b),P(s,b),Wear(a),stone?Finish.Setts:Finish.Earth,scale,
                    new Vector2(axis.Dot(path.A)+s,a)/scale,Wear(b));
            }
        }
    }
}
