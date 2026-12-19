using System;
using Godot;
using Strata.Simulation.Millennium;
using static TownMesh;

internal partial class StreetWorld
{
    private void GardenWall(TownMesh mesh,Lot lot,bool detail)
    {
        var along=Flat(lot.Right);
        var outwards=Flat(lot.Front);
        // The coping ends on the public edge, with the wall thickness on private land.
        Vector3 At(float u,float v)=>Ground(lot.Threshold+lot.Right*u+lot.Front*v);
        float edge=lot.Garden-.14f;
        float h=1.24f+.075f*Math.Abs(lot.Salt%6);
        void Panel(Vector3 a,Vector3 b)
        {
            var axis=(b-a)*.5f;
            var across=axis.Cross(Up).Normalized();
            mesh.Box((a+b)*.5f+Up*(h*.5f-.14f),axis,Up*(h*.5f+.14f),across*.11f,Masonry,Finish.Stone);
            mesh.Box((a+b)*.5f+Up*h,axis,Up*.068f,across*.14f,LightWood,Finish.Stone);
        }
        for(int side=-1;side<=1;side+=2)
        {
            float x=(lot.Width-.11f)*side;
            var corner=At(x,edge);
            Panel(At(x,0),corner);
            Panel(corner,At(.9f*side,edge));
            var post=At(.93f*side,edge);
            mesh.Box(post+Up*(h*.5f),along*.15f,Up*(h*.5f+.24f),outwards*.14f,Masonry,Finish.Stone);
            mesh.Box(post+Up*(h+.25f),along*.176f,Up*.066f,outwards*.16f,DarkWood,Finish.Oak);
            if(!detail || lot.Width<1.85f)continue;
            var rng=new Random(lot.Salt+side);
            float patch=Local(LocalSeed,lot.At,32,12);
            for(float v=.72f;v<edge-.45f;v+=.62f)
            {
                var root=At(x-side*.55f,v);
                float growth=.5f+rng.NextSingle()*.8f;
                var leaf=new Color("36562D").Lerp(new("889F49"),.3f+.28f*patch+.4f*rng.NextSingle());
                mesh.Crown(root+Up*growth*.28f,.38f+.067f*patch,growth*.75f,leaf);
                for(int j=0;j<4;j++)
                {
                    var shoot=root+along*(.52f*rng.NextSingle()-.26f)+outwards*(.4f*rng.NextSingle()-.2f)+Up*growth*.52f;
                    mesh.Crown(shoot,.19f,.38f*growth,leaf.Lightened(.09f),5);
                    if(patch>-.11f)mesh.Crown(shoot+Up*growth*.34f,.07f,.08f,patch>.24f?Cream:new("BF726B"),5);
                }
                if(v>.75f && rng.Next(3)==0)
                    mesh.Crown(root+Up*growth,.31f,.64f,leaf.Lightened(.09f));
            }
        }
    }

    private static void RearWing(TownMesh mesh,Lot lot,Vector3 p,Color paint,Color roof,bool detail)
    {
        var x=Flat(lot.Right);var z=Flat(lot.Front);
        var wing=lot.Rear;
        float a=wing.HalfWidth,d=wing.Length;
        Vector3 At(float u,float h,float back)=>p+x*(wing.Centre+u)+Up*h-z*(lot.Depth+back);
        float high=lot.Floor-.16f,low=high-.21f*d;
        mesh.Box(At(0,-.51f,d*.5f),x*(a+.05f),Up*.89f,z*(d*.5f+.035f),Masonry,Finish.Stone);
        mesh.Box(At(0,low*.5f,d*.5f-.04f),x*a,Up*(low*.5f),z*(d*.5f+.05f),paint,Finish.Lime);
        for(int s=-1;s<=1;s+=2)
        {
            var tip=At(s*a,high,0);
            mesh.Face(At(s*a,low,0),At(s*a,low,d),tip,tip,paint,Finish.Lime);
            mesh.Beam(At(s*a,low,d),tip,.075f,Timber);
            mesh.Beam(At(s*a,-.1f,d),At(s*a,low,d),.076f,DarkWood);
        }
        mesh.Face(At(-a-.17f,high,-.04f),At(a+.17f,high,-.04f),
            At(a+.17f,low-.042f,d+.19f),At(-a-.17f,low-.042f,d+.19f),roof,Finish.Slate);
        mesh.Beam(At(-a-.17f,low-.042f,d+.19f),At(a+.17f,low-.042f,d+.19f),.08f,DarkWood);
        if(!detail)return;
        mesh.Box(At(0,1.17f,d),x*.45f,Up*.38f,z*.071f,DarkWood,Finish.Oak);
        mesh.Box(At(0,1.17f,d+.07f),x*.365f,Up*.306f,z*.03f,Glass,Finish.Plain);
        mesh.Box(At(0,1.17f,d+.11f),x*.036f,Up*.32f,z*.03f,LightWood,Finish.Oak);
    }
    private static void Canopy(TownMesh mesh,Lot lot,Vector3 p,Color dye)
    {
        var x=Flat(lot.Right);var z=Flat(lot.Front);
        float width=lot.Span;
        int strips=2*(int)(width/.82f)+1;
        float step=2*width/strips;
        Vector3 Cloth(float u,float t,float drop=0)
            =>p+x*u+z*(lot.Depth+1.29f*t)+Up*(2.85f-.57f*t-.12f*MathF.Sin(t*MathF.PI)-drop);
        mesh.Beam(Cloth(-width,1),Cloth(width,1),.045f,Timber);
        for(int i=0;i<strips;i++)
        {
            var tint=i%2==0?dye:Cream;
            float l=-width+i*step,r=l+step;
            for(int j=0;j<4;j++)
            {
                float t=j*.25f;
                mesh.Face(Cloth(r,t),Cloth(l,t),Cloth(l,t+.25f),Cloth(r,t+.25f),tint,Finish.Canvas);
            }
            // Separate scallops and a narrow contrasting hem along the hanging edge.
            for(int j=0;j<6;j++)
            {
                float a=l+j*step/6,b=l+(j+1)*step/6;
                float ha=.13f+.11f*MathF.Sin(j*MathF.PI/6),hb=.13f+.11f*MathF.Sin((j+1)*MathF.PI/6);
                mesh.Face(Cloth(b,1),Cloth(a,1),Cloth(a,1,ha),Cloth(b,1,hb),tint.Darkened(.13f),Finish.Canvas);
                mesh.Face(Cloth(b,1,hb),Cloth(a,1,ha),Cloth(a,1,ha+.026f),Cloth(b,1,hb+.026f),new("CA974F"));
            }
        }
    }

    private void Planter(TownMesh mesh,Vector3 p,Vector3 x,Vector3 z,Random rng)
    {
        float garden=Local(LocalSeed,new(p.X,p.Z),33,18);
        var flower=garden<-.24f?new Color("AB75A3"):garden>.17f?Cream:new Color("B82F32");
        mesh.Box(p,x*.55f,Up*.105f,z*.155f,Timber,Finish.Oak);
        mesh.Box(p+Up*.084f,x*.572f,Up*.029f,z*.17f,LightWood,Finish.Oak);
        if(observed is {Snow:>1} or {Mean:<4} or {Season:"Winter"})
        {
            mesh.Box(p+Up*.137f,x*.54f,Up*.027f,z*.15f,
                observed.Snow>1?new Color("E3EDF3"):new Color("614833"));
            return;
        }
        for(int i=0;i<11;i++)
        {
            var leaf=p+x*(i*.092f-.46f)+Up*(.14f+rng.NextSingle()*.104f)+z*(rng.NextSingle()*.18f);
            mesh.Crown(leaf,.11f,.11f,new Color("365331").Lerp(new("93A13A"),rng.NextSingle()),4);
            if(rng.Next(4)!=1)mesh.Crown(leaf+Up*.09f+z*.038f,.063f,.062f,i%3==0?flower.Lightened(.33f):flower,5);
            if(i%4==0)mesh.Crown(leaf+z*.11f-Up*.132f,.068f,.16f,new("638037"),4);
        }
    }

    private void Frontage(TownMesh mesh,Lot lot,Vector3 p,float high,float rise,float floor,bool hall,bool shop)
    {
        var x=Flat(lot.Right);var z=Flat(lot.Front);
        var w=lot.Width;
        var vertical=lot.Vertical;
        Vector3 At(float u,float h,float depth)=>p+x*u+vertical*h+z*(lot.Depth+depth);
        void Block(float u,float h,float depth,float a,float b,float c,Color color,Finish mat=Finish.Oak)
            =>mesh.Box(At(u,h,depth),x*a,vertical*b,z*c,color,mat);
        if(HasLantern(lot))
        {
            float a=LampSide(lot);
            Block(a,2.35f,.24f,.032f,.032f,.255f,Iron,Finish.Plain);
            Block(a,2.17f,.44f,.018f,.18f,.018f,Iron,Finish.Plain);
            Block(a,1.94f,.44f,.092f,.147f,.092f,new("FFC460"),Finish.LitPane);
            for(int s=-1;s<=1;s+=2)
            {
                Block(a,1.94f+s*.163f,.44f,.134f,.026f,.134f,Iron,Finish.Plain);
                Block(a+s*.092f,1.94f,.543f,.014f,.15f,.014f,Iron,Finish.Plain);
            }
        }
        if(hall)
        {
            // A tracery wheel is set in the gable, scaled to the width of the hall.
            float r=Math.Min(w*.36f,rise*.33f);
            var centre=At(0,high+rise*.42f,.21f);
            Vector3 Ray(int i)=>x*MathF.Cos(i*MathF.Tau/32)+Up*MathF.Sin(i*MathF.Tau/32);
            for(int i=0;i<32;i++)
            {
                var a=Ray(i);var b=Ray(i+1);
                mesh.Face(centre,centre+a*r,centre+b*r,centre+b*r,
                    (i/4)%2==0?new("285770"):new("76413C"),HasLantern(lot)?Finish.LitPane:Finish.Plain);
                mesh.Beam(centre+a*r,centre+b*r,r*.074f,Masonry,Finish.Stone);
                mesh.Beam(centre+z*.051f+a*r*.32f,centre+z*.051f+b*r*.32f,r*.028f,Masonry,Finish.Stone);
                if(i%4==0)mesh.Beam(centre+z*.04f+a*r*.32f,centre+z*.04f+a*r,r*.031f,Masonry,Finish.Stone);
                var mid=Ray(i/4*4+2)*r*.625f;
                var start=centre+mid+z*.04f;
                var v=Ray(i*4)*r*.237f;
                var next=Ray(i*4+4)*r*.237f;
                mesh.Beam(start+v,start+next,r*.018f,Iron,Finish.Plain);
                mesh.Beam(start-v,start-next,r*.018f,Iron,Finish.Plain);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float u=s*Math.Min(w*.4f,2.7f);
                Block(u,5.02f,.24f,.5f,.042f,.06f,LightWood);
                Block(u,3.91f,.24f,.393f,1.08f,.031f,new("264F5D"),Finish.Canvas);
                if(plan.History.Society?.Faith is Worship.Assemblies or Worship.HighSee)
                {
                    Block(u,4.22f,.28f,.21f,.028f,.015f,Cream,Finish.Plain);
                    Block(u,4.22f,.28f,.028f,.39f,.015f,Cream,Finish.Plain);
                }
                else mesh.Box(At(u,4.22f,.28f),(x+Up)*.145f,(Up-x)*.145f,z*.02f,Cream);
                Block(u,3.01f,.28f,.393f,.055f,.015f,new("D4A452"),Finish.Plain);
                Block(u,5.02f,.12f,.04f,.06f,.13f,Timber);
            }
            return;
        }
        // Join the exposed joists to the wall plate, with braces between window bays.
        int bays=lot.Bays(w);
        bool framed=!lot.Door.Home || lot.Style.Framed;
        for(int level=1;level<=lot.Floors;level++)
        {
            float h=floor*level;
            if(!framed && level<lot.Floors)continue;
            Block(0,h+.105f,.14f,w+.13f,.043f,.074f,Timber);
            for(int i=0;i<=bays;i++)
            {
                float a=w*(2f*i/bays-1);
                Block(a,h-.132f,.166f,.096f,.097f,.186f,Timber);
                if(i==0 || i==bays)
                    mesh.Beam(At(a,h-.63f,.08f),At(a,h-.13f,.295f),.071f,DarkWood);
                else if(level<lot.Floors)
                    Block(a,h+floor*.5f,.073f,.063f,floor*.47f,.053f,DarkWood);
                if(i==bays || level==lot.Floors || w<2.1f)continue;
                float b=a+2*w/bays;
                mesh.Beam(At(a,h+.17f,.061f),At(b,h+.88f,.061f),.052f,Timber);
                if(shop || (lot.Door.Home?lot.Style.Cross:lot.Salt%2==0))
                    mesh.Beam(At(a,h+.88f,.061f),At(b,h+.17f,.061f),.052f,Timber);
            }
        }
        if(w<2.1f)return;
        if(framed && !lot.Hip && !lot.Design.Active)
        {
            Block(0,high+rise*.35f,.068f,w*.60f,.08f,.069f,Timber);
            for(int i=-1;i<=1;i+=2)
                mesh.Beam(At(i*w*.57f,high+rise*.36f,.09f),At(i*w*.94f,high+.06f,.09f),.065f,DarkWood);
        }
        if(lot.Door.Home && lot.Salt%3==0 && w>2.75f)
        {
            float a=w-.45f;
            mesh.Beam(At(-a,2.52f,.11f),At(-a,2.52f,.88f),.037f,Timber);
            mesh.Beam(At(a,2.52f,.11f),At(a,2.52f,.88f),.037f,Timber);
            mesh.Beam(At(-a,2.52f,.88f),At(0,2.33f,.88f),.012f,Iron,Finish.Plain);
            mesh.Beam(At(0,2.33f,.88f),At(a,2.52f,.88f),.012f,Iron,Finish.Plain);
            for(int j=0;j<5;j++)
            {
                float u=-a+.5f+j*.56f;
                if(Math.Abs(u)<1 || u>a-.3f)continue;
                float h=2.33f+.19f*Math.Abs(u)/a;
                mesh.Face(At(u+.22f,h,.88f),At(u-.22f,h,.88f),At(u-.24f,h-.73f,.94f),At(u+.21f,h-.66f,1.06f),
                    j%2==0?Cream:Wool[j],Finish.Canvas);
            }
        }
    }
}
