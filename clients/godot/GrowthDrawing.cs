using System;
using System.Linq;
using Godot;

public partial class ExploreMap
{
    private void DrawFarmland(CityPlan plan,Action<Vector2,float> grove,Rect2 view)
    {
        string[] soil=["799355","809654","778B4A","899850","7E8B4E"];
        string[] crops=["BFB45E","BD9648","D8B866","A8AA58","94A254","D7A450","CDB877"];
        foreach(var lot in plan.Land)
        {
            if(!view.HasPoint(lot.Centre))continue;
            var random=new Random(lot.Seed);
            float R()=>random.NextSingle();
            var p=lot.Origin;var a=lot.A;var b=lot.B;var skew=lot.Skew;
            bool settled=lot.UrbanYear<=plan.Year;
            bool farm=!settled && lot.FarmYear>0 && lot.FarmYear<=plan.Year;
            if(settled)
            {
                DrawColoredPolygon([p,p+a,p+a+b+skew,p+b],new("ADA56E"));
                continue;
            }
            if(farm)
            {
                a*=.94f;b*=.92f;
                DrawColoredPolygon([p,p+a,p+a+b+skew,p+b],new(HousingLayer==4 && plan.Year-lot.FarmYear<3?"F0CE54":crops[lot.Seed%crops.Length]));
                if(lot.Seed%3==1)(a,b)=(b,a);
                for(int f=1;f<8;f++)
                    DrawLine(p+b*f/8,p+a+(b+skew)*f/8,new("7153234F"),.86f,true);
                if(lot.Seed%9==1)
                {
                    DrawRect(new(p+new Vector2(4,5),new Vector2(9,6)),new("6C4130"));
                    DrawRect(new(p+new Vector2(4,5),new Vector2(9,3)),new("CB9353"));
                }
                else if(lot.Seed%3==0)for(int j=0;j<3;j++)grove(p+a*R(),2+R()*1.8f);
                continue;
            }
            DrawColoredPolygon([p,p+a,p+a+b+skew,p+b],new(soil[lot.Seed%soil.Length]+"55"));
            int trees=lot.Seed%6==0?1:4+lot.Seed%8;
            if(plan.Network)
            {
                float woodland=MathF.Sin(p.X/97+plan.Phase)+MathF.Cos(p.Y/58+p.X/196);
                if(woodland<-.42f)trees/=3;
                if(woodland>1.1f)trees+=2;
            }
            for(int k=0;k<trees;k++)
            {
                var at=p+a*R()+b*R();
                float radius=3+R()*5;
                if(plan.Site==CityPlan.Ground.Delta && Math.Abs(at.X)<10)continue;
                grove(at,radius);
            }
        }
        // Compact the immediate ground around construction, including irregular edges.
        foreach(var home in plan.Plots)
            if(home.Home && home.Built)
            {
                var ink=home.Quarter==0?"BAA685":home.Quarter==1?"B6A572":"A9A066";
                DrawCircle(home.At,home.Wing?14:10,new(ink));
            }
    }
    private void DrawGrowingRoads(CityPlan plan)
    {
        bool delta=plan.Site==CityPlan.Ground.Delta,plain=plan.Site==CityPlan.Ground.Plain;
        void Road(Vector2[] path,float width)
        {
            if(path.Length<2)return;
            DrawPolyline(path,new("83663E"),width+1,true);
            DrawPolyline(path,new("CEB07B"),width,true);
            DrawPolyline(path,new("EAD4A3"),width*.48f,true);
        }
        float lane=plan.RoadGrade+1.6f;
        if(plan.Network){DrawStreetNetwork(plan);return;}
        foreach(var area in plan.Outer)
        {
            var occupied=area.Lots.Where(p=>p.Built).ToArray();
            if(occupied.Length==0)continue;
            float edge=occupied.Max(p=>Math.Abs(p.At.X))+17;
            float depth=occupied.Max(p=>Math.Abs(p.At.Y))+16;
            foreach(var path in area.Lanes)
                Road(path.Where(t=>Math.Abs(t.X)<edge && Math.Abs(t.Y)<depth).ToArray(),lane*.84f);
            if(delta)
            {
                float x=-area.Bank*472;
                var a=plan.Shore(x,area.Bank);var b=plan.Shore(x,-area.Bank);
                Road([area.Lanes[8][0],a],lane);
                var dir=a.DirectionTo(b);
                DrawDashedLine(a,b,new("F1E6BF"),1.5f,6);
                DrawLine(a,a+dir*15,new("98683D"),8);
                DrawLine(b,b-dir*15,new("98683D"),8);
            }
            else Road([plan.Band(-area.Bank*320,0),area.Lanes[0][0]],lane);
        }
        foreach(var area in plan.Boroughs)
        {
            if(area.Centre.Stage==0)continue;
            Road(area.Approach,area.Centre.Stage==1?6:9);
            var centre=area.Centre.Bounds.GetCenter();
            float span=Math.Max(144,area.Radius);
            foreach(var street in area.Streets)
                Road(street.Where(p=>p.DistanceSquaredTo(centre)<span*span).ToArray(),lane);
        }
        if(delta)
        {
            foreach(int side in new[]{-1,1})
            {
                var end=plan.Shore(0,side);
                Road([end,new Vector2(0,side*700)],plan.MainWidth);
                float max=plan.Peak>4200?362:plan.Peak>1700?211:100;
                if(plan.Peak>=4200)
                    Road(FarmValley.Line(342,600,8,x=>plan.Bank(x*side,side,0)+Vector2.Down*side*(x-342)*.33f),lane);
                for(int row=0;row<5;row++)
                {
                    int rowIndex=row;
                    var pts=plan.Plots.Where(h=>h.Home && h.Built && h.Borough==0 &&
                        Math.Abs(h.At.Y-plan.Bank(h.At.X,side,rowIndex).Y)<13).Select(h=>h.At.X).ToArray();
                    float low=Math.Min(0,pts.DefaultIfEmpty().Min()-13),high=Math.Max(0,pts.DefaultIfEmpty().Max()+13);
                    if(row==0)
                    {
                        low=Math.Min(low,-max);high=Math.Max(high,max);
                        if(side==1 && plan.Wards[4].Stage>0)low=Math.Min(low,-234);
                    }
                    if(row==1 && side==-1 && plan.Wards[2].Stage>0)low=Math.Min(low,-198);
                    if(row==1 && side==1 && plan.Wards[3].Stage>0)high=Math.Max(high,198);
                    if(row==1 && side==-1 && plan.Wards.Any(w=>w.Role==CityPlan.Function.EastGreen && w.Stage>0))high=376;
                    foreach(int k in new[]{-17,-8,8,17})
                    {
                        int junction=plan.Branch(side,row,k);
                        if(Math.Abs(low-junction)<22)low=Math.Min(low,junction);
                        if(Math.Abs(high-junction)<22)high=Math.Max(high,junction);
                    }
                    if(pts.Length==0 && row>0 && high-low<36)continue;
                    Road(FarmValley.Line(low,high,7,x=>plan.Bank(x,side,rowIndex)),row==0?lane+1:lane);
                }
                foreach(int index in new[]{-17,-8,8,17})
                {
                    int last=0;
                    for(int row=1;row<5;row++)
                    {
                        int x=plan.Branch(side,row,index);
                        if(plan.Plots.Any(p=>p.Home && p.Built && p.Borough==0 && Math.Abs(p.At.X-x)<26 &&
                           Math.Abs(p.At.Y-plan.Bank(p.At.X,side,row).Y)<14))last=row;
                    }
                    if(last>0)Road(Enumerable.Range(0,last+1).Select(r=>plan.Bank(plan.Branch(side,r,index),side,r)).ToArray(),lane*.78f);
                }
            }
            Road([plan.Island(0,-1),plan.Island(0,1)],plan.MainWidth);
            Road([plan.Centre+Vector2.Left*(plan.Wards[0].Stage>0?144:32),
                plan.Centre+Vector2.Right*(plan.Wards[1].Stage>0?144:32)],lane);
        }
        else if(plain)
        {
            for(int i=0;i<7;i++)
                if(plan.Radius>=54+i*39-24)Road(plan.Roads[i],lane);
            for(int i=0;i<10;i++)
            {
                bool main=i is 0 or 5;
                if(!main && plan.Peak<750 && i%2!=0)continue;
                float radius=main?480:Math.Min(343,Math.Max(66,plan.Radius+20));
                if(plan.Fortified)radius=Math.Max(radius,135);
                Road([plan.Roads[7+i][0],plan.Radial(plan.Phase+i*Mathf.Tau/10,radius)],main?plan.MainWidth:lane);
            }
        }
        else
        {
            for(int i=0;i<11;i++)
            {
                if(i==5)Road(FarmValley.Line(-710,710,8,x=>plan.Band(x,0)),plan.MainWidth);
                else if(plan.OnLedge(i,0))Road(FarmValley.Line(plan.West[i],plan.East[i],8,x=>plan.Band(x,(i-5)*40)),lane);
            }
        }
        if(plain)return;
        foreach(var line in plan.Crossings)
        {
            float width=delta?plan.MainWidth+2:lane+2;
            var start=line[0];var end=line[1];
            if(!delta)
            {
                int top=5,bottom=5;
                while(top>0 && plan.OnLedge(top-1,start.X))top--;
                while(bottom<10 && plan.OnLedge(bottom+1,start.X))bottom++;
                start=plan.Band(start.X,(top-5)*40);
                end=plan.Band(end.X,(bottom-5)*40);
                if(end.Y<=start.Y)continue;
            }
            DrawLine(start,end,new("503B29"),width+2,true);
            DrawLine(start,end,new(delta?"BD8854":"CFBD95"),width,true);
            for(float n=0;n<start.DistanceTo(end);n+=3)
            {
                var p=start+start.DirectionTo(end)*n;
                DrawLine(p+Vector2.Left*width/2,p+Vector2.Right*width/2,new("805C42"),.75f,true);
            }
        }
    }
}
