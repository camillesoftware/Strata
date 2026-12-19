using Godot;
using System;
using Strata.Simulation.Millennium;
using static TownMesh;

internal partial class StreetWorld
{
    // A single river skiff by the public landing. Keep the hull off both
    // banks and out of the surveyed bridge corridor even on narrow rivers.
    private void RiverMooring(TownMesh mesh)
    {
        float Mid(float x)=>valley.River(x/ScaleMetres)*ScaleMetres;
        float side=Math.Sign(river.Y-Mid(river.X));
        if(side==0)return;
        float x=river.X+(bridges.Count==0?3:bridges[0].Width*.5f+5);
        float Shore(float u)=>Mid(u)+side*valley.HalfWidth(u/ScaleMetres)*ScaleMetres;
        var bank=new Vector2(x,Shore(x));
        var along=new Vector2(2,Shore(x+1)-Shore(x-1)).Normalized();
        var across=along.Orthogonal()*side;
        var centre=bank+across*3.85f;
        foreach(int end in new[]{-1,0,1})
        {
            var q=centre+along*end*2.5f;
            if(Bank(q)>-1.25f || bridges.Exists(b=>b.Nearest(q).DistanceTo(q)<b.Width*.5f+1.3f))return;
        }
        Vector3 P(float u,float h,float v)=>Flat(centre+along*u+across*v)+Up*h;
        Vector3 Edge(float t,int s,float course)
        {
            float v=s*(.76f-.59f*t*t)*(.67f+course*.33f);
            return P(t*(2.26f+.22f*course),-.11f+.56f*course+.20f*t*t,v);
        }
        for(int s=-1;s<=1;s+=2)
        {
            for(int j=-6;j<6;j++)
            {
                float a=j/6f,b=(j+1)/6f;
                for(int row=0;row<3;row++)
                {
                    float low=row/3f,high=(row+1)/3f;
                    mesh.Face(Edge(a,s,low),Edge(b,s,low),Edge(b,s,high),Edge(a,s,high),
                        row==2?new("994739"):Timber,Finish.Oak);
                }
                mesh.Beam(Edge(a,s,1),Edge(b,s,1),.043f,LightWood);
            }
            mesh.Face(Edge(s,-1,0),Edge(s,1,0),Edge(s,1,1),Edge(s,-1,1),Timber,Finish.Oak);
        }
        for(int j=-1;j<=1;j++)
            mesh.Box(P(j*1.15f,.34f,0),Flat(along)*.155f,Up*.042f,Flat(across)*(.72f-.14f*Math.Abs(j)),LightWood,Finish.Oak);
        mesh.Box(P(0,.11f,0),Flat(along)*1.94f,Up*.035f,Flat(across)*.39f,DarkWood,Finish.Oak);
        mesh.Beam(P(-1.69f,.41f,-.32f),P(1.55f,.41f,.25f),.032f,Timber);
        var stake=Flat(bank-across*.32f-along*2.33f);
        mesh.Beam(stake-Up,stake+Up*.96f,.097f,Timber);
        mesh.Beam(stake+Up*.78f,Edge(-1,-1,1),.019f,Cream,Finish.Plain);
    }
    private static void Cask(TownMesh mesh,Vector3 p,float scale)
    {
        void Ring(float from,float to,float r0,float r1,Color wood)
        {
            Vector3 Edge(int i,float height,float r)=>p+(Flat(Vector2.FromAngle(i*MathF.Tau/12))*r+Up*height)*scale;
            for(int i=0;i<12;i++)
            {
                var a=Edge(i,from,r0);var b=Edge(i+1,from,r0);var c=Edge(i+1,to,r1);var d=Edge(i,to,r1);
                mesh.Face(b,a,d,c,i%3==0?wood.Darkened(.1f):wood,Finish.Oak);
                if(to==1)mesh.Face(c,d,p+Up*scale,p+Up*scale,LightWood,Finish.Oak);
            }
        }
        Ring(-.05f,.5f,.314f,.37f,LightWood);Ring(.5f,1,.37f,.314f,LightWood);
        Ring(.1f,.17f,.34f,.35f,Iron);Ring(.8f,.87f,.35f,.34f,Iron);
        Ring(.45f,.53f,.38f,.38f,Iron);
    }
    private void DressShop(TownMesh mesh,Lot lot,Vector3 basePoint)
    {
        var x=Flat(lot.Right);var z=Flat(lot.Front);
        float span=lot.Span;
        Vector3 At(float u,float h,float v)=>basePoint+x*u+Up*h+z*(lot.Depth+v);
        if(span<1.6f)return;
        var random=new Random(lot.Salt);
        Cask(mesh,At(span-.38f,0,1.62f),.98f);
        if(span>2.6f)Cask(mesh,At(span-1.13f,0,1.67f),.81f);
        for(int s=-1;s<=1;s+=2)
        {
            float length=(span-.8f)*.5f;
            for(int j=0;j<4;j++)
            {
                float h=.14f+j*.224f;
                mesh.Box(At(s*(length+.8f),h,1.1f),x*length,Up*.1f,z*.034f,j%2==0?Timber:LightWood,Finish.Oak);
            }
            for(int i=0;i<3;i++)
                mesh.Box(At(s*(.855f+(length-.05f)*i),.5f,1.15f),x*.047f,Up*.49f,z*.038f,DarkWood);
            if(lot.Site?.Kind!=Facility.Shop)
            {
                Cask(mesh,At(s*1.25f,.98f,.68f),.47f);
                continue;
            }
            int crates=Math.Clamp((int)(length*2),1,5);
            float size=length*2/crates;
            for(int j=0;j<crates;j++)
            {
                float u=s*(.8f+(j+.5f)*size);
                for(int side=-1;side<=1;side+=2)
                {
                    mesh.Box(At(u,1.047f,.69f+side*.34f),x*(size*.49f),Up*.076f,z*.023f,LightWood,Finish.Oak);
                    mesh.Box(At(u+side*size*.47f,1.045f,.69f),x*.019f,Up*.084f,z*.34f,Timber,Finish.Oak);
                }
                var produce=((j+(s>0?1:0))%4) switch
                {
                    0=>new Color("AA3521"),1=>new("D38A24"),2=>new("7B9732"),_=>new("72353C")
                };
                for(int row=0;row<3;row++)
                for(float a=.138f;a<size-.094f;a+=.185f)
                {
                    float h=1.077f+random.NextSingle()*.05f+(row==1?.086f:0);
                    var pos=At(u+a-size*.5f,h,.49f+row*.2f+random.NextSingle()*.045f);
                    mesh.Crown(pos,.10f,.094f,produce.Lightened(random.NextSingle()*.16f),6);
                    if(row==1)mesh.Crown(pos+Up*.084f,.027f,.046f,new("567438"),4);
                }
            }
        }
        // Hanging guild sign in the space between the awning and the upper floor.
        float board=-span;
        if(lot.Floors==1)mesh.Beam(At(board,2.4f,.05f),At(board,4.55f,.05f),.069f,DarkWood);
        mesh.Beam(At(board,4,0),At(board,4,1.6f),.056f,Timber);
        mesh.Beam(At(board,4.48f,0),At(board,4,1.2f),.04f,Timber);
        foreach(float v in new[]{.72f,1.39f})mesh.Beam(At(board,4,v),At(board,3.6f,v),.018f,Iron);
        mesh.Box(At(board,3.45f,1.04f),x*.072f,Up*.44f,z*.52f,DarkWood,Finish.Oak);
        mesh.Box(At(board,3.45f,1.04f),x*.08f,Up*.37f,z*.46f,new("244F4B"));
        Color gold=new("F2BE58");
        mesh.Box(At(board,3.45f,1.04f),x*.087f,Up*.27f,z*.016f,gold);
        for(int i=0;i<3;i++)
        for(int s=-1;s<=1;s+=2)
            mesh.Box(At(board,3.36f+.109f*i,1.04f+.091f*s),x*.09f,(Up+z*s)*.069f,(z-Up*s)*.032f,gold);
    }
}
