using Godot;
using System;
using System.Linq;

public partial class ExploreMap
{
    private void DrawStreetNetwork(CityPlan plan)
    {
        foreach(var end in plan.Gates)
        {
            Vector2 dir=Math.Abs(end.X)>850?new(Math.Sign(end.X),.18f*MathF.Cos(end.Y)):new(.3f*MathF.Sin(end.X),Math.Sign(end.Y));
            DrawLine(end,end+dir*490,new("886B42"),plan.MainWidth+1,true);
            DrawLine(end,end+dir*490,new("E3C58D"),plan.MainWidth,true);
        }
        var roads=plan.Lanes.Where(l=>l.Opened<=plan.Year).OrderBy(l=>l.Load).ToArray();
        for(int pass=0;pass<2;pass++)
        foreach(var l in roads)
        {
            var a=plan.Node(l.A);var b=plan.Node(l.B);
            float width=l.Trunk?plan.MainWidth:Math.Min(8,2.5f+MathF.Sqrt(l.Load)*.091f);
            string ink=pass==0?"7F6448":l.Trunk?"E7CE9B":l.Load>650?"DBC699":"CDAE7D";
            if(l.Bridge)width=10;
            if(l.Bridge)ink=pass==0?"47382C":"B39269";
            if(HousingLayer==7 && pass==1)
            {
                ink=l.Load>=2000?"AC4231":l.Load>=650?"E88A43":"AA925F";
                width=l.Load>=2000?11:l.Load>=650?7:3;
            }
            DrawLine(a,b,new(ink),width+(pass==0?1.15f:0),true);
            if(l.Bridge && pass==1)
            {
                var across=(b-a).Normalized().Orthogonal();
                for(int i=0;i<24;i++)
                {
                    var p=a.Lerp(b,i/24f);
                    DrawLine(p-across*5,p+across*5,new("DFC48A"),1.7f);
                    if(i%6==0)DrawCircle(p,5,new("59422E"));
                }
            }
            DrawCircle(a,width*.52f,new(ink));
        }
        if(plan.RampartYear<=plan.Year && HousingLayer==2)
        {
            foreach(var edge in plan.Lanes.Where(l=>l.Inner==1 && !l.Bridge && l.Length>10))
            {
                var a=plan.Node(edge.A);var b=plan.Node(edge.B);
                var dir=a.DirectionTo(b);
                var n=dir.Orthogonal();
                if(plan.Site==CityPlan.Ground.Delta && Math.Abs(a.Y-b.Y)<27 &&
                    Math.Abs(a.Y-plan.Shore(a.X,Math.Sign(a.Y)).Y)<23)continue;
                if(edge.Trunk)continue;
                string masonry=plan.HasStone?"D8CCAC":plan.HasBrick?"BF7956":"A0784E";
                var u=a+dir*4+n*2.7f;var v=b-dir*4+n*2.7f;
                DrawLine(u+Vector2.Down*2,v+Vector2.Down*2,new("483632"),5,true);
                DrawLine(u,v,new("665342"),5,true);
                DrawLine(u,v,new(masonry),3.6f,true);
                for(float j=5;j<edge.Length-5;j+=6)DrawCircle(a+dir*j+n*2.7f,1.35f,new("F4DFA8"));
                if(edge.Length<34)continue;
                DrawCircle(u,5.6f,new("503C33"));
                DrawCircle(u,4.5f,new(masonry));
                DrawCircle(u,3.2f,new("644539"));
            }
        }
        if(plan.Site==CityPlan.Ground.Delta)
        {
            foreach(int side in new[]{-1,1})
            {
                var a=plan.Shore(0,side);var b=plan.Island(0,side);
                float width=plan.MainWidth+3;
                DrawLine(a,b,new("513622"),width+2,true);
                DrawLine(a,b,new("B28A58"),width,true);
                for(int i=0;i<9;i++)
                {
                    var t=a.Lerp(b,i/9f);
                    DrawLine(t-Vector2.Right*width*.5f,t+Vector2.Right*width*.5f,new("EFCD8D"),1.4f);
                }
            }
            DrawLine(plan.Centre-Vector2.Right*138,plan.Centre+Vector2.Right*138,new("D3B67E"),plan.MainWidth,true);
        }
    }
}
