using System;
using Godot;

public partial class ExploreMap
{
    private readonly System.Collections.Generic.List<(Rect2 Area,Vector2 Point)> workMarkers=[];
    private Vector2 WorksPoint(Vector2 cursor)
    {
        foreach(var mark in workMarkers)if(mark.Area.HasPoint(cursor))return mark.Point;
        return MapPoint(cursor);
    }
    private void DrawWorks(FarmValley v,Rect2 view)
    {
        workMarkers.Clear();
        var w=v.Works[SeasonIndex];
        for(int i=0;i<3;i++)
        {
            var lot=v.Woods[i];
            if(!view.Intersects(lot.Bounds))continue;
            DrawColoredPolygon(lot.Edge,new(i==0?"758450":i==1?"86934E":"709255"));
            var rng=new Random(v.Seed*527+i);
            int capacity=v.Forest[i],adult=w.Mature[i];
            int columns=Math.Max(1,(int)MathF.Round(MathF.Sqrt(capacity*lot.Length/lot.Span)));
            int rows=(capacity+columns-1)/columns;
            float size=Math.Clamp(.55f*Math.Min(lot.Length/columns,lot.Span/rows),1.8f,7);
            // Stable positions on rewind. The most recent felling is the smallest cohort.
            int cohort=SeasonIndex,young=w.Cut[i];
            float[] scale=new float[capacity];
            for(int n=0;n<capacity-adult;n++)
            {
                while(n>=young && cohort>0)young+=v.Works[--cohort].Cut[i];
                // Fell the oldest tree first, retaining the same location until it matures.
                int index=(w.Harvested[i]-1-n)%capacity;
                scale[index]=.06f+.9f*(SeasonIndex-cohort)/FarmValley.Rotation[i];
            }
            for(int n=0;n<capacity;n++)
            {
                float x=lot.X+lot.Length*((n%columns+.25f+.5f*rng.NextSingle())/columns-.5f);
                float y=lot.Y+lot.Span*((n/columns+.25f+.5f*rng.NextSingle())/rows-.5f);
                var p=v.Warp(x,y);
                float r=size*(.75f+.38f*rng.NextSingle());
                if(scale[n]>0)
                {
                    DrawCircle(p,r*.31f,new("785836"));
                    DrawCircle(p-Half*.32f,r*.2f,new("DEB678"));
                    r*=scale[n];
                    if(r<size*.13f)continue;
                }
                Tree(p,r,i==0?3:i==1?0:4);
                if(i==0)Tree(p-new Vector2(0,.35f*r),r*.62f,1);
            }
            DrawPolyline([..lot.Edge,lot.Edge[0]],new(Report==3+i?"FFE296":"53633D"),Report==3+i?2/Density:1,true);
        }
        void Beam(Vector2 a,Vector2 b,float width,string hex)=>DrawLine(a,b,new(hex),width,true);
        void Box(float x,float y,float sx,float sy,string hex)=>DrawRect(new(x,y,sx,sy),new(hex));
        if(w.Stage>=1)
        {
            var p=v.Intake;
            var tangent=(v.Warp(-774,v.Channel(-774))-v.Warp(-786,v.Channel(-786))).Normalized();
            var cross=tangent.Orthogonal()*(v.Width*.5f+2);
            if(w.Stage>=4)
            {
                float fill=w.Stored/FarmValley.Capacity;
                // Taper the backwater into the channel at its upstream end.
                var pool=FarmValley.Line(-855,-780,2,x=>v.Warp(x,v.Channel(x)));
                for(int layer=2;layer>=0;layer--)
                for(int j=1;j<pool.Length;j++)
                {
                    float t=(float)j/(pool.Length-1);
                    float radius=v.Width*.46f+fill*(7*t+2*MathF.Sin(t*4));
                    var centre=pool[j]-tangent*radius;
                    DrawCircle(centre,radius+.65f*layer,new(layer==2?"527559":layer==1?"39716F":"58949C"));
                }
                for(int j=1;j<pool.Length-5;j++)
                {
                    var centre=pool[j]+cross*(MathF.Sin(j*13)*.7f);
                    Beam(centre,centre+tangent*(1+j%4),.28f,"BAE6DA86");
                }
                cross*=1.45f;
            }
            Beam(p-cross,p+cross,w.Stage>=4?6:2,"4A4136");
            Beam(p-cross,p+cross,w.Stage>=4?4:1,"C79759");
            for(int j=-5;j<=5;j++)
            {
                var peg=p+cross*j/5;
                DrawCircle(peg,w.Stage>=4?.72f:.4f,new("63422C"));
            }
            if(w.Released>0)for(int j=-2;j<=2;j++)
            {
                var gate=p+cross*j*.1f;
                Beam(gate+tangent*3,gate+tangent*(6+Math.Abs(j)) ,.55f,"B0ECE5");
            }
        }
        if(w.Stage>=2)
        {
            DrawSetTransform(ScreenPoint(v.MineSite.Centre),0,Vector2.One*Density);
            DrawCircle(Vector2.Zero,13,new("927C58"));
            for(int j=0;j<13;j++)
            {
                var p=Vector2.Right.Rotated(j*.41f+2)*8;
                DrawCircle(p,3+j%3,new("594F44"));
                DrawCircle(p-Half*1.6f,2+j%3,new(j%2==0?"998D79":"A89B84"));
            }
            Box(-4,-4,8,7,"251F1C");
            for(int j=-1;j<=1;j+=2)
            {
                Box(j*4-.6f,-4,1.2f,8,"654027");
                Box(j*4-.5f,-4,.45f,8,"CE945A");
                Beam(new(j*4,-1),new(j*1.3f,-4),.7f,"996238");
            }
            Box(-5,-5,10,1.5f,"AE7845");
            Box(-5,-5,10,.35f,"E7B478");
            for(int j=0;j<6;j++)Box(-2,3+j*1.5f,4,.44f,"6C4731");
            Box(-1.4f,2,.32f,10,"453B33");Box(1.1f,2,.32f,10,"453B33");
            if(w.Ore>0){Box(-1.7f,6,3.4f,2.5f,"563D28");Box(-1.4f,6,2.8f,1.8f,"B86636");}
        }
        if(w.Stage>=3)
        {
            DrawSetTransform(ScreenPoint(v.MillSite.Centre),0,Vector2.One*Density);
            var random=new Random(v.Seed);
            for(int n=0;n<86;n++)
            {
                var tuft=Vector2.Right.Rotated(n*2.4f)*random.NextSingle()*12;
                DrawCircle(tuft,1+random.NextSingle()*2,new("B19A6488"));
            }
            DrawCircle(Vector2.Zero,8,new("B9A164"));
            DrawCircle(new(2,3),6,new("51422888"));
            DrawColoredPolygon([new(-5,5),new(-3,-5),new(3,-5),new(5,5)],new("EBD7A5"));
            DrawColoredPolygon([new(2,5),new(1,-5),new(3,-5),new(5,5)],new("BC9266"));
            Box(-1,2,2,3,"543728");
            Box(-.8f,2.3f,1.5f,2.7f,"885235");
            for(int i=0;i<4;i++)Box(-.75f+i*.38f,2.3f,.09f,2.7f,"593C29");
            for(int i=0;i<5;i++)Box(5.5f,2+i*.55f,3.4f,.47f,i%2==0?"714827":"99683D");
            Box(-2.7f,-1,.9f,1.35f,"463827");
            DrawColoredPolygon([new(-5,-4),new(0,-8),new(5,-4)],new("96452B"));
            Beam(new(-5,-4),new(5,-4),.5f,"5C3926");
            var hub=new Vector2(0,-2);
            for(int i=0;i<4;i++)
            {
                var d=Vector2.Right.Rotated((w.Grinding?.57f+SeasonIndex*.38f:0)+i*Mathf.Pi/2);
                var edge=d.Orthogonal()*1.75f;
                DrawColoredPolygon([hub+d*3,hub+d*9,hub+d*9+edge,hub+d*3+edge],new(w.Grinding?"FFF0C3":"AA946C"));
                Beam(hub,hub+d*9.4f,.38f,"694327");
                for(int j=3;j<=9;j+=2)Beam(hub+d*j,hub+d*j+edge,.13f,"926A40");
            }
            DrawCircle(hub,.87f,new("4E3523"));
            DrawCircle(hub,.47f,new("ECB666"));
        }
        DrawSetTransform(Vector2.Zero);
        if(Report==0)return;
        void Mark(Vector2 place,string text,int id)
        {
            if(Report!=1 && Report!=id && !(Report==2 && id<=5))return;
            if(Report==id && Density>3)return;
            var p=ScreenPoint(place);
            DrawCircle(p,6,new("17252C")); DrawCircle(p,3,new("F9D27E"));
            var font=GetThemeDefaultFont();
            var s=font.GetStringSize(text,fontSize:14);
            var rect=new Rect2(p-new Vector2(s.X*.5f+8,35),new(s.X+16,24));
            foreach(var mark in workMarkers)
                if(mark.Area.Intersects(rect.Grow(1)))rect.Position=new(rect.Position.X,p.Y+10);
            workMarkers.Add((rect,place));
            DrawRect(rect,new("102530ED"));DrawRect(rect,new("C0AA72"),false,1);
            DrawString(font,rect.Position+new Vector2(8,17),text,fontSize:14,modulate:new Color("FFF0CC"));
        }
        for(int i=0;i<3;i++) Mark(v.Woods[i].Centre,$"{FarmValley.Species[i]} · {w.Mature[i]}",i+3);
        if(w.Stage>=2 || Report==6)Mark(v.MineSite.Centre,w.Stage>=2?"Iron mine":"Mine site",6);
        if(w.Stage>=3 || Report==7)Mark(v.MillSite.Centre,w.Stage>=3?"Windmill":"Mill site",7);
        if(w.Stage>=1 || Report==8)Mark(v.Intake,w.Stage>=4?"Dam":w.Stage>=1?"Weir":"Intake site",8);
        DrawSetTransform(ScreenPoint(Vector2.Zero),0,Vector2.One*Density);
    }
}
