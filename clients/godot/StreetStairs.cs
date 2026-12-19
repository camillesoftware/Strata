using Godot;
using System;
using System.Collections.Generic;

internal partial class StreetWorld
{
    private Button upstairs=null!,downstairs=null!;
    private readonly Queue<Vector2> stairWalk=[];
    private void FloorButtons()
    {
        upstairs.Visible=inside!=null && !showJournal && (stair>=0 || storey<layout.Stairs.Length);
        downstairs.Visible=inside!=null && !showJournal && (stair>=0 || storey>0);
    }

    // The plan guarantees two clear transverse landings and a central aisle.
    // Walk to the flight along that aisle, using the same feet and collision
    // checks as manual movement. No floor change until reaching the last step.
    private void TakeStairs(bool up)
    {
        if(inside==null)return;
        int index=stair>=0?stair:up?storey:storey-1;
        if(index<0 || index>=layout.Stairs.Length)return;
        ResetControls();showJournal=false;
        var flight=layout.Stairs[index];
        if(stair<0)
        {
            float at=up?flight.Start*.5f:(flight.End+layout.Depth)*.5f;
            stairWalk.Enqueue(new(0,feet.Y));
            stairWalk.Enqueue(new(0,at));
            stairWalk.Enqueue(new(flight.X,at));
        }
        float finish=up?(flight.End+layout.Depth)*.5f:flight.Start*.5f;
        stairWalk.Enqueue(new(flight.X,finish));
        stairWalk.Enqueue(new(0,finish));
    }

    private void FollowStairs(float dt)
    {
        if(inside is not {} lot || stairWalk.Count==0)return;
        while(stairWalk.TryPeek(out var point) && feet.DistanceSquaredTo(point)<.0001f)stairWalk.Dequeue();
        if(!stairWalk.TryPeek(out var next))return;
        var delta=next-feet;
        var world=lot.Right*delta.X-lot.Front*delta.Y;
        float angle=MathF.Atan2(-world.X,-world.Y);
        yaw=Mathf.LerpAngle(yaw,angle,1-MathF.Exp(-7*dt));
        pitch=Mathf.Lerp(pitch,stair<0?-.25f:delta.Y>0?.08f:-.59f,1-MathF.Exp(-6*dt));
        var start=feet;
        MoveIndoors(world.LimitLength((stair<0?2.05f:1.62f)*dt));
        if(feet.DistanceSquaredTo(start)<1e-10f && dt>0)stairWalk.Clear();
        stride+=start.DistanceTo(feet)*3.5f;
        SetEye();
    }
}
