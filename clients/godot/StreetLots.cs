using Godot;
using System.Linq;
using System;
using Strata.Simulation.Millennium;
using static TownMesh;

internal partial class StreetWorld
{
    private readonly record struct Wing(float Centre,float HalfWidth,float Length);
    private readonly record struct Lot(Entrance Door,Vector2 At,Vector2 Front,float Width,float Depth,Building? Site,int Floors,int Salt,
        float BackLeft,float BackRight,float Floor,float Rise,bool Hip,bool Stall,Wing Rear,bool Direct,float Garden)
    {
        public Vector2 Right=>new(Front.Y,-Front.X);
        public Craft Style {get;init;}
        public HouseDesign Design {get;init;}
        public int Bays(float run)=>Math.Clamp((int)(run/(Door.Home?Style.Bay:1.07f)),1,5);
        public Vector3 Vertical=>Up+(Flat(Right)*Style.Lean+Flat(Front)*Style.Rake)/Math.Max(Height,1);
        public Vector2 Threshold=>At+Front*Depth;
        public Vector2 StreetLine=>Threshold+Front*Garden;
        public float BackWidth=>(BackLeft+BackRight)*.5f;
        public float Height=>Site?.State==ServiceState.Damaged?1.3f:Floor*Floors;
        public float Span=>Math.Min(Width*.88f,4.65f);
        public bool Yard=>Site?.Kind is Facility.Cemetery or Facility.Camp;
        public float Edge(int side,float z)=>Mathf.Lerp(Width,side<0?BackLeft:BackRight,Math.Clamp((Depth-z)/(2*Depth),0,1));
        public float PlanX(float x,float z)
        {
            float t=Math.Clamp((Depth-z)/(2*Depth),0,1);
            return (BackRight-BackLeft)*.5f*t+x*(1+t*(BackWidth/Width-1));
        }
        public Vector2 GroundPoint(float x,float z)=>At+Front*z+Right*PlanX(x,z);
        public float Radius=>new Vector2(Math.Max(Width,Math.Max(BackLeft,BackRight)),Depth+Math.Max(Rear.Length,Garden)).Length();
    }
    private static readonly Color[] Plaster=[new("EAD4AE"),new("D9B68D"),new("E8DFBD"),new("C79370"),new("D9C7A1"),new("E4C78F")];
    private static readonly Color[] Roofs=[new("985340"),new("BA6342"),new("785145"),new("52606A"),new("735345"),new("A67B4D")];
    private static readonly Color[] Trim=[new("255057"),new("456254"),new("8A4534"),new("926432"),new("486371")];
    private static readonly Color DarkWood=new("986E50"),Timber=new("CB996B"),LightWood=new("FFD89E");
    private static readonly Color Masonry=new("E8E2D7"),Iron=new("312D2B"),Glass=new("334A51"),Cream=new("F3DEAD");

    private void House(TownMesh mesh,Lot lot,bool detail)
    {
        var kind=lot.Site?.Kind;
        bool chapel=kind==Facility.Church;
        bool shop=lot.Stall;
        bool broken=lot.Site?.State==ServiceState.Damaged;
        float w=lot.Width,d=lot.Depth;
        var p=Ground(lot.At);
        var x=Flat(lot.Right);var z=Flat(lot.Front);
        var random=new Random(lot.Salt);
        var craft=lot.Style;
        bool home=lot.Door.Home,framed=!home || craft.Framed;
        var frame=home?craft.Wood:DarkWood;
        var vertical=lot.Vertical;
        Color paint=Plaster[random.Next(Plaster.Length)],roof=Roofs[random.Next(Roofs.Length)],shutter=Trim[random.Next(Trim.Length)];
        if(home){paint=craft.Paint;roof=craft.Roof;shutter=craft.Trim;}
        if(kind!=null)roof=chapel?new("485868"):kind==Facility.Library?new("545467"):new("9B503A");
        roof=roof.Lightened(.22f);
        if(observed is {Snow:>3})roof=new Color("DFECF5");
        var damage=default(Deed);
        if(observed!=null && home && properties.TryGetValue(lot.Door,out var title))
        {
            var last=title.Deeds.LastOrDefault(e=>e.Action is DeedKind.Flood or DeedKind.Earthquake or DeedKind.Tsunami or DeedKind.Ash or DeedKind.Landslide or DeedKind.Storm);
            if(last.Year>0 && plan.Year-last.Year<12)
            {
                damage=last;
                float weight=title.LastWork>last.Year?.14f:.52f;
                paint=paint.Lerp(new Color("776354"),weight);
                if(observed.Snow<3)roof=roof.Lerp(new Color("59463B"),weight);
            }
        }
        if(lot.Site is {} site)paint=paint.Lerp(new("B1ADA0"),Math.Clamp((plan.Year-site.Founded)/340f,0,.53f));
        if(shop)paint=new Color("F3E4C7").Lerp(paint,.42f);
        Vector3 P(float a,float y,float b)=>p+x*lot.PlanX(a,b)+vertical*y+z*b;
        void Part(float a,float y,float b,float u,float h,float v,Color tint,Finish finish=Finish.Oak)
        {
            if(lot.BackLeft==w && lot.BackRight==w || b-v>=d)
            {
                mesh.Box(P(a,y,b),x*u,vertical*h,z*v,tint,finish);
                return;
            }
            var bl=P(a-u,y,b-v);var br=P(a+u,y,b-v);
            var fl=P(a-u,y,b+v);var fr=P(a+u,y,b+v);
            var dy=vertical*h;
            void Face(Vector3 l,Vector3 r)=>mesh.Face(l-dy,r-dy,r+dy,l+dy,tint,finish);
            Face(fl,fr);Face(br,bl);Face(bl,fl);Face(fr,br);
            mesh.Face(fl+dy,fr+dy,br+dy,bl+dy,tint,finish);
            mesh.Face(bl-dy,br-dy,fr-dy,fl-dy,tint,finish);
        }
        void Beam(float a,float y,float b,float u,float h,float v,float thick,Color color)
            =>mesh.Beam(P(a,y,b),P(u,h,v),thick,color);
        void Rail(float a,float b,float c,float f)
        {
            for(int j=0;j<2;j++)Beam(a,.35f+.44f*j,b,c,.35f+.44f*j,f,.059f,Timber);
            int count=(int)MathF.Ceiling(new Vector2(a-c,b-f).Length()/2.2f);
            for(int j=0;j<=count;j++)Part(Mathf.Lerp(a,c,j/(float)count),.38f,Mathf.Lerp(b,f,j/(float)count),.075f,.58f,.075f,DarkWood);
        }
        if(kind==Facility.Cemetery)
        {
            BurialGround(mesh,lot,detail);
            return;
        }
        if(kind==Facility.Camp)
        {
            Rail(-w,-d,w,-d);Rail(-w,d,-w,-d);Rail(w,-d,w,d);
            for(int j=-1;j<=1;j+=2)
            {
                float u=w*.48f*j;
                for(int side=-1;side<=1;side+=2)
                    mesh.Face(P(u,2,-d*.7f),P(u,2,d*.72f),P(u+w*.41f*side,0,d*.82f),P(u+w*.41f*side,0,-d*.8f),Cream,Finish.Lime);
                Beam(u,0,d*.72f,u,2.4f,d*.72f,.07f,Timber);
            }
            Beam(w,0,d,w,5,d,.08f,DarkWood);
            mesh.Face(P(w,4.8f,d),P(w-2,4.55f,d+.4f),P(w-1.3f,4,d+.32f),P(w,3.9f,d),new("B04234"));
            return;
        }
        float floor=lot.Floor,high=lot.Height,rise=lot.Rise;
        Part(0,-.77f,0,w+.055f,1.23f,d+.055f,Masonry,Finish.Stone);
        bool boards=home && craft.WallType==Wall.Boards,stone=home && craft.WallType==Wall.Stone;
        bool stoneBase=lot.Floors>1 && (home?boards || craft.WallType==Wall.Frame && lot.Salt%4==1:
            lot.Salt%4==1 || kind is Facility.Bank or Facility.Shop);
        Part(0,high*.5f,0,w,high*.5f,d,broken?new("645951"):chapel?Masonry:boards?frame.Lightened(.34f):paint,
            chapel || stone?Finish.Stone:boards?Finish.Oak:Finish.Lime);
        if(broken)return;
        if(stoneBase)Part(0,floor*.5f,0,w+.029f,floor*.5f,d+.028f,Masonry,Finish.Stone);
        if(detail && damage.Year>0)
        {
            float side=lot.Salt%2==0?1:-1;
            if(damage.Action is DeedKind.Flood or DeedKind.Tsunami)
            {
                float mark=damage.Action==DeedKind.Tsunami?1.19f:.66f;
                for(int flank=-1;flank<=1;flank+=2)
                    if(w>1.16f)Part(flank*(w+.85f)*.5f,mark,d+.061f,(w-.85f)*.5f,.048f,.01f,new("745538"),Finish.Plain);
            }
            else
            {
                float at=side*w*.79f;
                for(int j=0;j<4;j++)
                    mesh.Beam(P(at+(j%2)*.12f,.44f+j*.21f,d+.067f),
                        P(at+((j+1)%2)*.12f,.65f+j*.21f,d+.067f),.017f,new("503F36"),Finish.Plain);
            }
        }
        if(lot.Rear.Length>0)RearWing(mesh,lot,p,paint,roof,detail);
        if(lot.Garden>0)GardenWall(mesh,lot,detail);
        var ridge=high+rise;
        float crest=w*craft.Ridge;
        float ridgeEnd=lot.Hip?d*.48f:d+.43f;
        bool crossRoof=lot.Design.Form==HouseRoof.Eaves;
        if(crossRoof)EavesRoof(mesh,lot,P,roof,paint,frame,stone);
        for(int side=-1;side<=1;side+=2)
        {
            if(!crossRoof)
            {
                var a=P(crest,ridge,-ridgeEnd);var b=P(crest,ridge,ridgeEnd);
                var c=P(side*(w+.36f),high-.18f,d+.43f);var e=P(side*(w+.36f),high-.18f,-d-.43f);
                mesh.Face(a,b,c,e,roof,Finish.Slate,2.3f);
                mesh.Beam(c,e,.109f,DarkWood);
            }
            float f=side*d;
            if(!crossRoof && lot.Hip)
            {
                var end=P(crest,ridge,side*ridgeEnd);
                var l=P(-w-.36f,high-.18f,f+side*.43f);var r=P(w+.36f,high-.18f,f+side*.43f);
                mesh.Face(l,r,end,end,roof,Finish.Slate,2.3f);
                mesh.Beam(l,end,.088f,DarkWood);mesh.Beam(r,end,.088f,DarkWood);mesh.Beam(l,r,.094f,DarkWood);
            }
            else if(!crossRoof)
            {
                var apex=P(crest,ridge,f);
                mesh.Face(P(-w,high,f),P(w,high,f),apex,apex,chapel?Masonry:paint,chapel || stone?Finish.Stone:Finish.Lime);
                if(framed)Beam(0,high,f,crest,ridge,f,.099f,frame);
                else if(rise>1.36f)
                {
                    Part(crest*.4f,high+rise*.37f,f,.24f,.31f,.06f,frame);
                    Part(crest*.4f,high+rise*.37f,f+side*.072f,.155f,.235f,.028f,Glass,Finish.Plain);
                }
            }
            for(int j=-1;j<=1;j+=2)
            {
                if(!lot.Hip && !(side==1 && lot.Design.Form==HouseRoof.Steps))
                    Beam(crest,ridge,f+side*.34f,j*(w+.36f),high-.18f,f+side*.34f,.12f,frame);
                if(framed)Part(j*w,high*.5f,f,.115f,high*.52f,.11f,frame);
            }
            for(int level=1;level<=lot.Floors;level++)
            {
                if(!framed && level<lot.Floors)continue;
                Part(0,level*floor,f,w+.12f,.13f,.122f,frame);
                Part(side*w,level*floor,0,.14f,.13f,d,frame);
            }
        }
        if(!crossRoof)Beam(crest,ridge,-ridgeEnd,crest,ridge,ridgeEnd,.13f,frame);
        if(lot.Design.Active)HouseFront(mesh,lot,P,detail);
        if(framed && w>2.5f && !lot.Hip && !lot.Design.Active)
        {
            for(int side=-1;side<=1;side+=2)
            {
                for(int post=-1;post<=1;post+=2)
                {
                    float x0=post*w*.42f;
                    Beam(x0,high,d*side,x0,high+.55f*rise,d*side,.088f,DarkWood);
                    Beam(x0,high+.49f*rise,d*side,0,high+.06f,d*side,.066f,DarkWood);
                }
                if(w>3.6f)
                {
                    int spans=Math.Max(2,(int)w/2);
                    for(int k=1;k<spans;k++)
                    {
                        float px=w*(2f*k/spans-1);
                        if(Math.Abs(px)<.91f)continue;
                        Part(px,high*.5f,d*side,.08f,high*.5f,.088f,DarkWood);
                    }
                }
            }
        }
        if(!chapel)
        {
            float chimney=w*(home?MathF.CopySign(.34f+.15f*Sample(lot.Salt,21),Sample(lot.Salt,22)):.49f);
            Part(chimney,high+rise*.7f,-d*.51f,.34f,rise*.4f+.63f,.36f,Masonry,Finish.Stone);
            Part(chimney,high+rise*1.1f+.61f,-d*.51f,.42f,.1f,.42f,DarkWood);
        }
        else
        {
            float tower=Math.Min(1.95f,w*.53f),top=ridge+4;
            Part(0,(ridge+top)/2-1,-d*.59f,tower,(top-ridge)/2+1,tower,new("CDC5AC"),Finish.Stone);
            Part(0,top,-d*.59f,tower+.2f,.19f,tower+.2f,DarkWood);
            for(int i=0;i<4;i++)
            {
                float j=i<2?-1:1,k=i%2==0?-1:1;
                var a=P(j*(tower+.32f),top,-d*.59f+k*(tower+.32f));
                var b=P((i is 0 or 3?-j:j)*(tower+.32f),top,-d*.59f+(i is 0 or 3?k:-k)*(tower+.32f));
                var tip=P(0,top+5.8f,-d*.59f);
                mesh.Face(a,b,tip,tip,roof,Finish.Slate);
                Part(j*tower*.36f,top-1.34f,-d*.59f+k*tower,.25f,.87f,.055f,Iron);
                Part(j*tower,top-1.34f,-d*.59f+k*tower*.36f,.055f,.87f,.25f,Iron);
            }
            Part(0,top+5.88f,-d*.59f,.06f,.65f,.06f,new("DEB961"));
        }
        if(!detail)return;
        if(chapel)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Part(side*1.53f,1.4f,d+.12f,.20f,1.6f,.24f,Masonry,Finish.Stone);
                Part(side*1.53f,2.83f,d+.12f,.30f,.18f,.33f,Cream,Finish.Stone);
                Beam(side*1.63f,2.98f,d+.19f,0,3.99f,d+.19f,.16f,Masonry);
                Part(side*(w-.3f),high*.41f,d+.17f,.29f,high*.43f,.35f,Masonry,Finish.Stone);
            }
        }
        float door=Math.Min(w*.49f,chapel?1.15f:home?.59f*craft.Scale+.049f*Sample(lot.Salt,23):.64f);
        float doorTop=home?Math.Clamp(2.12f+.37f*(craft.Scale-1)+craft.Error*.15f*Sample(lot.Salt,24),1.91f,2.21f):2.18f;
        bool hingeRight=home && Sample(lot.Salt,25)>0;
        int sign=hingeRight?-1:1,planks=home?Math.Clamp((int)(door*10+Sample(lot.Salt,26)),4,7):6;
        var panel=home && Sample(lot.Salt,27)>.14f?frame.Lightened(.16f):shutter;
        Part(0,doorTop*.5f,d+.064f,door+.14f,doorTop*.5f+.13f,.14f,stone?Masonry:frame,stone?Finish.Stone:Finish.Oak);
        Part(0,doorTop*.5f,d+.21f,door,doorTop*.5f,.048f,panel);
        for(int i=1;i<planks;i++)Part(door*(2f*i/planks-1),doorTop*.5f,d+.265f,.01f,doorTop*.5f,.01f,frame);
        for(int i=0;i<2;i++)Part(-sign*door*.48f,doorTop*(.21f+i*.59f),d+.28f,door*.52f,.05f,.029f,Iron);
        if(lot.Design.Active && lot.Design.Ward is 265 or 391)
        {
            Part(0,.79f,d+.28f,door,.051f,.034f,frame);
            Beam(-sign*(door-.06f),.19f,d+.295f,sign*(door-.06f),.76f,d+.295f,.045f,frame);
        }
        if(lot.Design.Stonework)
        {
            for(int side=-1;side<=1;side+=2)
            for(int row=0;row<6;row++)
                Part(side*(door+.08f),(row+.5f)*.366f,d+.16f,.093f,.177f,.095f,Masonry,Finish.Stone);
        }
        if(home && Sample(lot.Salt,28)>-.14f)
            Part(0,doorTop+.13f,d+.17f,door+.22f,.082f,.178f,stone?Masonry:Timber,stone?Finish.Stone:Finish.Oak);
        Part(sign*door*.65f,1.1f,d+.3f,.06f,.06f,.08f,new("C7A665"));
        Part(0,.075f,d+.37f,door+.16f,.095f,.28f,Masonry,Finish.Stone);
        // Glazing, raised sills and braces run along both side streets too.
        for(int level=0;level<lot.Floors;level++)
        for(int face=0;face<4;face++)
        {
            float reach=face<2?d:w;
            foreach(var opening in Windows(lot,level,face))
            {
                int i=opening.Bay;
                var window=opening.Pane;
                float u=window.Centre;
                float h=level*floor+window.SillCentre;
                void Panel(float a,float y,float half,float ht,float depth,Color ink,Finish finish=Finish.Oak)
                {
                    float edge=(face%2==0?1:-1)*(reach+depth);
                    if(face<2)Part(u+a,h+y,edge,half,ht,.038f,ink,finish);
                    else Part(edge,h+y,u+a,.038f,ht,half,ink,finish);
                }
                float hh=window.HalfHeight,hw=window.HalfWidth;
                Panel(0,0,hw+.08f,hh+.11f,.03f,frame);
                bool lit=(shop || chapel && lot.Site?.State==ServiceState.Open || lot.Door.Home && (lot.Salt+i+face+level)%3!=0);
                float light=Sample(lot.Salt,800+level*32+face*7+i);
                var pane=home?new Color("292622").Lerp(new("59737C"),.42f+.27f*light+.08f*level):Glass;
                Panel(0,0,hw,hh,.08f,pane,lit?Finish.LitPane:Finish.Plain);
                if(hw>.29f)Panel(0,0,.032f,hh,.13f,LightWood);
                if(!home || craft.Cross)Panel(0,hh*.24f,hw,.032f,.13f,LightWood);
                bool carved=lot.Design.Stonework && face==0;
                Panel(0,-hh-.1f,hw+(carved?.19f:.12f),.08f,.15f,stone||carved?Masonry:Timber,stone||carved?Finish.Stone:Finish.Oak);
                if(carved)
                {
                    Panel(0,hh+.09f,hw+.17f,.095f,.13f,Masonry,Finish.Stone);
                    for(int side=-1;side<=1;side+=2)Panel((hw+.045f)*side,0,.05f,hh,.11f,Masonry,Finish.Stone);
                }
                if(window.Shutter>0)
                {
                    for(int side=-1;side<=1;side+=2)
                    {
                        bool closed=home && !lit && side==(light<0?-1:1) && Math.Abs(light)>.46f;
                        float leaf=closed?hw*.50f:window.Shutter;
                        float at=side*(closed?leaf:hw+.095f+leaf);
                        float depth=closed?.21f:.064f;
                        Panel(at,0,leaf,hh,depth,shutter.Lightened(.18f));
                        if(face!=0)continue;
                        Panel(at,hh*.62f,leaf-.005f,.026f,depth+.049f,Iron,Finish.Plain);
                        Panel(at,-hh*.62f,leaf-.005f,.026f,depth+.049f,Iron,Finish.Plain);
                    }
                    if(face==0 && (shop && level==1 || !shop && Sample(lot.Salt,550+i+level*9)>.52f))
                        Planter(mesh,P(u,h-hh-.23f,d+.28f),x* Math.Min(1,(hw+.19f)/.57f),z,random);
                }
            }
            if(!chapel && framed && face>=2 && lot.Bays(d)%2==0 && !(face==3 && level==0 && ArtWall(lot)))
                Part((face==2?1:-1)*w,(level+.5f)*floor,0,.09f,floor*.5f,.079f,DarkWood);
        }
        if(framed)for(int i=-1;i<=1;i+=2)
        {
            Beam(w*i,high-1.07f,d+.08f,(w-.8f)*i,high,d+.08f,.08f,DarkWood);
            Beam(w*i,high-.95f,-d, w*i,high,-d+.89f,.08f,DarkWood);
        }
        Frontage(mesh,lot,p,high,rise,floor,chapel,shop);
        if(!shop && lot.Site is {Kind:Facility.Shop,State:ServiceState.Open})
        {
            // A tall or constrained shop serves through a street-level hatch.
            float a=w*.65f,half=Math.Min(.64f,w-.96f)*.83f;
            Part(a,1.52f,d+.14f,half,.53f,.055f,new("392E24"),Finish.Plain);
            Part(a,.99f,d+.21f,half+.05f,.062f,.16f,LightWood);
            Part(a,2.08f,d+.19f,half+.07f,.073f,.13f,Timber);
            for(float b=-half+.095f;b<half;b+=.18f)
                mesh.Crown(P(a+b,1.11f,d+.25f),.083f,.092f,new("BC7933"),6);
        }
        if(shop)
        {
            DressShop(mesh,lot,p);
            float span=lot.Span;
            Canopy(mesh,lot,p,kind==Facility.Shop?new("973D2C"):shutter);
            for(int i=-1;i<=1;i+=2)
            {
                Part(i*span,1.16f,d+1.26f,.048f,1.27f,.048f,Timber);
                if(span<1.55f)continue;
                Part(i*(span+.8f)*.5f,.49f,d+.68f,(span-.8f)*.5f,.49f,.41f,LightWood);
            }
        }
        if(kind is Facility.Library or Facility.Hospital or Facility.School or Facility.Tavern)
        {
            float u=w*.69f;
            Part(u,3.45f,d+.78f,.062f,.062f,.86f,DarkWood);
            Part(u,2.96f,d+1.1f,.065f,.38f,.38f,shutter);
            Part(u,2.96f,d+1.1f,.081f,.044f,.26f,Cream);
            Part(u,2.96f,d+1.1f,.081f,.26f,.044f,Cream);
        }
    }
}
