using Godot;
using System.Linq;
using System;

public partial class ExploreMap
{
    private void DrawDelta(CityPlan plan,Action<Vector2,float> grove)
    {
        var rnd=new Random(plan.Seed+143);
        float R()=>rnd.NextSingle();
        void Line(Vector2 a,Vector2 b,string ink,float width)=>DrawLine(a,b,new(ink),width,true);
        foreach((float extra,string paint) in new[]{(6,"837644"),(4,"E2CA8B"),(1,"7DA595"),(-5,"508B86"),(-12,"34767D")})
        {
            Vector2 Bank(float x,int side)=>plan.Shore(x,side)+Vector2.Down*(side*(extra+MathF.Sin(x/6)*1.2f));
            var upper=FarmValley.Line(-1250,1250,5,x=>Bank(x,-1));
            var lower=FarmValley.Line(1250,-1250,5,x=>Bank(x,1));
            DrawColoredPolygon([..upper,..lower],new(paint));
        }
        for(int i=0;i<950;i++)
        {
            float x=(R()*1140-570)*(plan.Hub?1.9f:1);
            var p=plan.Band(x,R()*148-74);
            Line(p,p+new Vector2(2+R()*13,R()-.5f),i%3==0?"E3E1BA60":"154F593F",.85f);
        }
        foreach((float extra,string ink) in new[]{(7,"7BA695"),(3,"D0B97B"),(0,"A7A46A")})
        {
            Vector2 Edge(float x,int side)=>plan.Island(x,side)+Vector2.Down*side*(extra+1.3f*MathF.Sin(x*.15f));
            var left=FarmValley.Line(-149,149,5,x=>Edge(x,-1));
            var right=FarmValley.Line(149,-149,5,x=>Edge(x,1));
            DrawColoredPolygon([..left,plan.Centre+Vector2.Right*(172+extra),..right,plan.Centre+Vector2.Left*(168+extra)],new(ink));
        }
        for(int i=0;i<220;i++)
        {
            int side=i%2==0?-1:1;
            var p=plan.Shore(R()*960-480,side);
            if(MathF.Abs(p.X)>22)Line(p,p+new Vector2(1,-2-R()*4),"657035",1.4f);
        }
        // Until the market and quay take their sites, this is a wooded gravel bar.
        for(int i=0;i<130;i++)
        {
            float x=R()*278-139;
            float y=R()*64-32;
            float r=2+R()*5;
            if(Math.Abs(x)<12 || Math.Abs(y)<7)continue;
            var at=plan.Centre+new Vector2(x,y);
            if(plan.Peak>=900 && Math.Abs(x)<53)continue;
            if(plan.Wards.Exists(w=>w.Stage>0 && w.Footprint.Grow(7).HasPoint(at)))continue;
            grove(at,r);
        }
    }
    private void DrawFreight(CityPlan plan)
    {
        var c=plan.SupplyYear;
        void Line(Vector2 a,Vector2 b,string ink,float width)=>DrawLine(a,b,new(ink),width,true);
        if(plan.Wards[1].Stage==0 && c.River>0)
        {
            var landing=plan.Island(18,-1);
            Line(landing+Vector2.Down*12,landing-Vector2.Down*9,"543E27",6);
            Line(landing+Vector2.Down*12,landing-Vector2.Down*9,"B99058",4);
        }
        foreach(int side in new[]{-1,1})
        {
            int stage=plan.Wards[1].Stage;
            if(stage>0 && (stage==2 || side<0))
            {
            float span=stage==1?15:36;
            var pier=plan.Island(95,side);
            var tip=pier+Vector2.Down*side*10;
            Line(pier-Vector2.Down*side*20,tip,"67452C",9);
            Line(pier-Vector2.Down*side*20,tip,"B78B52",6);
            Line(tip+Vector2.Left*span,tip+Vector2.Right*span,"583927",8);
            Line(tip+Vector2.Left*span,tip+Vector2.Right*span,"B58B5C",5);
            for(int i=-3;i<=3;i++)DrawCircle(tip+Vector2.Right*i*span/3,1.6f,new("4E3226"));
            }
            if(c.Road>0 && (side<0 || plan.RoadGrade>=2))
            {
                var cart=new Vector2(0,side*230);
                DrawRect(new(cart-new Vector2(6,7),new Vector2(12,14)),new("553525"));
                DrawRect(new(cart-new Vector2(4,6),new Vector2(8,12)),new("D59547"));
                for(int j=0;j<3;j++)DrawCircle(cart+Vector2.Down*(j*4-4),2.5f,new("FFE39E"));
                for(int j=0;j<2;j++)DrawCircle(cart+new Vector2(j*7-3,-side*12),3,new("63452D"));
            }
        }
        if(c.River<=0 || plan.Network)return;
        void Boat(Vector2 p,int d)
        {
            var a=Vector2.Right*d;
            var b=Vector2.Down;
            DrawColoredPolygon([p-a*17,p-a*11-b*6,p+a*10-b*6,p+a*19,p+a*10+b*6,p-a*11+b*6],new("412F25"));
            Line(p-a*11,p+a*11,"BD8A51",8);
            for(int j=-2;j<=2;j++)Line(p+a*j*4-b*3,p+a*j*4+b*3,"F9D687",2.7f);
            Line(p-a*18,p-a*30-b*3,"D8EAD485",1.4f);
            Line(p-a*18,p-a*30+b*4,"D8EAD485",1.4f);
        }
        Boat(plan.Band(-275,-8),1);
        if(c.River>9000)Boat(plan.Band(263,15),-1);
        if(c.River>20000)Boat(plan.Band(-380,18),1);
        if(c.River>45000)Boat(plan.Band(392,-19),-1);
        if(plan.Hub && c.River>85000)
        {
            Boat(plan.Band(-583,26),1);Boat(plan.Band(544,-10),-1);
            if(c.River>200000)
            {
                Boat(plan.Band(-722,-22),1);Boat(plan.Band(697,18),-1);
                Boat(plan.Band(-476,-45),1);Boat(plan.Band(470,44),-1);
            }
        }
    }
    private void DrawWards(CityPlan plan,Action<Vector2,float> grove)
    {
        foreach(var w in plan.Wards)
        {
            if(w.Stage==0)continue;
            var b=w.Bounds;
            var p=b.GetCenter();
            var size=b.Size;
            var origin=Size/2-planEye*PlanScale;
            DrawSetTransform(origin+p*(1-w.Scale)*PlanScale,0,Vector2.One*(PlanScale*w.Scale));
            void Path(Vector2 from,Vector2 to,string ink,float width)=>DrawLine(p+from,p+to,new(ink),width,true);
            void Shed(float x,float y,float width,float depth,string roof)
            {
                var area=new Rect2(p+new Vector2(x-width/2,y-depth/2),new(width,depth));
                DrawRect(new(area.Position+new Vector2(2,3),area.Size),new("3B251B80"));
                DrawRect(area.Grow(1),new("553525"));
                DrawRect(area,new(roof));
                DrawRect(new(area.Position,new Vector2(width,depth*.45f)),new Color(roof).Lightened(.33f));
                Path(new(x-width/2,y),new(x+width/2,y),"442C21",1);
                for(int j=4;j<width;j+=6)Path(new(x-width/2+j,y-depth/2),new(x-width/2+j,y+depth/2),"4E2F235A",.7f);
            }
            if(w.Role==CityPlan.Function.Court)
            {
                DrawRect(b.Grow(2),new("594A42"));
                DrawRect(b,new("CFBA89"));
                Shed(0,-12,64,14,"515F78");
                if(w.Stage==2)
                {
                    Shed(-29,6,13,31,"414D65");
                    Shed(29,6,13,31,"414D65");
                    for(int i=-1;i<=1;i++)
                    {
                        DrawCircle(p+new Vector2(i*28,-12),9,new("DDD7BB"));
                        DrawCircle(p+new Vector2(i*28,-12),6,new("414A68"));
                    }
                }
                Path(new(0,-10),new(0,-38),"433833",2);
                Path(new(0,-35),new(16,-35),"EBAD35",7);
            }
            else if(w.Role==CityPlan.Function.Harbour)
            {
                Path(new(-41,0),new(41,0),"523F2D",13);
                Path(new(-41,0),new(41,0),"C89556",9);
                for(int j=-1;j<=1;j++)
                {
                    var edge=new Vector2(32*j,0);
                    var across=Vector2.Down*Math.Sign(p.Y);
                    Path(edge+across*22,edge-across*7,"7C5536",6);
                    Path(edge+across*22,edge-across*7,"D4AF79",4);
                }
                Shed(-17,-4,18,10,"975632");
                if(w.Stage==2)Shed(16,-4,19,10,"975632");
            }
            else if(w.Role is CityPlan.Function.Common or CityPlan.Function.EastGreen)
            {
                DrawRect(b.Grow(2),new("617140"));
                DrawRect(b,new("95AD5B"));
                foreach(int s in new[]{-1,1})
                {
                    Path(new(-size.X/2,s*size.Y*.44f),new(size.X/2,-s*size.Y*.44f),"E3CA87",3);
                    Path(new(-size.X/2,0),new(size.X/2,0),"DFC384",4);
                }
                var random=new Random(plan.Seed);
                for(int i=0;i<46;i++)
                {
                    var pos=new Vector2(random.NextSingle()-.5f,random.NextSingle()-.5f);
                    if(Math.Abs(pos.Y)<.095f || Math.Abs(Math.Abs(pos.X)-Math.Abs(pos.Y))<.11f)continue;
                    grove(p+pos*size,4+random.NextSingle()*4);
                }
                DrawCircle(p,9,new("E3D29D"));
                DrawCircle(p,6,new("6F7057"));
                DrawCircle(p,4,new("84B9B4"));
            }
            else if(w.Role==CityPlan.Function.Tannery)
            {
                DrawRect(b,new("BEA074"));
                Path(new(-40,0),new(40,0),"F1D59B",5);
                for(int i=-2;i<=2;i++)
                {
                    var vat=p+new Vector2(i*14,-12);
                    DrawCircle(vat,6,new("533724"));
                    DrawCircle(vat,4,new(i%2==0?"933E24":"CE9052"));
                }
                Shed(-16,12,30,12,"804129");
                Shed(16,12,23,12,"735446");
            }
            else if(w.Role==CityPlan.Function.Mills)
            {
                DrawRect(b,new("BBA273"));
                Path(new(-49,0),new(49,0),"E5CE9C",5);
                int span=w.Stage==1?0:1;
                for(int i=-span;i<=span;i++)
                {
                    float x=i*31;
                    var wheel=p+(plan.Shore(p.X+x*w.Scale,1)-Vector2.Down*6-p)/w.Scale;
                    DrawLine(wheel,p+new Vector2(x,-11),new("774923"),6,true);
                    DrawCircle(wheel,8,new("533823"));
                    DrawCircle(wheel,6,new("BA8151"));
                    for(int j=0;j<4;j++)
                    {
                        var spoke=Vector2.Right.Rotated(j*Mathf.Pi/4)*8;
                        DrawLine(wheel-spoke,wheel+spoke,new("4F341C"),1.6f,true);
                    }
                    Shed(x,-12,23,15,"92482D");
                    Shed(x,12,20,12,"A87537");
                }
            }
            else if(w.Role==CityPlan.Function.Industry)
            {
                DrawRect(b.Grow(1),new("886544"));
                DrawRect(b,new("BD965D"));
                foreach(int side in new[]{-1,1})
                {
                    Shed(-size.X*.25f,side*size.Y*.3f,size.X*.4f,15,"8E472A");
                    for(int j=0;j<5;j++)
                    {
                        var log=new Vector2(6,side*(size.Y*.21f+j*3));
                        Path(log,log+new Vector2(17+j%2*3,0),"684325",2.6f);
                        Path(log,log+new Vector2(17+j%2*3,0),"D3A563",1);
                    }
                    if(plan.HasBrick)
                    {
                        var kiln=p+new Vector2(35,side*14);
                        DrawCircle(kiln,9,new("933B21"));DrawCircle(kiln,5,new("543022"));
                    }
                    else Shed(size.X*.34f,side*size.Y*.25f,11,18,"714332");
                }
                Path(new(-size.X/2,0),new(size.X/2,0),"D9BB85",6);
                if(plan.Site==CityPlan.Ground.Delta)
                {
                    var launch=p+(plan.Shore(p.X,1)-p)/w.Scale;
                    DrawLine(p,launch-Vector2.Down*15,new("5B402E"),10,true);
                    DrawLine(p,launch-Vector2.Down*15,new("BB8C59"),7,true);
                    DrawColoredPolygon([p+new Vector2(-5,-20),p+new Vector2(5,-20),p+new Vector2(8,3),p+new Vector2(0,23),p+new Vector2(-8,3)],new("56371F"));
                    for(int j=-15;j<=10;j+=4)Path(new(-5,j),new(5,j),"D9A561",1.7f);
                }
            }
            else
            {
                DrawRect(b,new(w.Role==CityPlan.Function.Market?"D9BD80":"B89864"));
                foreach(int side in new[]{-1,1})
                {
                    if(w.Role==CityPlan.Function.Market)
                    {
                        for(int i=0;i<(plan.SupplyYear.Shortage>0?2:plan.Fortified?6:4);i++)
                        {
                            var corner=p+new Vector2(-37+i*13,side*14-5);
                            DrawRect(new(corner+new Vector2(1,2),new Vector2(11,11)),new("694329"));
                            for(int k=0;k<4;k++)DrawRect(new(corner+Vector2.Right*k*2.7f,new Vector2(2.7f,10)),
                                new(k%2==0?"FFF1BE":i%3==1?"307977":"B9402C"));
                        }
                    }
                    else if(plan.SupplyYear.Capacity>0)
                    {
                        string colour=plan.HasBrick?"A7432B":plan.HasStone?"4B5D67":"75462D";
                        Shed(-20,side*14,32,13,colour);
                        if(w.Stage==2)Shed(20,side*14,32,13,colour);
                    }
                }
                Path(new(-size.X/2-8,0),new(size.X/2+8,0),"E1C995",5);
            }
            if(w==ChosenWard)DrawRect(b.Grow(2),new("B8FFF6"),false,2.5f/PlanScale);
            DrawSetTransform(origin,0,Vector2.One*PlanScale);
        }
    }
    private void DrawWardNames(CityPlan plan,Vector2 origin,float z)
    {
        var font=GetThemeDefaultFont();
        var taken=new System.Collections.Generic.List<Rect2>();
        void Tag(Vector2 point,string name,string ink,bool small=false)
        {
            int px=small?12:14;
            float width=font.GetStringSize(name,fontSize:px).X+16;
            var anchor=(origin+point*z).Round();
            if(anchor.X<width/2 || anchor.X>Size.X-width/2 || anchor.Y<13 || anchor.Y>Size.Y-13 ||
                anchor.Y<88 && anchor.X<230+width/2)return;
            var bounds=new Rect2(anchor-new Vector2(width/2,11),new Vector2(width,22));
            if(taken.Any(r=>r.Intersects(bounds.Grow(3))))return;
            taken.Add(bounds);
            DrawRect(bounds,new("132A2CE6"));
            DrawRect(new(bounds.Position,new Vector2(3,22)),new(ink));
            DrawString(font,bounds.Position+new Vector2(9,16),name,fontSize:px,modulate:new("FFF2D6"));
        }
        if(planZoom<2.6f)
        {
            foreach(var ward in plan.Wards)
            {
                if(ward.Stage==0)continue;
                if(plan.FrameFactor>1 && planZoom<1.4f && ward.Exchange==0 &&
                    ward.Role is not (CityPlan.Function.Market or CityPlan.Function.Grain))continue;
                string tint=ward.Role switch {CityPlan.Function.Common=>"A1CF69",CityPlan.Function.Grain=>"75DAD6",
                    CityPlan.Function.Industry=>"FF8C62",_=>"FFD36C"};
                float offset=ward.Role==CityPlan.Function.Harbour?23:ward.Footprint.Size.Y/2-7;
                Tag(ward.Bounds.GetCenter()+Vector2.Down*offset,ward.Name,tint,ward.Stage==1);
            }
            if(HousingLayer==5 && planZoom>=plan.FrameFactor)
            {
                foreach(var area in plan.Plots.Where(p=>p.Home && p.Built).GroupBy(p=>p.Quarter))
                {
                    if(area.Count()<5)continue;
                    // Anchor each caption in the densest cluster of its own period.
                    var anchor=area.OrderByDescending(p=>area.Count(q=>p.At.DistanceSquaredTo(q.At)<60*60)).First();
                    Tag(anchor.At,plan.QuarterName(area.Key),QuarterInks[area.Key]);
                }
            }
            if(plan.Site==CityPlan.Ground.Delta)
            {
                if(HousingLayer==2 && plan.Peak>=3700 && planZoom>=plan.FrameFactor)
                {
                    Tag(plan.Bank(115,-1,2),"Northbank homes","F2D8AE",true);
                    Tag(plan.Bank(-137,1,2),"Southbank homes","F2D8AE",true);
                }
                if(plan.SupplyYear.River>0 || plan.SupplyYear.Blocked)Tag(plan.Band(-312,-35),plan.SupplyYear.Blocked?"River blocked":$"Barges   {plan.SupplyYear.River:N0} →",plan.SupplyYear.Blocked?"FF8265":"75DAD6");
                Tag(new(0,-284*plan.FrameFactor),$"Farm road   {plan.SupplyYear.Road:N0} ↓","FFD36C");
            }
        }
    }
}
