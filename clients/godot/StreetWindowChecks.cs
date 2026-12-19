using Godot;
using System;
using System.Linq;
using Strata.Simulation.Millennium;
using static SurveyChecks;

internal partial class StreetWorld
{
    private void CheckWindows()
    {
        int panes=0,flights=0,addresses=0,unlit=0,rooms=0,darkRooms=0,missingHearth=0;
        foreach(var lot in lots)
        {
            if(!layouts.TryGetValue(lot.Door,out var shell))continue;
            string label=lot.Door.Address;
            foreach(var s in shell.Stairs)
            {
                int wall=s.X>0?2:3;
                Require(Windows(lot,s.Level,wall).Length==0 && Windows(lot,s.Level+1,wall).Length==0,
                    "Window beside staircase "+label);
                flights++;
            }
            for(int level=0;level<lot.Floors;level++)
            {
                float part=shell.Rooms[level].Partition;
                bool front=false,rear=false;
                for(int face=0;face<4;face++)
                {
                    float end=float.NegativeInfinity;
                    foreach(var glass in Windows(lot,level,face))
                    {
                        float x=glass.Along,r=glass.Half;
                        float extent=glass.Pane.HalfWidth+Math.Max(.12f,.095f+2*glass.Pane.Shutter);
                        Require(Math.Abs(glass.Pane.Centre)+extent<(face<2?lot.Width:lot.Depth) &&
                            (face!=0 || level!=0 || Math.Abs(glass.Pane.Centre)-extent>=.89f),"Exterior window clearance "+label);
                        Require(x-r>end && r>=.20f,"Overlapping windows "+label);
                        end=x+r;
                        Require(face!=0 || level!=0 || Math.Abs(x)-r>.86f,"Glazed doorway "+label);
                        if(face>=2 && part>0)Require(Math.Abs(x-part)>r+.19f,"Partition in window "+label);
                        if(face==0 || face>=2 && x<part)front=true;else rear=true;
                        panes++;
                    }
                }
                if(!lot.Door.Home)continue;
                if(!front && !rear)
                {
                    if(unlit<5)GD.Print($"NO_WINDOW {label} {level} w {shell.Width} d {shell.Depth}");
                    unlit++;
                }
                rooms+=part>0?2:1;
                if(!front && (!rear || part>0))darkRooms++;
                if(!rear && part>0)darkRooms++;
            }
            void Inspect(HousePlan plan)
            {
                float w=plan.Width*.5f;
                foreach(var item in plan.Contents)
                {
                    if(item.Kind is Fitting.Stool or Fitting.Bench)continue;
                    var bounds=new Rect2(item.X-item.HalfX,item.Z-item.HalfZ,2*item.HalfX,2*item.HalfZ);
                    for(int face=0;face<4;face++)
                    foreach(var glass in Windows(lot,item.Level,face))
                    {
                        float r=glass.Half+.17f;
                        var zone=face<2?new Rect2(glass.Along-r,face==0?0:plan.Depth-1,2*r,1):
                            new Rect2(face==2?w-1:-w,glass.Along-r,1,2*r);
                        Require(!bounds.Intersects(zone),$"{item.Kind} in front of window {label}");
                    }
                }
            }
            Inspect(shell);
            if(!lot.Door.Home)continue;
            addresses++;
            for(int n=lot.Door.First+1;n<=lot.Door.Last;n++)
            {
                var occupant=Lookup(lot.Door.Plot,n);
                var alternate=HouseholdLayout(lot,occupant);
                Require(alternate.Stairs.SequenceEqual(shell.Stairs) && alternate.Contents.Length>0,"Lost shared layout "+label);
                if(!alternate.Contents.Any(q=>q.Kind==Fitting.Hearth))missingHearth++;
                Inspect(alternate);
                addresses++;
            }
        }
        GD.Print($"WINDOW_SURVEY {panes} windows, {addresses} households, {flights} stairwells, {unlit} dark floors, {darkRooms}/{rooms} dark rooms, {missingHearth} alternate homes without hearth");
        Require(panes>0 && flights>0 && addresses>homeLots.Count && unlit==0 && darkRooms==0 && missingHearth==0,"Window coverage");
    }
}
