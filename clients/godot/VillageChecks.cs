using Godot;
using System;
using System.Linq;
using static SurveyChecks;

public partial class SurveyView
{
    private void CheckFarmAndHome()
    {
        var book = villageBook!;
        VillagePlan.CheckInteriors(book);
        int checkedPlots = 0;
        foreach (var town in book.Years.SelectMany(y=>y.Towns))
        {
            var diagram = new VillageFields(town);
            var f = town.Farm;
            Require(town.Districts.SelectMany(d=>d.Buildings).Sum(b=>b.Demand) == f.Demand,
                $"Households don't balance in {town.Name}");
            Require(f.Plots.Sum(p=>p.Harvest)==f.Harvest && f.Plots.Sum(p=>p.Area)==f.Worked+f.Resting,
                $"Plot totals differ in {town.Name}");
            for (int i=0;i<diagram.Plots.Length;i++)
            {
                var box = diagram.Plots[i];
                Require(box.HasArea() && diagram.Bounds.Encloses(box) && Math.Abs(box.Area-f.Plots[i].Area)<1,
                    $"Field area mismatch in {town.Name} · {box.Area} vs {f.Plots[i].Area}");
                Require(!diagram.Districts.Any(d=>d.Intersects(box)) && !diagram.Plots.Take(i).Any(p=>p.Intersects(box)),
                    $"Field overlaps in {town.Name}");
                checkedPlots++;
            }
        }
        void Click(Vector2 p,bool twice=false)
        {
            using var mouse = new InputEventMouseButton { ButtonIndex=MouseButton.Left, Pressed=true, DoubleClick=twice, Position=p };
            villagePlan._GuiInput(mouse);
        }
        void Arrow()
        {
            using var key = new InputEventKey { Pressed=true,Keycode=Key.Right };
            villagePlan._GuiInput(key);
        }
        Require(SelectedHome?.Demand==24 && householdLand.Text.Contains("153×") && linkedField.Visible, "Home footprint comparison failed.");
        ToggleRoof();
        Click(villagePlan.Centre(0),true);
        Require(villagePlan.Mode==VillageMode.Inside && fixtureList.ItemCount>2,"No interior on double-click.");
        Arrow();
        Require(fixtureList.Selected==1 && fixtureText.Text.Length>0, "Interior selection failed.");
        JumpToPlot();
        Require(villagePlan.Mode==VillageMode.Fields && plotInfo.Text.Contains("42929") && linkedHome.Visible, "Missing orchard link.");
        Click(villagePlan.PlotCentre(0));
        Require(plotList.Selected==0 && plotTitle.Text.Contains("Wheat"),"Field click failed.");
        Arrow();
        Require(plotList.Selected==1 && villagePlan.SelectedPlot==1,"Field arrows failed.");
        ShowPlot(PlotFor(SelectedHome!));
        JumpToHome();
        Require(SelectedHome?.Name=="Heatherwood-1" && villagePlan.Cutaway,"Did not return to the correct home.");
        ToggleRoof();
        SetVillageYear(2,Town.Name);
        ToggleLand();
        Require(Town.Farm.Resting==160524 && Town.Farm.Plots.Length==43, "Farm ledger mismatch.");
        Require(sameFarmer.Visible, "Multi-plot household link missing.");
        NextManagedPlot();
        Require(plotList.Selected > 0 && Town.Farm.Plots[plotList.Selected].House == Town.Farm.Plots[0].House,
            "Lost the household while cycling holdings.");
        SetVillageYear(1,Town.Name);
        Require(Town.Farm.Source=="Estimate" && !linkedHome.Visible && farmExplanation.Text.Contains("estimates"),
            "Invented tenure on the older account.");
        SetTown(Array.FindIndex(Page.Towns,t=>t.Farm.Plots.Length==0));
        Require(plotList.Disabled && villagePlan.SelectedPlot==-1 && !linkedHome.Visible,"Empty field list leaked a holding.");
        BackToWard();
        SetVillageYear(0,"Heatherwood");
        GD.Print($"VILLAGE_FIELDS_OK {checkedPlots} plots · areas, collisions, demand, holdings and interiors");
    }
}
