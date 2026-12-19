using System;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

internal partial class EmpireCanvas : Control
{
    internal EmpireHistory History=null!;
    internal int City,Date,Layer,Plot=-1;
    internal Action? OnWalkPoint;
    private readonly System.Collections.Generic.Dictionary<int,StreetLocation> locations=[];
    internal StreetLocation? Location=>locations.TryGetValue(City,out var spot)?spot:null;
    internal void ResetLocations()=>locations.Clear();
    private bool StreetMap=>Layer is >=1 and <=9 && !(Layer==7 && villageMap);
    internal void MarkLocation(StreetLocation spot,bool reveal=false)
    {
        locations[City]=spot;
        var point=spot.Position/WalkingPlan.MetresPerUnit;
        if(reveal && StreetMap && !new Rect2(Vector2.Zero,Size).Grow(-20).HasPoint(Screen(point)))
            pan=(new Vector2(500,315)-point)*MapZoom;
        QueueRedraw();
    }
    internal Action<int>? PickCity,PickDistrict;
    internal DistrictView View=new();
    private float zoom=1;
    private Vector2 pan,pressed;
    private bool dragging,moved;
    private Vector2 Focus=>Size/2+pan;
    private float MapZoom=>Math.Min(Size.X/1000,Size.Y/630)*zoom*(Layer==0 || Layer==7 && villageMap?1:.62f);
    private Vector2 World(Vector2 p)=>(p-Focus)/MapZoom+new Vector2(500,315);
    private Vector2 Screen(Vector2 p)=>Focus+(p-new Vector2(500,315))*MapZoom;
    private ImperialYear Year=>History.Years[Date-1];
    private CityLedger Account=>Year.Cities[City];
    private ImperialSite Site=>History.Sites[City];
    private static readonly string[] Roof=["A96949","AD7756","855747","934D39","A37A51","9C6044","6B5850","865542"];
    private static readonly string[] Tints=["C1AA7B","DD993B","367787","8F4D35","4F834F","735080","913946","567648"];
    private static readonly string[] Field=["B9AE61","A9A756","C1A35D","859650","A69A50","A79D61","C8AC68"];
    private static readonly string[] Use=["Residential","Market","River wharves","Kilns and dye works","Garden ward","Guild quarter","Court precinct","Old village"];
    internal static string Kind(Quarter q)=>Use[(int)q.Kind];
    private static int Hash(int a,int b)
    {
        uint x=unchecked((uint)a*2654435761u+(uint)b*2246822519u);
        x=(x^(x>>15))*0x7feb352d;
        return (int)((x^(x>>14))&0x7fffffff);
    }
    private void Fill(Vector2 a,Vector2 b,Vector2 c,Vector2 d,string ink)=>DrawColoredPolygon([a,b,c,d],new Color(ink));
    private void Stroke(Vector2 a,Vector2 b,string ink,float w=1)=>DrawLine(a,b,new Color(ink),w,true);
    private void Dot(Vector2 a,float r,string ink)=>DrawCircle(a,r,new Color(ink));
    private void Label(Vector2 p,string text,int size,string ink="F8EDD4",bool selected=false)
    {
        var font=GetThemeDefaultFont();
        var width=font.GetStringSize(text,fontSize:size).X;
        var box=new Rect2(p.X-width/2-7,p.Y-size-2,width+14,size+9);
        DrawRect(box,new Color(selected?"183F48":"162C30EB"));
        if(selected)DrawRect(box,new Color("F9CC77"),false,1);
        DrawString(font,p-new Vector2(width/2,0),text,fontSize:size,modulate:new Color(ink));
    }
    private void Tree(Vector2 at,float r,int seed)
    {
        Dot(at+new Vector2(1,1)*r*.6f,r*.96f,"51663C");
        Dot(at,r,seed%2==0?"617841":"476C46");
        Dot(at-new Vector2(.25f,.3f)*r,r*.68f,seed%3==0?"849451":"738949");
    }
    private void Ripples(int n)
    {
        var r=new Random(History.Seed);
        for(int k=0;k<n;k++)
        {
            var a=new Vector2(r.Next(-240,1240),r.Next(-100,740));
            Stroke(a,a+new Vector2(r.Next(4,18),0),k%3==0?"A4DBCC62":"376E746B",.7f);
        }
    }
    private static float Coast(float y)=>882+19*MathF.Sin(y/57)+13*MathF.Cos(y/27)+5*MathF.Sin(y/9);
    private void Land()
    {
        for(int y=-200;y<820;y+=6)
        {
            float a=Coast(y),b=Coast(y+6);
            Fill(new(-500,y),new(a,y),new(b,y+6),new(-500,y+6),"9CA05F");
            Stroke(new(a,y),new(b,y+6),"E3CB8B",4);
        }
    }
    private Vector2 TownPoint(int i)=>new(History.Sites[i].X,History.Sites[i].Y);
    private Vector2[] CountryLine(int i)
    {
        var r=History.Routes[i];
        var a=TownPoint(r.From);var b=TownPoint(r.To);
        var pts=new Vector2[25];
        for(int p=0;p<=24;p++)
        {
            float f=p/24f;
            pts[p]=a.Lerp(b,f)+(b-a).Normalized().Orthogonal()*
                (MathF.Sin(f*Mathf.Pi)*(6*MathF.Sin(11*f+i)+4*MathF.Cos(17*f)+
                (r.Mode==TradeRouteMode.Sea?78:0)));
        }
        return pts;
    }
    private void Country()
    {
        Ripples(1900);Land();
        var lines=Enumerable.Range(0,History.Routes.Length).Select(CountryLine).ToArray();
        // This small-scale map uses field symbols. Keep their entire footprint
        // clear of the actual winding roads and waterways, including bends.
        bool ClearForField(Vector2 centre)
        {
            foreach(var line in lines)
            for(int j=1;j<line.Length;j++)
            {
                var a=line[j-1];var b=line[j];
                if(Math.Min(a.X,b.X)>centre.X+14 || Math.Max(a.X,b.X)<centre.X-14 ||
                   Math.Min(a.Y,b.Y)>centre.Y+14 || Math.Max(a.Y,b.Y)<centre.Y-14)continue;
                if(Geometry2D.GetClosestPointToSegment(centre,a,b).DistanceSquaredTo(centre)<196)return false;
            }
            return true;
        }
        var rng=new Random(History.Seed^733);
        for(int k=0;k<4200;k++)
        {
            float x=rng.Next(-85,885),y=rng.Next(-40,690);
            if(x>Coast(y)-9)continue;
            float wave=MathF.Sin(x*.023f+y*.036f)+MathF.Cos(y*.061f-x*.018f);
            if(x<160 && wave>-.4f)
            {
                var p=new Vector2(x,y);
                float w=4+rng.Next(10);
                DrawColoredPolygon([p-Vector2.Right*w,p-Vector2.Down*w*1.4f,p+Vector2.Right*w],new("746D51"));
                DrawColoredPolygon([p-Vector2.Right*w,p-Vector2.Down*w*1.4f,p+Vector2.Down],new("B1A47D"));
            }
            else if(wave>.6f || x<260 && wave>-.8f)Tree(new(x,y),rng.Next(2,6),k);
            else if(wave<-.4f)
            {
                var p=new Vector2(x,y);
                if(ClearForField(p+new Vector2(7,2.5f)))
                    Fill(p,p+new Vector2(13,-2),p+new Vector2(14,5),p+new Vector2(2,7),Field[k%Field.Length]);
            }
        }
        for(int i=0;i<History.Routes.Length;i++)
        {
            var r=History.Routes[i];var e=Year.Edges[i];
            var pts=lines[i];
            if(r.Mode==TradeRouteMode.River)
            {
                DrawPolyline(pts,new("D8C78B"),9,true);DrawPolyline(pts,new("48888B"),5,true);
            }
            if(r.Mode==TradeRouteMode.Road)
            {
                DrawPolyline(pts,new("756A48"),4,true);DrawPolyline(pts,new("D9BA80"),2,true);
            }
            if(r.Mode==TradeRouteMode.Sea)DrawPolyline(pts,new("B0D4BE"),1.6f,true);
            if(e.Load>0)
            {
                DrawPolyline(pts,new("1F4753"),1+Math.Min(5,MathF.Sqrt(e.Load)/400),true);
                for(int p=3;p<24;p+=5)Dot(pts[p],1.6f,"FFE4A1");
            }
            if(e.Closed)
            {
                var p=pts[12];
                Stroke(p-new Vector2(6,6),p+new Vector2(6,6),"B12F26",4);
                Stroke(p-new Vector2(-6,6),p+new Vector2(-6,6),"B12F26",4);
            }
        }
        for(int i=0;i<EmpireHistory.Count;i++)
        {
            var p=TownPoint(i);
            if(History.Sites[i].Port)Stroke(p,new Vector2(Coast(p.Y),p.Y),"48888B",7);
            int people=Year.Cities[i].Next;
            float radius=4+MathF.Sqrt(people)/86;
            if(i==City)DrawCircle(p,radius+6,new("FFE4A1"),false,3,true);
            Dot(p,radius+2,"3F3425");
            Dot(p,radius,i==History.Seat?"F2C45C":people>150000?"B05332":"E7CA92");
            Dot(p,radius*.44f,"773A2F");
            if(i==History.Seat)
            {
                Stroke(p,p-Vector2.Down*28,"44301C",2);
                DrawColoredPolygon([p+new Vector2(0,-28),p+new Vector2(17,-24),p+new Vector2(0,-19)],new("992D2E"));
            }
        }
        DrawSetTransform(Vector2.Zero);
        for(int i=0;i<EmpireHistory.Count;i++)
        {
            var p=Screen(TownPoint(i));
            float radius=6+MathF.Sqrt(Year.Cities[i].Next)/86;
            Label(p+new Vector2(0,17+radius*MapZoom),History.Sites[i].Name,i==City?16:14,i==City?"FFDD8C":"F7EBCD",i==City);
            if(zoom>1.45f)Label(p+new Vector2(0,43+radius*MapZoom),Year.Cities[i].Next.ToString("N0"),13);
        }
    }

    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero,Size),new("467F86"));
        if(History==null || Size.X<1 || Size.Y<1)return;
        if(Layer==10){DrawClimate();return;}
        DrawSetTransform(Focus-new Vector2(500,315)*MapZoom,0,Vector2.One*MapZoom);
        if(Layer==0)Country();else if(Layer==7 && villageMap)VillageDetail();else CityMap();
        if(StreetMap && Location is {} spot)
        {
            DrawSetTransform(Vector2.Zero);
            var at=Screen(spot.Position/WalkingPlan.MetresPerUnit);
            var forward=Vector2.Up.Rotated(-spot.Yaw);
            Dot(at,10,"102736");
            Dot(at,7,"F6FCF5");
            Dot(at,5,"008C88");
            DrawColoredPolygon([at+forward*18,at+forward*7+forward.Orthogonal()*5,
                at+forward*7-forward.Orthogonal()*5],new Color("F6FCF5"));
            Label(at+new Vector2(0,-24),"3D",13,"9DF5E6",true);
        }
    }
    internal void ResetLens(){zoom=1;pan=Vector2.Zero;Plot=-1;QueueRedraw();}
    public override void _GuiInput(InputEvent e)
    {
        if(Layer==10){ClimateInput(e);return;}
        if(e is InputEventMouseMotion motion && dragging)
        {
            if(pressed.DistanceTo(motion.Position)>4)moved=true;
            if(moved)
            {
                var extent=Size*(zoom-1)/2*(Layer==8?1.4f:1);
                pan=(pan+motion.Relative).Clamp(-extent,extent);QueueRedraw();
            }
        }
        if(e is not InputEventMouseButton b)return;
        if(b.ButtonIndex==MouseButton.Right && b.Pressed){ResetLens();if(Layer==7)SelectBuilding?.Invoke(-1);else PickDistrict?.Invoke(-1);}
        if(b.ButtonIndex==MouseButton.Left)
        {
            if(b.Pressed){pressed=b.Position;dragging=true;moved=false;return;}
            if(!dragging)return;
            dragging=false;
            if(moved || !new Rect2(Vector2.Zero,Size).HasPoint(b.Position))return;
            if(StreetMap)
            {
                var target=StreetWorld.InBounds(World(b.Position)*WalkingPlan.MetresPerUnit);
                MarkLocation(new(target,Location?.Yaw??0,Location?.Pitch??-.04f));
                OnWalkPoint?.Invoke();
            }
            if(Layer==8){PickWalk(b.Position);return;}
            if(Layer==7){PickBuilding(b.Position);return;}
            var p=World(b.Position);
            if(Layer==0)
            {
                int nearest=Enumerable.Range(0,EmpireHistory.Count).MinBy(i=>p.DistanceSquaredTo(TownPoint(i)));
                PickCity?.Invoke(nearest);
                return;
            }
            Prepare();
            Plot=Array.FindIndex(outlines,poly=>Geometry2D.IsPointInPolygon(p,poly));
            PickDistrict?.Invoke(Plot);QueueRedraw();
        }
        if(b.Pressed && b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            var at=World(b.Position);
            zoom=Math.Clamp(zoom*(b.ButtonIndex==MouseButton.WheelUp?1.35f:1/1.35f),1,Layer==8?24:10);
            var extent=Size*(zoom-1)/2;
            pan=(pan+b.Position-Screen(at)).Clamp(-extent,extent);
            QueueRedraw();
        }
    }
}
