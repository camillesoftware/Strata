using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
using Godot;
using Strata.Simulation.Millennium;
using FileAccess=System.IO.FileAccess;
using IOPath=System.IO.Path;

internal partial class StreetWorld
{
    private HouseholdInventory? inventory;
    private HousePlan originalLayout=null!;
    private readonly string checkRun=Guid.NewGuid().ToString("N");
    private string moveFile="";
    private string? originalJson;
    private List<ObjectMove> edits=[];
    private bool locked;

    private void LoadInventory(Lot lot)
    {
        inventory=null;
        if(occupants==null || !lot.Door.Home)return;
        originalLayout=layout;
        var history=plan.History;
        string settings=JsonSerializer.Serialize(new {history.Seed,history.Policy,history.Society,history.WalkingEnabled});
        string world=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(settings)))[..24];
        if(history.ClimateEnabled)world+="-climate";
        string root=preview?IOPath.Combine(IOPath.GetTempPath(),"Strata-checks",checkRun):
            ProjectSettings.GlobalizePath("user://households");
        moveFile=IOPath.Combine(root,world,$"city-{plan.City}-ward-{occupants.Plot}-home-{occupants.Number}-built-{occupants.Built}.json");
        locked=false;originalJson=null;edits=[];
        try
        {
            if(File.Exists(moveFile))
            {
                originalJson=File.ReadAllText(moveFile);
                edits=JsonSerializer.Deserialize<List<ObjectMove>>(originalJson)??throw new JsonException();
            }
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException)
        {
            locked=true;GD.PushWarning("Household history unavailable: "+e.Message);
        }
        inventory=BuildInventory(edits);
        layout=inventory.Plan;
    }

    private HouseholdInventory BuildInventory(List<ObjectMove> moves)=>
        new(originalLayout,occupants!,plan.Year,f=>ClearsWindows(inside!.Value,f),moves);

    private bool SaveArrangement(List<ObjectMove> proposed)
    {
        if(locked){arrangeNote="Saved history unavailable. Read only.";return false;}
        var changed=BuildInventory(proposed);
        if(!changed.Plan.Free(feet.X,feet.Y,storey))
        {
            arrangeNote="Step away from the destination first.";return false;
        }
        string temp=moveFile+"."+Guid.NewGuid().ToString("N")+".part";
        try
        {
            Directory.CreateDirectory(IOPath.GetDirectoryName(moveFile)!);
            using var guard=new FileStream(moveFile+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None);
            string? existing=File.Exists(moveFile)?File.ReadAllText(moveFile):null;
            if(existing!=originalJson)
            {
                arrangeNote="Home changed. Re-enter it to reload.";return false;
            }
            string json=JsonSerializer.Serialize(proposed);
            File.WriteAllText(temp,json);
            File.Move(temp,moveFile,true);
            originalJson=json;
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning(e.Message);arrangeNote="Could not save. No changes made.";return false;
        }
        edits=proposed;inventory=changed;layout=changed.Plan;
        rooms.QueueFree();rooms=new Node3D();AddChild(rooms);
        Furnish();TickPeople(0);hud.QueueRedraw();
        return true;
    }

    private void UndoPlacement()
    {
        int index=edits.FindLastIndex(m=>m.Year==plan.Year);
        if(index<0){arrangeNote="No moves to undo this year.";return;}
        var pendingMoves=new List<ObjectMove>(edits);
        pendingMoves.RemoveAt(index);
        if(SaveArrangement(pendingMoves)){arrangeNote="Last move undone.";chosenItem=null;}
    }

    private bool PickBelonging(Vector2 pixel)
    {
        if(inventory==null || inside is not {} lot || stair>=0)return false;
        var ray=eye.ProjectRayNormal(pixel);
        var pos=eye.Position-originFloor;
        var x=Flat(lot.Right);var z=-Flat(lot.Front);
        var eyeLocal=new Vector3(pos.Dot(x),pos.Y,pos.Dot(z));
        var direction=new Vector3(ray.Dot(x),ray.Y,ray.Dot(z));
        float best=6;
        string? selected=null;
        foreach(var item in inventory.Items.Values)
        {
            var q=item.Position;
            if(q.Level!=storey)continue;
            float height=item.Kind switch {
                Fitting.Bookcase or Fitting.Loom=>1.78f,Fitting.Bed=>.73f,Fitting.Jug=>.24f,
                Fitting.Hammer or Fitting.Book=>.09f,
                _=>item.Top>0?item.Top:item.Handling==Handling.Portable?.18f:.9f};
            var box=new Aabb(new Vector3(q.X-q.HalfX,q.Level*layout.Floor+q.Elevation,q.Z-q.HalfZ),
                new Vector3(q.HalfX*2,height,q.HalfZ*2));
            float enter=0,exit=best;
            for(int axis=0;axis<3;axis++)
            {
                float d0=box.Position[axis]-eyeLocal[axis],d1=box.End[axis]-eyeLocal[axis];
                if(Math.Abs(direction[axis])<.00001f)
                {
                    if(d0>0 || d1<0){exit=-1;break;}
                    continue;
                }
                float a=d0/direction[axis],b=d1/direction[axis];
                enter=Math.Max(enter,Math.Min(a,b));exit=Math.Min(exit,Math.Max(a,b));
            }
            if(enter>exit)continue;
            var point=eyeLocal+direction*enter;
            float part=layout.Rooms[storey].Partition;
            if(part>0 && (point.Z-part)*(feet.Y-part)<0 &&
                Math.Abs(feet.X+(point.X-feet.X)*(part-feet.Y)/(point.Z-feet.Y))>.52f)continue;
            float d=point.DistanceTo(eyeLocal);
            if(d>=best)continue;
            best=d;selected=item.Id;
        }
        if(selected==null)return false;
        OpenArrangement(selected);
        return true;
    }

    internal void OpenFurnishedHome()
    {
        if(inside!=null)ExitHouse();
        var target=homeLots.OrderByDescending(l=>layouts[l.Door].Contents.Any(f=>f.Kind==Fitting.Table))
            .ThenByDescending(l=>l.Floors>1)
            .ThenByDescending(l=>layouts[l.Door].Contents.Length)
            .ThenByDescending(l=>l.Width).First();
        ShowDetails(target);DoorAction();OpenArrangement();
        GD.Print($"OBJECTS_READY {CityName} home {visitAddress} ward {target.Door.Plot+1} · {inventory!.Items.Count} objects");
    }
}
