using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    private DailyLife? life;
    private LivingHouse? visitingFamily;
    private WeatherDay[] residentYear=[];
    private Dictionary<string,Outlook> outlooks=[];
    private int Minute=>Math.Clamp((int)(clock*60),0,1439);
    private int lastMinute=-1;
    private static string TimeText(int minutes)=>$"{minutes/60:00}:{minutes%60:00}";

    private void SettleHouseholds()
    {
        string file=System.IO.Path.Combine(OS.GetExecutablePath().GetBaseDir(),"priorities.tsv");
        if(System.IO.File.Exists(file))outlooks=DailyLife.ReadOutlooks(System.IO.File.ReadLines(file));
        var sample=homeLots.OrderBy(h=>h.At.DistanceSquaredTo(market.At)).Take(120)
            .Select(h=>(h.Door,properties[h.Door]));
        life=new DailyLife(plan,sample,residentYear,outlooks);
        life.AdvanceTo(SurveyDay);
        foreach(var h in life.Homes)
        foreach(var p in h.Members)
        {
            var w=new Walker{Day=p,House=h,Member=p.Member,Address=h.Door,
                Offset=Sample(h.Title.Plot*31+h.Title.Number*3+p.Index,32)*.39f};
            // Attach lightweight nodes first. Bake a person's mesh only when seen.
            w.Body.Visible=false;AddChild(w.Body);
            walkers.Add(w);
        }
        peopleButton!.Visible=walkers.Count>0;
        TickPeople(0);
        GD.Print($"LIFE_READY {life.Homes.Length} homes {walkers.Count} residents {walkers.Count(w=>w.Day!.Traits.Local)} local profiles");
    }

    private void NextDate(float hour)
    {
        if(life==null)return;
        if(SurveyDay>=residentYear.Length){clock=23.999f;return;}
        clock=hour;SurveyDay++;
        observed=residentYear[SurveyDay-1];life.AdvanceTo(SurveyDay);
        struckCrops=residentYear.Take(SurveyDay).TakeLast(21).Any(d=>d.Events.HasFlag(Hazard.Hail) || d.Events.HasFlag(Hazard.Flood));
        burnScar|=observed.Events.HasFlag(Hazard.LightningFire);
        ReadWeather();
        foreach(var area in cells.Values)
        {
            area.Geometry?.QueueFree();area.Geometry=null;
        }
        pending=true;Stream(preview,nearby:true);
        if(inside==null && !Clear(position))
        {
            position=NearestOpen(position);
            SetEye();
        }
        if(inside!=null)CurrentFamily();
        lastMinute=-1;
    }

    private static (Vector2 Foot,Vector2 Heading) OnRoad(Walker w,Episode e,float minute)
    {
        var route=e.Trip!;
        if(w.Route!=route)
        {
            w.Route=route;w.Points=route.Points.Select(V).ToArray();w.Length=route.Metres;
        }
        float progress=Math.Clamp((minute-e.Start)/(e.End-e.Start),0,1);
        bool back=e.Action==Duty.Returning;
        w.Distance=back?(1-progress)*w.Length:progress*w.Length;
        float left=w.Distance;
        for(int i=1;i<w.Points.Length;i++)
        {
            var a=w.Points[i-1];var b=w.Points[i];
            float length=a.DistanceTo(b);
            if(left>length && i<w.Points.Length-1){left-=length;continue;}
            var dir=a.DirectionTo(b);
            float lateral=w.Offset*Math.Clamp(Math.Min(left,length-left),0,1);
            return (a+dir*Math.Min(left,length)+dir.Orthogonal()*lateral,back?-dir:dir);
        }
        return (w.Points[0],Vector2.Up);
    }

    private void TickSchedules()
    {
        int minute=Minute;
        if(minute!=lastMinute){hud.QueueRedraw();lastMinute=minute;}
        int visitor=0;
        foreach(var w in walkers)
        {
            var p=w.Day!;
            var e=p.At(minute);
            w.Moving=e.Walking;
            if(!e.Walking && e.Trip!=null && inside is {} building && e.Trip.Door==building.Door &&
                (!building.Door.Home || visitAddress==building.Door.First))
            {
                // The same person who walked here is now in the room. Keep
                // the entrance and the aisle clear and cap the visible crowd.
                w.Body.Visible=false;
                while(visitor<24)
                {
                    int k=visitor++;
                    float x=(k%2==0?-1:1)*Math.Min(layout.Width*.27f,.86f);
                    float z=1.2f+k/2*.81f;
                    if(z>layout.Depth-.48f || !layout.Free(x,z,0))continue;
                    var point=IndoorPoint(x,.045f,z);
                    if(point.DistanceSquaredTo(eye.Position-Vector3.Up*1.6f)<.58f ||
                        household.Any(m=>m.Body.Visible && m.Body.Position.DistanceSquaredTo(point)<.44f))continue;
                    EnsureDressed(w);
                    w.Body.Position=point;w.Body.Visible=true;
                    var face=building.Right*(x<0?1:-1);
                    w.Body.Rotation=new(0,MathF.Atan2(-face.X,-face.Y),0);
                    for(int j=0;j<4;j++)w.Limbs[j].Rotation=new(j<2?0:.34f*MathF.Sin(clock*1150+p.Index+j),0,0);
                    break;
                }
                continue;
            }
            // Residents at a venue are inside it. They approach the stall
            // outside a shop, and spread into the field through its opening.
            if(e.Trip==null || !e.Walking && e.Action is not (Duty.BuyFood or Duty.Harvest))
            {
                w.Body.Visible=false;continue;
            }
            var (foot,dir)=OnRoad(w,e,clock*60);
            if(!e.Walking)
            {
                var gate=V(e.Trip.Door.Gate);
                if(e.Trip.Door.Site==-2 && plan.Fields.TryGetValue(e.Trip.Door.Plot,out var parcel))
                {
                    var along=V(parcel.Approach).DirectionTo(gate);
                    float t=Math.Clamp(Math.Min(clock*60-e.Start,e.End-clock*60)*6,0,1);
                    foot=gate+(along*(3+4*w.Offset)+along.Orthogonal()*w.Offset*3)*t;
                    dir=along;
                }
                else
                {
                    var front=sites[e.Trip.Door.Site];
                    dir=gate.DirectionTo(front.Threshold);
                    foot=gate+dir*Math.Min(1,gate.DistanceTo(front.Threshold)*.65f)+dir.Orthogonal()*w.Offset*4;
                }
            }
            float distance=foot.DistanceSquaredTo(position);
            w.Body.Visible=distance<145*145 && distance>.46f && Clear(foot) &&
                !(inside is {} host && Math.Abs((foot-host.At).Dot(host.Right))<host.Width &&
                  Math.Abs((foot-host.At).Dot(host.Front))<host.Depth);
            if(!w.Body.Visible)continue;
            EnsureDressed(w);
            float wave=e.Walking?w.Distance*4.55f:clock*1350+p.Index;
            float height=Deck(foot)?1.73f:Height(foot)+.09f;
            w.Body.Position=Flat(foot)+Vector3.Up*(height+(e.Walking?MathF.Abs(MathF.Sin(wave))*.032f:0));
            w.Body.Rotation=new(e.Action==Duty.Harvest?-.27f+.18f*MathF.Sin(wave):0,MathF.Atan2(-dir.X,-dir.Y),0);
            for(int k=0;k<4;k++)
            {
                float phase=MathF.Sin(wave)*(k%2==0?1:-1);
                float swing=e.Walking?phase*(k<2?.43f:-.32f):k<2?0:.58f+phase*.18f;
                w.Limbs[k].Rotation=new(swing,0,0);
            }
        }
    }
    private void EnsureDressed(Walker w)
    {
        if(w.Limbs.Length!=0)return;
        var p=w.Day!;
        Dress(w,new Random(unchecked(w.House!.Title.Number*117+p.Member.Born*23+p.Index)));
        if(p.Age<16)w.Body.Scale*=Math.Clamp(.43f+p.Age*.036f,.45f,.95f);
    }
}
