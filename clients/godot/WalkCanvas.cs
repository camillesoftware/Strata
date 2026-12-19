using System;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

internal partial class EmpireCanvas
{
    internal int TrafficMode=1;
    internal Entrance? Start,End;
    internal Walk? Trip;
    internal RoadProject? Project;
    private bool pendingFrame;
    internal Action? OnWalk;
    private WalkingPlan? survey;
    private double trace=-1;
    internal WalkingPlan SurveyWalk()
    {
        if(survey!=null && survey.History==History && survey.City==City && survey.Year==Date)return survey;
        Project=null;
        bool same=survey?.History==History && survey.City==City;
        survey=History.Walks(City,Date);
        Entrance? Resume(Entrance? old)
        {
            if(!same || old is not {} d)return null;
            if(!d.Home)return survey.Sites.Any(s=>s.Id==d.Site)?survey.Venue(d.Site):null;
            var hit=survey.Doors.FirstOrDefault(e=>e.Home && e.Plot==d.Plot && e.First<=d.First && e.Last>=d.First);
            return hit==default?null:survey.Home(d.Plot,d.First);
        }
        Start=Resume(Start);End=Start==null?null:Resume(End);Recalculate();
        return survey;
    }
    internal string DoorName(Entrance d)=>d.Home?d.Address:SiteName(survey!.Sites.First(s=>s.Id==d.Site))+$" · ward {d.Plot+1}";
    internal void ClearWalk(){Project=null;Start=End=null;Trip=null;trace=-1;QueueRedraw();}
    internal void Recalculate()
    {
        trace=-1;
        Trip=Start is {} a && End is {} b?survey!.Route(a,b,TrafficMode==1):null;
        QueueRedraw();
    }
    internal void TraceWalk()
    {
        if(Trip==null || Trip.Distance<=0)return;
        trace=0;QueueRedraw();
    }
    public override void _Process(double delta)
    {
        if(pendingFrame && Layer==8 && Size.X>0 && Size.Y>0)
        {
            pendingFrame=false;FrameWalk();
        }
        if(trace<0)return;
        if(Layer!=8 || Trip==null || !IsVisibleInTree()){trace=-1;return;}
        trace+=delta/7;
        if(trace>1.15)trace=-1;
        QueueRedraw();
    }
    internal void FrameWalk()
    {
        if(Trip is not {} route)return;
        var bounds=new Rect2(V(route.Start.Point),Vector2.Zero);
        foreach(var step in route.Steps)bounds=bounds.Expand(V(step.B));
        zoom=1;
        float baseScale=MapZoom;
        if(baseScale<.01f){pendingFrame=true;return;}
        zoom=Math.Clamp(Math.Min(Size.X/(bounds.Size.X+75),Size.Y/(bounds.Size.Y+70))/baseScale,1,16);
        pan=(new Vector2(500,315)-bounds.GetCenter())*MapZoom;
        QueueRedraw();
    }
    private void PickWalk(Vector2 point)
    {
        var plan=SurveyWalk();
        var d=plan.Doors.MinBy(g=>Screen(V(g.Point)).DistanceSquaredTo(point));
        if(Screen(V(d.Point)).DistanceTo(point)>Math.Max(12,d.Radius*MapZoom*1.4f))return;
        Project=null;
        if(Start==null || End!=null){Start=d;End=null;}else End=d;
        Recalculate();OnWalk?.Invoke();
    }
    internal void InspectProject(RoadProject project)
    {
        Prepare();ClearWalk();Project=project;
        var plan=SurveyWalk();var road=plan.Traffic.Roads[project.Road];
        var area=new Rect2(V(valley.Wards[road.A].Point),Vector2.Zero)
            .Expand(V(valley.Wards[road.B].Point)).Expand(V(plan.Venue(project.Site).Point));
        zoom=1;
        if(MapZoom<.01f)return;
        zoom=Math.Clamp(Math.Min(Size.X/(area.Size.X+100),Size.Y/(area.Size.Y+92))/MapZoom,1,12);
        pan=(new Vector2(500,315)-area.GetCenter())*MapZoom;
    }
    private void WalkHouse(Entrance entrance)
    {
        var p=V(entrance.Point);
        var axis=(p-V(entrance.Gate)).Normalized().Orthogonal();
        if(axis==default)axis=Vector2.Right;
        if(axis.X<0)axis=-axis;
        float r=entrance.Radius;
        string ink=Layer switch {2=>Tints[(int)View.Blocks[entrance.Plot].Kind],
            4=>PatronInk(entrance.Plot),5=>Coverage(entrance.Plot),6=>"886857",
            _=>Roof[Hash(entrance.Plot,entrance.First)%Roof.Length]};
        var toward=(V(entrance.Gate)-p).Normalized();
        float depth=r*.66f;
        if(entrance.Frontage!=StreetFront.Open)
        {
            var edge=V(entrance.Gate)-toward*entrance.RoadHalfWidth;
            if(entrance.Frontage==StreetFront.House)depth=edge.DistanceTo(p);
            else
            {
                for(int s=-1;s<=1;s+=2)
                {
                    var corner=edge+axis*(r*s);
                    Stroke(corner,edge+axis*(s*.5f),"756652",.28f);
                    Stroke(corner,p+toward*depth+axis*(r*s),"756652",.28f);
                }
            }
        }
        RoofAt(p,axis*r,-axis.Orthogonal()*depth,r*.51f,ink,MapZoom>1.9f);
    }
    private void DrawWalkMap(Rect2 face)
    {
        var plan=SurveyWalk();var t=plan.Traffic;
        float z=MapZoom;
        foreach(var site in plan.Sites)
        {
            var gate=plan.Venue(site.Id);
            float court=Math.Min(gate.Radius,MathF.Sqrt(plan.Gathering(site.Id).Court)*.14f);
            if(court>0)Dot(V(gate.Gate),court,"D6BF92");
        }
        for(int pass=0;pass<2;pass++)
        foreach(var path in plan.Ways)
        {
            var a=V(path.A);var b=V(path.B);
            if(!face.HasPoint(a) && !face.HasPoint(b))continue;
            bool privateWay=path.Kind==AccessKind.Private;
            string ink=path.Kind switch {
                AccessKind.Main=>"FFE2A2",AccessKind.Street=>"F5D39E",AccessKind.Alley=>"D8E1B2",
                AccessKind.Private=>"DBC391",AccessKind.Forecourt=>"E8CC99",
                AccessKind.Footpath=>"C7D88F",_=>"DAAF79"};
            float width=path.Width;
            if(path.Road>=0)
            {
                var road=t.Roads[path.Road];var flow=t.Crowds[path.Road];
                if(flow.Overgrown){ink="85935A";width=.65f;}
                if(TrafficMode!=2 && (road.Trips>0 || flow.Surge>0))
                {
                    float pressure=(road.Trips+(TrafficMode==1?flow.Surge:0))/(float)road.Capacity;
                    ink=pressure>=1?"EA5743":pressure>=.7?"F19850":pressure>=.35?"EBBC70":"83C7B4";
                }
            }
            if(pass==0)
            {
                if(!privateWay)Stroke(a,b,"745F45",width+(path.Kind==AccessKind.Bridge?3:.55f));
                continue;
            }
            if(!privateWay || z>1.3f)
            {
                var overlap=(b-a).Normalized()*.29f;
                Stroke(a-overlap,b+overlap,ink,width);
                if(!privateWay && z>1.25f)Dot(b,width*.5f,ink);
            }
        }
        foreach(var entrance in plan.Doors)
        {
            var p=V(entrance.Point);
            if(!entrance.Home || !face.HasPoint(p))continue;
            WalkHouse(entrance);
        }
        foreach(var site in plan.Sites)
        {
            var e=plan.Venue(site.Id);var p=V(e.Point);
            if(!face.HasPoint(p))continue;
            LandmarkArt(p,site,e.Radius/8.4f);
        }
        DrawSetTransform(Vector2.Zero);
        if(Trip is {} route && route.Steps.Length>0)
        {
            var points=route.Steps.Select(s=>Screen(V(s.A))).Append(Screen(V(route.Finish.Point))).ToArray();
            DrawPolyline(points,new("29373C"),7,true);
            DrawPolyline(points,new("FFDC65"),3.6f,true);
            if(trace>=0)
            {
                float left=(float)Math.Min(1,trace)*route.Distance;
                foreach(var step in route.Steps)
                {
                    if(left>step.Length){left-=step.Length;continue;}
                    var spot=Screen(V(step.A).Lerp(V(step.B),left/step.Length));
                    Dot(spot,8,"102736");Dot(spot,5,"F9F8DE");break;
                }
            }
        }
        void Pin(Entrance door,string letter,bool above)
        {
            var point=Screen(V(door.Point));
            Dot(point,8,"122B36");Dot(point,5,above?"8CECD8":"FFCF60");
            var x=Math.Clamp(point.X,Math.Min(110,Size.X/2),Math.Max(Size.X-110,Size.X/2));
            if(new Rect2(Vector2.Zero,Size).HasPoint(point))
                Label(new(x,point.Y+(above?-15:31)),letter+"   "+DoorName(door),14,"FFF0BE",true);
        }
        if(Project is {} selected)
        {
            foreach(var edge in plan.Ways.Where(e=>e.Road==selected.Road))
            {
                var a=Screen(V(edge.A));var b=Screen(V(edge.B));
                Stroke(a,b,"233944",8);Stroke(a,b,"FFDE66",5);
            }
            Pin(plan.Venue(selected.Site),"Event",true);
        }
        if(Start is {} first)Pin(first,"A",true);
        if(End is {} last)Pin(last,"B",false);
        DrawRect(new(13,Size.Y-44,510,32),new Color("112633F5"));
        var font=GetThemeDefaultFont();
        if(TrafficMode==2)
            DrawString(font,new(25,Size.Y-22),"Green footways    ·    Ochre roads    ·    Fine private paths",fontSize:14);
        else
        {
            string[] palette=["83C7B4","EBBC70","F19850","EA5743"];
            string[] labels=["Below 35%","35–70%","70–100%","Over capacity"];
            for(int i=0;i<4;i++)
            {
                Dot(new(32+117*i,Size.Y-27),5,palette[i]);
                DrawString(font,new(44+117*i,Size.Y-22),labels[i],fontSize:14);
            }
        }
    }
}
