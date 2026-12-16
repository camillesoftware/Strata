using Godot;
using System;
using System.Linq;

public partial class SurveyView
{
    private Button landButton = null!, roofButton = null!, homeButton = null!, linkedField = null!, linkedHome = null!;
    private Button sameFarmer = null!;
    private VBoxContainer farmPanel = null!, homePanel = null!, registerBox = null!, fixtures = null!;
    private Label planHint = null!, householdLand = null!, homeNote = null!, fixtureText = null!,
        plotTitle = null!, plotInfo = null!, farmTotal = null!, farmExplanation = null!;
    private OptionButton plotList = null!, fixtureList = null!;
    private static string Ha(double metres) => $"{metres/10000:0.##} ha";
    private int PlotFor(VillageHouse b) => b.Kind != "Home" ? -1 : Array.FindIndex(Town.Farm.Plots,
        p => p.Workers > 0 && p.House == b.Name);
    private VillageHouse? SelectedHome => villagePlan.Chosen < 0 ? null : villagePlan.Ward!.Buildings[villagePlan.Chosen];

    private void RefreshPlan()
    {
        bool inside = villagePlan.Mode == VillageMode.Inside, land = villagePlan.Mode == VillageMode.Fields;
        var ward = villagePlan.Ward!;
        var farm = Town.Farm;
        int homes = ward.Buildings.Count(b => b.Occupied && b.Kind == "Home");
        string resting = farm.Source == "Holdings" ? $"{Ha(farm.Resting)} resting" : "Resting area unknown";
        villageTitle.Text = $"{Town.Name} · {Town.Population} residents · {Town.Districts.Length} {(Town.Districts.Length==1 ? "district" : "districts")} · cell {Town.Cell}   /   " +
            (farm.Worked > 0 ? $"~{Ha(farm.Worked)} worked · {farm.Harvest:N0} field rations" : "No recorded cultivated area") +
            "\n" + (land ? $"All districts · {farm.Plots.Length} strips · {resting} · {farm.Demand:N0} rations needed per year" :
                $"{ward.Form} · {homes} occupied homes · {ward.Gardens.Length} kitchen gardens · {ward.Buildings.Sum(b => b.Records.Length)} records");
        farmPanel.Visible = land;
        homePanel.Visible = !land;
        fixtures.Visible = inside;
        registerBox.Visible = !inside && holding.ItemCount > 0;
        homeButton.Text = inside ? "Back to village" : "See inside";
        landButton.Text = land ? "Village" : "Fields";
        roofButton.Visible = !land && !inside;
        roofButton.Text = villagePlan.Cutaway ? "Show roofs" : "Hide roofs";
        foreach (var b in new[] {homeButton, landButton, roofButton}) b.AccessibilityName = b.Text;
        planHint.Text = land ? "Select a field or use the arrows. Click the settlement to return. Areas are to scale. Boundaries and positions are illustrative." :
            inside ? "Click furniture or use the arrows to inspect it. Esc returns to the village. The entrance follows the recorded lane." :
            "Double-click a home or press Enter to see inside. The small vegetable beds are kitchen gardens. Choose Fields for farmland.";
        villagePlan.AccessibilityName = (land ? "Farm map" : inside ? "Home interior" : "Village plan") + ". " + planHint.Text;
        villagePlan.QueueRedraw();
    }

    private void BackToWard()
    {
        villagePlan.Mode = VillageMode.Village;
        SetHouse(villagePlan.Chosen);
        villagePlan.GrabFocus();
    }

    private void ToggleRoof()
    {
        villagePlan.Cutaway = !villagePlan.Cutaway;
        RefreshPlan();
        villagePlan.GrabFocus();
    }

    private void InspectHome()
    {
        if (villagePlan.Mode == VillageMode.Inside) { BackToWard(); return; }
        if (SelectedHome is not { } b || !VillagePlan.CanOpen(b)) return;
        villagePlan.Mode = VillageMode.Inside;
        fixtureList.Clear();
        foreach (string text in VillagePlan.InteriorItems(b)) fixtureList.AddItem(text.Split('·')[0].Trim());
        homeNote.Text = VillagePlan.InteriorSummary(b);
        RefreshPlan();
        ShowFixture(0);
        villagePlan.GrabFocus();
    }

    private void ShowFixture(int i)
    {
        if (villagePlan.Mode != VillageMode.Inside || SelectedHome is not { } b) return;
        var notes = VillagePlan.InteriorItems(b);
        if ((uint)i >= notes.Length) return;
        villagePlan.InteriorSelection = i;
        fixtureList.Select(i);
        fixtureText.Text = notes[i];
        villagePlan.AccessibilityDescription = $"{b.Label} · {fixtureText.Text} · {homeNote.Text}";
        villagePlan.QueueRedraw();
    }

    private void ToggleLand()
    {
        if (villagePlan.Mode == VillageMode.Fields) { BackToWard(); return; }
        ShowPlot(Math.Max(0,villagePlan.SelectedPlot));
        villagePlan.GrabFocus();
    }

    private void JumpToPlot()
    {
        if (SelectedHome is not { } b || PlotFor(b) < 0) return;
        ShowPlot(PlotFor(b));
        villagePlan.GrabFocus();
    }

    private (int ward, int home) Holder(VillagePlot plot)
    {
        if (!string.IsNullOrEmpty(plot.House) && plot.Workers > 0)
        {
            for (int i = 0; i < Town.Districts.Length; i++)
            {
                int j = Array.FindIndex(Town.Districts[i].Buildings, b => b.Name == plot.House && VillagePlan.CanOpen(b));
                if (j >= 0) return (i,j);
            }
        }
        return (-1,-1);
    }

    private void JumpToHome()
    {
        var (d,h) = Holder(Town.Farm.Plots[villagePlan.SelectedPlot]);
        if (h < 0) return;
        SetWard(d); SetHouse(h);
        villagePlan.GrabFocus();
    }

    private void NextManagedPlot()
    {
        var plots = Town.Farm.Plots;
        int start = villagePlan.SelectedPlot;
        if (start < 0) return;
        for (int n=1; n<plots.Length; n++)
        {
            int i = (start+n)%plots.Length;
            if (plots[i].Workers == 0 || plots[i].House != plots[start].House) continue;
            ShowPlot(i); return;
        }
    }

    private void ShowPlot(int i)
    {
        var f = Town.Farm;
        villagePlan.Mode = VillageMode.Fields;
        villagePlan.SelectedPlot = i = f.Plots.Length > 0 ? i : -1;
        plotList.Select(i);
        plotList.Disabled = i < 0;
        linkedHome.Visible = sameFarmer.Visible = false;
        bool estimate = f.Source == "Estimate";
        plotTitle.Text = "No field breakdown available";
        plotInfo.Text = "";
        if (i >= 0)
        {
            var p = f.Plots[i];
            string provenance = p.Cell < 0 ? "Estimated strip" : $"Survey cell {p.Cell}";
            plotTitle.Text = $"{p.Label} · {p.Area:N0} m² · {Ha(p.Area)}";
            plotInfo.Text = $"{provenance} · {p.Workers} workers\n" +
                (p.Workers == 0 ? "Resting · no harvest" :
                $"{p.Harvest} rations · {p.Harvest*10000.0/p.Area:0.#} per ha" +
                (string.IsNullOrEmpty(p.House) ? "" : $"\nWorked by {p.House}"));
            var (ward, home) = Holder(p);
            linkedHome.Visible = home >= 0;
            if (home >= 0)
            {
                var managed = f.Plots.Where(q=>q.House==p.House && q.Workers>0).ToArray();
                sameFarmer.Visible = managed.Length > 1;
                plotInfo.Text += $"\nHousehold · {managed.Sum(q=>q.Harvest)} grown across {managed.Length} " +
                    (managed.Length == 1 ? "strip" : "strips") +
                    $" · {Town.Districts[ward].Buildings[home].Demand} needed. Food is pooled.";
            }
        }
        farmTotal.Text = $"Village food · year {Page.Year}\n{f.Food:N0} produced · {f.Demand:N0} required\n{f.Imports:N0} imported · {f.Exports:N0} exported";
        farmExplanation.Text = f.Source == "None" ? "No farm ledger survives here. The map leaves the fields blank." :
            (f.Needed < 0 ? "No harvest to estimate the land needed." :
            $"At this year's yield, {Ha(f.Needed)} would cover demand after other local food. {Ha(f.Worked)} worked.") +
            "\n\n" + (estimate ? "This example kept town totals only. Individual strips and their yields are estimates." :
            "Harvest and workers come from the farm ledger. Area is estimated from labour, crop and available land. Kitchen gardens are excluded.");
        RefreshPlan();
        villagePlan.AccessibilityDescription = $"{plotTitle.Text} · {plotInfo.Text} · {farmTotal.Text}";
    }
}
