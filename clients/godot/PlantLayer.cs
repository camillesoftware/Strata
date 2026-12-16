using Godot;
using Strata.Contracts;
using Strata.Simulation;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class SurveyView
{
    private VBoxContainer plantPane = null!, plantDetails = null!, plantTrial = null!;
    private OptionButton plantGroup = null!, plantPicker = null!, plantPeriod = null!, plantWeather = null!;
    private Label plantNames = null!, plantProfile = null!, plantResult = null!, plantLocal = null!,
        plantReport = null!, plantCompare = null!, plantHint = null!;
    private Button bestGround = null!, sow = null!, fallow = null!;
    private Survey? plantSurvey;
    private PlantStand? stand;
    private readonly Dictionary<int, PlantStand> trials = [];
    private Plant species = Flora.Named("Wheat");
    private int bestCell = -1;
    private PlantWeather Conditions => (PlantWeather)plantWeather.Selected;
    private bool WildRange => plantPeriod.Selected == 6;
    private Season? Period => plantPeriod.Selected is >= 2 and <= 5 ? (Season)(plantPeriod.Selected - 2) : null;
    private bool PlantLayer => localScale && lens == "Plants";
    private static readonly string[] groups = ["All plants", "Growing here", "Farmable here", .. Flora.All.Select(p => p.Group).Distinct()];

    private void BuildPlantLayer(Control left, Control side)
    {
        plantPane = Add(left, new VBoxContainer { Visible = false });
        var strip = Add(plantPane, new HFlowContainer());
        VBoxContainer Item(int width) => Add(strip, new VBoxContainer { CustomMinimumSize = new(width,0) });
        plantGroup = Choose(Item(180), "Plant group", groups, _ => { ListPlants(true); UpdatePlantLayer(); });
        plantPicker = Choose(Item(194), $"Plant · {Flora.All.Length} types", [], index =>
        {
            species = Flora.All[plantPicker.GetItemId(index)];
            UpdatePlantLayer();
        });
        plantPeriod = Choose(Item(175), "Map", ["Habitat fit", "Annual yield", "Spring yield", "Summer yield", "Autumn yield", "Winter yield", "Wild presence"], _ => UpdatePlantLayer());
        plantWeather = Choose(Item(144), "Trial weather", Enum.GetNames<PlantWeather>(), _ => UpdatePlantLayer());
        var actions = Add(plantPane, new HFlowContainer());
        bestGround = ActionButton(actions, "Best location", () =>
        {
            if (bestCell < 0 || region == null || !PlantLayer) return;
            InspectAtlas(bestCell, false);
            globe.ScaleTo(Math.Max(4, globe.Zoom));
        });
        ActionButton(actions, "Local trial", () => plantTrial.Visible = !plantTrial.Visible);
        plantHint = Text(plantPane);
        plantTrial = Add(plantPane, new VBoxContainer { Visible = false });
        var field = Add(plantTrial, new HFlowContainer());
        sow = ActionButton(field, "Plant test plot", () => TrialStep(t => t.StartTrial(species)));
        fallow = ActionButton(field, "Clear plot", () => TrialStep(t => t.ClearTrial()));
        ActionButton(field, "+ Season", () => TrialStep(t => t.Advance(Conditions)));
        ActionButton(field, "+ Year", () => TrialStep(t => t.Advance(Conditions, 4)));
        ActionButton(field, "Reset this cell", () =>
        {
            trials.Remove(regionIndex); stand = null;
            if (WildRange) UpdatePlantLayer(); else ShowPlants();
        });
        plantReport = Text(plantTrial);
        plantReport.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        Text(plantTrial, "Local experiments last for this regional preview. The map shows potential. Plots and wild growth stay separate from world history.");
        plantNames = Text(side);
        plantDetails = Add(side, new VBoxContainer { Visible = false });
        plantResult = Text(plantDetails, "", true);
        plantResult.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        plantCompare = Text(plantDetails, "", true);
        plantLocal = Text(plantDetails);
        plantProfile = Text(plantDetails);
        ListPlants(false);
    }

    private void ClearPlantLayer()
    {
        stand = null; plantSurvey = null; trials.Clear();
        bestCell = -1;
        plantPane.Visible = plantNames.Visible = plantDetails.Visible = plantTrial.Visible = false;
        plantResult.Text = plantHint.Text = plantLocal.Text = plantProfile.Text = plantReport.Text = plantCompare.Text = plantNames.Text = "";
        plantGroup.Select(0);
        ListPlants(false);
    }

    private void ListPlants(bool selectFirst)
    {
        int group = plantGroup.Selected;
        IEnumerable<Plant> items = group switch
        {
            1 when stand != null => Flora.All.Where(p => stand.Cover(p) > 0).OrderByDescending(stand.Cover),
            2 when stand != null => Flora.All.Where(p => p.Farmable && stand.Fit(p).Possible).OrderByDescending(p => stand.Fit(p).Rate),
            >= 3 => Flora.All.Where(p => p.Group == groups[group]),
            _ => Flora.All.OrderBy(p => p.Name, StringComparer.Ordinal)
        };
        plantPicker.Clear();
        int selectedItem = -1;
        foreach (var p in items)
        {
            if (p == species) selectedItem = plantPicker.ItemCount;
            plantPicker.AddItem(p.Name, p.Id);
        }
        if (selectFirst && plantPicker.ItemCount > 0)
        {
            selectedItem = 0;
            species = Flora.All[plantPicker.GetItemId(0)];
        }
        if (selectedItem < 0)
        {
            selectedItem = plantPicker.ItemCount;
            plantPicker.AddItem(species.Name + " · outside filter", species.Id);
        }
        plantPicker.Select(selectedItem);
    }

    private Image RenderPlants()
    {
        var d = region!.Data;
        var weather = Conditions;
        var period = Period;
        bool habitat = plantPeriod.Selected == 0;
        bool wild = WildRange;
        int sites = 0, present = 0;
        bestCell = -1;
        double maximum = 0;
        var values = new double[d.Length];
        for (int i = 0; i < d.Length; i++)
        {
            var fit = Botany.Evaluate(d, i, species);
            if (!fit.Possible) continue;
            sites++;
            if (wild)
            {
                bool grows = trials.TryGetValue(i, out var simulated) ? simulated.Cover(species) > 0 :
                    PlantStand.Established(d, i, region.Seed, species, fit);
                if (!grows) continue;
                present++;
            }
            double amount = habitat || wild ? fit.Suitability : Botany.Yield(d, i, species, fit, weather, period);
            if (amount > maximum) { maximum = amount; bestCell = i; }
            values[i] = amount;
        }
        if (!habitat && !wild && maximum > 0)
            for (int i = 0; i < values.Length; i++) values[i] /= maximum;
        bestGround.Disabled = bestCell < 0;
        string peak = habitat ? $"{maximum:P0} fit" : $"{maximum:F2} {species.Unit} / worker";
        plantHint.Text = $"{species.Name} · {sites:N0} suitable cells · " +
            (maximum > 0 ? $"Regional best {peak}" : sites > 0 ? "No output this season" : "No suitable habitat");
        if (wild) plantHint.Text = species.Natural ? $"{species.Name} · Present in {present:N0} of {sites:N0} suitable cells" :
            $"{species.Name} is cultivated only. Choose Habitat fit to find suitable land.";
        return relief!.Render(region, "Plants", values);
    }

    private void PlantVisibility()
    {
        plantPane.Visible = plantDetails.Visible = PlantLayer;
        plantNames.Visible = localScale;
        if (PlantLayer) ShowPlants();
    }

    private void UpdatePlantLayer()
    {
        if (PlantLayer && region != null && !atlasBusy) RefreshAtlasImage(false);
    }

    private void TrialStep(Action<PlantStand> change)
    {
        if (stand == null || region == null || !PlantLayer || atlasBusy) return;
        trials[stand.Cell] = stand;
        change(stand);
        if (WildRange) UpdatePlantLayer(); else ShowPlants();
    }

    private void ShowPlants()
    {
        if (region == null || !localScale) return;
        if (!ReferenceEquals(plantSurvey, region))
        {
            ClearPlantLayer();
            plantSurvey = region;
        }
        var d = region.Data;
        if (stand == null || stand.Cell != regionIndex)
            stand = trials.TryGetValue(regionIndex, out var saved) ? saved : new PlantStand(d, regionIndex, region.Seed);
        var here = stand;
        var wild = Flora.All.Where(p => here.Cover(p) > 0).OrderByDescending(here.Cover).ToArray();
        var crops = Flora.All.Where(p => p.Farmable && here.Fit(p).Possible).OrderByDescending(p => here.Fit(p).Rate).ToArray();
        string names = string.Join(", ", wild.Take(3).Select(p => p.Name));
        string options = string.Join(", ", crops.Take(3).Select(p => p.Name));
        plantNames.Visible = true;
        plantNames.Text = (wild.Length == 0 ? "No established plants" : $"{wild.Length} wild types · {names}") + "\n" +
            (crops.Length == 0 ? "No suitable crops" : $"{crops.Length} crop options · {options}");
        if (!PlantLayer) return;
        if (plantGroup.Selected is 1 or 2) ListPlants(false);
        var fit = here.Fit(species);
        double output = Botany.Yield(d, regionIndex, species, fit, Conditions, Period);
        string period = Period?.ToString() ?? "Year";
        plantResult.Text = $"{species.Name}    /    {fit.Suitability:P0} fit\n{fit.Reason}\n" +
            $"{period} · {output:F2} {species.Unit} per worker at maturity";
        plantCompare.Text = "";
        if (globe.Pin is int pin)
        {
            var other = Botany.Evaluate(d, pin, species);
            double amount = Botany.Yield(d, pin, species, other, Conditions, Period);
            plantCompare.Text = $"Pinned #{pin} · {other.Suitability:P0} fit · {amount:F2} {species.Unit}\nSelected minus pinned    {output - amount:+0.00;-0.00;0.00}";
        }
        double occupied = here.Cover(species);
        string presence = species.Natural ? $"{here.Stage(species)} · {occupied:P2} cover" : "Cultivation only";
        plantLocal.Text = $"Wild cover · {here.Total:P1} of cell\n{presence}" +
            (occupied == 0 ? "" : $" · age {here.Age(species) / 4d:0.##} y") +
            $"\nLocal summer {Botany.Summer(d, regionIndex):F1} °C · {d.Rain[regionIndex]} mm/yr\nSoil {d.SoilDepth[regionIndex]} cm · Slope {d.Slope[regionIndex]}%";
        string use = species.Product == PlantUse.Cover ? "Ground cover" : species.Product.ToString();
        plantProfile.Text = $"{species.Group} · {use}" + (species.Toxic ? " · Toxic" : species.Medicinal ? " · Medicinal" : "") +
            $"\nPreferred summer {species.Summer} °C · {species.Rain} mm/yr\n" +
            $"Maturity {species.Maturity} y · Lifespan {species.Life} y\nSpread · {species.Spread} · up to {species.Reach} km";
        bool spring = here.Season == Season.Spring;
        sow.Disabled = here.Trial != null || !species.Farmable || !fit.Possible || !spring || here.CerealYears >= 3 || here.Fertility < 62;
        fallow.Disabled = here.Trial == null;
        string plot = here.Trial is Plant planted ? $"{planted.Name} · {here.TrialSeasons} seasons · {here.TrialOutput:F2} {planted.Unit}" :
            here.CerealYears >= 3 || here.Fertility < 62 ? "Rest soil through winter" : !spring ? "Plant in spring" :
            !species.Farmable ? "Wild plant only" : !fit.Possible ? "Unsuitable plot" : "Ready to plant";
        plantReport.Text = $"Cell #{regionIndex} · Year {here.Year} · {here.Season} · Fertility {here.Fertility}% · {plot}\n{here.Report}";
    }
}
