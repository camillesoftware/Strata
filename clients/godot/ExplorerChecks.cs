using Godot;
using System;
using System.IO;
using System.Linq;
using Strata.Contracts;
using static SurveyChecks;

public partial class SurveyView
{
    private async void ExplorerSmoke()
    {
        try { await CheckExplorerMap(); GetTree().Quit(); }
        catch(Exception ex) { GD.PrintErr(ex); GetTree().Quit(1); }
    }

    private async System.Threading.Tasks.Task CheckExplorerMap()
    {
        PickMode(SurveyMode.WorldBuilder);
        // The headless backend gives us a tiny dummy window. Exercise a real desktop layout.
        if(DisplayServer.GetName()=="headless")
        {
            explorerScreen.SetAnchorsPreset(LayoutPreset.TopLeft);
            explorerScreen.Size=new Vector2(1280,720);
        }
        await OpenExplorer();
        var canvas=explorerMap;
        Require(canvas.Page!=null && canvas.IsVisibleInTree() && canvas.Size.X>300 && canvas.Size.Y>=180,
            $"Missing usable map at {canvas.Size} · {explorerStatus.Text}");
        int town=canvas.HighlightTown;
        Require(ActiveTown.Name=="Heatherwood" && ActiveTown.Population==56 && CurrentPage.Year==26,"Wrong starting year");
        void Click(Vector2 point,bool twice=false)
        {
            using var mb=new InputEventMouseButton {Position=point,Pressed=true,DoubleClick=twice,ButtonIndex=MouseButton.Left};
            canvas._GuiInput(mb);
            mb.Pressed=false; canvas._GuiInput(mb);
        }
        void Wheel(bool up,Vector2 point)
        {
            using var mb=new InputEventMouseButton {Position=point,Pressed=true,ButtonIndex=up?MouseButton.WheelUp:MouseButton.WheelDown};
            canvas._GuiInput(mb);
        }
        Navigate(0);
        Click(canvas.Size/2);
        Require(canvas.Selection.Planet>=0 && pickedKind.Text.Contains("PLANET"),
            $"Planet inspection failed. {canvas.Size} {canvas.Eye} {canvas.Density} · {canvas.Selection} · {canvas.PickAt(canvas.Size/2)}");
        Click(canvas.ScreenPoint(Vector2.Zero),true);
        Require(canvas.Selection.Cell>=0 && canvas.Across < 600000,"Could not enter Edrin");
        var cursor=canvas.Size*new Vector2(.62f,.54f);
        var anchor=canvas.MapPoint(cursor);
        Wheel(true,cursor);
        Require(canvas.ScreenPoint(anchor).DistanceTo(cursor)<.2f,"Lost cursor anchor.");
        Wheel(false,cursor);
        var focus=canvas.ScreenPoint(canvas.TownCentre(town));
        Click(focus);
        Require(canvas.Selection.Town==town,"Settlement marker failed.");
        for(int i=0;i<20 && canvas.Density<.15f;i++) Wheel(true,focus);
        Require(canvas.Density>=.15f && canvas.PickAt(focus).Town==town,"Wheel lost village.");
        Navigate(2);
        var farm=canvas.Layouts[town];
        Click(canvas.ScreenPoint(canvas.TownOrigin(town)+farm.Plots[0].GetCenter()));
        Require(canvas.Selection.Plot==0 && pickedName.Text=="Wheat","Strip pick lost.");
        Navigate(3);
        var yard=ActiveTown.Districts[0].Gardens[0];
        Click(canvas.ScreenPoint(canvas.TownOrigin(town)+farm.Districts[0].Position+new Vector2(2*yard[0]+1,2*yard[1]+1)));
        Require(canvas.Selection.Garden==0 && pickedName.Text=="Kitchen garden","Garden missing.");
        var building=canvas.BuildingCentre(town,0,0);
        Click(canvas.ScreenPoint(building),true);
        Require(canvas.Selection.Building==0 && canvas.RoofsOff && pickedBody.Text.Contains("Quian"),"House did not open.");
        var place=canvas.Eye;
        var initial=canvas.Selection;
        var hearth=canvas.ScreenPoint(building+new Vector2(-.34f,-1.85f));
        Click(hearth);
        Require(canvas.Selection.Fixture>=0 && pickedBody.Text.Contains("hearth"),"Hearth inspection failed.");
        using(var button=new InputEventMouseButton {Position=canvas.Size/2,Pressed=true,ButtonIndex=MouseButton.Left})
        using(var move=new InputEventMouseMotion {ButtonMask=MouseButtonMask.Left,Position=canvas.Size/2+new Vector2(85,20)})
        {
            canvas._GuiInput(button); canvas._GuiInput(move); button.Pressed=false; button.Position=move.Position; canvas._GuiInput(button);
            Require(canvas.Eye!=place && canvas.Selection.Fixture>=0,"Dragging must pan without changing selection.");
        }
        InspectPoint(initial,true);
        PlayHistory(1); TickHistory(.5);
        Require(CurrentPage.Year==27 && ActiveTown.Population==60 && canvas.Eye==place,"Playback lost house or date.");
        PlayHistory(-1); TickHistory(.5);
        Require(CurrentPage.Year==26 && timeDirection==0,"Reverse did not stop at founding.");
        yearsBar.Value=185;
        Require(CurrentPage.Year==185 && ActiveTown.Population==158 && pickedBody.Text.Contains("Hehen") &&
            !pickedBody.Text.Contains("Quian") && canvas.Eye==place,"Timeline did not follow the building.");
        var later=ActiveTown.Districts[0].Buildings;
        int newHouse=Array.FindIndex(later,b=>b.Built>26);
        Require(newHouse>=0,"Expected a later building.");
        InspectPoint(new(town,0,newHouse),false);
        SeekHistory(26);
        Require(canvas.Selection.Building<0 && pickedBody.Text.Contains("absent"),"A future building appeared early.");
        SeekHistory(185);
        Require(canvas.Selection.Building==newHouse,"Did not recover the selected plot.");
        SeekHistory(26); InspectPoint(initial,true);
        Require(pickedBody.Text.Contains("Quian") && !pickedBody.Text.Contains("Hehen"),"Rewind leaked later residents.");
        for(int i=0;i<52;i++) Wheel(false,canvas.Size/2);
        Require(canvas.Across>30000000,"Unable to zoom back to the planet.");
        await LeaveExplorer();
        Require(!explorerScreen.Visible && atlasScreen.Visible,"Could not return to atlas.");
        PickMode(SurveyMode.Discovery);
        Require(chronicle==null && canvas.Page==null && observedTown==null && pickedBody.Text=="","Concealed history retained.");
        GD.Print("EXPLORER_MAP_OK planet to hearth, wheel anchor, drag, inspect, play, seek, reverse and concealment");
    }

    private async void ExplorerPreview(string folder)
    {
        try
        {
            if (!Directory.Exists(folder) || DisplayServer.GetName()=="headless")
                throw new InvalidOperationException("Use a new capture directory and a rendered viewport.");
            PickMode(SurveyMode.WorldBuilder);
            await OpenExplorer();
            Require(explorerMap.Page!=null,explorerStatus.Text);
            async System.Threading.Tasks.Task Capture(string name)
            {
                for(int i=0;i<5;i++) await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var img=GetViewport().GetTexture().GetImage();
                using var output=new FileStream(Path.Combine(folder,name+".png"),FileMode.CreateNew,System.IO.FileAccess.Write);
                output.Write(img.SavePngToBuffer());
            }
            await Capture("Village");
            Navigate(0); await Capture("Planet");
            Navigate(1); await Capture("Region");
            Navigate(2); await Capture("Fields");
            Navigate(4); await Capture("Home");
            SeekHistory(185); await Capture("Later");
            Navigate(3); await Capture("Growth");
            GD.Print("EXPLORER_RENDER_OK");
            GetTree().Quit();
        }
        catch(Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
    }
}
