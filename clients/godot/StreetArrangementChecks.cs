using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Strata.Simulation.Millennium;
using static SurveyChecks;

internal partial class StreetWorld
{
    private async Task CheckArrangement(Func<string,Task> save)
    {
        void KeyPress(Key k)=>HandleStreetInput(new InputEventKey{Pressed=true,Keycode=k});
        void Click(Vector2 at)
        {
            foreach(bool pressed in new[]{true,false})HandleStreetInput(new InputEventMouseButton{
                ButtonIndex=MouseButton.Left,Position=at,Pressed=pressed});
        }
        OpenFurnishedHome();
        await save("Arrange");
        var lot=inside!.Value;
        var inv=inventory!;
        var table=inv.Items.Values.First(b=>b.Kind==Fitting.Table);
        var jug=inv.Items.Values.First(b=>b.Kind==Fitting.Jug && b.Support==table.Id);
        Vector2 At(Belonging b)=>OnPlan(b.Position.X,b.Position.Z);
        Click(At(jug));
        Require(chosenItem==jug.Id,"Could not select a portable item");
        Click(OnPlan(0,1));
        Require(edits.Count==0 && chosenItem==jug.Id,"Dropped into walkway");
        KeyPress(Key.R);
        Vector2 FindSpot(Belonging item)
        {
            for(float z=.30f;z<layout.Depth;z+=.11f)
            for(float x=-layout.Width*.5f+.15f;x<layout.Width*.5f;x+=.10f)
            {
                var pt=OnPlan(x,z);
                var move=Target(pt);var check=Proposed(move);
                if(check.Valid && check.Support==null && Math.Abs(move.X-item.Position.X)+Math.Abs(move.Z-item.Position.Z)>.40f)
                    return pt;
            }
            throw new InvalidOperationException("No move for "+item.Id);
        }
        var spot=FindSpot(jug);
        HandleStreetInput(new InputEventMouseMotion{Position=spot});
        await save("Placing");
        Click(spot);
        Require(edits.Count==1 && inventory!.Items[jug.Id].Support==null && inventory.Items[jug.Id].Position.Turns==1,"Drop failed "+arrangeNote);
        var saved=inventory!.Items[jug.Id];
        KeyPress(Key.M);
        Require(!arranging,"Close arrangement");
        ExitHouse();ShowDetails(lot);DoorAction();
        Require(inventory!.Items[jug.Id]==saved && edits.Count==1,"Lost move on re-entry");
        KeyPress(Key.M);KeyPress(Key.Z);
        Require(inventory!.Items[jug.Id]==jug && edits.Count==0,"Undo failed");
        var furniture=inventory.Items.Values.Where(i=>i.Handling==Handling.Furniture && i.Position.Level==0)
            .OrderBy(i=>i.Kg).First();
        SelectItem(furniture.Id);
        Click(FindSpot(furniture));
        var placed=inventory!.Items[furniture.Id];
        Require(placed!=furniture && !layout.Free(placed.Position.X,placed.Position.Z,0),"Missing furniture collision");
        KeyPress(Key.Z);KeyPress(Key.M);
        Require(inventory!.Items[furniture.Id]==furniture,"Furniture undo");
        await save("Furnished");
        var crate=inventory.Items.Values.First(i=>i.Kind==Fitting.Crate && i.Position.Level==0);
        var pos=crate.Position;
        var toCrate=lot.Right*(pos.X-feet.X)-lot.Front*(pos.Z-feet.Y);
        yaw=MathF.Atan2(-toCrate.X,-toCrate.Y);
        pitch=MathF.Atan2(.34f-1.61f,toCrate.Length());SetEye();
        await save("Crate");
        Click(eye.UnprojectPosition(IndoorPoint(pos.X,.34f,pos.Z)));
        Require(arranging && chosenItem==crate.Id,"Selecting furniture from first person");
        KeyPress(Key.M);
        GD.Print($"OBJECTS_OK {inv.Items.Count} items, blocked aisle, turn, save, re-entry, collision, undo");
    }
}
