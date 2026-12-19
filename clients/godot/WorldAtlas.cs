using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Strata.Contracts;
using Strata.Core;
using Strata.Simulation;
using Strata.Storage;

public partial class SurveyView
{
    private readonly AtlasCanvas globe = new();
    private readonly ScrollContainer atlasScreen = new();
    private ScrollContainer workshopScreen = null!;
    private bool worldOnly = true, atlasBusy, localScale;
    private WorldRelief? relief;
    private Survey? region, workshopBase;
    private Button reviewPreview = null!, findRiver = null!, findDeposit = null!;
    private SurveyPackage? preview;
    private readonly CancellationTokenSource atlasLifetime = new();
    private int globalIndex, regionIndex;
    private readonly Dictionary<TerrainField, LineEdit> atlasRules = [];
    private readonly List<Button> lenses = [];
    private Button atlasEntry = null!, surveyHere = null!, worldTab = null!, regionTab = null!, applyWorld = null!,
        siteToggle = null!, downstream = null!, editRegion = null!, pinPoint = null!, nextSiteButton = null!;
    private Label atlasStatus = null!, atlasSummary = null!, placeName = null!, coordinates = null!, comparisonText = null!,
        measurements = null!, deposits = null!, atlasKey = null!, atlasZoom = null!, featureText = null!;
    private LineEdit atlasSeed = null!;
    private VBoxContainer atlasSettings = null!;
    private HFlowContainer regionTools = null!, planetTools = null!;
    private string lens = "Relief";
    private CheckBox evolved = null!;
    private OptionButton landscapePicker = null!;
    private static readonly string[] PlanetLayers = ["Relief", "Rock", "Fractures", "Range age"];
    private static readonly string[] RegionLayers = ["Relief", "Landforms", "Range age", "Wetlands", "Plants", "Biome", "Water", "Rain", "Food", "Deposits", "Rock", "Fractures"];

    private void BuildWorldAtlas(ScrollContainer workshop, Control bar)
    {
        workshopScreen = workshop;
        atlasEntry = ActionButton(bar, "World atlas", () => _ = ReturnToAtlas());
        Add(this, atlasScreen);
        atlasScreen.Visible = false;
        atlasScreen.FollowFocus = true;
        atlasScreen.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        atlasScreen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var margin = Add(atlasScreen, new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        foreach (string edge in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride("margin_" + edge, 18);
        var root = Add(margin, new VBoxContainer());
        var barTop = Add(root, new HFlowContainer());
        var name = Add(barTop, new Label { Text = "STRATA    /    WORLD ATLAS     " });
        name.AddThemeFontSizeOverride("font_size", 21);
        name.AddThemeColorOverride("font_color", Accent);
        worldTab = ActionButton(barTop, "Planet", () => ShowAtlasScale(false));
        regionTab = ActionButton(barTop, "Region", () => ShowAtlasScale(true));
        BuildExplorer(barTop);
        BuildVillages(barTop);
        ActionButton(barTop, "World settings", () => atlasSettings.Visible = !atlasSettings.Visible);
        editRegion = ActionButton(barTop, "Workshop", GoWorkshop);
        reviewPreview = ActionButton(barTop, "Review region for workshop", ReviewPreview);
        var reading = new HFlowContainer { Visible = false };
        ActionButton(barTop, "Reading options", () => reading.Visible = !reading.Visible);
        Add(root, reading);
        ActionButton(reading, "Larger type", () => { percent = Math.Min(200, percent + 25); Style(); });
        ActionButton(reading, "Smaller type", () => { percent = Math.Max(100, percent - 25); Style(); });
        ActionButton(reading, "Toggle high contrast", () => { contrast = !contrast; Style(); });
        atlasSettings = Add(root, new VBoxContainer { Visible = false });
        var rules = Add(atlasSettings, new HFlowContainer());
        VBoxContainer FieldBox() => Add(rules, new VBoxContainer { CustomMinimumSize = new(200,0) });
        atlasSeed = Input(FieldBox(), "Planet seed", "5062");
        foreach (var f in Enum.GetValues<TerrainField>())
        {
            var setting = TerrainRules.Describe(f);
            var number = Input(FieldBox(), $"{setting.Label} · {setting.Unit}", setting.Default.ToString(Inv));
            number.TooltipText = $"{setting.Minimum} to {setting.Maximum} · {setting.Effect}";
            atlasRules[f] = number;
        }
        var generate = Add(atlasSettings, new HFlowContainer());
        evolved = Add(generate, new CheckBox { Text = "Geological history", ButtonPressed = true });
        applyWorld = ActionButton(generate, "Generate preview", ApplyWorldSettings);
        ActionButton(generate, "Random seed", () => atlasSeed.Text = GD.Randi().ToString(Inv));
        ActionButton(generate, "Reset terrain values", () =>
        {
            foreach (var (f, number) in atlasRules) number.Text = TerrainRules.Describe(f).Default.ToString(Inv);
        });
        Text(atlasSettings, "New previews use the values above. Soil and ore settings appear in regional surveys. Open the workshop for regional overrides, history and saved files.");
        atlasStatus = Text(root, "Drawing the planet…");
        atlasStatus.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        var row = Add(root, new BoxContainer());
        var left = Add(row, new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 2.9f });
        var card = Add(row, new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkBegin });
        card.AddThemeStyleboxOverride("panel", Surface("13212C","304857"));
        var side = Add(card, new VBoxContainer());
        var layers = Add(left, new HFlowContainer());
        foreach (var layer in RegionLayers)
        {
            var button = ActionButton(layers, layer, () => { lens = layer; RefreshAtlasImage(false); });
            button.ToggleMode = true;
            lenses.Add(button);
        }
        globe.FocusMode = FocusModeEnum.All;
        globe.TextureFilter = TextureFilterEnum.Nearest;
        globe.AccessibilityName = "World map. Select with arrows, shift for ten, C to compare and plus or minus to zoom.";
        globe.Pick = InspectAtlas;
        globe.Hint = AtlasHint;
        globe.ScaleChanged = RefreshAtlasZoom;
        globe.FocusEntered += globe.QueueRedraw;
        globe.FocusExited += globe.QueueRedraw;
        Add(left, globe);
        void Layout()
        {
            row.Vertical = Size.X * 100 / percent < 1000;
            card.CustomMinimumSize = new(row.Vertical ? 0 : 336 * percent / 100, 0);
            globe.CustomMinimumSize = new(0, Math.Clamp(left.Size.X / 2, 170, Math.Max(280, Size.Y - 275)));
        }
        left.Resized += Layout; Resized += Layout; ThemeChanged += Layout;
        Layout();
        atlasKey = Text(left);
        var nav = Add(left, new HFlowContainer());
        ActionButton(nav, "−", () => globe.ScaleTo(globe.Zoom / 2)).AccessibilityName = "Zoom out";
        ActionButton(nav, "Fit", () => globe.ScaleTo(1));
        ActionButton(nav, "+", () => globe.ScaleTo(globe.Zoom * 2)).AccessibilityName = "Zoom in";
        pinPoint = ActionButton(nav, "Pin selection", () => InspectAtlas(globe.Pin ?? globe.Selected, true));
        atlasZoom = Add(nav, new Label());
        atlasSummary = Text(left, "", true);
        Text(left, "Click to inspect  ·  Wheel to zoom  ·  Right-drag to pan  ·  Shift-click to compare  ·  Arrows select, Shift skips ten");
        Text(side, "SELECTION", true);
        placeName = Text(side);
        placeName.AddThemeFontSizeOverride("font_size", 23);
        placeName.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        coordinates = Text(side, "", true);
        surveyHere = ActionButton(side, "Survey this region", () => _ = SurveySelection());
        regionTools = Add(side, new HFlowContainer());
        siteToggle = ActionButton(regionTools, "Hide sites", () =>
        {
            globe.Sites = !globe.Sites;
            siteToggle.Text = siteToggle.AccessibilityName = globe.Sites ? "Hide sites" : "Show sites";
            globe.QueueRedraw();
        });
        nextSiteButton = ActionButton(regionTools, "Next site", NextAtlasSite);
        landscapePicker = Add(regionTools, new OptionButton { AccessibilityName = "Find a landform or wetland" });
        landscapePicker.ItemSelected += n => FindLandscape((int)n);
        findRiver = ActionButton(regionTools, "Find river", () => FindFeature(true));
        findDeposit = ActionButton(regionTools, "Find deposit", () => FindFeature(false));
        downstream = ActionButton(regionTools, "Downstream", () =>
        {
            if (region != null && region.Data.Down[globe.Selected] is int i && i >= 0) InspectAtlas(i, false);
        });
        featureText = Text(side, "", true);
        BuildPlantLayer(left, side);
        left.MoveChild(plantPane, 1);
        Add(side, new HSeparator());
        measurements = Text(side);
        measurements.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        deposits = Text(side);
        comparisonText = Text(side, "", true);
        planetTools = Add(side, new HFlowContainer());
        ActionButton(planetTools, "Highest point", () => { if (relief != null) InspectAtlas(relief.Summit, false); });
        ActionButton(planetTools, "Young range", () => FindBelt(3));
        ActionButton(planetTools, "Ancient range", () => FindBelt(4));
        ActionButton(planetTools, "Deepest point", () => { if (relief != null) InspectAtlas(relief.Trench, false); });
        ActionButton(planetTools, "Rift", () =>
        {
            if (relief == null) return;
            int i = Array.FindIndex(relief.Points, p => p.Setting == 5 && p.Height > 0);
            if (i >= 0) InspectAtlas(i, false);
            else atlasStatus.Text = "No dry rift appears at this sampling scale.";
        });
        ReadyAtlas(false);
    }

    private void ReadyAtlas(bool busy)
    {
        atlasBusy = busy;
        bool ready = !busy && relief != null;
        applyWorld.Disabled = busy;
        surveyHere.Disabled = pinPoint.Disabled = !ready;
        regionTab.Disabled = !ready || region == null || localScale;
        worldTab.Disabled = !ready || !localScale;
        planetTools.Visible = ready && !localScale;
        regionTools.Visible = ready && localScale && !PlantLayer;
        plantPane.Visible = ready && PlantLayer;
        reviewPreview.Visible = ready && localScale && preview != null && !ReferenceEquals(document, preview)
            && (document != null || draftChanged) && pending == null;
        surveyHere.Visible = !localScale;
        editRegion.Disabled = busy;
        villageEntry.Disabled = !ready;
        explorerEntry.Disabled = !ready;
        foreach (var b in lenses) b.Disabled = !ready;
        globe.MouseFilter = busy ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
    }

    private void ApplyWorldSettings()
    {
        try
        {
            if (!uint.TryParse(atlasSeed.Text, NumberStyles.None, Inv, out uint world))
                throw new ArgumentException("Enter a seed from 0 to 4294967295.");
            var settings = new SurveyDraft { Evolved = evolved.ButtonPressed };
            foreach (var (f, box) in atlasRules)
            {
                if (!int.TryParse(box.Text, NumberStyles.Integer, Inv, out int value))
                    throw new ArgumentException($"Use a whole number for {TerrainRules.Describe(f).Label}.");
                settings.Set(f, value, false);
            }
            _ = BuildPlanet(settings.Capture(world, WorldRelief.At(globalIndex)), null, null);
        }
        catch (ArgumentException ex) { atlasStatus.Text = ex.Message; }
    }

    private async Task BuildPlanet(SurveyPlan plan, Survey? existing, SurveyPackage? package)
    {
        if (atlasBusy || Mode != SurveyMode.WorldBuilder) return;
        ReadyAtlas(true);
        atlasStatus.Text = $"Mapping planet {plan.Seed}…";
        try
        {
            var token = atlasLifetime.Token;
            var data = await Task.Run(() => new WorldRelief(plan, token), token);
            if (token.IsCancellationRequested || Mode != SurveyMode.WorldBuilder) return;
            relief = data; region = existing; preview = package;
            globalIndex = WorldRelief.Index(plan.Center);
            regionIndex = existing == null ? 0 : selected;
            atlasSeed.Text = plan.Seed.ToString(Inv);
            evolved.ButtonPressed = plan.Evolved;
            var snapshot = SurveyDraft.Restore(plan).Snapshot();
            foreach (var (f, box) in atlasRules) box.Text = snapshot[f].ToString(Inv);
            atlasSettings.Visible = false;
            ShowAtlasScale(existing != null);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (!atlasLifetime.IsCancellationRequested) atlasStatus.Text = ex.Message; }
        finally { if (!atlasLifetime.IsCancellationRequested) ReadyAtlas(false); }
    }

    private async Task SurveySelection()
    {
        if (relief == null || atlasBusy || localScale || Mode != SurveyMode.WorldBuilder) return;
        var plan = relief.Setup with { Center = Geography.Normalize(WorldRelief.At(globalIndex)) };
        ReadyAtlas(true);
        atlasStatus.Text = "Calculating the watershed, soil and resources at 1 km resolution…";
        try
        {
            var package = await Task.Run(() => SurveyPackage.Create(plan, SurveyMode.WorldBuilder, Territory.Preview));
            if (atlasLifetime.IsCancellationRequested || Mode != SurveyMode.WorldBuilder) return;
            preview = package;
            region = package.VisibleLand!;
            regionIndex = (region.Rows / 2) * region.Width + region.Width / 2;
            ShowAtlasScale(true);
        }
        catch (Exception ex) { if (!atlasLifetime.IsCancellationRequested) atlasStatus.Text = ex.Message; }
        finally { if (!atlasLifetime.IsCancellationRequested) ReadyAtlas(false); }
    }

    private void ShowAtlasScale(bool regional)
    {
        if (relief == null || regional && region == null) return;
        if (regional)
        {
            findRiver.Disabled = !region!.Data.Water.Contains(4);
            findDeposit.Disabled = !region.Data.Mineral.Any(n => n > 0);
            ListLandscapes(region.Data.Geology);
        }
        if (!ReferenceEquals(region, plantSurvey)) ClearPlantLayer();
        localScale = regional;
        lens = "Relief";
        RefreshAtlasImage(true);
        ReadyAtlas(atlasBusy);
        InspectAtlas(regional ? regionIndex : globalIndex, false);
        atlasStatus.Text = regional ? $"Seed {region!.Seed}    /    Regional survey    /    {Coords(region.Center)}    ·    White circles mark candidate sites." :
            $"Seed {relief.Setup.Seed}    /    Planet    ·    Select a point and choose Survey this region for plants, rivers and resources.";
        atlasSummary.Text = regional ?
            $"{region!.Width} × {region.Rows} km   ·   {region.Sites.Length} candidate sites   ·   {region.Routes.Length} possible corridors   ·   {region.Data.Water.Count(w => w == 4):N0} river cells" :
            $"Estimated land {relief.LandPercent:F1}%   ·   Ocean {100 - relief.LandPercent:F1}%   ·   Elevation {relief.Points[relief.Trench].Height:N0} to {relief.Points[relief.Summit].Height:N0} m";
        globe.GrabFocus();
    }

    private void RefreshAtlasImage(bool reset)
    {
        if (relief == null) return;
        var shown = localScale ? region : null;
        PlantVisibility();
        regionTools.Visible = !atlasBusy && localScale && !PlantLayer;
        using var image = PlantLayer ? RenderPlants() : relief.Render(shown, lens);
        globe.ShowImage(image, shown, reset);
        foreach (var b in lenses)
        {
            b.Visible = localScale || PlanetLayers.Contains(b.Text);
            if (b.Text is "Landforms" or "Wetlands" or "Range age")
                b.Visible &= localScale ? shown?.Data.Geology != null : relief.Setup.Evolved;
            b.SetPressedNoSignal(lens == b.Text);
            b.AddThemeColorOverride("font_color", lens == b.Text ? Accent : Colors.White);
        }
        atlasKey.Text = lens switch
        {
            "Landforms" => "Teal valleys · Mint floodplains · Ice blue glacial terrain · Orange young ranges · Violet ancient ranges · Gold passes",
            "Range age" => "Last uplift in millions of years · Gold to orange 5–65 · Lilac to violet 180–700 · Grey outside mapped ranges",
            "Wetlands" => "Turquoise marsh · Green swamp · Pink bog · Yellow fen · Lime mangrove · Peach salt marsh",
            "Plants" => WildRange ? "Wild presence · Slate absent. Teal to gold shows habitat fit where established." :
                plantPeriod.Selected == 0 ? "Habitat fit · Slate unsuitable, teal low, gold high. Weather changes output, not habitat." :
                "Potential yield per worker · Slate zero, teal low, gold regional maximum. No existing farm is implied.",
            "Rock" => "Rock type   ·   Slate blue basalt, rose granite, gold sandstone, green limestone. Inspect for exact layers.",
            "Fractures" => "Fracture index   ·   Dark blue 0 to bright amber 100",
            "Water" => "Blue lakes, cyan rivers and streams, pale springs   ·   Green shows stronger aquifers.",
            "Food" => "Food potential   ·   Plum 0 to yellow-green 100",
            "Rain" => "Annual rainfall   ·   Rust 0 to cyan 1,800+ mm",
            "Deposits" => "Iron in rust, copper in green, gold in yellow, coal in charcoal and clay in violet",
            "Biome" => "Sand for desert, pale green for grassland, dark green for forest, teal for wetlands",
            _ => "Elevation   ·   Deep blue ocean, turquoise shelf, green lowlands, ochre uplands, white peaks"
        };
        RefreshAtlasZoom();
    }

    private void RefreshAtlasZoom() => atlasZoom.Text = localScale ?
        $"  {globe.Zoom}×   ·   {region!.Width / (double)globe.Zoom:0.##} km across" :
        $"  {globe.Zoom}×   ·   {360d / globe.Zoom:0.##}° across";

    private void FindFeature(bool river)
    {
        if (!localScale || region == null) return;
        var d = region.Data;
        for (int n = 1; n <= d.Length; n++)
        {
            int i = (regionIndex + n) % d.Length;
            if (river ? d.Water[i] != 4 : d.Mineral[i] == 0) continue;
            lens = river ? "Water" : "Deposits";
            RefreshAtlasImage(false);
            InspectAtlas(i, false);
            globe.ScaleTo(Math.Max(4, globe.Zoom));
            break;
        }
    }

    private void ReviewPreview()
    {
        if (preview == null || region == null || pending != null || atlasBusy) return;
        GoWorkshop();
        pending = preview;
        pendingValley = null;
        transfer.Visible = review.Visible = true;
        importNote.Text = $"Atlas survey · seed {region.Seed} · {Coords(region.Center)}\nOpening replaces the current in-memory survey, drafts and history. Save any work first. Saved files are unchanged.";
        cancelImport.GrabFocus();
    }

    private void GoWorkshop()
    {
        if (atlasBusy) return;
        atlasScreen.Visible = false;
        workshopScreen.Visible = true;
        if (preview != null && document == null && !draftChanged && pending == null)
        {
            pending = preview;
            CommitImport();
        }
        if (region != null && ReferenceEquals(region, ValleyLand))
        {
            if (Displayed == null) Inspect(regionIndex, false);
            else Probe(regionIndex);
        }
        else if (document == null && relief != null && !draftChanged && pending == null)
        {
            draft = SurveyDraft.Restore(relief.Setup);
            var p = WorldRelief.At(globalIndex);
            seed.Text = relief.Setup.Seed.ToString(Inv);
            latitude.Text = Geography.Coordinate(p.Lat); longitude.Text = Geography.Coordinate(p.Lon);
            presets.Select(3);
            Refresh();
            status.Text = "Planet selection staged. Generate land to create the regional survey.";
        }
        else if (preview != null && !ReferenceEquals(preview, document))
            status.Text = "Your existing workshop is unchanged. Return to World atlas to view the separate preview.";
        workshopBase = ValleyLand;
        atlasEntry.GrabFocus();
    }

    private async Task ReturnToAtlas()
    {
        if (Mode != SurveyMode.WorldBuilder || residentActive || atlasBusy) return;
        if (nature is { Playing: true }) { nature.Pause(); sinceSave.Stop(); }
        workshopScreen.Visible = false;
        atlasScreen.Visible = true;
        if (relief != null && ReferenceEquals(workshopBase, ValleyLand) && !ReferenceEquals(region, ValleyLand))
        {
            ReadyAtlas(false);
            globe.GrabFocus();
            return;
        }
        if (ValleyLand is Survey land && document?.EditableDraft() is SurveyDraft saved)
        {
            await BuildPlanet(saved.Capture(land.Seed, land.Center), land, document);
            return;
        }
        if (relief != null) { globe.GrabFocus(); return; }
        await BuildPlanet(new SurveyDraft { Evolved = true }.Capture(5062, new(-16.33250803, -139.69979153)), null, null);
    }

    private void ClearAtlas()
    {
        ClearExplorer();
        villageScreen.Visible = false;
        villagePlan.Ward = null;
        villagePlan.Settlement = null;
        villagePlan.Fields = null;
        villagePlan.Mode = VillageMode.Village;
        villagePlan.InteriorSelection = villagePlan.SelectedPlot = -1;
        villagePlan.Cutaway = false;
        fixtureList.Clear(); plotList.Clear();
        plotTitle.Text = plotInfo.Text = farmTotal.Text = farmExplanation.Text = householdLand.Text =
            fixtureText.Text = homeNote.Text = planHint.Text = "";
        villagePlan.AccessibilityDescription = "";
        villageBook = null;
        villageTitle.Text = houseTitle.Text = houseInfo.Text = shelfText.Text = "";
        foreach (var box in new[] { villageDate, villageTown, villageWard, dwelling, holding }) box.Clear();
        relief = null; region = null; preview = null; workshopBase = null;
        globe.ClearImage();
        landscapePicker.Clear();
        ClearPlantLayer();
        atlasStatus.Text = atlasSummary.Text = atlasKey.Text = atlasZoom.Text = "";
        placeName.Text = coordinates.Text = measurements.Text = deposits.Text = featureText.Text = comparisonText.Text = "";
        atlasSettings.Visible = false;
    }
}
