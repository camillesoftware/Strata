namespace Strata.Simulation.Millennium;

public enum Fitting { Hearth, Bed, Table, Bench, Chest, Bookcase, Loom, Workbench, Oven, Counter, PottersWheel, Crate, Stool,
    Jug, Bowl, Book, Hammer, Candle, Cup, Loaf }
public readonly record struct Furnishing(int Level,Fitting Kind,float X,float Z,float HalfX,float HalfZ)
{
    public int Turns {get;init;}
    public float Elevation {get;init;}
}
public readonly record struct Storey(string Front,string Rear,float Partition,int Posts);
public readonly record struct Stair(int Level,float X,float Start,float End,int Steps,float Half)
{
    public float Inner=>Math.Abs(X)-Half;
    public bool Serves(int level)=>level==Level || level==Level+1;
    public static bool Fits(float halfWidth,float depth,float floor)=>
        halfWidth>=1.68f && depth>=2.32f+.202f*MathF.Ceiling(floor/.197f);

    internal static Stair[] Flights(float halfWidth,float depth,float floor,int levels)
    {
        var flights=new Stair[levels-1];
        if(levels==1)return flights;
        int steps=(int)MathF.Ceiling(floor/.197f);
        float half=Math.Min(halfWidth-.62f,Math.Clamp(halfWidth*.46f,1.16f,1.52f))*.5f;
        float landing=Math.Clamp((depth-steps*.285f)*.5f,Math.Min(1.16f,depth*.23f),1.68f);
        for(int i=0;i<flights.Length;i++)
            flights[i]=new(i,(i%2==0?1:-1)*(halfWidth-half-.11f),landing,depth-landing,steps,half);
        return flights;
    }
}
public sealed record HousePlan(float Width,float Depth,float Floor,Storey[] Rooms,Stair[] Stairs,Furnishing[] Contents)
{
    // Local x measures distance along the frontage. z runs inwards from the threshold.
    public static HousePlan Design(Property property,float halfWidth,float depth,float floor,int levels,
        Func<Furnishing,bool>? canPlace=null)
    {
        if(halfWidth<1.17f || depth<2.4f || floor<2.4f || levels is <1 or >4)
            throw new ArgumentOutOfRangeException(nameof(halfWidth));
        var rooms=new Storey[levels];
        var stairs=Stair.Flights(halfWidth,depth,floor,levels);
        var items=new List<Furnishing>();
        var trade=property.Trade;
        var work=trade switch {
            Occupation.Weaver=>Fitting.Loom,Occupation.Joiner=>Fitting.Workbench,Occupation.Baker=>Fitting.Oven,
            Occupation.Merchant or Occupation.Butcher=>Fitting.Counter,Occupation.Scholar=>Fitting.Bookcase,
            Occupation.Potter=>Fitting.PottersWheel,Occupation.Carrier=>Fitting.Crate,_=>Fitting.Bench};
        for(int i=0;i<levels;i++)
        {
            bool divide=depth>=5.05f && halfWidth>=1.72f && (levels==1 || stairs[0].Inner>=1.04f);
            float part=divide?depth*(i==0?.49f:.55f):0;
            string front=i>0?"Sleeping chamber":trade switch {
                Occupation.Merchant=>"Shop",Occupation.Baker=>"Bakehouse",Occupation.Scholar=>"Study",
                Occupation.Butcher=>"Butcher's shop",
                Occupation.Labourer=>"Common room",Occupation.Carrier=>"Store",_=>"Workshop"};
            rooms[i]=new(front,divide?(i==0?"Kitchen":"Family room"):"",part,
                Math.Max(1,(int)Math.Ceiling(depth/(property.Fabric==BuildingFabric.Stone?3.6f:2.8f))));
            // Reserve the central aisle, both landings and the full stair flight.
            bool Put(Fitting kind,int side,float z,float w,float d)
            {
                float edge=halfWidth-.08f;
                foreach(var s in stairs)
                {
                    if(!s.Serves(i) || s.X*side<=0)continue;
                    if(kind is Fitting.Crate or Fitting.Stool or Fitting.Chest)return false;
                    // The entire turn between the centre aisle and each end
                    // must stay open, even when the piece is beside the rail.
                    if(z-d<s.Start+.19f || z+d>s.End-.19f)return false;
                    edge=s.Inner-.14f;
                }
                float x=side*(edge-w);
                if(edge-2*w<.52f || z-d<.08f || z+d>depth-.05f ||
                    part>0 && Math.Abs(z-part)<d+.18f || items.Any(q=>q.Level==i &&
                    Math.Abs(q.X-x)<q.HalfX+w+.08f && Math.Abs(q.Z-z)<q.HalfZ+d+.08f))return false;
                var candidate=new Furnishing(i,kind,x,z,w,d);
                if(canPlace!=null && !canPlace(candidate))return false;
                items.Add(candidate);return true;
            }
            void Place(Fitting kind,float z,float w,float d,int preferred)
            {
                foreach(int side in new[]{preferred,-preferred})
                    if(Put(kind,side,z,w,d))return;
                // A low shelf, pallet or compact bench fits a constrained bay.
                for(float at=depth-d-.1f;at>=d+.1f;at-=.17f)
                    foreach(int side in new[]{preferred,-preferred})
                        if(Put(kind,side,at,.26f,d))return;
            }
            if(i==0)
            {
                Place(work,.65f,.32f,.48f,-1);
                Place(Fitting.Hearth,depth-.56f,.32f,.45f,-1);
                if(levels==1)Place(Fitting.Bed,depth-1.05f,.43f,.9f,1);
                Place(Fitting.Table,depth*.68f,.39f,.62f,1);
                Place(Fitting.Bench,1.91f,.23f,.44f,-1);
            }
            else
            {
                Place(Fitting.Bed,1.12f,.44f,.91f,-1);
                if(property.Residents.Length>2)Place(Fitting.Bed,depth-1.13f,.42f,.91f,1);
                // Dress the sleeping space first. A chest beside the head
                // of a bed uses the otherwise bare wall in the front room.
                var bed=items.FirstOrDefault(q=>q.Level==i && q.Kind==Fitting.Bed);
                if(bed.HalfZ==0 || !Put(Fitting.Chest,Math.Sign(bed.X),bed.Z+bed.HalfZ+.49f,.31f,.36f))
                    Place(Fitting.Chest,depth-.44f,.29f,.33f,-1);
            }
            if(property.Means>57)Place(Fitting.Bookcase,depth*.70f,.21f,.45f,1);
            Place(i==0?Fitting.Crate:Fitting.Stool,depth*.38f,.24f,.24f,1);
        }
        return new(halfWidth*2,depth,floor,rooms,stairs,items.ToArray());
    }

    public static HousePlan Venue(Facility use,float w,float depth,float floor,int levels)
    {
        var item=use switch {
            Facility.Library=>Fitting.Bookcase,Facility.School=>Fitting.Table,Facility.Hospital=>Fitting.Bed,
            Facility.Bank=>Fitting.Chest,Facility.Shop=>Fitting.Counter,Facility.Tavern=>Fitting.Table,_=>Fitting.Bench};
        var rooms=new Storey[levels];var stairs=Stair.Flights(w,depth,floor,levels);
        var contents=new List<Furnishing>();
        for(int i=0;i<levels;i++)
        {
            rooms[i]=new(use.ToString(),"",0,Math.Max(1,(int)Math.Ceiling(depth/3)));
            foreach(int side in new[]{-1,1})
            {
                var stair=stairs.FirstOrDefault(s=>s.X*side>0 && s.Serves(i));
                float x=stair.Half>0?stair.Inner-.49f:w-.45f;
                if(x<.87f)continue;
                for(float z=stair.Start+1.08f;z<=(stair.Half>0?stair.End-1.08f:depth-.96f);z+=2.3f)
                    contents.Add(new(i,item,x*side,z,.35f,.87f));
            }
        }
        return new(2*w,depth,floor,rooms,stairs,contents.ToArray());
    }

    public bool Free(float x,float z,int level)
    {
        if(level<0 || level>=Rooms.Length || Math.Abs(x)>Width*.5f-.19f || z>Depth-.19f || z<.15f)return false;
        float part=Rooms[level].Partition;
        if(part>0 && Math.Abs(z-part)<.24f && Math.Abs(x)>.40f)return false;
        foreach(var s in Stairs)
            if(s.Serves(level) && z>s.Start && z<s.End && Math.Abs(x-s.X)<s.Half+.13f)return false;
        return !Contents.Any(q=>q.Level==level && Math.Abs(x-q.X)<q.HalfX+.16f && Math.Abs(z-q.Z)<q.HalfZ+.16f);
    }
}
