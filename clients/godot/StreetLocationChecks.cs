using Godot;
using System.Threading.Tasks;
using Strata.Simulation.Millennium;
using static SurveyChecks;

public partial class SurveyView
{
    private async Task CheckStreetReturn()
    {
        var original=em.Location??throw new System.InvalidOperationException("Tab did not record a position");
        SwitchMap(1);
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        Require(streetButton.IsVisibleInTree(),"No 3D button on the city map");
        var point=em.CheckStreetClick();
        Require(em.Location is {} chosen && chosen.Position.DistanceTo(point)<.001f &&
            chosen.Yaw==original.Yaw && chosen.Pitch==original.Pitch,"Wrong map destination");
        SwitchMap(9);
        Require(streetButton.IsVisibleInTree(),"No 3D button on wildlife");
        streetButton.EmitSignal(BaseButton.SignalName.Pressed);
        var visit=GetTree().Root.GetChild<StreetWorld>(-1);
        var spot=visit.Location;
        Require(!Visible && spot.Position.DistanceTo(point)<.001f,"3D missed clear ground");
        visit.BackToMapTest();
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        Require(Visible && em.Layer==9 && em.Location==spot,"Wrong return screen or position");
        SeekEmpire(101);SwitchMap(8);
        var later=EnterStreet(true,true);
        Require(later.Location==spot,"A year or route change moved the player");
        later.CheckBlockedArrival();
        later.BackToMapTest();
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        GD.Print("STREET_RETURN_OK map click, drag, zoom, wildlife, year, route");
    }
}

internal partial class StreetWorld
{
    internal void CheckBlockedArrival()
    {
        var blocked=Location with {Position=market.At};
        Require(!Clear(blocked.Position),"Test needs an occupied spot");
        Arrive(blocked);
        Require(Clear(position) && position.DistanceTo(market.At)<market.Radius+2 &&
            yaw==blocked.Yaw && pitch==blocked.Pitch,"Blocked arrival lost direction or missed the building");
    }
}

internal partial class EmpireCanvas
{
    internal Vector2 CheckStreetClick()
    {
        var before=Location;
        var centre=Size/2;
        void Click(Vector2 point,bool down)=>_GuiInput(new InputEventMouseButton
            {ButtonIndex=MouseButton.Left,Position=point,Pressed=down});
        _GuiInput(new InputEventMouseButton{ButtonIndex=MouseButton.WheelUp,Position=centre,Pressed=true});
        Click(centre,true);
        var delta=new Vector2(21,17);
        _GuiInput(new InputEventMouseMotion{Position=centre+delta,Relative=delta});
        Click(centre+delta,false);
        Require(Location==before,"Panning changed the 3D destination");
        var target=new Vector2(168,105);
        var at=Screen(target);
        Click(at,true);Click(at,false);
        return target*WalkingPlan.MetresPerUnit;
    }
}
