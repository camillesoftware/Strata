using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

public partial class ExploreMap
{
    internal string Following="";
    internal int Report;
    internal FarmValley.Part SelectedPart;
    private ImageTexture? earth;
    private readonly List<(Vector2 p,float r,bool stone)> copse=[];
    private readonly List<ImageTexture> crowns=[];
    private static readonly Vector2 Half=new(.5f,.5f);
    internal void ResetValley()
    {
        Plan=null;ResetPlanCamera();
        earth?.Dispose(); earth=null; copse.Clear();
        foreach(var t in crowns)t.Dispose();
        crowns.Clear(); Valley=null; Following=""; Report=0; LocalLot=LocalField=LocalFixture=-1;
        SelectedPart=FarmValley.Part.Hall;
        QueueRedraw();
    }
    internal static Vector2 InHouse(FarmValley.Lot b,Vector2 p)=>
        (p-b.At).Rotated(-b.Angle)*.5f+b.House.Area.GetCenter();
    internal int LocalHouseAt(Vector2 p)=>LocalHouseAt(p,out _);
    internal int LocalHouseAt(Vector2 p,out FarmValley.Part part)
    {
        var sites=Valley!.History[SeasonIndex].Sites;
        for(int i=0;i<sites.Length;i++)
        {
            if(sites[i] is not {} lot || lot.At.DistanceSquaredTo(p)>400)continue;
            var local=lot.Local(p);
            foreach(var choice in FarmValley.Parts)
                if(FarmValley.Shape(lot,choice).HasPoint(local)){part=choice;return i;}
        }
        part=FarmValley.Part.Hall;return -1;
    }
    private void PaintGround(FarmValley v)
    {
        const int n=1200;
        var pixels=new byte[n*n*3];
        // Independent rows, seeded texture, height shading and moisture. No changing weather in cache.
        System.Threading.Tasks.Parallel.For(0,n,y=>{
            var rng=new Random(v.Seed+y*1093);
            for(int x=0;x<n;x++)
            {
                Vector2 q=v.Unwarp(new(x*2-1199,y*2-1199));
                var a=v.Ground(q.X,q.Y);
                float moss=Math.Clamp(.13f+a.Wood*.87f+a.Wet*.19f-a.Stone*.55f,0,1);
                float dry=Math.Clamp(1-v.Rain/940f,0,1);
                float grain=rng.NextSingle()*17-8;
                float shade=(a.Sun-.85f)*80+grain+5*MathF.Sin(q.X/12)*MathF.Sin(q.Y/11);
                int k=(y*n+x)*3;
                pixels[k]=(byte)Math.Clamp(164+dry*42-102*moss+shade,0,255);
                pixels[k+1]=(byte)Math.Clamp(174-dry*8-61*moss+shade,0,255);
                pixels[k+2]=(byte)Math.Clamp(94-28*moss+shade*.7f+46*a.Stone,0,255);
            }
        });
        using var img=Image.CreateFromData(n,n,false,Image.Format.Rgb8,pixels);
        img.GenerateMipmaps();
        earth=ImageTexture.CreateFromImage(img);
        var random=new Random(v.Seed);
        foreach(string hex in new[]{"496936","3A603D","617F3C","34553A","738C43"})
        {
            using var tree=Image.CreateEmpty(48,48,false,Image.Format.Rgba8);
            var c=new Color(hex);
            for(int y=0;y<48;y++) for(int x=0;x<48;x++)
            {
                var p=new Vector2(x-23,y-23);
                float angle=p.Angle(),r=p.Length();
                if(r>19+2*MathF.Sin(7*angle)+1.7f*MathF.Cos(angle*11)+random.NextSingle()*1.6f) continue;
                float t=.96f-(p.X+p.Y)*.014f+random.NextSingle()*.24f-.2f*r/19;
                tree.SetPixel(x,y,new Color(c.R*t,c.G*t,c.B*t,1));
            }
            tree.GenerateMipmaps();crowns.Add(ImageTexture.CreateFromImage(tree));
        }
        for(int i=0;i<112000;i++)
        {
            var p=new Vector2(random.Next(-1200,1200),random.Next(-1200,1200));
            var q=v.Unwarp(p);
            if(Math.Abs(q.Y)<7 || Math.Abs(q.X-v.Bridges[0])<6 || Math.Abs(q.Y-v.Channel(q.X))<v.Width*.7f)continue;

            var a=v.Ground(q.X,q.Y);
            float density=Math.Clamp((a.Wood-.28f)*1.43f,.012f,.92f)*Math.Clamp(v.Rain/730f,.35f,1);
            bool stone=a.Stone>.4f&&random.NextSingle()<a.Stone;
            if(!stone && random.NextSingle()>density) continue;
            copse.Add((p,stone?random.Next(2,6):random.Next(4,10),stone));
        }
        copse.Sort((a,b)=>a.p.Y.CompareTo(b.p.Y));
    }
    private void Tree(Vector2 p,float r,int index)
    {
        var t=crowns[Math.Abs(index%crowns.Count)];
        DrawTextureRect(t,new(p-Vector2.One*(r*.69f),Vector2.One*(2*r)),false,new Color("17231880"));
        DrawTextureRect(t,new(p-Vector2.One*r,Vector2.One*2*r),false);
    }
    private void DrawValley(FarmValley v)
    {
        if(earth==null) PaintGround(v);
        DrawLayer(earth!,new(-1200,-1200,2400,2400));
        var view=new Rect2(MapPoint(Vector2.Zero),Size/Density).Grow(16);
        DrawSetTransform(ScreenPoint(Vector2.Zero),0,Vector2.One*Density);
        int k=0;
        foreach(var (p,r,stone) in copse)
        {
            if(!view.HasPoint(p))continue;
            if(p.LengthSquared()<400*400 && v.History[SeasonIndex].Sites.Any(site=>site is {} h && h.At.DistanceSquaredTo(p)<2401 &&
                (FarmValley.Court.Grow(3).HasPoint(h.Local(p)) ||
                Geometry2D.GetClosestPointToSegment(p,h.At,h.Lane).DistanceTo(p)<4)))continue;
            if(!stone)Tree(p,r,(int)(p.X+p.Y));
            else
            {
                DrawCircle(p+Half*r,r,new("423E3190"));
                DrawCircle(p,r,new("777566"));
                DrawCircle(p-Half*(r*.34f),r*.75f,new("B6AE92"));
            }
        }
        foreach(var f in v.Parcels)
        {
            if(!view.Intersects(f.Bounds))continue;
            var a=f.Years[SeasonIndex];
            if(a.Crop=="Wild")continue;
            PaintParcel(v,f,a,view);
        }
        void Stroke(Vector2[] path,string hex,float width)=>DrawPolyline(path,new Color(hex),width,true);
        Stroke(v.Stream,"627B42",v.Width+13);
        Stroke(v.Stream,"ACAA72",v.Width+5);
        Stroke(v.Stream,"355C52",v.Width+1);
        Stroke(v.Stream,"4D9085",v.Width-1);
        Stroke(v.Stream,"5198A0",v.Width*.69f);
        Stroke(v.Stream,"A6DBCA75",1);
        for(int j=2;j<v.Stream.Length-2;j++)
        {
            var p=v.Stream[j];if(!view.HasPoint(p))continue;
            var normal=(v.Stream[j+1]-v.Stream[j-1]).Normalized().Orthogonal();
            if(j%4!=0) Tree(p+normal*(j%2==0?1:-1)*(v.Width*.5f+3+j%5),3+j%4,j);
            if(j%3==0)DrawLine(p+normal*2,p.Lerp(v.Stream[j+1],.6f)+normal*2,new("C7E5C884"),.48f);
        }
        if(v.Works[SeasonIndex].Stage>0)foreach(var line in v.Ditches)
        {
            Stroke(line,"526139",3.5f);
            Stroke(line,v.Works[SeasonIndex].Watered?"6FA9A2":"99764D",v.Works[SeasonIndex].Stage>=5?2.6f:1.85f);
        }
        foreach(var road in v.Tracks)
        {
            float w=k++<2?5.2f:2.8f;
            Stroke(road,"756745",w+2);Stroke(road,"C6A977",w);
            Stroke(road,"DFCA99",w*.54f);
        }
        foreach(float x in v.Bridges)
        {
            float y=v.Channel(x);
            var p=v.Warp(x,y-v.Width*.8f);var z=v.Warp(x,y+v.Width*.8f);
            DrawLine(p,z,new("4E3726"),8);
            DrawLine(p,z,new("AC7348"),6);
            for(int j=0;j<=22;j++)
            {
                var m=p.Lerp(z,j/22f);var d=(z-p).Normalized().Orthogonal()*3;
                DrawLine(m-d,m+d,new("EDC185"),.56f);
            }
        }
        DrawWorks(v,view);
        var selected=Report==0 && LocalField>=0 && LocalField<v.Parcels.Count?v.Parcels[LocalField]:null;
        var title=selected?.Register[SeasonIndex];
        if(Report==0 && (LocalLot>=0 || Following!=""))
        {
            DrawSetTransform(ScreenPoint(Vector2.Zero),0,Vector2.One*Density);
            foreach(var p in v.Parcels)
            {
                if(!p.Bounds.Intersects(view))continue;
                var holding=p.Register[SeasonIndex];
                if(holding.Owner is not {} owner)continue;
                bool own=Following!=""?owner.Family==Following:owner.Site==LocalLot;
                if(!own && (LocalLot<0 || holding.Worker!=LocalLot))continue;
                var ring=p.Edge.Append(p.Edge[0]).ToArray();
                DrawColoredPolygon(p.Edge,new Color(own?"55F5D236":"F9C45138"));
                Stroke(ring,"20332E",4/Density);
                Stroke(ring,own?"80FFE4":"FFCF65",2/Density);
            }
        }
        if(selected?.JourneyAt(SeasonIndex).Path is {Length:>1} route)
        {
            DrawSetTransform(ScreenPoint(Vector2.Zero),0,Vector2.One*Density);
            Stroke(route,"273828",4.5f/Density);
            Stroke(route,"FFE398",2.1f/Density);
            DrawCircle(route[0],5/Density,new("FFE398"));
        }
        for(int i=0;i<v.Lots.Count;i++)
        {
            if(v.History[SeasonIndex].Sites[i] is not {} h)continue;
            if(!view.Grow(52).HasPoint(h.At))continue;
            DrawSetTransform(ScreenPoint(Vector2.Zero),0,Vector2.One*Density);
            DrawPolyline([h.Door,h.Elbow,h.Lane],new(h.House.Occupied?"D3B985":"988D5C"),h.House.Occupied?1.55f:1.2f,true);
            DrawSetTransform(ScreenPoint(h.At),h.Angle,h.Axes*Density);
            DrawCourt(h);
            DrawSetTransform(ScreenPoint(h.At)-h.House.Area.GetCenter().Rotated(h.Angle)*2*Density,h.Angle,Vector2.One*2*Density);
            DrawLocalHouse(h.House,RoofsOff,LocalLot==i && SelectedPart==FarmValley.Part.Hall,LocalFixture,Density);
            DrawSetTransform(ScreenPoint(h.At),h.Angle,h.Axes*Density);
            DrawAdditions(h,LocalLot==i);
            DrawSetTransform(ScreenPoint(h.At)-h.House.Area.GetCenter().Rotated(h.Angle)*2*Density,h.Angle,Vector2.One*2*Density);
            if(Following!="" && v.History[SeasonIndex].Members.Any(a=>a.Site==i && a.Family==Following))
            {
                DrawRect(h.House.Area.Grow(.4f),new("15252A"),false,3.5f/Density);
                DrawRect(h.House.Area.Grow(.4f),new("90F5EA"),false,1.8f/Density);
            }
            else if(h.House.Built==SeasonIndex+1 && SeasonIndex>0 && Density<8)
                DrawRect(h.House.Area.Grow(.48f),new("FFDA84"),false,1.15f/Density);
            if(!h.House.Occupied && Density<8)
                DrawRect(h.House.Area.Grow(.3f),new("52382C"),false,1.05f/Density);
        }
        DrawSetTransform(Vector2.Zero);
        if(title?.Owner is {} holder)
        {
            void LabelHome(int index,string label,Color color,bool below=false)
            {
                var point=ScreenPoint(v.Lots[index].Door);
                if(!new Rect2(Vector2.Zero,Size).HasPoint(point))return;
                var font=GetThemeDefaultFont();
                var width=font.GetStringSize(label,fontSize:14).X+18;
                var pos=new Vector2(Math.Clamp(point.X-width*.5f,3,Math.Max(3,Size.X-width-3)),point.Y<46 || below && point.Y<Size.Y-46?point.Y+15:point.Y-41);
                DrawCircle(point,6,new("182D2C"));DrawCircle(point,3.7f,color);
                DrawRect(new Rect2(pos,new(width,26)),new("132828F0"));
                DrawRect(new Rect2(pos,new(width,26)),color,false,1);
                DrawString(font,pos+new Vector2(9,18),label,fontSize:14,modulate:color);
            }
            var who=title.Value;
            if(who.Borrowed)LabelHome(holder.Site,$"Owner · {holder.Site+1}",new("80FFE4"),true);
            int home=who.Worker<0?holder.Site:who.Worker;
            LabelHome(home,who.Borrowed?$"Farmer · {home+1}":$"Home {home+1} · {holder.Family}",new("FFE398"));
        }
    }

    private void PaintParcel(FarmValley v,FarmValley.Parcel f,FarmValley.Season a,Rect2 view)
    {
        var random=new Random(v.Seed+f.Id*117);
        float R()=>random.NextSingle();
        bool grazing=FarmValley.Grazing(a.Crop);
        var c=new Color(a.Crop switch{
            "Wheat"=>"D7B45F","Barley"=>"C3AC61","Oats"=>"B8B968","Beans"=>"829D46",
            "Millet"=>"D7A556","Orchard"=>"809749","Hay"=>"96A84B","Goats"=>"8B985C",
            "Sheep"=>"9EAD63","Cattle"=>"82A452",_=>"A1835B"});
        c=c.Darkened(.12f*R()).Lerp(new("BC945C"),Math.Clamp(a.Deficit/520,0,.58f));
        if(grazing || a.Crop=="Hay")
            c=c.Lerp(new("BFA461"),Math.Clamp(1-v.Weather[SeasonIndex]/810,0,.76f));
        DrawColoredPolygon(f.Edge,c);
        float x0=f.X-f.Length/2,y0=f.Y-f.Span/2;
        if(!grazing && a.Crop!="Orchard")
        {
            float step=Density>2?1.5f:Math.Max(3,2.8f/Density);
            for(float y=y0+1.5f;y<y0+f.Span-1;y+=step)
            {
                var row=FarmValley.Line(x0+1,x0+f.Length-1,12,x=>v.FieldPoint(f,x,y));
                DrawPolyline(row,new Color("49361F").Lerp(c,.72f+.21f*R()),Math.Min(2.6f,step*.43f),true);
            }
        }
        else if(a.Crop=="Orchard")
        {
            for(float y=y0+4;y<y0+f.Span-3;y+=7)
            for(float x=x0+4;x<x0+f.Length-3;x+=7)
            {
                var p=v.FieldPoint(f,x,y);
                if(view.HasPoint(p))Tree(p,Math.Min(3.7f,1+a.Age*.57f),(int)x);
            }
        }
        else
        {
            for(int j=0;j<120*f.Area;j++)
            {
                var p=v.FieldPoint(f,x0+4+R()*(f.Length-8),y0+4+R()*(f.Span-8));
                float r=R();
                if(!view.HasPoint(p))continue;
                if(r<a.Cover*.35f) Tree(p,2.5f,j);
                else if(Density>.88f) DrawCircle(p,.5f+r,new("61723830"));
            }
            for(int i=0;i<Math.Min(80,a.Animals-a.Sheltered);i++)
            {
                var p=v.FieldPoint(f,f.X+(R()-.5f)*f.Length*.5f,f.Y+(R()-.5f)*f.Span*.5f);
                if(!view.HasPoint(p)) continue;
                float r=a.Crop=="Cattle"?1:.6f;
                DrawCircle(p+Half*r,r,new("38443299"));
                DrawCircle(p,r,new(i%3==0?"633D24":"EDE4CB"));
                DrawCircle(p+Vector2.Right*r,r*.46f,new("4A3323"));
            }
        }
        if(a.Terrace)
            for(float y=y0+21;y<y0+f.Span-6;y+=21)
            {
                var contour=FarmValley.Line(x0,x0+f.Length,8,x=>v.FieldPoint(f,x,y));
                DrawPolyline(contour,new("706341"),1.7f,true);
                DrawPolyline(contour,new("CCBD88"),.75f,true);
            }
        var ring=f.Edge.Append(f.Edge[0]).ToArray();
        DrawPolyline(ring,new("4F5B32"),1.65f,true);
        DrawPolyline(ring,new("AD985E"),.68f,true);
        random=new Random(v.Seed+f.Id*113);
        for(int j=0;j<f.Edge.Length;j++)
        {
            int kind=random.Next(7);float r=1.3f+R()*2;
            if(kind<3&&view.HasPoint(f.Edge[j])) Tree(f.Edge[j],r,j);
        }
        if(LocalField==f.Id) {DrawPolyline(ring,new("2E3625"),5/Density,true);DrawPolyline(ring,new("FFEF9F"),2.5f/Density,true);}
    }
}

public partial class VillagePlan
{
    internal void DrawLocalHouse(VillageHouse h,bool open,bool chosen,int fixture,float density)
    {
        if(open&&CanOpen(h))
        {
            InteriorSelection=chosen?fixture:-1;
            DrawInterior(h,h.Area,density>7);
            InteriorSelection=-1;
        }
        else Roof(h);
        if(chosen) HighlightDetail(h.Area,density);
    }
}
