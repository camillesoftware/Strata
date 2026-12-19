using System;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;
using static TownMesh;

internal partial class StreetWorld
{
    private void Furnish()
    {
        var lot=inside!.Value;
        float w=layout.Width*.5f,d=layout.Depth,h=layout.Floor;
        var x=Flat(lot.Right);var z=-Flat(lot.Front);
        var mesh=new TownMesh();
        Vector3 P(float a,float y,float b)=>IndoorPoint(a,y,b);
        void Box(float a,float y,float b,float hw,float hh,float hd,Color tint,Finish mat=Finish.Oak)
        {
            if(hw>.001f && hh>.001f && hd>.001f)mesh.Box(P(a,y,b),x*hw,Up*hh,z*hd,tint,mat);
        }
        var fabric=occupants?.Fabric??BuildingFabric.Stone;
        var wall=fabric switch {BuildingFabric.Boards=>Finish.Oak,BuildingFabric.Stone=>Finish.Stone,_=>Finish.Lime};
        var tint=lot.Door.Home?lot.Style.Paint.Lightened(.13f):Masonry;
        var rug=lot.Door.Home?lot.Style.Trim:new Color("883D31");
        var joinery=lot.Door.Home?lot.Style.Wood:DarkWood;
        var border=rug.Lerp(Cream,.67f);
        bool fine=occupants is {Means:>=53};
        var accents=Wool[(int)((uint)lot.Salt%Wool.Length)];
        float door=Math.Min(.59f,w*.49f);
        for(int level=0;level<layout.Rooms.Length;level++)
        {
            float y=level*h;
            var room=layout.Rooms[level];
            void Slab(float left,float right,float a,float b)
            {
                if(right<=left || b<=a)return;
                bool stone=level==0 && wall==Finish.Stone;
                Box((left+right)/2,y-.085f,(a+b)/2,(right-left)/2,.085f,(b-a)/2,
                    stone?Masonry:joinery,stone?Finish.Stone:Finish.Oak);
                if(stone)return;
                int count=(int)Math.Ceiling((right-left)/(fine?.24f:.31f));
                float board=(right-left)/count;
                for(int i=0;i<count;i++)
                {
                    float centre=left+(i+.5f)*board;
                    var wood=Timber.Lerp(joinery,.18f+.11f*Sample(lot.Salt,1450+i+level*51));
                    Box(centre,y+.002f,(a+b)*.5f,board*.5f-.004f,.002f,(b-a)*.5f,wood);
                }
            }
            if(level==0)Slab(-w,w,0,d);
            else
            {
                var hole=layout.Stairs[level-1];
                Slab(-w,w,0,hole.Start);Slab(-w,w,hole.End,d);
                Slab(-w,hole.X-hole.Half,hole.Start,hole.End);
                Slab(hole.X+hole.Half,w,hole.Start,hole.End);
            }
            if(level==0)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    Box(side*(door+.044f),1.11f,.02f,.055f,1.11f,.095f,DarkWood);
                }
                Box(0,2.16f,.02f,door+.14f,.08f,.094f,DarkWood);
                Box(door+.04f,1.03f,-.6f,.055f,1.04f,door,DarkWood);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Box(s*(w-.02f),y+h-.14f,d/2,.09f,.12f,d/2,DarkWood);
            }
            float left=-w,right=w;
            foreach(var s in layout.Stairs)
                if(s.Serves(level))
                {
                    if(s.X<0)left=-s.Inner+.06f;
                    else right=s.Inner-.06f;
                }
            for(int j=0;j<=room.Posts;j++)
            {
                float b=.08f+(d-.16f)*j/room.Posts;
                for(int side=-1;side<=1;side+=2)
                    Box(side*(w-.034f),y+h/2,b,.066f,h/2,.067f,DarkWood);
                Box((left+right)/2,y+h-.195f,b,(right-left)/2,.083f,.087f,DarkWood);
            }
            if(room.Partition>0)
            {
                float at=room.Partition;
                Box((left-.62f)/2,y+h/2,at,(-left-.62f)/2,h/2,.061f,tint,Finish.Lime);
                Box((right+.62f)/2,y+h/2,at,(right-.62f)/2,h/2,.061f,tint,Finish.Lime);
                Box((right+left)/2,y+h-.24f,at,(right-left)*.5f,.12f,.094f,DarkWood);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(s*.61f,y+h*.5f,at,.068f,h*.5f,.09f,Timber);
                    float extent=s<0?-left:right;
                    if(extent<.98f)continue;
                    float centre=(extent+.66f)*.5f;
                    Box(s*centre,y+.31f,at,(extent-.66f)*.5f,.31f,.076f,joinery);
                    Box(s*centre,y+.64f,at,(extent-.66f)*.5f,.035f,.102f,Timber);
                    if(lot.Door.Home && extent>1.65f)
                    {
                        // Tools and household cloth hang on the partition,
                        // above the skirting and out of the central opening.
                        Box(s*centre,y+1.82f,at-.10f,.41f,.045f,.042f,joinery);
                        for(int hook=-1;hook<=1;hook++)
                            Box(s*centre+hook*.28f,y+1.82f,at-.175f,.023f,.023f,.049f,Timber);
                        Box(s*centre,y+1.38f,at-.156f,.265f,.418f,.015f,accents,Finish.Canvas);
                        for(int j=0;j<6;j++)
                            Box(s*centre+(j-2.5f)*.089f,y+1.36f,at-.175f,.022f,.44f,.012f,
                                accents.Lightened(.1f),Finish.Canvas);
                        for(int j=0;j<2;j++)Box(s*centre,y+1.01f+.062f*j,at-.19f,.27f,.014f,.009f,border,Finish.Canvas);
                    }
                    for(int j=-1;j<=1;j+=2)
                        mesh.Beam(P(s*.65f,y+h-.53f,at+j*.087f),P(s*Math.Min(extent,1.19f),y+h-.18f,at+j*.087f),.048f,joinery);
                }
            }
            for(int face=0;face<4;face++)
            {
                int side=face%2==0?1:-1;
                float cursor=face<2?-w-.12f:0;
                void Fill(float from,float to,float low,float high)
                {
                    float mid=(from+to)*.5f,half=(to-from)*.5f;
                    float centre=y+(low+high)*.5f,rise=(high-low)*.5f;
                    if(face<2)Box(mid,centre,face==0?-.06f:d+.06f,half,rise,.06f,tint,wall);
                    else Box(side*(w+.06f),centre,mid,.06f,rise,half,tint,wall);
                }
                // The number of openings on either side of the door can differ.
                bool needsDoor=face==0 && level==0;
                void DoorGap()
                {
                    Fill(cursor,-door,0,h);Fill(-door,door,2.15f,h);cursor=door;
                    needsDoor=false;
                }
                foreach(var opening in Windows(lot,level,face))
                {
                    var glass=opening.Pane;
                    float u=opening.Along,hw=opening.Half,hh=glass.HalfHeight;
                    if(needsDoor && u>0)DoorGap();
                    Fill(cursor,u-hw,0,h);
                    Fill(u-hw,u+hw,0,glass.SillCentre-hh);
                    Fill(u-hw,u+hw,glass.SillCentre+hh,h);
                    cursor=u+hw;
                    void Panel(float dy,float offset,float a,float b,Color ink,Finish mat)
                    {
                        if(face<2)Box(u,y+glass.SillCentre+dy,face==0?offset:d-offset,a,b,.025f,ink,mat);
                        else Box(side*(w-offset),y+glass.SillCentre+dy,u,.025f,b,a,ink,mat);
                    }
                    foreach(int j in new[]{-1,1})
                    {
                        float edge=u+j*(hw+.023f);
                        if(face<2)Box(edge,y+glass.SillCentre,face==0?0:d,.053f,hh+.07f,.062f,DarkWood);
                        else Box(side*w,y+glass.SillCentre,edge,.062f,hh+.07f,.053f,DarkWood);
                    }
                    Panel(hh+.03f,.03f,hw+.08f,.06f,DarkWood,Finish.Oak);
                    Panel(0,.022f,.024f,hh,Timber,Finish.Oak);
                    Panel(.13f,.022f,hw,.025f,Timber,Finish.Oak);
                    Panel(-hh-.068f,.08f,hw+.13f,.055f,Timber,Finish.Oak);
                    if(lot.Door.Home && face<2 && level>0 && fine)
                    {
                        Panel(hh+.16f,.11f,hw+.15f,.021f,joinery,Finish.Oak);
                        for(int j=-1;j<=1;j+=2)
                        {
                            float edge=u+j*hw;
                            Box(edge,y+glass.SillCentre,face==0?.115f:d-.115f,.073f,hh+.14f,.04f,rug,Finish.Canvas);
                            Box(edge,y+glass.SillCentre-.15f,face==0?.115f:d-.115f,.083f,.028f,.051f,border,Finish.Canvas);
                        }
                    }
                }
                if(needsDoor)DoorGap();
                Fill(cursor,face<2?w+.12f:d,0,h);
            }
            float offset=room.Partition>0?room.Partition*.5f:d*.5f;
            float runner=Math.Min(1.15f,offset-.28f);
            Box(0,y+.008f,offset,.43f,.007f,runner,rug,Finish.Canvas);
            for(int side=-1;side<=1;side+=2)
            {
                Box(.36f*side,y+.018f,offset,.019f,.006f,runner-.035f,Cream,Finish.Canvas);
                Box(0,y+.018f,offset+side*(runner-.11f),.36f,.006f,.02f,Cream,Finish.Canvas);
                for(int j=-7;j<=7;j++)
                    Box(j*.053f,y+.012f,offset+side*(runner+.033f),.012f,.004f,.05f,border,Finish.Canvas);
                for(int j=-1;j<=1;j++)
                {
                    float centre=offset+j*runner*.53f;
                    for(int k=-1;k<=1;k+=2)
                        mesh.Beam(P(side*.18f,y+.021f,centre),P(0,y+.021f,centre+k*.17f),.014f,border,Finish.Canvas);
                    Box(0,y+.02f,centre,.048f,.005f,.048f,accents,Finish.Canvas);
                }
            }
            // The light and suspension share a mount. Keep both clear of the stair void.
            float lampZ=d*.34f;
            Box(0,y+h-.29f,lampZ,.014f,.23f,.014f,Iron,Finish.Plain);
            Box(0,y+h-.49f,lampZ,.11f,.118f,.11f,new("FFE5A7"),Finish.LitPane);
            foreach(int n in new[]{-1,1})Box(0,y+h-.49f+n*.12f,lampZ,.143f,.02f,.143f,Iron,Finish.Plain);
            var glow=new OmniLight3D{OmniRange=Math.Min(7,d+1),LightColor=new("FFDAA0"),LightEnergy=1.02f,
                Position=P(0,y+h-.67f,lampZ)};
            rooms.AddChild(glow);
            if(lot.Door.Home && room.Partition>0)
            {
                float back=(room.Partition+d)*.5f;
                rooms.AddChild(new OmniLight3D{OmniRange=4.2f,LightColor=new("FFD6A5"),
                    LightEnergy=.58f,Position=P(0,y+h-.47f,back)});
                if(fine || level>0)
                {
                    float run=Math.Min(.94f,(d-room.Partition)*.35f);
                    Box(0,y+.011f,back,.44f,.006f,run,accents,Finish.Canvas);
                    for(int j=-1;j<=1;j+=2)
                    for(int k=1;k<=3;k++)
                        Box(0,y+.021f,back+j*(run-k*.081f),.438f,.004f,.018f,k==2?rug:border,Finish.Canvas);
                }
            }
        }
        Box(0,h*layout.Rooms.Length+.01f,d/2,w+.16f,.11f,d/2+.14f,Timber);
        foreach(var s in layout.Stairs)
        {
            float tread=(s.End-s.Start)/s.Steps,rise=h/s.Steps;
            float edge=MathF.CopySign(s.Inner,s.X);
            float bottom=s.Level*h,upper=bottom+h;
            var rail=lot.Door.Home?lot.Style.Wood:DarkWood;
            for(int i=0;i<s.Steps;i++)
            {
                float y=s.Level*h+rise*i,b=s.Start+tread*(i+.5f);
                Box(s.X,y+rise*.5f,b,s.Half,rise*.5f,tread*.5f,rail);
                Box(s.X,y+rise-.022f,b,s.Half,.024f,tread*.52f,Timber);
                Box(s.X,y+rise-.023f,b-tread*.5f,s.Half,.026f,.024f,LightWood);
                if(i%2==0)Box(edge,y+rise+.394f,b,.029f,.42f,.029f,rail);
            }
            mesh.Beam(P(edge,bottom+.90f,s.Start),P(edge,upper+.90f,s.End),.049f,Timber);
            mesh.Beam(P(edge,bottom,s.Start),P(edge,upper,s.End),.09f,rail);
            mesh.Beam(P(s.X,bottom-.12f,s.Start),P(s.X,upper-.12f,s.End),.11f,rail);
            // Protect the open upper floor along the well and across its low
            // end. The high end stays fully open for entering from above.
            float middle=(s.Start+s.End)*.5f;
            Box(edge,upper+.90f,middle,.054f,.051f,(s.End-s.Start)*.5f,Timber);
            Box(s.X,upper+.90f,s.Start,s.Half,.051f,.054f,Timber);
            Box(edge,upper-.085f,middle,.063f,.096f,(s.End-s.Start)*.5f,rail);
            int rails=(int)Math.Ceiling((s.End-s.Start)/.28f);
            for(int i=1;i<rails;i++)Box(edge,upper+.44f,Mathf.Lerp(s.Start,s.End,i/(float)rails),.022f,.43f,.022f,rail);
            for(int i=-2;i<3;i++)Box(s.X+s.Half*i/3,upper+.44f,s.Start,.023f,.43f,.023f,rail);
            foreach(var post in new[]{(bottom,s.Start),(upper,s.End),(upper,s.Start)})
            {
                Box(edge,post.Item1+.47f,post.Item2,.065f,.5f,.065f,rail);
                Box(edge,post.Item1+.99f,post.Item2,.087f,.038f,.087f,Timber);
            }
        }
        foreach(var item in inventory==null?layout.Contents:inventory.Items.Values.Select(b=>b.Position))
        {
            float a=item.X,b=item.Z,y=item.Level*h+item.Elevation,u=item.HalfX,v=item.HalfZ;
            bool swap=item.Turns%2!=0;
            if(swap)(u,v)=(v,u);
            int s=Math.Sign(a);
            (float X,float Z) Turn(float dx,float dz)=>item.Turns switch {
                1=>(-dz,dx),2=>(-dx,-dz),3=>(dz,-dx),_=>(dx,dz)};
            void Part(float dx,float dy,float dz,float l,float height,float r,Color ink,Finish mat=Finish.Oak)
            {
                var offset=Turn(dx*s,dz);
                Box(a+offset.X,y+dy,b+offset.Z,swap?r:l,height,swap?l:r,ink,mat);
            }
            void Top(float height)
            {
                Part(0,height,0,u,.05f,v,Timber);
                for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                    Part(i*(u-.063f),height/2,j*(v-.06f),.045f,height/2,.045f,DarkWood);
            }
            void Pot(float dx,float dy,float dz,float radius,Color clay,bool jug)
            {
                var origin=P(a+dx*s,y+dy,b+dz);
                var profile=jug?new (float R,float H)[]{(.52f,0),(1,.69f),(.85f,1.32f),(.38f,1.72f),(.44f,2.06f),(.34f,2.06f),(.32f,1.81f)}:
                    [(.49f,0),(1,.56f),(1,.69f),(.89f,.69f),(.46f,.12f),(0,.12f)];
                for(int j=0;j<12;j++)
                {
                    Vector3 Ring(int i,int k)
                    {
                        float t=k*MathF.Tau/12;
                        return origin+radius*(Up*profile[i].H+(x*MathF.Cos(t)+z*MathF.Sin(t))*profile[i].R);
                    }
                    for(int k=1;k<profile.Length;k++)
                        mesh.Face(Ring(k-1,j),Ring(k-1,j+1),Ring(k,j+1),Ring(k,j),
                            k==profile.Length-2?clay.Lightened(.19f):clay,Finish.Plain);
                }
                if(!jug)return;
                var axis=Turn(0,1);
                var grip=origin+(x*axis.X+z*axis.Z)*radius*1.27f+Up*radius*1.22f;
                mesh.Beam(origin+Up*radius*1.75f,grip,radius*.115f,clay,Finish.Plain);
                mesh.Beam(grip,origin+Up*radius*.45f,radius*.115f,clay,Finish.Plain);
            }
            switch(item.Kind)
            {
                case Fitting.Jug:case Fitting.Cup:
                    Pot(0,0,0,u*.94f,item.Kind==Fitting.Cup?rug:new("A66242"),true);break;
                case Fitting.Bowl:
                    Pot(0,0,0,u,Cream,false);
                    if(u>.14f)for(int j=-1;j<=1;j++)mesh.Crown(P(a+j*.07f,y+.07f,b+.03f*(j%2)),.059f,.067f,
                        new(j==0?"94A648":"BD512E"),8);
                    break;
                case Fitting.Loaf:
                    Part(0,.018f,0,u,.018f,v,LightWood);
                    mesh.Crown(P(a,y+.07f,b),.132f,.105f,new("CB8646"),10);break;
                case Fitting.Candle:
                    Part(0,.012f,0,.068f,.012f,.068f,Iron,Finish.Plain);
                    Part(0,.112f,0,.032f,.09f,.032f,Cream,Finish.Plain);
                    Part(0,.209f,0,.004f,.009f,.004f,DarkWood);break;
                case Fitting.Book:
                    Part(0,.036f,0,u-.006f,.024f,v-.009f,Cream,Finish.Canvas);
                    for(int i=0;i<2;i++)Part(0,.006f+i*.06f,0,u,.006f,v,rug,Finish.Canvas);
                    Part(-u+.006f,.036f,0,.006f,.036f,v,rug,Finish.Canvas);
                    Part(0,.074f,0,.042f,.002f,.025f,new("CFB36B"),Finish.Plain);break;
                case Fitting.Hammer:
                    Part(0,.031f,0,.02f,.019f,.215f,LightWood);
                    Part(0,.036f,.16f,.104f,.036f,.038f,Iron,Finish.Plain);break;
                case Fitting.Bed:
                    Top(.32f);
                    // The mat is flat and stays on the room side of the bed.
                    float mat=Math.Min(.42f,(Math.Abs(a)-u-.38f)*.5f);
                    if(mat>.13f && item.Turns==0)
                    {
                        Part(-u-mat,.012f,0,mat,.006f,v*.92f,accents,Finish.Canvas);
                        for(int j=-1;j<=1;j+=2)
                        {
                            Part(-u-mat+j*mat*.83f,.021f,0,.012f,.005f,v*.90f,border,Finish.Canvas);
                            for(int k=0;k<3;k++)Part(-u-mat,.021f,j*(v*.83f-k*.064f),mat*.82f,.005f,.015f,
                                k==1?rug:border,Finish.Canvas);
                        }
                    }
                    Part(0,.455f,0,u,.102f,v,Cream,Finish.Canvas);
                    Part(0,.545f,-v*.25f,u+.01f,.066f,v*.69f,rug,Finish.Canvas);
                    Part(0,.589f,v*.71f,u*.83f,.092f,.18f,new("EFD7B3"),Finish.Canvas);
                    Part(0,.41f,v-.035f,u,.41f,.04f,DarkWood);
                    for(int j=-1;j<=1;j+=2)
                    {
                        Part(j*(u-.044f),.48f,v-.035f,.048f,.48f,.045f,joinery);
                        Part(j*(u-.044f),.96f,v-.035f,.055f,.043f,.056f,Timber);
                    }
                    for(int j=-1;j<=1;j++)Part(0,.614f,-v*.68f+j*.073f,u,.006f,j==0?.021f:.009f,border,Finish.Canvas);
                    Part(-u,.43f,-v*.25f,.026f,.18f,v*.69f,rug,Finish.Canvas);
                    for(int j=0;j<3;j++)Part(-u,.39f,-v*.68f+j*.073f,.03f,.142f,j==0?.02f:.009f,border,Finish.Canvas);
                    Part(-u,.29f,-v*.25f,.03f,.012f,v*.69f,border,Finish.Canvas);
                    Part(0,.841f,v-.035f,u,.039f,.052f,Timber);
                    Part(0,.62f,v-.082f,u*.86f,.052f,.023f,joinery);
                    break;
                case Fitting.Oven:case Fitting.Hearth:
                    Part(0,.085f,0,u,.085f,v,Masonry,Finish.Stone);
                    Part(.09f,.59f,0,u-.09f,.44f,v-.03f,new("463E32"),Finish.Stone);
                    for(int j=-1;j<=1;j+=2)Part(0,.56f,j*(v-.08f),u,.48f,.08f,Masonry,Finish.Stone);
                    Part(0,1.05f,0,u,.13f,v,Masonry,Finish.Stone);
                    Part(0,1.21f,0,u,.045f,v,joinery);
                    if(inventory==null)
                    {
                        Pot(-u*.57f,1.255f,-v*.56f,.093f,new("9C5336"),true);
                        Pot(-u*.57f,1.255f,v*.56f,.113f,rug,false);
                    }
                    Part(u*.4f,(h+1.1f)/2,0,u*.6f,(h-1.1f)/2,.24f,Masonry,Finish.Stone);
                    for(int j=-1;j<=1;j++)
                    {
                        Part(-u+.081f,.20f,j*.11f,.092f,.034f,.05f,new("37241B"));
                        Part(-u+.023f,.261f,j*.115f,.027f,.037f,.038f,new("FC8B30"),Finish.LitPane);
                        mesh.Crown(P(a-s*(u-.08f),y+.28f,b+j*.15f),.092f,j==0?.35f:.18f,new("FF8531"),6);
                    }
                    rooms.AddChild(new OmniLight3D{Position=P(a-s*(u+.14f),y+.48f,b),LightColor=new("FF883B"),OmniRange=2.9f,LightEnergy=.75f});
                    break;
                case Fitting.Bookcase:
                    Part(u-.04f,.88f,0,.04f,.88f,v,DarkWood);
                    for(int j=0;j<5;j++)
                    {
                        Part(0,.15f+j*.38f,0,u,.035f,v,Timber);
                        for(int k=0;k<(int)(v/.055f);k++)
                            Part(0,.32f+j*.38f,k*.106f-v+.06f,u*.68f,.12f+k%3*.017f,.046f,Wool[(k+j)%6]);
                    }
                    break;
                case Fitting.Loom:
                    for(int j=-1;j<=1;j+=2)Part(0,.81f,(v-.06f)*j,.05f,.81f,.045f,Timber);
                    for(int j=0;j<3;j++)Part(0,.32f+j*.63f,0,.06f,.05f,v,LightWood);
                    for(int j=0;j<16;j++)Part(-.035f,.95f,v*(j-7.5f)/9,.014f,.6f,.011f,Cream,Finish.Canvas);
                    Part(-.065f,.58f,0,.012f,.24f,v*.84f,rug,Finish.Canvas);
                    break;
                case Fitting.Crate:case Fitting.Chest:
                    Part(0,.29f,0,u,.29f,v,Timber);
                    for(int j=-1;j<=1;j+=2)Part(0,.29f,j*v*.68f,u+.012f,.31f,.026f,Iron,Finish.Plain);
                    Part(0,.58f,0,u+.02f,.047f,v+.02f,DarkWood);
                    Part(-u,.50f,0,.023f,.08f,.039f,new("B99758"),Finish.Plain);
                    if(item.Kind==Fitting.Chest)
                    {
                        if(inventory==null)
                        {
                            Part(0,.66f,-v*.31f,u*.74f,.032f,v*.48f,accents,Finish.Canvas);
                            Part(0,.719f,-v*.31f,u*.7f,.026f,v*.45f,border,Finish.Canvas);
                            Pot(0,.63f,v*.55f,.105f,new("995338"),true);
                        }
                        for(int j=-1;j<=1;j+=2)
                            Part(-u,.3f,j*v*.4f,.018f,.17f,.024f,joinery);
                    }
                    break;
                case Fitting.Bench:case Fitting.Stool:
                    Top(.43f);
                    Part(0,.14f,0,.035f,.038f,v-.045f,joinery);
                    if(fine)Part(0,.505f,0,u-.02f,.024f,v-.035f,rug,Finish.Canvas);
                    break;
                case Fitting.PottersWheel:
                    Top(.57f);
                    mesh.Crown(P(a,y+.68f,b),u,.12f,DarkWood,10);
                    Pot(0,.78f,0,u*.58f,new("B56844"),true);
                    break;
                case Fitting.Table:
                    Top(.78f);
                    Part(0,.837f,0,u+.007f,.006f,v*.36f,rug,Finish.Canvas);
                    Part(-u,.74f,0,.012f,.1f,v*.36f,rug,Finish.Canvas);
                    if(inventory!=null)break;
                    Pot(.02f,.83f,v*.62f,.119f,new("A66242"),true);
                    Pot(0,.846f,0,.17f,Cream,false);
                    for(int j=-1;j<=1;j++)mesh.Crown(P(a+j*.07f,y+.904f,b+.03f*(j%2)),.059f,.067f,
                        new(j==0?"94A648":"BD512E"),8);
                    Part(0,.86f,-v*.59f,u*.75f,.025f,.146f,LightWood);
                    mesh.Crown(P(a,y+.91f,b-v*.59f),.139f,.105f,new("CB8646"),10);
                    break;
                default:
                    Top(.78f);
                    if(inventory!=null)break;
                    for(int j=-1;j<=1;j++)
                    {
                        if(item.Kind==Fitting.Workbench)Part(0,.89f,j*.14f,u*.84f,.055f,.055f,LightWood);
                        else mesh.Crown(P(a,y+.9f,b+j*.23f),.121f,.135f,item.Kind==Fitting.Counter?new("B54C27"):Cream,8);
                    }
                    break;
            }
        }
        rooms.AddChild(mesh.Bake(paints));
    }
}
