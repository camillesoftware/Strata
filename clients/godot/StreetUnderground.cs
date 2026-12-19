using System;
using System.Collections.Generic;
using Godot;
using static TownMesh;

internal partial class StreetWorld
{
    private Portal? below;
    private Node3D gallery=null!;
    private MeshInstance3D? tub;
    private OmniLight3D torch=null!;
    private readonly List<OmniLight3D> galleryLamps=[];
    private Vector2 tunnelFeet;
    private readonly List<Control> hiddenButtons=[];
    private int FaceDepth=>cuts.Length==0?42:cuts.Length-1;
    private readonly List<Vector2> pillars=[];
    private static readonly Vector3 Underground=new(0,-250,0);
    private float FloorAt(float d)=>cuts.Length==0?-.045f*d:Section(d,n=>cuts[(int)n].Floor);
    private static float Bend(float d)=>3.8f*MathF.Sin(d*.18f);
    private float WidthAt(float d)=>2.75f+4.8f*MathF.Pow(MathF.Sin(d*MathF.PI/FaceDepth),4);
    private Vector3 Tunnel(float x,float y,float d)=>new(x+Track(d),FloorAt(d)+y,-d);
    private static float Section(float d,Func<float,float> f)=>Mathf.Lerp(f(MathF.Floor(d)),f(MathF.Ceiling(d)),d-MathF.Floor(d));
    private void MoveBelow(Vector2 delta)
    {
        var old=tunnelFeet;
        float d=Math.Clamp(-old.Y-delta.Y,.6f,FaceDepth-.95f);
        bool cave=below!.Kind==null;
        if(tub!=null && below.Loaded)d=Math.Max(2.45f,d);
        float x=cave?Section(d,Bend):Track(d);
        float left=cave?Section(d,WidthAt)-.92f:Section(d,n=>cuts[(int)n].Left)-.57f;
        float right=cave?left:Section(d,n=>cuts[(int)n].Right)-.57f;
        float lateral=Math.Clamp(old.X+delta.X-x,-left,right);
        if(tub!=null && !below.Loaded && Math.Abs(d-(FaceDepth-4))<.97f && Math.Abs(lateral)<.89f)
            lateral=old.X<x?-.89f:.89f;
        var candidate=new Vector2(x+lateral,-d);
        foreach(var island in pillars)
            if(candidate.DistanceSquaredTo(island)<1.42f*1.42f)
                candidate=island+(candidate-island).Normalized()*1.42f;
        tunnelFeet=candidate;
        stride+=old.DistanceTo(tunnelFeet)*3;
    }
    private void BelowEye()
    {
        float d=-tunnelFeet.Y;
        eye.Position=Underground+Tunnel(tunnelFeet.X-Track(d),1.69f+.025f*MathF.Sin(stride),d);
        eye.Rotation=new(pitch,yaw,0);
        torch.Position=eye.Position-Underground+Vector3.Up*.36f;
        // Keep the player's lamp within the Compatibility renderer's light budget.
        foreach(var light in galleryLamps)
            light.Visible=light==torch || Math.Abs(light.Position.Z+d)<13;
        if(tub!=null)
        {
            float at=below!.Loaded?Math.Clamp(d-1.6f,1,FaceDepth-4):FaceDepth-4;
            tub.Position=Tunnel(0,0,at);
            tub.Rotation=new(0,Heading(at),0);
        }
        hud.QueueRedraw();
    }
    private void EnterGallery(Portal site)
    {
        ResetControls();ShowDetails(null);
        pillars.Clear();
        below=site;cuts=site.Kind is {} mineral?TraceLode(TreeSeed(site.Mouth),mineral):[];
        tunnelFeet=new(Track(1.5f),-1.5f);
        yaw=site.Kind==null?-.45f:MathF.Atan2(Track(1.5f)-Track(7),5.5f);pitch=-.04f;
        gallery=new Node3D{Position=Underground};AddChild(gallery);
        foreach(var child in hud.GetChildren())
            if(child is Control {Visible:true} c){hiddenButtons.Add(c);c.Hide();}
        sun.Visible=rain.Visible=false;
        eye.Environment=new Godot.Environment{
            BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new("070D14"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new("819BB2"),
            AmbientLightEnergy=.13f,FogEnabled=true,FogDensity=.018f,FogLightColor=new("0D1B27")};
        torch=Lamp(Vector3.Zero,"FFCE89",8,2.1f);
        BuildGallery(site);
        BelowEye();
    }
    private OmniLight3D Lamp(Vector3 at,string color,float range,float strength)
    {
        var light=new OmniLight3D{Position=at,LightColor=new(color),OmniRange=range,LightEnergy=strength};
        gallery.AddChild(light);galleryLamps.Add(light);return light;
    }
    private void ExitGallery()
    {
        var site=below!;
        below=null;gallery.QueueFree();tub=null;galleryLamps.Clear();
        foreach(var c in hiddenButtons)c.Show();
        hiddenButtons.Clear();
        eye.Environment=null;sun.Visible=true;rain.Visible=raining;
        ResetControls();position=site.Yard;pitch=0;yaw=MathF.Atan2(site.Inward.X,site.Inward.Y);
        SetEye();TickPeople(0);
    }
    // The historical ledger already contains these loads. Hauling replays that
    // output and must never increment a city's stock or deplete its seam again.
    private void Haul()
    {
        if(below is not {Kind:not null} site)return;
        float d=-tunnelFeet.Y;
        if(site.Loaded && d<=4)
        {
            site.Loaded=false;site.Delivered++;
            tub?.QueueFree();tub=null;
            if(site.Delivered<site.Account.Extracted)BuildCart(site);
            if(site.Delivered<=4)DrawLoad(site,site.Delivered);
        }
        else if(!site.Loaded && site.Delivered<site.Account.Extracted && d>=FaceDepth-3)
        {
            site.Loaded=true;tub?.QueueFree();BuildCart(site);
            yaw=MathF.PI+Heading(d);pitch=-.19f;
        }
        BelowEye();
    }
    private void DrawLoad(Portal site,int index)
    {
        var pile=new TownMesh();
        pile.Crown(Tunnel(cuts[index].Right-.43f,.22f,index),.5f,.52f,Vein(site.Kind),6,Finish.Bedrock);
        gallery.AddChild(pile.Bake(paints));
    }
    private void BuildCart(Portal site)
    {
        var mesh=new TownMesh();
        var wood=new Color("BE945B");var iron=new Color("423934");
        mesh.Box(Up*.65f,Vector3.Right*.68f,Up*.32f,Vector3.Back*.62f,wood,Finish.Oak);
        foreach(int side in new[]{-1,1})
        {
            mesh.Box(Up*.94f+Vector3.Right*side*.67f,Vector3.Right*.05f,Up*.12f,Vector3.Back*.67f,iron);
            foreach(int end in new[]{-1,1})
            {
                var axle=new Vector3(.64f*side,.32f,end*.39f);
                for(int i=0;i<8;i++)
                {
                    Vector3 Rim(int k)=>axle+new Vector3(0,MathF.Sin(k*MathF.PI/4),MathF.Cos(k*MathF.PI/4))*.19f;
                    mesh.Face(axle,Rim(i),Rim(i+1),axle,iron);
                }
            }
        }
        if(site.Loaded)for(int i=0;i<9;i++)
            mesh.Crown(new Vector3(i%3-1,0,i/3-1)*.35f+Up*.99f,.31f,.25f,Vein(site.Kind),5,Finish.Bedrock);
        tub=mesh.Bake(paints);gallery.AddChild(tub);
    }
    private void BuildGallery(Portal site)
    {
        bool cave=site.Kind==null;
        var mesh=new TownMesh();
        var oak=new Color("AB7744");int lastLamp=-8;
        int seed=TreeSeed(site.Mouth);
        Vector3 Point(int i,int k)
        {
            float mid=cave?Bend(i):0;
            float w=cave?WidthAt(i):k is 1 or 2 or 3?cuts[i].Right:cuts[i].Left;
            float h=cave?w*1.1f+1:cuts[i].Roof;
            float n=Sample(seed,i*10+k);
            if(cave)w+=.51f*n;
            return k switch {
                0=>Tunnel(mid-w,0,i),1=>Tunnel(mid+w,0,i),
                2=>Tunnel(mid+w+.26f*n,h*.58f,i),3=>Tunnel(mid+w*.68f,h*.92f+.26f*n,i),
                4=>Tunnel(mid,h+.41f*n,i),5=>Tunnel(mid-w*.68f,h*.92f+.26f*n,i),
                _=>Tunnel(mid-w+.26f*n,h*.58f,i)};
        }
        for(int i=0;i<FaceDepth;i++)
        {
            for(int k=0;k<7;k++)
            {
                int next=(k+1)%7;
                var tint=new Color(cave?"877E75":"756A60").Lightened(.09f+.08f*Sample(seed,500+i*7+k));
                var a=Point(i,k);var b=Point(i,next);var c=Point(i+1,next);var e=Point(i+1,k);
                if(cave || k==0)mesh.Face(a,b,c,e,tint.Lightened(.23f),k==0?Finish.Earth:Finish.Bedrock,3);
                else
                {
                    // Break the span into pick-sized facets while keeping the ring
                    // boundaries shared. Wall pockets reach into the softer bands.
                    int id=1200+i*77+k*8;
                    var normal=(b-a).Cross(e-a).Normalized();
                    var middle=a.Lerp(b,.5f+.24f*Sample(seed,id)).Lerp(e.Lerp(c,.5f),.5f+.18f*Sample(seed,id+1));
                    middle+=normal*(.21f*Sample(seed,id+2)+.08f);
                    tint=tint.Lightened(.15f+.09f*Sample(seed,id+3));
                    void Chip(Vector3 v,Vector3 w,int index)
                    {
                        var ridge=(v+w+middle)/3+normal*(.096f*Sample(seed,id+index));
                        mesh.Face(v,w,ridge,ridge,tint,Finish.Bedrock);
                        mesh.Face(w,middle,ridge,ridge,tint.Lightened(.045f),Finish.Bedrock);
                        mesh.Face(middle,v,ridge,ridge,tint.Darkened(.065f),Finish.Bedrock);
                    }
                    Chip(a,b,4);Chip(b,c,5);Chip(c,e,6);Chip(e,a,7);
                }
            }
            if(cave)
            {
                var mid=Bend(i);
                if(i%2==0)
                {
                    var roof=Point(i,4);
                    mesh.Crown(roof,.72f,-(1.13f+.84f*Sample(seed,i)),new("B1ABA8"),6,Finish.Bedrock);
                    var toe=Point(i,i%4==0?0:1);
                    mesh.Crown(toe,.74f,1.38f+.75f*Sample(seed,i+49),new("B7A791"),7,Finish.Bedrock);
                    for(int j=0;j<5;j++)
                    {
                        float r=.13f+.21f*(1+Sample(seed,117+i*5+j));
                        mesh.Crown(toe+new Vector3(Sample(seed,i+j)*.46f,0,Sample(seed,91+i+j)),r,r*2,new("948470"),6,Finish.Bedrock);
                    }
                }
                if(i%10==5)Lamp(Tunnel(mid,2.7f,i),"76C7E3",10,1.8f);
                continue;
            }
            var cut=cuts[i];float cap=cut.Roof*.855f;
            if(cut.Pillar!=0)
            {
                int side=cut.Pillar;
                var basePt=Tunnel(3.03f*side,0,i);
                pillars.Add(new(basePt.X,basePt.Z));
                // Undercut, faceted pillar with a mineral band left in the rock.
                float seam=1.05f+.37f*Sample(seed,i+425);
                Vector3 Rim(int k,float height,float radius)
                {
                    k%=11;
                    var dir=Flat(Vector2.FromAngle(k*MathF.Tau/11));
                    float slant=.16f*dir.X-.17f*dir.Z+.095f*Sample(seed,2471+k);
                    float run=height>0 && height<2?slant:0;
                    if(height>seam+.15f && height<2)run+=.083f*Sample(seed,k+641);
                    return basePt+dir*radius*(1+.17f*Sample(seed,i*17+k))+Up*(height+run);
                }
                for(int n=0;n<11;n++)
                {
                    void Ring(float low,float high,float r1,float r2,Color color)=>
                        mesh.Face(Rim(n,low,r1),Rim(n+1,low,r1),Rim(n+1,high,r2),Rim(n,high,r2),color,Finish.Bedrock);
                    Ring(-.4f,seam,1.22f,.86f,new("908276"));
                    Ring(seam,seam+.24f,.86f,.95f,Vein(site.Kind));
                    Ring(seam+.24f,cut.Roof+1.5f,.95f,1.45f,new("817465"));
                }
                for(int j=0;j<24;j++)
                {
                    var outcrop=Rim(j%11,seam+.12f*Sample(seed,180+j),.91f);
                    mesh.Crown(outcrop,.13f+.066f*Sample(seed,j+614),.19f,Vein(site.Kind),4,Finish.Bedrock);
                }
                Lamp(basePt+Vector3.Right*side*1.87f+Up*1.8f,"ED974A",6,2.25f);
            }
            float grain=Sample(seed,i+48),warp=Sample(seed,i+50);
            var beamColor=oak.Darkened(.13f+.13f*grain);
            mesh.Beam(Tunnel(-.97f,.03f,i+.11f*(grain+1)),Tunnel(1+.11f*warp,.03f,i+.10f*(warp+1)),.049f+.012f*grain,beamColor);
            foreach(int side in new[]{-1,1})
            {
                mesh.Beam(Tunnel(.64f*side,.122f,i),Tunnel(.64f*side,.122f,i+1),.053f,oak.Darkened(.23f));
                float wall=side<0?-cut.Left:cut.Right;
                for(int j=0;j<5;j++)
                {
                    int id=1720+16*i+side*6+j;
                    float size=.12f+.09f*Sample(seed,id+1);
                    var rubble=Tunnel(wall*(.81f+.12f*Sample(seed,id)),.025f,i+.51f+.42f*Sample(seed,id+4));
                    mesh.Crown(rubble,size,size*.87f,new Color("958876").Lightened(.1f*Sample(seed,id+3)),5,Finish.Bedrock);
                }
                if(!cut.Support)continue;
                float post=wall*.81f;
                float thickness=.103f+.024f*Sample(seed,i+66*side);
                mesh.Beam(Tunnel(post,0,i+.11f*(1+grain*side)),Tunnel(post*.92f,cap+.1f*warp*side,i),thickness,beamColor);
                if(Sample(seed,89+i+side)>.04f)
                    mesh.Beam(Tunnel(post*.97f,cap-.54f,i),Tunnel(post*.62f,cap,i),.084f,beamColor);
            }
            if(cut.Support)
                mesh.Beam(Tunnel(-cut.Left*.86f,cap-.1f*warp,i),Tunnel(cut.Right*.86f,cap+.1f*warp,i),.131f,beamColor);
            if((cut.Support && i-lastLamp>=6) || i-lastLamp>=10)
            {
                int side=grain>0?1:-1;
                float wall=side<0?-cut.Left:cut.Right;
                var hook=Tunnel(wall*.68f,Math.Min(cap-.4f,2.12f),i);
                var hanger=Tunnel(wall*.68f,cut.Support?cap:cut.Roof,i);
                mesh.Beam(hook,hanger,.019f,new("3F332B"),Finish.Plain);
                mesh.Box(hook,Vector3.Right*.09f,Up*.14f,Vector3.Back*.09f,new("FFE3A0"));
                foreach(int t in new[]{-1,1})
                    mesh.Box(hook+Up*.14f*t,Vector3.Right*.117f,Up*.023f,Vector3.Back*.117f,new("342C20"));
                Lamp(hook-Vector3.Right*.36f*side,"FFAA5D",8,2.45f);
                lastLamp=i;
            }
        }
        foreach(int end in new[]{0,FaceDepth})
        {
            var centre=Tunnel(cave?Bend(end):0,1.55f,end);
            for(int k=0;k<7;k++)
                mesh.Face(centre,Point(end,k),Point(end,(k+1)%7),centre,new("766A5B"),end==0 && !cave?Finish.Oak:Finish.Bedrock);
        }
        if(!cave)
        {
            if(site.Account.Remaining>0 || site.Account.Extracted>site.Delivered)
                for(int i=0;i<30;i++)
                {
                    float x=Sample(seed,i+331)*1.25f;
                    mesh.Crown(Tunnel(x,1.66f+.46f*x+Sample(seed,i+311)*.33f,FaceDepth-.09f),
                        .28f,.42f,Vein(site.Kind),6,Finish.Bedrock);
                }
            if(site.Delivered<site.Account.Extracted)BuildCart(site);
            for(int i=1;i<=Math.Min(4,site.Delivered);i++)DrawLoad(site,i);
        }
        gallery.AddChild(mesh.Bake(paints));
    }
}
