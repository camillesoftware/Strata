using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using Strata.Simulation;

// Coordinates in metres. Two shears keep adjoining patches connected, even on a bend.
// The floodplain, field surveys, canals and renderer use the same terrain functions.
internal sealed partial class FarmValley
{
    internal readonly int Seed, Rain;
    internal readonly string Name;
    internal readonly float River, Angle, Width, Relief;
    internal readonly record struct Site(float Height,float Grade,float Depth,float Stone,float Sun,float Wet,float Wood);
    internal readonly record struct Lot(Vector2 At,float Angle,VillageHouse House,int Side,Vector2 Lane,
        int Plan,int Rooms=0,Yard Stock=default)
    {
        internal Vector2 Axes=>new((Plan&1)==0?1:-1,Side);
        internal Vector2 Door=>At+new Vector2(1,-Side*House.H).Rotated(Angle);
        internal Vector2 Elbow=>Door.Lerp(Lane,.45f)+new Vector2(Plan%5-2,0).Rotated(Angle);
        internal Vector2 World(Vector2 local)=>At+(local*Axes).Rotated(Angle);
        internal Vector2 Local(Vector2 p)=>(p-At).Rotated(-Angle)*Axes;
    }
    internal readonly List<Lot> Lots=[];
    internal readonly List<Parcel> Parcels=[];
    internal readonly List<Vector2[]> Tracks=[], Ditches=[];
    internal readonly List<float> Bridges=[];
    internal readonly Vector2[] Stream;
    internal readonly float[] Weather,Supply,Withdrawn;
    internal int Population => History[25].Count;
    private readonly Random rng;
    private readonly float phase,bend,lean,grade,side;
    private float R(float lo,float hi)=>lo+rng.NextSingle()*(hi-lo);
    private static float Clamp(float x)=>Math.Clamp(x,0,1);
    private static float Wave(float x)=>MathF.Sin(x);
    internal CityYear[] Market {get;private set;}
    internal readonly MarketCase Trade;
    internal Realm Country {get;private set;}
    // Completed histories are immutable. Following a different town changes
    // the selected series without repeating 360 years of decisions.
    internal FarmValley Refocus(CityRole role)
    {
        if(!Country.Shared)throw new InvalidOperationException();
        var view=(FarmValley)MemberwiseClone();
        view.Country=Country with {Role=role};
        view.Market=National.Select(year=>year.At(role)).ToArray();
        return view;
    }
    internal bool InRealm=>Country.Shared || Trade is MarketCase.TradeHub or MarketCase.TradeSiege;
    internal readonly CountryYear[] National;
    internal FarmValley(int seed,MarketCase trade=MarketCase.Connected,Realm? country=null,Customs? rules=null)
    {
        Country=(country??Realm.ImperialPort) with {Shared=trade is MarketCase.Country or MarketCase.CountrySiege};
        int duration=Country.Shared?CountryEconomy.Duration:160;
        Rules=rules??Customs.Local(seed);
        if(Rules.From<2 || Rules.ReserveMonths is <0 or >12 || !Enum.IsDefined(Rules.First) ||
            !Enum.IsDefined(Rules.Vacant) || !Enum.IsDefined(Rules.Later))throw new ArgumentOutOfRangeException(nameof(rules));
        Passage=new PassageYear[duration];
        Returns=new ReturnYear[duration];
        Food=new FoodYear[duration];
        Fish=new FishYear[duration];
        Market=new CityYear[duration];Weather=new float[duration];
        Supply=new float[duration];Withdrawn=new float[duration];
        History=new Roll[duration];Works=new WorksYear[duration];
        National=Country.Shared?new CountryYear[Market.Length]:[];
        Trade=trade;
        Seed=seed; rng=new(seed);
        string[] first=["Elm","Thorn","Alder","Moss","Lark","Hare","Briar","Oak","Stone","Birch","Ash","Red"];
        string[] last=["ford","mead","bank","cross","wick","brook","bridge","hurst","stead","water"];
        Name=first[rng.Next(first.Length)]+last[rng.Next(last.Length)];
        Rain=rng.Next(285,1281);
        phase=R(0,6.28f); Angle=R(-.72f,.72f); bend=R(19,52); lean=R(-.22f,.22f);
        grade=R(.009f,.026f); Relief=R(.55f,1.95f); side=R(.55f,1.65f);
        River=R(128,220); Width=R(6,14)+Rain/180f;
        Stream=Line(-1600,1600,5,x=>Warp(x,Channel(x)));
        Build();
        TraceWalks();
        Simulate();
    }
    private float Valley(float x)=>lean*x+bend*Wave(x/138+phase)+12*Wave(x/55-phase);
    private float Cross(float y)=>22*Wave(y/118+phase)-8*Wave(y/58+phase);
    internal float Channel(float x)=>River+14*Wave(x/55+phase)+6*Wave(x/23-phase)+2.6f*Wave(x/12+phase);
    internal Vector2 Warp(float x,float y)
    {
        x+=Cross(y)-Cross(0);
        return new Vector2(x,y+Valley(x)-Valley(0)).Rotated(Angle);
    }
    internal Vector2 Unwarp(Vector2 p)
    {
        p=p.Rotated(-Angle);
        float y=p.Y-Valley(p.X)+Valley(0);
        return new(p.X-Cross(y)+Cross(0),y);
    }
    internal static Vector2[] Line(float start,float end,float step,Func<float,Vector2> point)
    {
        int n=Math.Max(1,(int)MathF.Ceiling(Math.Abs(end-start)/step));
        var v=new Vector2[n+1];
        for(int i=0;i<=n;i++) v[i]=point(Mathf.Lerp(start,end,(float)i/n));
        return v;
    }
    private float Bed(float x)=>120-x*grade;
    private float Height(float x,float y)
    {
        float bank=Math.Abs(y-Channel(x));
        // The settlement lane runs along the upper floodplain terrace.
        float hill=Math.Max(0,Math.Abs(y-River)-Math.Max(172,River+24));
        float ridges=.54f+.21f*Wave(x/114+phase)+.16f*Wave(y/69-phase)+.09f*Wave((x+y)/42);
        float flats=Math.Min(1,bank/42);
        // Spurs and shallow hollows interrupt the terrace at different stations.
        float rib=Wave(x/73+y/105+phase)+.6f*Wave(x/37-y/81-phase);
        float spur=Math.Max(0,rib-.45f)*Relief*Math.Max(0,1-Math.Abs(y+35)/181)*6.5f;
        float hollow=Math.Max(0,-rib-.78f)*Math.Max(0,1-Math.Abs(y-46)/135)*3.2f;
        return Bed(x)+flats*(spur-hollow)+flats*(2.1f+.012f*bank+1.15f*Wave(x/77+y/50+phase))+
            hill*Relief*(y<0?side:1)*(.044f+.115f*ridges)+
            Math.Min(hill/125,1)*4*Wave(x/38+phase)*Wave(y/53);
    }
    internal Site Ground(float x,float y)
    {
        float z=Height(x,y), along=(Height(x+6,y)-Height(x-6,y))/12,
            across=(Height(x,y+6)-Height(x,y-6))/12;
        float slope=100*MathF.Sqrt(along*along+across*across);
        float seam=Wave(x/67+phase)*Wave(y/48)+.46f*Wave(x/19-y/31+phase);
        float rock=Clamp(Math.Max(0,slope-10)/38+Math.Max(0,seam-.6f)*(.14f+Math.Max(0,Math.Abs(y-River)-172)/1800));
        float wet=Clamp(1-(z-Bed(x))/3.85f);
        float depth=Math.Clamp(116-1.7f*slope-46*rock+17*Wave(x/116+y/107+phase)+wet*24,3,160);
        float wood=Clamp(.18f+Wave(x/87+y/123)*.23f+seam*.21f+slope*.011f+
            .24f*Wave(y/71-phase)+.13f*Wave(x/26-y/37));
        float sun=Clamp(.94f-.83f*across-.13f*Math.Max(0,wood-.5f)-.16f*rock);
        return new(z,slope,depth,rock,sun,wet,wood);
    }
    internal sealed class Parcel
    {
        internal required Vector2[] Edge;
        internal required Rect2 Bounds;
        internal required Vector2 Centre;
        internal required Site Soil;
        internal required float Area,Length,Span,X,Y,Reach,Shade;
        internal required int Id;
        internal Journey[] Routes=[];
        internal Holding[] Register=[];
        internal float Effort=>Routes[2].Effort;
        internal Journey JourneyAt(int y)=>Routes[Register[y].Worker>=0?Register[y].Worker:Register[y].Owner?.Site??2];
        internal int Opened;
        internal required Footprint Shape;
        internal float WaterHead;
        internal bool Canal;
        internal string Use="";
        internal required Season[] Years;
        internal bool Contains(Vector2 p)=>Bounds.HasPoint(p)&&Geometry2D.IsPointInPolygon(p,Edge);
    }
    internal static Rect2 Extent(Vector2[] points)
    {
        Rect2 r=new(points[0],Vector2.Zero);
        foreach(var p in points) r=r.Expand(p);
        return r;
    }
    // Taper a field where the corners run into a hollow, ridge or stand of timber.
    // The plough, soil probes and boundary all use the same four corners.
    internal readonly record struct Footprint(Vector2 A,Vector2 B,Vector2 C,Vector2 D)
    {
        internal Vector2 At(float u,float v)=>A.Lerp(B,u).Lerp(D.Lerp(C,u),v);
    }
    internal Vector2 FieldPoint(Parcel f,float x,float y)
    {
        var p=f.Shape.At(.5f+(x-f.X)/f.Length,.5f+(y-f.Y)/f.Span);
        return Warp(p.X,p.Y);
    }
    private Parcel Survey(float x0,float x1,float y0,float y1)
    {
        Vector2 Corner(float u,float v)
        {
            var site=Ground(u,v);
            float trim=Clamp((site.Grade-5)/19+site.Stone+.65f*site.Wood+site.Wet);
            return new(u+((x0+x1)/2-u)*.44f*trim,v+((y0+y1)/2-v)*.38f*trim);
        }
        var shape=new Footprint(Corner(x0,y0),Corner(x1,y0),Corner(x1,y1),Corner(x0,y1));
        var centre=shape.At(.5f,.5f);
        float x=centre.X,y=centre.Y;
        var ring=new List<Vector2>();
        void Side(Vector2 a,Vector2 b)=>ring.AddRange(Line(0,1,10/Math.Max(1,a.DistanceTo(b)),t=>{
            var p=a.Lerp(b,t);return Warp(p.X,p.Y);
        })[..^1]);
        Side(shape.A,shape.B);Side(shape.B,shape.C);
        Side(shape.C,shape.D);Side(shape.D,shape.A);
        var edge=ring.ToArray();
        float area=0,depth=0,steep=0,stone=0,sun=0,wet=0,wood=0,high=0,shade=0;
        for(int k=0;k<edge.Length;k++) area+=edge[k].Cross(edge[(k+1)%edge.Length])*.5f;
        // Survey at most 20 m apart. Keep the worst slope and shallowest rooting
        // layer so that a strip cannot average away a rock ledge.
        int nx=(int)Math.Ceiling((x1-x0)/20),ny=(int)Math.Ceiling((y1-y0)/20);
        int count=nx*ny;
        depth=float.MaxValue;
        for(int j=0;j<ny;j++) for(int i=0;i<nx;i++)
        {
            var probe=shape.At((i+.5f)/nx,(j+.5f)/ny);
            float a=probe.X,b=probe.Y;
            var s=Ground(a,b);
            high=Math.Max(high,s.Height); depth=Math.Min(depth,s.Depth); steep=Math.Max(steep,s.Grade);
            stone=Math.Max(stone,s.Stone); sun+=s.Sun; wet=Math.Max(wet,s.Wet); wood+=s.Wood;
            shade+=Math.Max(0,Height(a,b+60)-s.Height-9)/25;
        }
        float bridge=Bridges.Min(v=>Math.Abs(v-x));
        float drink=Math.Abs(y-Channel(x))*(1+steep*.018f);
        return new(){Shape=shape,Edge=edge,Years=[],Bounds=Extent(edge),Centre=Warp(x,y),Area=area/10000,Id=Parcels.Count,
            Length=x1-x0,Span=y1-y0,X=x,Y=y,Shade=Clamp(shade/count),
            Soil=new(high,steep,depth,stone,Clamp(sun/count-shade/count),wet,wood/count),
            Reach=drink+(y>River?bridge*.4f:0)};
    }
    private void Build()
    {
        // Through lane, ford approaches and ridge paths. Keep verges and a riparian reserve.
        Tracks.Add(Line(-1600,1600,6,x=>Warp(x,0)));
        float crossing=R(-64,64);
        Bridges.Add(crossing);
        Tracks.Add(Line(-1500,1500,6,y=>Warp(crossing,y)));

        var cuts=new List<float>{crossing};
        foreach(int sign in new[]{-1,1})
        {
            float x=crossing;
            while(Math.Abs(x)<645)
            {
                x+=sign*R(118,225);
                cuts.Add(x);
                if(Math.Abs(x)<610 && rng.Next(3)!=0)
                {
                    float end=R(270,630);
                    Tracks.Add(Line(-end,River-42,7,y=>Warp(x,y)));
                }
            }
        }
        cuts.Sort();
        ReserveSites();
        var courts=Lots.Select(l=>(l,edge:Boundary(l))).ToArray();
        void Divide(float left,float right,float low,float high)
        {
            float w=right-left,h=high-low;
            if(w<16||h<16)return;
            var field=Survey(left,right,low,high);
            bool collision=courts.Any(c=>field.Bounds.Grow(60).HasPoint(c.l.At) &&
                (Touches(c.edge,field.Edge)||Enumerable.Range(0,12).Any(n=>field.Contains(c.l.At.Lerp(c.l.Lane,n/11f)))));
            // Follow changes of workability. Keep a level meadow whole, split the
            // difficult edge off a good plot, leave the yard and its entrance clear.
            float Contrast(Site a,Site b)=>Math.Abs(a.Grade-b.Grade)/13+Math.Abs(a.Stone-b.Stone)+
                Math.Abs(a.Wet-b.Wet)*1.5f+Math.Abs(a.Wood-b.Wood);
            float x=(left+right)/2,y=(low+high)/2;
            float across=Contrast(Ground(left,y),Ground(right,y));
            float up=Contrast(Ground(x,low),Ground(x,high));
            bool rough=field.Soil.Wood>.53f || field.Soil.Grade>19 || field.Soil.Stone>.45f;
            bool split=collision || !rough && field.Area>.62f && (Math.Max(across,up)>1.13f || w>179 || h>152);
            if(split && Math.Max(w,h)> (collision?36:68))
            {
                if(w>36 && (h<=36 || w*(.65f+across)>h*(.65f+up)))
                {
                    float cut=x+w*.13f*Wave(y/43+phase);
                    Divide(left,cut-1.1f,low,high);Divide(cut+1.1f,right,low,high);
                }
                else
                {
                    float cut=y+h*.13f*Wave(x/37-phase);
                    Divide(left,right,low,cut-1.1f);Divide(left,right,cut+1.1f,high);
                }
            }
            else if(!collision && field.Area>=.055f)
            {
                field.Years=new Season[Market.Length];
                field.Register=new Holding[Market.Length];
                field.Routes=new Journey[Lots.Count];
                Parcels.Add(field);
            }
        }
        for(int i=1;i<cuts.Count;i++)
        {
            float a=cuts[i-1]+3.8f,b=cuts[i]-3.8f;
            bool village=a<140 && b> -140;
            void Belt(float lo,float hi,float span)
            {
                while(hi-lo>14)
                {
                    float top=Math.Min(hi,lo+R(.6f,1.45f)*span);
                    if(hi-top<.53f*span) top=hi;
                    Divide(a,b,lo,top);
                    lo=top+2.8f;
                }
            }
            // Shared greens, back plots and small groups of houses need varying depth.
            float verge=54+14*Wave(a/98+phase);
            Belt(village?verge:8,River-42,55);
            Belt(-R(370,620),village?verge-114:-8,85);
            if(village)
            {
                Divide(a,b,8,verge);
                Divide(a,b,verge-114,-8);
            }
            // Across the river only the ford aligns with the village lanes.
            float Offset(int j)=>cuts[j]==crossing?0:44*Wave(cuts[j]/115+phase);
            a+=Offset(i-1);b+=Offset(i);
            Belt(River+42,River+R(260,415),91);
        }
        // Two feeder ditches from an upstream weir. The water surface must stay
        // above the ground along the surveyed contour and at the field inlet.
        foreach(int sign in new[]{-1,1})
        {
            const float inlet=-780;
            float level=Bed(inlet)+3.6f;
            float bank=River+sign*39;
            float Head(float x)=>level-.0016f*(x-inlet);
            var line=new List<Vector2>{Warp(inlet,Channel(inlet))};
            for(float x=inlet;x<=780;x+=8)
            {
                float y=Mathf.Lerp(Channel(inlet),bank,Clamp((x-inlet)/85));
                if(Height(x,y)>Head(x)+1.5f) break;
                line.Add(Warp(x,y));
                foreach(var f in Parcels)
                {
                    if(Math.Abs(f.X-x)>4 || Math.Sign(f.Y-River)!=sign || Math.Abs(f.Y-bank)>145) continue;
                    f.WaterHead=Head(x)-f.Soil.Height;
                    if(f.WaterHead<.25f || Math.Abs(f.Y-River)>River-5) continue;
                    bool open=true;
                    for(int j=0;j<=8;j++) if(Height(x,Mathf.Lerp(bank,f.Y,j/8f))>Head(x)) open=false;
                    f.Canal=open;
                }
            }
            if(line.Count>1) Ditches.Add(line.ToArray());
        }
    }
}
