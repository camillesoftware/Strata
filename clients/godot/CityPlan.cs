using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

// A comparative plan of the regional city, not a second population simulation.
// Every plot has a stable address. Earlier peak demand leaves empty buildings behind.
internal sealed partial class CityPlan
{
    internal enum Ground { Delta, Ridge, Plain }
    internal enum Supply { Local, Timber, ImportedStone }
    internal sealed record Plot(int Id,Vector2 At,float Angle,float Width,float Depth,
        string Design,string Soil,string Fabric,string Base,int MaxFloors,int BaseSeats,int Trigger,int Tone)
    {
        internal bool SmallHall;
        internal string Use=>SmallHall?"Market hall":Design;
        internal int Floors=>!Home?SmallHall?2:MaxFloors:Math.Min(1+Stage,MaxFloors);
        internal bool Home=>BaseSeats>0;
        internal Location Value;
        internal int FirstYear;
        internal int Stage,Seats,Residents,Quarter,LastWork;
        internal int Neighbours,Borough;
        internal Lane? Frontage;
        internal float Walk;
        internal int DoorNode,Entrance,Watered,Drained,Damage;
        internal Courtyard? Yard;
        internal float MarketWalk;
        internal string Destination="";
        internal bool Fringe;
        internal float Access;
        internal Plot[] Nearby=[];
        // Narrow plots cannot fit a rear dwelling. Larger courtyards can
        // keep an open yard even when the street beside them is divided.
        internal int Limit=>Width<10.4f?MaxFloors-1:MaxFloors==1?1:
            MaxFloors+(Quarter==0 || Width>12.2f?1:0);
        internal bool Wing=>Stage>=MaxFloors;
        internal string Form=>Stage==0?"Single-storey house":Stage<MaxFloors?"Upper rooms":
            Stage==MaxFloors?"Rear dwellings":"Divided tenements";
        internal bool Built;
        internal float Front=>!Home?Width:Stage==0?Width*.71f:Wing?Width+1:Width;
        internal float Span=>!Home?Depth:Stage==0?Depth*.75f:Wing?Depth+2:Depth;
        internal bool Hit(Vector2 p)
        {
            var d=(p-At).Rotated(-Angle).Abs();
            return d.X<=Front/2+1 && d.Y<=Span/2+1;
        }
    }
    internal readonly Ground Site;
    internal readonly Supply Materials;
    internal readonly int Seed;
    internal readonly List<Plot> Plots=[];
    internal readonly List<Vector2[]> Roads=[], Crossings=[];
    internal readonly string Name;
    internal readonly float Phase;
    internal int Peak,People,Housed,Occupied,Vacant;
    internal bool HasStone=>Materials==Supply.ImportedStone || Site==Ground.Ridge && Materials==Supply.Local;
    internal bool HasBrick=>Site==Ground.Plain && Materials==Supply.Local;
    internal bool Fortified=>Peak>=5000;
    internal string Reason=>Site switch {
        Ground.Delta=>Peak<1000?"A farm track meets the crossing. Grain from nearby strips reaches the first houses by cart.":
            SupplyYear.Blocked?"The river is closed to grain barges. The two bridges still connect the market to farms on both banks.":
            "The island splits one wide crossing into two short bridges. Farmers meet river merchants here. Housing spreads along both banks.",
        Ground.Ridge=>!HasStone?"The crest can bear a tower, but without dressed stone the builders use a timber hall.":
            Fortified?"The rock shelf carries a masonry tower. Side streets follow cut benches and stairs connect the terraces.":"A two-storey hall occupies the crest. At 5,000 residents the guild can build a stone tower.",
        _=>HasBrick?"Clay supplies the kilns. A broad plinth supports the brick hall on the dry central bench. Drainage lanes separate the outer courts.":
            HasStone?"Imported stone allows a masonry hall. The subsoil still rules out a tall keep.":"Timber framing replaces brick. Lower rooflines need more plots to house the same population."};
    internal float Bend(float x)=>Site==Ground.Ridge?
        41*MathF.Sin(x/148+Phase)+.00028f*x*x:18*MathF.Sin(x/122+Phase)+5*MathF.Cos(x/63);
    internal Vector2 Band(float x,float y)=>new(x,Bend(x)+y);
    internal Vector2 Radial(float angle,float radius)
    {
        float r=radius*(1+.034f*MathF.Sin(3*angle+Phase)+.028f*MathF.Cos(5*angle));
        return new(1.5f*r*MathF.Cos(angle)+.12f*r*MathF.Sin(angle),r*MathF.Sin(angle));
    }
    internal int Length(int band)=>
        397-(int)(7*band*band+14*MathF.Sin(band+Phase));
    internal Vector2 Centre=>Site==Ground.Plain?Vector2.Zero:Band(0,0);
    private readonly Random rng;
    internal CityPlan(int seed,Ground site,Supply supply,Strata.Simulation.Realm? country=null)
    {
        Seed=seed;Site=site;Materials=supply;Country=country;
        rng=new Random(seed*713+998);
        Phase=rng.NextSingle()*Mathf.Tau;
        Name=site switch {Ground.Delta=>"Reedhaven",Ground.Ridge=>"Highscar",_=>"Kilnwick"};
        bool ridge=site==Ground.Ridge,delta=site==Ground.Delta;
        string heart=delta?"Gravel rise":ridge?"Exposed limestone":"Drained clay bench";
        string baseWork=delta?"Gravel pad":ridge?"Stepped rock footing":"Broad, drained plinth";
        string main=HasStone?"Cut stone":HasBrick?"Fired brick":"Timber frame";
        void Public(Vector2 at,float span,float depth,string use,int floors,int threshold)
        {
            Plots.Add(new(Plots.Count,at,0,span,depth,use,heart,main,baseWork,floors,0,threshold,0));
        }
        Public(Centre+new Vector2(-20,-12),ridge && HasStone?23:32,19,
            ridge && HasStone?"Guild tower":HasBrick?"Brick guildhall":"Market hall",
            ridge && HasStone?5:delta?2:HasStone||HasBrick?3:2,900);
        Public(Centre+new Vector2(21,12),29,14,"Grain hall",delta?1:2,1500);
        Public(Centre+new Vector2(21,-13),25,14,"Scholars’ hall",2,5000);
        SetWards();
        if(Network)
        {
            BuildBoroughs();
            LayStreets();
        }
        else if(delta)BuildDelta();
        else if(site==Ground.Plain)BuildPlain();
        else BuildBands();
        if(Hub && !Network)BuildBoroughs();
        PrepareStreets();
        SetWind(Breeze.East);
    }
    private void Home(Vector2 at,float angle,bool low,bool exposed,int borough=0)
    {
        if(Wards.Any(w=>w.Bounds.Grow(8).HasPoint(at)))return;
        if(Math.Abs(at.X-Centre.X)<52 && Math.Abs(at.Y-Centre.Y)<34)return;
        bool delta=Site==Ground.Delta,ridge=Site==Ground.Ridge;
        string soil=delta?low?"Wet silt":"Sandy levee":ridge?exposed?"Rock shelf":"Slope debris":
            low?"Seasonally wet clay":"Firm clay";
        bool heavy=(!ridge || exposed) && !low;
        string build=HasStone && heavy?"Limestone":HasBrick && heavy?"Fired brick":"Timber frame";
        string foundation=delta?low?"Timber piles":"Raised sill":ridge?exposed?"Stepped rock footing":"Retained bench":
            low?"Raised and drained sill":"Wide plinth";
        int floors=low?1:build=="Timber frame" || delta?2:exposed?3:2;
        float w=10+rng.NextSingle()*3.5f,d=9+rng.NextSingle()*2.5f;
        if(Network){w-=.7f;d-=1.2f;}
        int tone=rng.Next(12);
        // Keep the two frontages clear of each other even on a sharp bend.
        foreach(var other in Around(at))
        {
            if(other.At.DistanceSquaredTo(at)>400)continue;
            var diff=(other.At-at).Rotated(-angle).Abs();
            float spin=MathF.Abs(MathF.Sin(other.Angle-angle)),dot=MathF.Abs(MathF.Cos(other.Angle-angle));
            if(2*diff.X<w+other.Width*dot+other.Depth*spin+1 &&
               2*diff.Y<d+other.Depth*dot+other.Width*spin+1)return;
        }
        // A roof represents a multi-household urban plot, including its rear dwellings.
        Plots.Add(new(Plots.Count,at,angle,w,d,"Residential court",soil,build,foundation,
            floors,(Network?14:11)+tone%4,0,tone){Borough=borough});
        if(!blocks.TryGetValue(Block(at),out var list))blocks[Block(at)]=list=[];
        list.Add(Plots[^1]);
    }
    private void BuildBands()
    {
        for(int b=-5;b<=5;b++)
        {
            int length=Length(b);
            float y=b*40;
            Roads.Add(FarmValley.Line(-length,length,9,x=>Band(x,y)));
            for(int i=-length/16+1;i<=length/16-1;i++)
            {
                if(i%9==0)continue;
                float x=i*16+rng.NextSingle()*3-1.5f;
                foreach(int side in new[]{-1,1})
                    Home(Band(x,y+side*(9+rng.NextSingle()*2)),(Band(x+1,y)-Band(x-1,y)).Angle(),false,Math.Abs(b)<4);
            }
        }
        for(int i=-2;i<=2;i++)
        {
            int x=i*144;
            int top=-5,bottom=5;
            while(top<0 && Length(top)<Math.Abs(x)+3)top++;
            while(bottom>0 && Length(bottom)<Math.Abs(x)+3)bottom--;
            Crossings.Add([Band(x,top*40),Band(x,bottom*40)]);
        }
    }
    private void BuildPlain()
    {
        const int sectors=10;
        float arc=Mathf.Tau/sectors;
        for(int ring=0;ring<7;ring++)
        {
            float radius=54+ring*39;
            Roads.Add(FarmValley.Line(0,Mathf.Tau,.04f,a=>Radial(a,radius)));
            for(int i=0;i<sectors;i++)
            foreach(int side in new[]{-1,1})
            {
                float r=radius+side*(9+rng.NextSingle()*2);
                float start=arc*i+Phase;
                int n=(int)(Radial(start,r).DistanceTo(Radial(start+arc,r))/16);
                for(int j=1;j<n;j++)
                {
                    float a=start+arc*(j+.2f*(rng.NextSingle()-.5f))/n;
                    var p=Radial(a,r);
                    Home(p,(Radial(a+.01f,r)-Radial(a-.01f,r)).Angle(),p.Y>119 && p.X<80,ring<=1);
                }
            }
        }
        for(int j=0;j<sectors;j++)
            Roads.Add([Radial(Phase+j*arc,22),Radial(Phase+j*arc,343)]);
    }
    internal void Populate(FarmValley v,int y)
    {
        Develop(v,y);
        SupplyYear=v.Market[y];
        People=SupplyYear.People;
        Peak=0;
        bool school=false;
        for(int i=0;i<=y;i++)
        {
            Peak=Math.Max(Peak,v.Market[i].People);
            school|=v.Market[i].Scholars>0;
        }
        Housed=Occupied=Vacant=0;
        Rich=Middle=Low=0;
        Occupy();
        foreach(var p in Plots)
        {
            p.SmallHall=p.Id==0 && p.MaxFloors>2 && !Fortified;
            p.Built=p.Home?p.Seats>0:p.Id==2?school:Peak>=p.Trigger && (p.Id!=1 || SupplyYear.Capacity>0);
            Housed+=p.Residents;
            if(p.Home && p.Built)
            {
                if(p.Residents==0)Vacant++;else Occupied++;
                if(p.Value.Tier==Housing.High)Rich+=p.Residents;
                else if(p.Value.Tier==Housing.Low)Low+=p.Residents;
                else Middle+=p.Residents;
            }
        }
        if(Network)UseStreets();else ShapeLandscape();
    }
}
