using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Strata.Simulation.Millennium;
using static SurveyChecks;

internal partial class StreetWorld
{
    private async Task CheckStairWalks(Func<string,Task> save)
    {
        int flights=0,buildings=0;
        bool bedroom=false;
        foreach(var lot in lots.Where(l=>layouts.TryGetValue(l.Door,out var plan) && plan.Stairs.Length>0)
            .OrderByDescending(l=>l.Door.Home).ThenByDescending(l=>l.Width))
        {
            ShowDetails(lot);DoorAction();
            Require(inside?.Door==lot.Door,"Stair visit failed");
            string label=lot.Door.Address;
            foreach(var s in layout.Stairs)
            {
                Require(s.Half*2>=1.05f && (s.End-s.Start)/s.Steps>=.2f && s.Start>=1.15f &&
                    layout.Depth-s.End>=1.15f,"Small stair "+label);
                for(int level=s.Level;level<=s.Level+1;level++)
                foreach(float z in new[]{s.Start*.5f,(s.End+layout.Depth)*.5f})
                for(int k=0;k<=10;k++)Require(layout.Free(s.X*k/10,z,level),"Blocked turn "+label);
            }
            void Walk(int target)
            {
                bool up=target>storey;
                HandleStreetInput(new InputEventKey{Keycode=up?Key.U:Key.L,Pressed=true});
                bool climbed=false;
                for(int i=0;i<600 && stairWalk.Count>0;i++)
                {
                    Advance(.04f);
                    climbed|=stair>=0;
                }
                Require(climbed && storey==target && stair<0 && stairWalk.Count==0 && Math.Abs(feet.X)<.02f &&
                    Math.Abs(altitude-target*layout.Floor)<.001f && layout.Free(feet.X,feet.Y,target),
                    $"Blocked assisted walk {label} to {target}, at {feet}, stair {stair} floor {storey}");
            }
            for(int i=1;i<layout.Rooms.Length;i++)Walk(i);
            if(!bedroom && lot.Door.Home && layout.Contents.Any(f=>f.Level==storey && f.Kind==Fitting.Bed))
            {
                bedroom=true;
                var bed=layout.Contents.First(f=>f.Level==storey && f.Kind==Fitting.Bed);
                float roomEnd=layout.Rooms[storey].Partition;
                float viewZ=bed.Z+(bed.Z>layout.Depth*.5f?-1.65f:1.65f);
                if(roomEnd>0)viewZ=bed.Z>roomEnd?Math.Max(viewZ,roomEnd+.39f):Math.Min(viewZ,roomEnd-.39f);
                Move(-lot.Front*(viewZ-feet.Y));
                var toBed=lot.Right*bed.X-lot.Front*(bed.Z-feet.Y);
                yaw=MathF.Atan2(-toBed.X,-toBed.Y);pitch=-.30f;SetEye();TickPeople(0);
                await save("Bedchamber");
            }
            for(int i=layout.Rooms.Length-2;i>=0;i--)Walk(i);
            if(buildings==0)
            {
                // Stress the alternating flights at the narrowest supported
                // width and in a large home, independent of local demand.
                var original=layout;
                foreach(int levels in new[]{3,4})
                {
                    layout=HousePlan.Design(properties[lot.Door],levels==3?1.69f:4.3f,levels==3?5.5f:9.8f,2.8f,levels);
                    for(int i=1;i<levels;i++)Walk(i);
                    for(int i=levels-2;i>=0;i--)Walk(i);
                }
                layout=original;
                feet=new(0,layout.Stairs[0].Start*.5f);
            }
            // Approach both ends off-centre, push against the railing,
            // reverse part-way, then finish the entire trip using manual motion.
            var first=layout.Stairs[0];
            float side=Math.Sign(first.X),at=first.Start*.5f;
            Move(lot.Right*(first.X+side*(first.Half-.04f)));
            Move(-lot.Front*(layout.Depth*.5f-at)+lot.Right*(side*.07f));
            Require(stair==0 && altitude>0 && altitude<layout.Floor,"Could not enter flight "+label);
            Move(lot.Front*(layout.Depth*.5f-at));
            Require(stair==-1 && storey==0 && altitude==0,"Could not reverse "+label);
            Move(-lot.Front*(layout.Depth-2*at));
            Require(stair==-1 && storey==1,"Manual ascent "+label);
            Move(lot.Right*(first.X-side*(first.Half-.04f)-feet.X));
            Move(lot.Front*(layout.Depth-2*at));
            Require(stair==-1 && storey==0 && altitude==0,"Manual descent "+label);
            TakeStairs(true);
            for(int i=0;i<400 && altitude<layout.Floor*.4f;i++)Advance(.04f);
            HandleStreetInput(new InputEventKey{Pressed=true,Keycode=Key.Escape});
            var stopped=feet;
            Advance(.08f);
            Require(stair==0 && feet==stopped && inside!=null,"Could not pause on stairs "+label);
            Walk(0);
            flights+=layout.Stairs.Length;buildings++;
            ExitHouse();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        Require(flights>0 && bedroom,"No multi-storey house");
        OpenWorkshop();
        await save("Interior");
        var workshop=inside!.Value;
        var hearth=layout.Contents.FirstOrDefault(f=>f.Kind==Fitting.Hearth);
        if(hearth.HalfZ>0)
        {
            float at=Math.Max(layout.Depth*.7f,hearth.Z-1.6f);
            Move(-workshop.Front*(at-feet.Y));
            var target=workshop.Right*hearth.X-workshop.Front*(hearth.Z-feet.Y);
            yaw=MathF.Atan2(-target.X,-target.Y);pitch=-.23f;SetEye();TickPeople(0);await save("Kitchen");
        }
        TakeStairs(true);
        for(int i=0;i<500 && stair<0;i++)Advance(.04f);
        Require(stair==0,"Workshop landing approach");
        TickPeople(0);await save("StairFoot");
        for(int i=0;i<500 && stairWalk.Count>0;i++)Advance(.04f);
        TakeStairs(false);
        for(int i=0;i<500 && stair<0;i++)Advance(.04f);
        Require(stair==0,"Workshop upper approach");
        pitch=-.67f;SetEye();TickPeople(0);await save("Landing");
        ResetControls();ExitHouse();
        GD.Print($"STAIRS_OK {buildings} buildings, {flights} flights, manual and guided");
    }
}
