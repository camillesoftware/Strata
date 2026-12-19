using System;
using System.Collections.Generic;
using Godot;

public partial class ExploreMap
{
    private Control traffic=null!;
    private float hour,elapsed;
    internal bool StreetMotion=true;

    // Redraw the travellers independently. A market day can run while the
    // historical clock is paused, and has no influence on the replay.
    internal void InstallStreetLife()
    {
        traffic=new Control{MouseFilter=MouseFilterEnum.Ignore,Visible=false};
        AddChild(traffic);
        traffic.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        traffic.Draw+=DrawStreetLife;
    }
    private void TickStreetLife(double dt)
    {
        if(traffic==null)return;
        bool show=PlanVisible && Plan is {Network:true} && HousingLayer is 2 or 7 && StreetMotion;
        traffic.Visible=show;
        if(!show)return;
        elapsed+=(float)dt;
        if(elapsed<.04f)return;
        hour+=Math.Min(.12f,elapsed);elapsed=0;
        traffic.QueueRedraw();
    }

    private void DrawStreetLife()
    {
        if(Plan is not {Network:true} plan || !PlanVisible || !StreetMotion)return;
        float z=PlanScale;
        Vector2 Screen(Vector2 p)=>Size*.5f+(p-planEye)*z;
        bool InView(Vector2 p)=>p.X>0 && p.Y>0 && p.X<Size.X && p.Y<Size.Y && !(p.X<230 && p.Y<76)
            && !(HousingLayer==7 && p.Y<76 && p.X>Size.X-300);
        // Sample populated addresses and walk out and back on their actual
        // market paths. Traffic represents journeys, not an extra census.
        foreach(var plot in plan.Plots)
        {
            if(!plot.Home || plot.Residents==0 || plot.Id%11!=0 && plot!=ChosenPlot)continue;
            var edge=plot.Frontage!;
            var start=Geometry2D.GetClosestPointToSegment(plot.At,plan.Node(edge.A),plan.Node(edge.B));
            int node=plot.Entrance;
            var end=plan.Node(node);
            float span=start.DistanceTo(end);
            var path=plan.Route(plot);
            bool cart=plot.Id%4==0;
            float length=span;
            foreach(var l in path)if(l!=edge)length+=l.Length;
            if(length<4)continue;
            float t=(hour*(cart?13:8)+plot.Id*73)%(length*2);
            bool returning=t>length;
            if(returning)t=2*length-t;
            if(t>span)
            {
                t-=span;
                foreach(var l in plan.Route(plot))
                {
                    if(l==edge)continue;
                    start=end;node=l.Other(node);end=plan.Node(node);span=l.Length;
                    if(t<=span)break;
                    t-=span;
                }
            }
            var dir=start.DirectionTo(end);
            var p=Screen(start+dir*t);
            if(!InView(p))continue;
            dir*=returning?-1:1;
            if(!cart)
            {
                float r=Math.Max(1,z*.95f);
                traffic.DrawCircle(p+new Vector2(.5f,1),r+.35f,new("382A22"));
                traffic.DrawCircle(p,r,new(plot.Id%2==0?"FAE7B9":"553E34"));
            }
            else
            {
                float w=Math.Max(1.4f,z*1.85f);
                var u=dir*w;var n=u.Orthogonal();
                traffic.DrawLine(p-u,p+u,new("392921"),w*1.9f,true);
                traffic.DrawLine(p-u*.85f,p+u*.65f,new(returning?"A46D3E":"F4CB69"),w*1.3f,true);
                traffic.DrawCircle(p+n*.86f,w*.31f,new("392921"));
                traffic.DrawCircle(p-n*.86f,w*.31f,new("392921"));
                traffic.DrawCircle(p+u*1.65f,w*.56f,new("473327"));
            }
        }
        if(plan.Site!=CityPlan.Ground.Delta || plan.SupplyYear.River==0)return;
        int count=1+Math.Min(17,plan.SupplyYear.River/45000);
        for(int k=0;k<count;k++)
        {
            int sign=k%2==0?1:-1;
            float x=sign*((hour*(7+k%5)+k*257+1180)%2310-1155);
            var p=Screen((plan.Shore(x,sign)+plan.Island(Math.Clamp(x,-150,150),sign))*.5f);
            if(Math.Abs(x)>150)
            {
                float y=plan.Shore(x,sign).Y-sign*(22+Math.Min(1,(Math.Abs(x)-150)/83)*(10+k%3*11));
                p=Screen(new(x,y));
            }
            if(!InView(p) || Math.Abs(x)<14)continue;
            bool crossing=false;
            foreach(var l in plan.Lanes)
                if(l.Bridge && l.Opened<=plan.Year && Geometry2D.GetClosestPointToSegment(p,Screen(plan.Node(l.A)),Screen(plan.Node(l.B))).DistanceTo(p)<15*z)
                {crossing=true;break;}
            if(crossing)continue;
            var a=Vector2.Right*sign*z;var b=Vector2.Down*z;
            traffic.DrawColoredPolygon([p-a*14,p-a*9-b*4,p+a*9-b*4,p+a*16,p+a*9+b*4,p-a*9+b*4],new("423228"));
            traffic.DrawLine(p-a*9,p+a*9,new("D29954"),6*z,true);
            for(int j=-2;j<=2;j++)traffic.DrawLine(p+a*j*3-b*2.5f,p+a*j*3+b*2.5f,new("FFDF95"),1.6f*z,true);
            traffic.DrawLine(p-a*13,p-a*24+b*3,new("DCF1DD9F"),z,true);
            traffic.DrawLine(p-a*13,p-a*24-b*3,new("DCF1DD9F"),z,true);
        }
    }
}
