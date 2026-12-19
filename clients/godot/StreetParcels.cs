using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    // An entrance is an address on the walking graph. Its survey radius is a
    // land claim, not the side of a square building. Keep that graph intact.
    private readonly record struct Claim(Entrance Door,Building? Site,Vector2 Centre,float Size,int Seed)
    {
        public bool Burial=>Site?.Kind==Facility.Cemetery;
        public float Reserve=>Burial?3.65f:Door.Home?2.12f:2.85f;
    }
    private readonly record struct Limit(float X,float Z,float Distance);
    private void JoinStreetEdges()
    {
        // Extend a private boundary only to its immediate neighbour on the
        // same straight run. Leave bends, open greens and all routes alone.
        foreach(var lot in homeLots)
        {
            if(!lot.Direct && lot.Garden==0)continue;
            var a=lot.StreetLine+lot.Width*lot.Right;
            float gap=6;
            foreach(var key in Around(a))
            {
                if(!cells.TryGetValue(key,out var area))continue;
                foreach(var other in area.Lots)
                {
                    if(!other.Direct && other.Garden==0 || lot.Front.Dot(other.Front)<.99998f)continue;
                    var offset=other.StreetLine-a;
                    if(Math.Abs(offset.Dot(lot.Front))>.055f)continue;
                    float next=offset.Dot(lot.Right)-other.Width;
                    if(next>0)gap=Math.Min(gap,next);
                }
            }
            if(gap<.12f || gap>=6)continue;
            a-=lot.Front*.18f;
            var wall=new Boundary(a,a+lot.Right*gap);
            var cell=Area(CellAt((wall.A+wall.B)*.5f));
            bool blocked=false;
            foreach(var path in cell.Paths)
            {
                if(path.Kind is not (AccessKind.Private or AccessKind.Forecourt) &&
                    Math.Abs((path.B-path.A).Normalized().Dot(lot.Front))<.001f &&
                    Math.Abs((path.A-a).Dot(lot.Front)-path.Width*.5f-.18f)<.02f)continue;
                float clearance=path.Width*.5f+.36f;
                if(Geometry2D.SegmentIntersectsSegment(wall.A,wall.B,path.A,path.B).VariantType!=Variant.Type.Nil ||
                    wall.Nearest(path.A).DistanceTo(path.A)<clearance || wall.Nearest(path.B).DistanceTo(path.B)<clearance ||
                    path.Nearest(wall.A).DistanceTo(wall.A)<clearance || path.Nearest(wall.B).DistanceTo(wall.B)<clearance)
                {blocked=true;break;}
            }
            if(!blocked)cell.Boundaries.Add(wall);
        }
    }
    private static IEnumerable<Vector2I> Around(Vector2 p)
    {
        var key=CellAt(p);
        for(int i=-1;i<=1;i++)
        for(int j=-1;j<=1;j++)yield return key+new Vector2I(i,j);
    }
    private void ParcelSurvey()
    {
        var catalogue=plan.Sites.ToDictionary(s=>s.Id);
        var view=plan.History.View(plan.City,plan.Year);
        var grid=new Dictionary<Vector2I,List<Claim>>();
        var placed=new Dictionary<Entrance,Claim>();
        IEnumerable<Claim> Neighbours(Vector2 p)
        {
            foreach(var key in Around(p))
                if(grid.TryGetValue(key,out var row))
                    foreach(var other in row)yield return other;
        }
        // Keep sites with usable land first. Shared gates need separate centres
        // in the surrounding green, especially in densely rebuilt wards.
        foreach(var door in plan.Doors.OrderBy(d=>d.Point==d.Gate).ThenBy(d=>d.Home))
        {
            Building? site=door.Home?null:catalogue[door.Site];
            int seed=unchecked((door.Plot+1)*32183+(door.Home?door.First:door.Site)*359+plan.History.Seed);
            var claim=new Claim(door,site,V(door.Point),door.Radius*ScaleMetres,seed);
            var gate=V(door.Gate);
            float Room(Vector2 q)
            {
                float gap=Math.Min(Bank(q)-2.2f,q.DistanceTo(gate)-1);
                foreach(var other in Neighbours(q))
                {
                    float margin=claim.Burial || other.Burial?1.65f:.35f;
                    gap=Math.Min(gap,q.DistanceTo(other.Centre)-other.Reserve-margin);
                    if(gap<0)return gap;
                }
                if(cells.TryGetValue(CellAt(q),out var area))
                    foreach(var path in area.Paths)
                    {
                        if(path.Kind is AccessKind.Private or AccessKind.Forecourt)continue;
                        gap=Math.Min(gap,q.DistanceTo(path.Nearest(q))-path.Width*.5f);
                    }
                return gap;
            }
            float best=Room(claim.Centre);
            // A house with an assigned street plot may narrow before giving
            // up its frontage. Avoid moving a whole row to fit one broad lot.
            if(best<(door.Frontage==StreetFront.Open?claim.Reserve:1.92f))
            {
                var candidate=claim.Centre;
                for(int i=0;i<144 && best<claim.Reserve+.3f;i++)
                {
                    var q=gate+Vector2.FromAngle(i*2.39996f+seed%37)*(4.9f+.127f*i);
                    float room=Room(q);
                    if(room<=best)continue;
                    best=room;candidate=q;
                }
                claim=claim with {Centre=candidate};
            }
            var cell=CellAt(claim.Centre);
            if(!grid.TryGetValue(cell,out var row))grid.Add(cell,row=[]);
            row.Add(claim);placed.Add(door,claim);
        }
        foreach(var door in plan.Doors)
        {
            var claim=placed[door];
            claimPoints.Add(door,claim.Centre);
            var lot=Fit(claim,Neighbours(claim.Centre),view.Blocks[door.Plot]);
            if(!lot.Yard && lot.Site?.State!=ServiceState.Damaged)
            {
                float w=Math.Min(lot.Width,Math.Min(lot.BackLeft,lot.BackRight))-.115f;
                float depth=lot.Depth*2-.19f;
                if(!layouts.ContainsKey(door))layouts[door]=door.Home?
                    HousePlan.Design(properties[door],w,depth,lot.Floor,lot.Floors):
                    HousePlan.Venue(lot.Site!.Value.Kind,w,depth,lot.Floor,lot.Floors);
            }
            RegisterLot(lot);
        }
    }

    private void RegisterLot(Lot lot)
    {
        if(housesEnabled && lot.Door.Home)lot=DesignHouse(lot,properties[lot.Door]);
        Area(CellAt(lot.At)).Lots.Add(lot);lots.Add(lot);
        if(lot.Door.Home)homeLots.Add(lot);else sites[lot.Door.Site]=lot;
    }

    private Lot Fit(Claim claim,IEnumerable<Claim> neighbours,Quarter block)
    {
        var door=claim.Door;
        var at=claim.Centre;
        var front=(V(door.Gate)-at).Normalized();
        if(front==Vector2.Zero)front=Vector2.Up;
        var right=new Vector2(front.Y,-front.X);
        var ward=valley.Wards[door.Plot];
        var site=claim.Site;
        bool aligned=door.Frontage!=StreetFront.Open && at==V(door.Point);
        bool direct=aligned && door.Frontage==StreetFront.House;
        float streetEdge=at.DistanceTo(V(door.Gate))-door.RoadHalfWidth*ScaleMetres;
        bool house=door.Home,church=site?.Kind==Facility.Church;
        bool yard=claim.Burial || site?.Kind==Facility.Camp;
        bool trading=site is {Kind:Facility.Shop or Facility.Bank or Facility.Tavern,State:ServiceState.Open};
        var rng=new Random(claim.Seed);
        float Mix(float a,float b)=>Mathf.Lerp(a,b,rng.NextSingle());
        var limits=new List<Limit>();
        void Fence(Vector2 direction,float distance)
        {
            if(distance>22 || direction==Vector2.Zero)return;
            var n=direction.Normalized();
            limits.Add(new(n.Dot(right),n.Dot(front),distance));
        }
        foreach(var other in neighbours)
        {
            if(other.Door==door)continue;
            var delta=other.Centre-at;
            float distance=delta.Length();
            if(distance>41)continue;
            // Divide spare land in proportion to the two claims. A graveyard
            // leaves a walking strip on both sides of its perimeter.
            float free=distance-claim.Reserve-other.Reserve;
            float split=claim.Reserve+free*claim.Size/(other.Size+claim.Size);
            float margin=claim.Burial || other.Burial?.87f:.19f;
            Fence(delta,split-margin);
        }
        if(cells.TryGetValue(CellAt(at),out var cell))
            foreach(var path in cell.Paths)
            {
                if(path.Kind is AccessKind.Private or AccessKind.Forecourt &&
                   path.A==V(door.Point) && path.B==V(door.Gate))continue;
                var delta=path.Nearest(at)-at;
                float edge=delta.Length()-path.Width*.5f;
                if(edge<1.45f && path.Kind is AccessKind.Private or AccessKind.Forecourt)continue;
                // Leave access on the public side. The front wall can sit
                // exactly on the road boundary, including at segment cuts.
                if(direct && path.Kind is not (AccessKind.Private or AccessKind.Forecourt) &&
                    Math.Abs((path.B-path.A).Normalized().Dot(front))<.001f &&
                    Math.Abs((path.A-at).Dot(front)-path.Width*.5f-streetEdge)<.008f)continue;
                Fence(delta,edge-.22f);
            }
        for(int i=0;i<ward.Outline.Length;i++)
        {
            var a=V(ward.Outline[i]);var b=V(ward.Outline[(i+1)%ward.Outline.Length]);
            var delta=Geometry2D.GetClosestPointToSegment(at,a,b)-at;
            if(delta.Length()>1.5f)Fence(delta,delta.Length());
        }
        var bank=new Vector2(Bank(at+Vector2.Left)-Bank(at+Vector2.Right),Bank(at+Vector2.Up)-Bank(at+Vector2.Down));
        Fence(bank,(Bank(at)-1.1f)/Math.Max(1,bank.Length()*.5f));
        float size=Math.Max(claim.Size,claim.Reserve);
        var craft=house?Workshop(claim,properties[door]):default;
        float variation=.25f+.75f*craft.Error;
        float desired=house?Math.Clamp(size*craft.Scale*(.95f+variation*Mix(-.26f,.26f)),2.1f,4.9f):size*Mix(.72f,.97f);
        float length=house?Math.Clamp(size*craft.Scale*(1.07f+variation*Mix(-.28f,.28f)),2.15f,5.3f):size*Mix(.69f,1.03f);
        float min=house?1.34f:yard?1.69f:1.56f;
        if(aligned)desired=Math.Max(desired,size-.12f);
        // Sample progressively shallower plans. Front and rear corner limits
        // are solved independently against the same convex parcel.
        float best=float.NegativeInfinity,w=min,d=min,left=min,rightBack=min;
        float wall=direct?streetEdge:0;
        float skew=Mix(-.14f,.14f),taper=Mix(.86f,1.09f);
        if(house){skew*=variation;taper=Mathf.Lerp(1,taper,variation);}
        else if(claim.Seed%3==0){skew=0;taper=1;}
        for(int i=0;i<10;i++)
        {
            float depth=Mathf.Lerp(Math.Max(length,min),min,i/9f);
            float forward=direct?wall:depth;
            float back=depth;
            float width=desired,l=desired*(taper-skew),r=desired*(taper+skew);
            foreach(var edge in limits)
            {
                float a=Math.Abs(edge.X);
                if(a<.001f){if(Math.Max(edge.Z*forward,-edge.Z*back)>edge.Distance)width=-1;continue;}
                width=Math.Min(width,(edge.Distance-edge.Z*forward)/a);
                if(edge.X<0)l=Math.Min(l,(edge.Distance+edge.Z*back)/a);
                else r=Math.Min(r,(edge.Distance+edge.Z*back)/a);
            }
            if(yard || church)width=l=r=Math.Min(width,Math.Min(l,r));
            width=Math.Min(width,Math.Min(l,r)*1.46f);
            l=Math.Min(l,width*1.4f);r=Math.Min(r,width*1.4f);
            if(Math.Min(width,Math.Min(l,r))<min)continue;
            float score=(forward+back)*(width*2+l+r);
            if(score<=best)continue;
            best=score;w=width;d=depth;left=l;rightBack=r;
        }
        float rearDistance=d;
        if(direct)
        {
            // Vary the rear wall without pulling the threshold away from the street.
            at+=front*((wall-d)*.5f);
            d=(wall+d)*.5f;
        }
        float floor=church?4.7f:house?Math.Clamp(2.75f+(craft.Scale-1)*.78f+variation*Mix(-.23f,.23f),2.54f,3.06f):Mix(2.99f,3.23f);
        float span=Math.Min(Math.Min(w*2,left+rightBack),d*2);
        bool hip=!church && !yard && (w>d*1.15f || (house?rng.NextSingle()<craft.HipChance:rng.Next(4)==0));
        float rise=Math.Min(4.95f,(hip?Math.Min(w,d):w)*(house?craft.Pitch:Mix(.62f,.99f)));
        if(church)rise=Math.Min(w*1.24f,5.5f);
        int demand=house?1+(block.Height-1)/2+(rng.Next(5)<2?1:0):1+site!.Value.Size/2;
        float support=ward.Protected?1.23f:1.67f;
        int capacity=Math.Clamp((int)((span*support-rise*.45f)/floor),1,4);
        int floors=yard?0:church?2:Math.Clamp(demand,1,capacity);
        if(floors>1 && !Stair.Fits(Math.Min(w,Math.Min(left,rightBack))-.115f,2*d-.19f,floor))floors=1;
        if(floors>2 && Math.Min(w,Math.Min(left,rightBack))<1.95f)floors=2;
        bool stall=trading && w>2.05f && floors<=2 && at.DistanceTo(V(door.Gate))-d>2.35f;
        if(stall)
        {
            float reach=Math.Min(w*.88f,4.65f)+.23f;
            foreach(var edge in limits)
                if(Math.Abs(edge.X)*reach+edge.Z*(d+2.12f)>edge.Distance){stall=false;break;}
        }
        Wing rear=default;
        // A kitchen or workroom may occupy the spare land on just one side
        // of the back yard. Keep its eaves inside the same parcel limits.
        if(house && left+rightBack>3.95f && rng.Next(5)<3)
        {
            float half=Math.Min(1.77f,(left+rightBack)*Mix(.22f,.318f));
            float target=Mix(1.85f,3.4f);
            for(int side=-1;side<=1;side+=2)
            {
                float centre=side<0?-left+half+.1f:rightBack-half-.1f;
                float available=target;
                foreach(var edge in limits)
                {
                    if(edge.Z>=0)continue;
                    float offset=centre*edge.X+Math.Abs(edge.X)*(half+.17f);
                    available=Math.Min(available,(edge.Distance-offset)/-edge.Z-rearDistance-.19f);
                }
                if(available>Math.Max(1.25f,rear.Length))rear=new(centre,half,available);
            }
        }
        float garden=aligned && !direct?Math.Max(0,streetEdge-d):0;
        return new Lot(door,at,front,w,d,site,floors,claim.Seed,left,rightBack,floor,rise,hip,stall,rear,direct,garden){Style=craft};
    }
}
