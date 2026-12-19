using System;
using System.Linq;
using Godot;

public partial class ExploreMap
{
    private void DrawPlan()
    {
        if(Plan is not {} plan)return;
        float z=PlanScale;
        var origin=Size/2-planEye*z;
        var view=new Rect2(PlanWorld(Vector2.Zero),Size/z).Grow(34);
        void World()=>DrawSetTransform(origin,0,Vector2.One*z);
        World();
        var rng=new Random(plan.Seed*91+311);
        float R()=>rng.NextSingle();
        void Stroke(Vector2[] path,string ink,float width)=>DrawPolyline(path,new Color(ink),width,true);
        void Beam(Vector2 p,Vector2 q,string ink,float width)=>DrawLine(p,q,new Color(ink),width,true);
        void Dot(Vector2 p,float radius,string ink)=>DrawCircle(p,radius,new Color(ink));
        bool marsh=plan.Site==CityPlan.Ground.Delta,ridge=plan.Site==CityPlan.Ground.Ridge;
        var extent=new Rect2(-1300,-900,2600,1800);
        DrawRect(extent,new Color(marsh?"427D81":ridge?"7F8A61":"B4AF70"));
        void Grove(Vector2 p,float r)
        {
            if(!view.HasPoint(p))return;
            Dot(p+new Vector2(1.6f,2.4f),r,"34362368");
            Dot(p,r,"40573C");Dot(p-Vector2.One*r*.13f,r*.84f,"647747");
            Dot(p-new Vector2(.3f,.37f)*r,r*.51f,"8A974F");
        }
        DrawRect(extent,new("80914F"));
        DrawFarmland(plan,Grove,view);
        if(marsh)DrawDelta(plan,Grove);
        else if(ridge && !plan.Network)
        {

            // Exposed rock lies below the terraces. Ledges follow the same curve as the streets.
            for(int b=5;b>=-5;b--)
            {
                int low=(int)plan.West[b+5],high=(int)plan.East[b+5];
                if(high-low<10)continue;
                for(int j=5;j>=0;j--)
                {
                    int k=j;
                    var edge=FarmValley.Line(low-15,high+15,5,x=>plan.Band(x,b*40+k*4+MathF.Sin(x/13)));
                    Stroke(edge,j==0?(b%2==0?"BCB581":"B3AC77"):j==1?"E5D6AE":j%2==0?"786F59":"9D9272",40);
                }
                for(int x=low;x<=high;x+=6)
                {
                    var p=plan.Band(x,b*40+16);
                    Beam(p,p+new Vector2(2,3+R()*4),"4D433964",1.2f);
                }
            }
        }
        else if(!plan.Network && plan.Peak>=1850)
        {
            var town=FarmValley.Line(0,Mathf.Tau,.035f,a=>plan.Radial(a,Math.Min(273,plan.Radius+24)));
            Stroke(town,"678479",plan.Fortified?6:3);
            Stroke(town,"8EB1A1",2);
        }
        for(int i=0;i<9200;i++)
        {
            var p=new Vector2(R()*1070-535,R()*680-340);
            if(view.HasPoint(p))DrawRect(new(p,new Vector2(1+R()*2,1)),new(i%2==0?"FFF1CF29":"2419081F"));
            else R();
        }
        DrawGrowingRoads(plan);
        if(!plan.Network && !marsh && plan.Fortified)
        {
            string wall=plan.HasStone?"D9CDB0":plan.HasBrick?"B65B39":"A2754A";
            void Rampart(Vector2[] way)
            {
                Stroke(way,"473A31",8);Stroke(way,wall,5);
                for(int k=0;k<way.Length;k+=3)Dot(way[k],1.3f,"F6DBAB");
            }
            if(!ridge)
            {
                // Leave the original circuit between the second and third streets.
                // Later wards grow through the gates into the field belt.
                const float belt=112.5f;
                for(int i=0;i<10;i++)
                {
                    float a=plan.Phase+i*Mathf.Tau/10;
                    Rampart(FarmValley.Line(a+.024f,a+Mathf.Tau/10-.024f,.015f,t=>plan.Radial(t,belt)));
                    var gate=plan.Radial(a,belt);
                    Dot(gate,7,"513C2C");Dot(gate,5,wall);Dot(gate,2,"4D473A");
                }
            }
            else foreach(int sign in new[]{-1,1})
                Rampart(FarmValley.Line(-Math.Min(plan.Reach,plan.Length(5)),Math.Min(plan.Reach,plan.Length(5)),6,x=>plan.Band(x,sign*140)));
        }
        if(plan.Network)DrawCourtyards(plan,Grove,view);
        DrawWards(plan,Grove);
        var square=plan.Centre;
        if(plan.Peak>=900)DrawRect(new(square-new Vector2(46,26),new Vector2(92,52)),new("D5BF91"));
        else DrawCircle(square,14,new("D5BF91"));
        for(int s=0;s<(plan.Peak>=900?6:0);s++)
        {
            var tent=square+new Vector2(-37+s*6,8);
            DrawRect(new(tent,new Vector2(5,8)),new(s%2==0?"B84C33":"E6D8AC"));
            Beam(tent+Vector2.Down*3,tent+new Vector2(5,3),"FAEACF",1);
        }
        if(marsh)DrawFreight(plan);
        if(HousingLayer==1)DrawPlumes(plan);
        string[] tile=["A04126","AF502E","C55F36","AD4930"];
        string[] slate=["41525A","56616B","465663","566672"];
        string[] shingle=["82482C","A36238","86523B","99643E"];
        string[] thatch=["BE903E","987239","AD893B","C39758"];
        foreach(var p in plan.Plots.OrderBy(p=>p.At.Y))
        {
            if(!view.HasPoint(p.At))continue;
            if(!p.Built)continue;
            float w=p.Front/2,h=p.Span/2;
            DrawSetTransform(origin+p.At*z,p.Angle,Vector2.One*z);
            var roof=new Rect2(-w,-h,w*2,h*2);
            bool empty=p.Home && p.Residents==0;
            var shift=new Vector2(1,2.3f).Rotated(-p.Angle)*p.Floors;
            if(p.Home && !p.Wing && p.Tone%3!=1)
            {
                // Wattle gardens and small sheds give way to enclosed courts.
                var yard=new Rect2(-w-2,-h-2,w*2+4,h*2+4);
                DrawRect(yard,new("899049"));
                DrawRect(yard,new("755935"),false,.65f);
                if(p.Stage==0)
                {
                    Dot(new(-w-1,h),2.9f,"445C35");
                    Dot(new(-w-1,h-.7f),2.2f,"94A747");
                }
            }
            DrawRect(new(roof.Position+shift,roof.Size),new("30201666"));
            DrawRect(new(roof.Position+shift*.62f,roof.Size),new(p.Fabric=="Fired brick"?"8F5037":"E2CAA1"));
            if(p.Home && p.Floors>=2)
                for(float x=-w+1;x<w-1;x+=3)DrawRect(new(x,h,1.35f,2),new("513A2C"));
            DrawRect(roof.Grow(.75f),new("4F392B"));
            var palette=p.Fabric=="Fired brick"?tile:p.Fabric=="Timber frame"?shingle:slate;
            if(marsh && p.Home && p.Fabric=="Timber frame")
            {
                if(p.Soil=="Wet silt" || p.Stage==0 && p.Quarter!=0)palette=thatch;
                else if(p.Quarter==0 && p.Tone%4!=1 || p.Stage>=2 && p.Tone%3==0)palette=tile;
                if(p.Borough>0 && p.Stage>0 && p.Tone%3!=0)
                {
                    var role=plan.Boroughs[p.Borough-1].Centre.Role;
                    palette=role==CityPlan.Function.Court || p.Stage>=2?tile:shingle;
                }
                if(!empty && p.Tone%3==0 && Math.Abs(p.At.Y)>140)
                {
                    Dot(new(-w-1,h*.7f),2.6f,"40573C");
                    Dot(new(-w-1.5f,h*.7f-.6f),1.9f,"829043");
                }
            }
            var paint=empty?new Color("BDAF94"):new Color(palette[p.Tone%4]);
            if(plan.Network && HousingLayer==2 && !empty && p.Home)
            {
                if(p.Value.Tier==CityPlan.Housing.High)paint=new(p.Tone%3==0?"964635":"50616A");
                else if(p.Value.Tier==CityPlan.Housing.Low)paint=new(p.Tone%2==0?"AE7935":"846038");
                else if(p.Borough>0 && p.Tone%3==1)paint=new("8B513C");
                else if(p.Frontage!.Trunk || p.At.DistanceTo(plan.Centre)<160)paint=new(tile[p.Tone%4]);
                if(p.Damage>0)paint=new("4F4540");
            }
            if(!empty && p.Home && HousingLayer==6)paint=new(p.Damage>0?"972D35":
                p.Drained<p.Residents || p.Watered<p.Residents?"CB8640":"257F94");
            if(!empty && p.Home && HousingLayer==7)paint=new("746F61");
            if(!empty && p.Home && HousingLayer==4 && plan.Year-p.LastWork<3)paint=new Color(p.Stage==0?"007E74":"824A9E");
            if(!empty && p.Home && HousingLayer==5)paint=new Color(QuarterInks[p.Quarter]);
            if(!empty && p.Home && FreightVisible && p.Id<JobByPlot.Length)paint=new(JobInks[JobByPlot[p.Id]]);
            if(!empty && p.Home && TradesVisible && p.Id<TradePaint.Length)paint=new(TradeInks[TradePaint[p.Id]]);
            if(!empty && p.Home && HousingLayer is not (2 or 4 or 5 or 6 or 7 or 8 or 9))paint=SocietyVisible && p.Id<MoneyByPlot.Length?
                new Color(HousingInks[MoneyByPlot[p.Id]<0?2:MoneyByPlot[p.Id]>=250?0:1]):HousingColour(p.Value);
            DrawRect(roof,paint);
            DrawRect(new(-w,-h,2*w,h),paint.Lightened(.29f));
            Beam(new(-w,0),new(w,0),"492F29",.9f);
            Beam(new(-w,-h),new(w,-h),"F3CA917A",.8f);
            if(p.Home && !empty && p.Tone%3==2)
            {
                foreach(float side in new[]{-1f,1f})
                {
                    var end=new Vector2(side*w,0);
                    var joint=end-Vector2.Right*side*3;
                    DrawColoredPolygon([end+Vector2.Up*h,joint,end+Vector2.Down*h],paint.Darkened(.15f));
                    Beam(end+Vector2.Up*h,joint,"F5C59F90",.65f);
                }
            }
            if(!empty && p.Home && p.Wing)
            {
                // A perpendicular rear roof, sometimes split into narrow gables.
                int wings=p.Stage>p.MaxFloors && p.Tone%3!=0?2:1;
                for(int k=0;k<wings;k++)
                {
                    float x=w*(wings==2?k==0?-.49f:.49f:p.Tone%2==0?-.42f:.42f);
                    float top=-h-.5f-(p.Tone%3)*.75f;
                    float width=w*(wings==2?.42f:.5f);
                    float length=(h-top)*(p.Tone%3==0?.55f:p.Tone%3==1?.83f:1f)-k;
                    DrawRect(new(x-width-.5f,top-.5f,2*width+1,length+1),new("573422"));
                    DrawRect(new(x-width,top,2*width,length),paint.Darkened(.16f));
                    DrawRect(new(x-width,top,width,length),paint.Lightened(.22f));
                    Beam(new(x,top),new(x,top+length),"653D2B",.75f);
                    Beam(new(x-width,top),new(x+width,top),"F2CF93",.8f);
                }
            }
            if(!empty && p.Home && p.Stage>p.MaxFloors && p.Tone%3==0)
            {
                DrawRect(new(-w,h-2,w*2,2.5f),paint.Lightened(.35f));
                for(float x=-w;x<w-1;x+=3)DrawRect(new(x,h-2,1.5f,2.5f),new("F6D59D"));
            }
            if(!empty && p.Tone%4==0)DrawRect(new(w*.46f,-h*.9f,1.7f,2.7f),new("D9C7A6"));
            if(p.Home && !empty && HousingLayer==0)
            {
                if(p.Value.Tier==CityPlan.Housing.High)
                {
                    Beam(new(-w,-h),new(w,-h),"FFF0A4",1.3f);
                    Dot(new(-w-1,h*.7f),2.3f,"315837");
                    Dot(new(-w-1.5f,h*.7f-.5f),1.5f,"95B44E");
                }
                if(p.Value.Tier==CityPlan.Housing.Low)
                    Beam(new(0,-h),new(0,h),"683724",1);
            }
            if(empty)
            {
                Beam(new(-w,-h),new(w,h),"5C5145",1.2f);
                Beam(new(w,-h),new(-w,h),"5C5145",1.2f);
            }
            if(!p.Home)
            {
                for(float x=-w+2;x<w;x+=4)Beam(new(x,-h),new(x,h),"43271F70",.9f);
                if(p.Floors>=4)
                {
                    DrawRect(roof.Grow(-2),new("DFCFAD"));
                    DrawRect(roof.Grow(-4),new("726858"));
                    for(int j=0;j<4;j++)for(int k=0;k<2;k++)
                        DrawRect(new(-w+j*6,-h+k*(2*h-3),4,4),new("F4E4C1"));
                }
                if(p.Id!=1)
                {
                    Beam(Vector2.Zero,new(0,-21),"413731",1.25f);
                    DrawColoredPolygon([new(0,-21),new(12,-18),new(0,-14)],new(p.Id==2?"FFCE47":"A52E2E"));
                }
            }
            if(plan.Network && p.Home && p.Damage>0 && HousingLayer is 2 or 6)
            {
                Beam(new(-w,-h),new(w,h),"F78345",2);
                Beam(new(w,-h),new(-w,h),"FFB65B",1.5f);
            }
            if(ChosenPlot==p)DrawRect(roof.Grow(2),new("A8FFF2"),false,2.5f/z);
            World();
        }
        if(HousingLayer==4 && ChosenLand is {} land)
        {
            var p=land.Origin;
            Stroke([p,p+land.A,p+land.A+land.B+land.Skew,p+land.B,p],"A7FFF1",3/z);
        }
        if(plan.Network && ChosenPlot is {Home:true,Built:true} tracked)
            foreach(var lane in plan.Route(tracked))
                Beam(plan.Node(lane.A),plan.Node(lane.B),"FFEB93",2.8f/z);
        DrawSetTransform(Vector2.Zero);
        DrawWardNames(plan,origin,z);
        MarkCarrier(origin,z);
        if(TradesVisible)DrawTradeKey();else DrawHousingKey(plan);
        DrawFreightTrend();
        var font=GetThemeDefaultFont();
        DrawRect(new(12,12,213,62),new("112731EB"));
        DrawString(font,new(24,38),plan.Name,fontSize:20,modulate:new Color("FAE9BD"));
        DrawString(font,new(24,60),$"Year {SeasonIndex+1}   ·   {plan.People:N0} people",fontSize:14,modulate:new Color("A2E0CD"));
    }
}
