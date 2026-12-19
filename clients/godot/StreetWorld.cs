using Godot;
using System;
using System.Linq;
using Strata.Simulation.Millennium;

internal partial class StreetWorld : Node3D
{
    private WalkingPlan plan=null!;
    private CityValley valley=null!;
    private Material[] paints=null!;
    private Camera3D eye=null!;
    private DirectionalLight3D sun=null!;
    private Godot.Environment sky=null!;
    private StreetHud hud=null!;
    private Vector2 position;
    private Vector2I lastCell;
    private float yaw,pitch,stride;
    private bool pending,preview,sunset;
    private Viewport.Msaa oldAa;
    private Action? close;
    private Vector2 origin,originLook;
    private Lot market,church;
    private Vector2 river;
    private Walk? route;
    internal string CityName=>plan.History.Sites[plan.City].Name;
    internal void Begin(WalkingPlan survey,Walk? trip,Entrance? start,Action back,Action<Entrance> onMap,bool testing,string? folder)
    {
        plan=survey;valley=plan.History.Valley(plan.City);
        if(plan.History.ClimateEnabled)
        {
            var season=plan.History.Calendar(plan.City,plan.Year);
            residentYear=season;
            observed=season[SurveyDay-1];
            struckCrops=season.Take(SurveyDay).TakeLast(21).Any(d=>d.Events.HasFlag(Hazard.Hail) || d.Events.HasFlag(Hazard.Flood));
            burnScar=season.Take(SurveyDay).Any(d=>d.Events.HasFlag(Hazard.LightningFire));
            clock=SurveyHour;
        }
        PreparePlants();
        close=back;preview=testing;route=trip;
        priorFps=Engine.MaxFps;
        if(!testing && (priorFps==0 || priorFps>60))Engine.MaxFps=60;
        oldAa=GetViewport().Msaa3D;
        if(DisplayServer.GetName()!="headless")GetViewport().Msaa3D=Viewport.Msaa.Msaa2X;
        paints=TownMesh.Paints();
        housesEnabled=ArtEnabled && System.IO.File.Exists(MarkPath("marks.json"));
        Prepare(folder);
        SurveyWoods();
        SurveyPortals();
        GrowCanopy();
        if(lots.Count==0)throw new InvalidOperationException("Empty settlement");
        var centre=V(valley.Wards[EmpireHistory.Centre].Point);
        Lot Landmark(Facility kind)
        {
            var options=sites.Values.Where(l=>l.Site?.Kind==kind && l.Site?.State==ServiceState.Open)
                .OrderByDescending(l=>l.Site!.Value.Size).ThenBy(l=>l.At.DistanceTo(centre));
            return options.FirstOrDefault(lots.MinBy(l=>l.At.DistanceTo(centre)));
        }
        market=Landmark(Facility.Shop);church=Landmark(Facility.Church);
        river=bridges.Count>0?bridges[0].A:V(plan.Doors.MinBy(d=>Bank(V(d.Gate))).Gate);
        var startLot=start is {} s?lots.FirstOrDefault(l=>l.Door.Point==s.Point,market):market;
        origin=V(startLot.Door.Gate);originLook=startLot.At;
        if(start!=null && trip!=null)
        {
            foreach(var step in trip.Steps)
                if(origin.DistanceTo(V(step.B))>4){originLook=V(step.B);break;}
        }
        Daylight();
        eye=new Camera3D{Near=.063f,Far=500,Fov=71,Current=true};
        AddChild(eye);
        var layer=new CanvasLayer{Layer=6};AddChild(layer);
        hud=new StreetHud{World=this,MouseFilter=Control.MouseFilterEnum.Ignore};
        layer.AddChild(hud);hud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Controls(onMap);
        InstallArt();
        if(housesEnabled)InstallHouseMarks();
        BuildRain();
        if(observed!=null)ReadWeather();
        if(Arrival is {} spot)Arrive(spot);
        else Jump(start==null?1:4,true);
        if(observed==null)Journeys();
        else
        {
            SettleHouseholds();
            if(inside!=null)CurrentFamily();
        }
        if(!testing)
        {
            Input.MouseMode=Input.MouseModeEnum.Visible;
            GD.Print($"STREET_READY {CityName} Y{plan.Year} · {lots.Count} lots · {walkers.Count} pedestrians");
        }
    }

    private Lot StreetExample(int point)
    {
        // Prefer a long, visible row along a main street. Look only in nearby cells.
        int RowLength(Lot lot)
        {
            int count=0;
            foreach(var key in Around(lot.StreetLine))
            {
                if(!cells.TryGetValue(key,out var cell))continue;
                foreach(var other in cell.Lots)
                {
                    if((!other.Direct && other.Garden==0) || other.Front.Dot(lot.Front)<=.999f)continue;
                    var delta=other.StreetLine-lot.StreetLine;
                    if(Math.Abs(delta.Dot(lot.Front))<.1f && delta.Dot(lot.Right) is >0 and <38)count++;
                }
            }
            return count;
        }
        return homeLots.Where(l=>(point==7?l.Garden>0:l.Direct) && Clear(V(l.Door.Gate)))
            .OrderByDescending(l=>point switch {8=>(int)(l.Style.Error*10),9=>-(int)(l.Style.Error*10),_=>0})
            .ThenByDescending(l=>l.Door.RoadHalfWidth>=1.4f).ThenByDescending(RowLength)
            .ThenBy(l=>l.At.DistanceSquaredTo(market.At)).FirstOrDefault();
    }

    // Spawn on the public way, facing the selected destination.
    private void Jump(int point,bool first=false)
    {
        if(inside!=null)ExitHouse();
        var target=point==2?church:market;
        var gate=V(target.Door.Gate);
        var aim=target.At;
        if(point==3)
        {
            gate=river;
            aim=bridges.Count>0?bridges[0].B:gate+Vector2.Down*Math.Sign(valley.River(gate.X/ScaleMetres)*ScaleMetres-gate.Y)*24;
        }
        else if(point==4){gate=origin;aim=originLook;}
        else if(point==5)
        {
            var ground=sites.Values.Where(l=>l.Site?.Kind==Facility.Cemetery).OrderByDescending(l=>l.Width*l.Depth).FirstOrDefault();
            if(ground.Site==null)return;
            gate=ground.Threshold+ground.Front*7-ground.Right*1.6f;
            aim=ground.At;
        }
        else if(point is >=6 and <=9)
        {
            var sample=StreetExample(point);
            if(!sample.Direct && sample.Garden==0)return;
            gate=V(sample.Door.Gate);
            aim=gate+sample.Right*.8f-sample.Front*(point>=8?.58f:sample.Direct?.21f:1.45f);
        }
        else
        {
            // Back up along the public way for an oblique view of the frontage.
            var approach=plan.Ways.Where(w=>w.Road>=0 && (V(w.A)==gate || V(w.B)==gate))
                .OrderByDescending(w=>w.Length).FirstOrDefault();
            if(approach.Length>0)
            {
                var away=(V(approach.A)==gate?V(approach.B):V(approach.A))-gate;
                gate+=away.Normalized()*Math.Min(11,away.Length()*.8f);
            }
        }
        if(point==1)aim=aim.Lerp(V(target.Door.Gate),.50f);
        position=gate;pending=true;Stream(preview);
        if(!Clear(position))position=NearestOpen(gate);
        var dir=(aim-position).Normalized();
        yaw=MathF.Atan2(-dir.X,-dir.Y);pitch=point switch{5=>-.09f,3 or 4=>-.04f,6 or 7=>.08f,8 or 9=>.24f,_=>.18f};
        stride=0;SetEye();TickPeople(0);
    }
    private Vector2 NearestOpen(Vector2 from)
    {
        from=InBounds(from);
        // A click can land deep in the river, well beyond a doorway's search radius.
        if(NearbySpace(from,Clear,240) is {} spot)return spot;
        foreach(var gate in lots.Select(l=>V(l.Door.Gate)).OrderBy(p=>p.DistanceSquaredTo(from)))
            if(Clear(gate))return gate;
        throw new InvalidOperationException("Blocked street entrance");
    }
    private static Vector2? NearbySpace(Vector2 from,Func<Vector2,bool> free,int rings)
    {
        if(free(from))return from;
        for(int ring=1;ring<=rings;ring++)
        {
            float radius=ring*.25f;
            int count=Math.Max(16,ring*4);
            for(int j=0;j<count;j++)
            {
                var candidate=from+Vector2.FromAngle(MathF.Tau*j/count)*radius;
                if(free(candidate))return candidate;
            }
        }
        return null;
    }
    private bool Deck(Vector2 p)=>bridges.Any(b=>b.Nearest(p).DistanceTo(p)<b.Width*.5f-.31f);
    private bool Clear(Vector2 query)
    {
        if(PortalBlocked(query))return false;
        if(Bank(query)<3.6f && !Deck(query))return false;
        if(InBounds(query)!=query)return false;
        var key=CellAt(query);
        if(cells.TryGetValue(key,out var here))
            foreach(var field in here.Crops)if(field.Blocks(query))return false;
        for(int i=-1;i<=1;i++)
        for(int j=-1;j<=1;j++)
        {
            if(!cells.TryGetValue(key+new Vector2I(i,j),out var cell))continue;
            foreach(var wall in cell.Boundaries)
                if(wall.Nearest(query).DistanceSquaredTo(query)<.4f*.4f)return false;
            foreach(var lot in cell.Lots)
            {
                var diff=query-lot.At;
                float x=MathF.Abs(diff.Dot(lot.Right)),z=diff.Dot(lot.Front);
                if(lot.Yard)
                {
                    if(x<.55f && z>=-lot.Depth+.52f)continue;
                }
                float padding=lot.Yard?.49f:.36f;
                if(lot.Garden>0 && z>=lot.Depth && z<=lot.Depth+lot.Garden+.34f)
                {
                    if(Math.Abs(x-lot.Width)<.38f)return false;
                    if(z>lot.Depth+lot.Garden-.5f && x>.5f && x<lot.Width+.38f)return false;
                }
                if(lot.Rear.Length>0 && z< -lot.Depth &&
                   z> -lot.Depth-lot.Rear.Length-padding &&
                   Math.Abs(diff.Dot(lot.Right)-lot.Rear.Centre)<lot.Rear.HalfWidth+padding)return false;
                if(x<lot.Edge(Math.Sign(diff.Dot(lot.Right)),z)+padding && Math.Abs(z)<lot.Depth+padding)return false;
                if(lot.Stall && z>lot.Depth && z<lot.Depth+1.52f && x>.53f && x<lot.Span+.24f)return false;
                if(lot.Stall && diff.Dot(lot.Right)>lot.Span-1.75f && x<lot.Span+.27f && z>lot.Depth && z<lot.Depth+2.19f && diff.Dot(lot.Right)>.54f)return false;
            }
            foreach(var p in cell.Trunks)
            {
                float distance=p.DistanceSquaredTo(query);
                if(distance>1.5f)continue;
                float clearance=cell.Girth.TryGetValue(p,out var radius)?.26f+radius*1.32f:.5831f;
                if(distance<clearance*clearance)return false;
            }
        }
        return true;
    }
    private void Move(Vector2 delta)
    {
        if(below!=null){MoveBelow(delta);return;}
        if(inside!=null){MoveIndoors(delta);return;}
        int n=Math.Max(1,(int)MathF.Ceiling(delta.Length()/.16f));
        var step=delta/n;
        for(int i=0;i<n;i++)
        {
            if(Clear(position+step))position+=step;
            else
            {
                if(Clear(position+new Vector2(step.X,0)))position.X+=step.X;
                if(Clear(position+new Vector2(0,step.Y)))position.Y+=step.Y;
            }
        }
    }
    private void SetEye()
    {
        if(below!=null){BelowEye();return;}
        FloorButtons();
        NearbyLights();
        eye.Position=Flat(position)+Vector3.Up*((Deck(position)?1.71f:Height(position)+.13f)+1.65f+MathF.Sin(stride)*.029f);
        if(inside!=null)eye.Position=IndoorPoint(feet.X,altitude+1.61f+MathF.Sin(stride)*.018f,feet.Y);
        ForestLight();
        eye.Rotation=new Vector3(pitch,yaw,0);hud.QueueRedraw();
    }
}
