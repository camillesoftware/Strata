using Godot;
using System;
using System.Linq;
using Strata.Simulation.Millennium;

// Positions stay in street metres, independent of map zoom, routes and census year.
internal readonly record struct StreetLocation(Vector2 Position,float Yaw,float Pitch,RoomLocation? Room=null);
internal readonly record struct RoomLocation(Entrance Door,int Address,Vector2 Feet,int Level,int Stair);

internal partial class StreetWorld
{
    internal StreetLocation? Arrival {get;init;}
    internal bool ReturnToMap {get;init;}
    internal int CurrentHour=>Minute/60;
    internal StreetLocation Location=>inside is {} lot
        ?new(lot.Threshold+lot.Right*feet.X-lot.Front*feet.Y,yaw,pitch,new(lot.Door,visitAddress,feet,storey,stair))
        :new(position,yaw,pitch);

    internal static Vector2 InBounds(Vector2 point)=>point.Clamp(new Vector2(-655,-572),new Vector2(2205,1548));

    private void Arrive(StreetLocation spot)
    {
        if(spot.Room is not {} room || !ResumeRoom(spot.Position,room))
        {
            position=InBounds(spot.Position);
            // Terrain generation adds tree collision. Include neighbouring cells
            // before checking a point on an edge or searching for a clear spot.
            pending=true;
            Stream(preview,nearby:true);
            position=NearestOpen(position);
        }
        yaw=spot.Yaw;pitch=spot.Pitch;
        SetEye();TickPeople(0);
    }

    private bool ResumeRoom(Vector2 at,RoomLocation room)
    {
        var lot=lots.FirstOrDefault(l=>l.Door.Site==room.Door.Site && (!room.Door.Home ||
            l.Door.Plot==room.Door.Plot && room.Address>=l.Door.First && room.Address<=l.Door.Last));
        if(lot.Width==0 || !layouts.TryGetValue(lot.Door,out var drawing))return false;
        // A replacement building can inherit the address at another location.
        var offset=at-lot.Threshold;
        var local=new Vector2(offset.Dot(lot.Right),-offset.Dot(lot.Front));
        if(local.DistanceSquaredTo(room.Feet)<.000001f)local=room.Feet;
        if(Math.Abs(local.X)>drawing.Width/2 || local.Y<0 || local.Y>drawing.Depth)return false;

        EnterRoom(lot,drawing,room.Address);
        if(room.Stair>=0 && room.Stair<layout.Stairs.Length &&
            layout.Stairs[room.Stair] is var flight && local.Y>flight.Start && local.Y<flight.End &&
            Math.Abs(local.X-flight.X)<=flight.Half-.14f)
        {
            storey=room.Level;stair=room.Stair;
            IndoorStep(local);
        }
        else if(room.Level<layout.Rooms.Length &&
            NearbySpace(local,q=>layout.Free(q.X,q.Y,room.Level),24) is {} open)
        {
            feet=open;storey=room.Level;altitude=storey*layout.Floor;
        }
        // Otherwise keep the clear entry point supplied by EnterRoom.
        position=lot.Threshold+lot.Right*feet.X-lot.Front*feet.Y;
        return true;
    }
}
