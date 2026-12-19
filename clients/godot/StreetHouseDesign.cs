using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using Strata.Simulation.Millennium;
using static TownMesh;

internal partial class StreetWorld
{
    private Button? housesButton;
    private int facadeIndex;
    internal void NextFacade()
    {
        if(!housesEnabled)return;
        var wards=homeLots.GroupBy(l=>l.Design.Ward).OrderBy(g=>g.Key).ToArray();
        var homes=wards[facadeIndex%wards.Length];
        int round=facadeIndex++/wards.Length;
        if(inside!=null)ExitHouse();
        ResetControls();ShowDetails(null);hud.Visible=true;
        var views=new List<(Lot Home,Vector2 Stand,float Score)>();
        foreach(var lot in homes)
        {
            float score=float.NegativeInfinity;
            var stand=V(lot.Door.Gate);
            float distance=Math.Clamp(Math.Max(lot.Height+lot.Rise,lot.Width*1.8f),5.2f,10.5f);
            float signature=lot.Design.Ward switch
            {
                73 or 166 or 265 when lot.Design.Form==HouseRoof.Gable=>3,
                143 when lot.Design.Form==HouseRoof.Hip=>3,
                151 when lot.Design.Form==HouseRoof.Steps=>3,
                231 or 391 when lot.Design.Dormer=>3,
                _=>0
            };
            float sunward=lot.Front.Dot(new Vector2(-.63f,.77f));
            float appeal=signature+(lot.Design.Mark>=0?2:0)+(lot.Design.Stonework?.5f:0)+
                sunward*.69f+lot.Width*.24f-lot.Garden+(lot.Design.Ward==73 && lot.Floors>1?1:0);
            foreach(float offset in new[]{.3f,-.3f,0,.55f,-.55f})
            foreach(float scale in new[]{1f,.8f,1.19f,.6f})
            {
                var q=lot.Threshold+(lot.Front+lot.Right*offset)*(distance*scale);
                float rank=appeal-Math.Abs(1-scale)*6-Math.Abs(Math.Abs(offset)-.3f);
                if(rank<=score || !Clear(q))continue;
                bool open=true;
                for(int k=1;k<=9 && open;k++)open=Clear(q.Lerp(lot.Threshold,k*.1f));
                if(!open)continue;
                score=rank;stand=q;
            }
            views.Add((lot,stand,score));
        }
        var (best,view,_)=views.OrderByDescending(v=>v.Score).ElementAt(round%views.Count);
        position=Clear(view)?view:NearestOpen(view);
        pending=true;Stream(true);stride=0;SetEye();
        var delta=Ground(best.At)+Flat(best.Front)*best.Depth+Up*((best.Height+best.Rise)*.49f)-eye.Position;
        yaw=MathF.Atan2(-delta.X,-delta.Z);
        pitch=MathF.Atan2(delta.Y,new Vector2(delta.X,delta.Z).Length());
        SetEye();TickPeople(0);ShowDetails(best);
    }
    private bool housesEnabled;
    private enum HouseRoof { Original,Gable,Hip,Eaves,Steps }
    private readonly record struct HouseDesign(HouseRoof Form,string School,int Ward,int Mark,int Pattern,bool Stonework,bool Dormer)
    {
        public bool Active=>Form!=HouseRoof.Original;
        public string RoofName=>Form switch {HouseRoof.Hip=>"hipped roof",HouseRoof.Steps=>"stepped gable",
            HouseRoof.Eaves=>"street eaves",_=>"front gable"};
    }
    // Reviewed workshop vocabulary for Skelwick Y100. Keep the surveyed plan,
    // storeys, window openings, entrance and material sources intact.
    private static Lot DesignHouse(Lot lot,Property house)
    {
        int ward=lot.Door.Plot+1;
        var (school,paint,trim,wood,tiles)=ward switch
        {
            73=>("Smoked oak","F5E3BF","425E52","5B3C30","844031"),
            143=>("Clay wash","E6B876","935837","957357","BA704B"),
            151=>("Cut limestone","E8DBBE","64392E","74513D","455267"),
            166=>("Blue ash","D4D7CA","436681","715547","555962"),
            231=>("Red earth","DC9372","74432E","714334","A44931"),
            265=>("Green slats","D1C595","6D8455","856543","867451"),
            391=>("Chestnut","E4BF92","B35938","995937","924B39"),
            _=>throw new InvalidDataException("Unexpected Skelwick ward "+ward)
        };
        float Draw(int n)=>.5f+.5f*Sample(lot.Salt,1200+n);
        float investment=(house.Means*.65f+house.Builder.Skill*.35f)*.01f;
        float care=investment+.29f*(Draw(2)-.5f);
        bool stonework=ward is 151 or 231 && care>.31f;
        float roll=Draw(0);
        bool broad=lot.Width>lot.Depth*.84f;
        var form=ward==151 && care>.48f && roll<.75f ? HouseRoof.Steps :
            broad && roll<(ward is 143 or 391?.76f:.36f) ? HouseRoof.Eaves :
            roll>(ward is 73 or 151 or 265?.83f:.66f) ? HouseRoof.Hip : HouseRoof.Gable;
        int pattern=(int)(Draw(1)*3);
        int mark=(ward,house.Trade.ToString()) switch
        {
            (73,"Baker") or (151,"Weaver") or (265,"Potter") or (391,"Baker")=>1,
            (73 or 151 or 391,"Scholar") or (231,"Joiner") or (265,"Carrier")=>2,
            (151,"Joiner") or (166,"Baker") or (231,"Merchant") or (391 or 143,"Weaver")=>0,
            (143,"Carrier")=>1,
            _=>Draw(3)>.38f+investment ? -1 : (int)(3*Draw(4))
        };
        var craft=lot.Style;
        Color LocalTint(Color baseTone,string dye,float amount)=>
            baseTone.Lerp(new Color(dye),amount*(.84f+.16f*Draw(5)));
        craft=craft with {Paint=LocalTint(craft.Paint,paint,.67f),Trim=LocalTint(craft.Trim,trim,.87f),
            Roof=LocalTint(craft.Roof,tiles,.68f),Wood=LocalTint(craft.Wood,wood,.74f),
            Ridge=form==HouseRoof.Steps?0:craft.Ridge};
        float rise=form==HouseRoof.Eaves?Math.Min(lot.Rise,lot.Depth*.88f):lot.Rise;
        bool dormer=form==HouseRoof.Eaves && rise>1.95f && lot.Width>2.7f &&
            care>(ward==391?.30f:.43f);
        return lot with {Style=craft,Design=new(form,school,ward,mark,pattern,stonework,dormer),
            Hip=form is HouseRoof.Hip or HouseRoof.Eaves,Rise=rise};
    }
    private delegate Vector3 HousePoint(float x,float y,float z);
    private static void EavesRoof(TownMesh mesh,Lot lot,HousePoint p,Color roof,Color paint,Color frame,bool stone)
    {
        float w=lot.Width,d=lot.Depth,h=lot.Height,r=h+lot.Rise;
        float ridge=lot.Style.Ridge*d;
        foreach(int s in new[]{-1,1})
        {
            var left=p(-w-.27f,h-.18f,s*(d+.37f));var right=p(w+.27f,h-.18f,s*(d+.37f));
            mesh.Face(left,right,p(w+.27f,r,ridge),p(-w-.27f,r,ridge),roof,Finish.Slate,2.3f);
            mesh.Beam(left,right,.11f,frame);
            var apex=p(s*w,r,ridge);
            mesh.Face(p(s*w,h,-d),p(s*w,h,d),apex,apex,paint,stone?Finish.Stone:Finish.Lime);
            foreach(int end in new[]{-1,1})
                mesh.Beam(p(s*(w+.27f),r,ridge),p(s*(w+.27f),h-.18f,end*(d+.37f)),.10f,frame);
        }
        mesh.Beam(p(-w-.27f,r,ridge),p(w+.27f,r,ridge),.12f,frame);
        if(!lot.Design.Dormer)return;
        // The cheek walls meet the roof plane. The ridge dies into the slope
        // before the main ridge, so the loft light never floats on a shallow roof.
        float slope=(r-h+.18f)/(d+.37f-ridge);
        float front=d*.78f,baseY=h-.18f+(d+.37f-front)*slope;
        float top=baseY+.95f,peak=top+.47f;
        if(peak>=r)return;
        int count=lot.Design.Pattern==1 && w>3.3f?2:1;
        for(int i=0;i<count;i++)
        {
            float centre=count==1?0:(i*2-1)*w*.45f;
            Vector3 Q(float a,float y,float v=0)=>p(centre+a,y,front+v);
            var tip=Q(0,peak,.17f);var back=Q(0,peak,-(peak-baseY)/slope);
            mesh.Face(Q(-.62f,baseY-.06f),Q(.62f,baseY-.06f),Q(.62f,top),Q(-.62f,top),paint,Finish.Lime);
            mesh.Face(Q(-.62f,top),Q(.62f,top),Q(0,peak),Q(0,peak),paint,Finish.Lime);
            foreach(int side in new[]{-1,1})
            {
                float a=.62f*side;
                var end=Q(a,top,-.95f/slope);
                mesh.Face(Q(a,baseY-.06f),Q(a,top),end,end,frame,Finish.Oak);
                var eave=Q(.73f*side,top-.05f,.17f);
                mesh.Face(tip,back,Q(.73f*side,top-.05f,-.95f/slope),eave,roof,Finish.Slate,2.3f);
                mesh.Beam(tip,eave,.065f,frame);
                mesh.Beam(Q(a,baseY,.03f),Q(a,top,.03f),.057f,frame);
            }
            var right=Flat(lot.Right);var normal=Flat(lot.Front);
            mesh.Box(Q(0,baseY+.48f,.04f),right*.36f,Up*.39f,normal*.055f,frame,Finish.Oak);
            mesh.Box(Q(0,baseY+.48f,.11f),right*.27f,Up*.31f,normal*.033f,Glass,Finish.Plain);
            mesh.Beam(Q(0,baseY+.16f,.16f),Q(0,baseY+.81f,.16f),.028f,Timber);
            mesh.Beam(Q(-.41f,baseY+.10f,.13f),Q(.41f,baseY+.10f,.13f),.063f,frame);
        }
    }

    private static void HouseFront(TownMesh mesh,Lot lot,HousePoint p,bool detail)
    {
        var design=lot.Design;
        float w=lot.Width,d=lot.Depth,h=lot.Height,r=lot.Rise,crest=w*lot.Style.Ridge;
        var wood=lot.Style.Wood;var trim=lot.Style.Trim;
        var x=Flat(lot.Right);var z=Flat(lot.Front);
        void Block(float a,float y,float v,float hw,float hh,float hd,Color c,Finish finish=Finish.Oak)=>
            mesh.Box(p(a,y,d+v),x*hw,lot.Vertical*hh,z*hd,c,finish);
        void Strut(float a,float y,float b,float top,float thick,Color c)=>
            mesh.Beam(p(a,y,d+.15f),p(b,top,d+.15f),thick,c);
        if(design.Form==HouseRoof.Steps)
        {
            int count=3+design.Pattern;
            float step=(w+.38f)/(count+.5f);
            for(int i=-count;i<=count;i++)
            {
                float up=r*(1-(Math.Abs(i)-.5f)/(count+.5f))+.13f;
                // Continue the stone courses across the entire facade instead
                // of starting the same texture at each step.
                float a=step*(i-.5f),b=a+step;
                mesh.Face(p(a,h-.2f,d+.475f),p(b,h-.2f,d+.475f),p(b,h+up,d+.475f),p(a,h+up,d+.475f),
                    lot.Style.Paint,Finish.Stone,2,new Vector2(a*.5f,0));
                Block(step*i,h+up*.5f-.1f,.28f,step*.5f,up*.5f+.1f,.18f,lot.Style.Paint,Finish.Stone);
                Block(step*i,h+up,.28f,step*.53f,.07f,.24f,Masonry,Finish.Stone);
            }
            Block(0,h+.41f*r,.48f,.23f,.37f,.06f,wood);
            Block(0,h+.41f*r,.56f,.16f,.29f,.04f,Glass,Finish.Plain);
        }
        if(!detail)return;
        if(design.Form==HouseRoof.Gable && lot.Style.Framed)
        {
            int posts=design.Ward==265?Math.Max(3,(int)(w/.23f)):2+design.Pattern;
            for(int i=1;i<posts;i++)
            for(int s=-1;s<=1;s+=2)
            {
                float t=i/(float)posts,a=Mathf.Lerp(crest,s*w,t),top=h+r*(1-t);
                if(design.Ward==265)Block(a,(h+top)*.5f,.07f,.085f,(top-h)*.5f,.066f,trim.Lightened(.10f*(i%3)));
                else Strut(a,h,a,top,.07f,wood);
            }
            if(design.Ward!=265)
            {
                Strut(-.63f*w,h+.32f*r,.63f*w,h+.32f*r,.08f,wood);
                for(int s=-1;s<=1;s+=2)
                    Strut(s*w*.64f,h+.02f,crest,h+r*(design.Pattern==0?.68f:.34f),.08f,wood);
            }
        }
        if(design.Ward==391 || design.Form==HouseRoof.Eaves)
        {
            int count=(int)(w*2.6f);
            for(int i=0;i<=count;i++)
                Block((w-.12f)*(2f*i/count-1),h-.19f,.16f,.062f,.087f,.24f,wood);
        }
        if(design.Stonework)
        {
            int rows=(int)(h/.33f);
            for(int i=1;i<rows;i++)
            for(int s=-1;s<=1;s+=2)
            {
                float width=i%2==0?.16f:.24f;
                Block(s*(w-width+.065f),(i+.5f)*h/rows,.022f,width,h/(2*rows)-.013f,.071f,
                    Masonry.Darkened(.04f*(i%3)),Finish.Stone);
            }
        }
        if(design.Ward==143 || design.Stonework)
        {
            // Shallow, segmented hood moulding above the door.
            for(int i=-3;i<=3;i++)
                Block(i*.213f,2.31f+.21f*(1-i*i/9f),.21f,.105f,.115f,.104f,
                    design.Ward==143?lot.Style.Paint.Lightened(.22f):Masonry,Finish.Stone);
        }
        else if(lot.Salt%3!=0 && (design.Pattern!=0 || design.Ward==73))
        {
            float length=design.Ward==73?.71f:.46f;
            Block(0,2.41f,length*.5f,.92f,.078f,length*.5f,wood);
            Block(0,2.44f,length,.95f,.077f,.06f,trim);
            for(int s=-1;s<=1;s+=2)
                mesh.Beam(p(.71f*s,1.99f,d+.13f),p(.71f*s,2.36f,d+length),.061f,wood);
        }
        if(design.Mark>=0)Block(0,1.38f,.309f,.206f,.206f,.047f,wood);
    }

    private string MarkPath(string name)=>System.IO.Path.Combine(ArtFolder!,"builders",name);
    private sealed record MarkRecord(int ward,string id,string sha256);
    private void InstallHouseMarks()
    {
        var records=JsonSerializer.Deserialize<MarkRecord[]>(File.ReadAllText(MarkPath("marks.json")))!;
        var faces=new Dictionary<string,QuadMesh>();
        foreach(var record in records)
        {
            if(!Enumerable.Range(0,3).Any(i=>record.id==$"{record.ward}-{i}"))throw new InvalidDataException("Invalid house mark");
            var bytes=File.ReadAllBytes(MarkPath(record.id+".png"));
            using var image=new Image();
            if(!String.Equals(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)),record.sha256,
                StringComparison.OrdinalIgnoreCase) || image.LoadPngFromBuffer(bytes)!=Error.Ok)
                throw new InvalidDataException("Damaged house mark "+record.id);
            image.GenerateMipmaps();
            var material=new StandardMaterial3D{AlbedoTexture=ImageTexture.CreateFromImage(image),Roughness=1,MetallicSpecular=0,
                AlbedoColor=new Color(.79f,.76f,.72f),
                TextureFilter=BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic};
            faces.Add(record.id,new QuadMesh{Size=new(.36f,.36f),Material=material});
        }
        foreach(var lot in homeLots.Where(l=>l.Design.Mark>=0))
        {
            var n=Flat(lot.Front);
            var center=Ground(lot.At)+n*(lot.Depth+.362f)+lot.Vertical*1.38f;
            streetArt.AddChild(new MeshInstance3D{Mesh=faces[$"{lot.Design.Ward}-{lot.Design.Mark}"],
                Transform=new Transform3D(new Basis(Up.Cross(n),Up,n),center),VisibilityRangeEnd=42});
        }
    }
}
