using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Strata.Contracts;
using Strata.Core;
using Strata.Diagnostics;
using Strata.Simulation;
using Strata.Storage;
using static SurveyChecks;

public partial class SurveyView : Control
{
    private SurveyDraft draft = new();
    private readonly SurveyMap map = new();
    private readonly BoxContainer shell = new(), workspace = new();
    private readonly VBoxContainer setup = new(), atlas = new(), inspector = new(), options = new(), advanced = new();
    private readonly List<Control> targets = [];
    private readonly Queue<string> failures = new();
    private readonly Theme skin = new();
    private LineEdit seed = null!, latitude = null!, longitude = null!, edit = null!, cell = null!, file = null!;
    private Label summary = null!, facts = null!, status = null!, detail = null!, scale = null!, errors = null!, help = null!;
    private Button optionsButton = null!, lockButton = null!, undo = null!, reset = null!, pin = null!, apply = null!;
    private OptionButton field = null!, features = null!, binding = null!;
    private readonly SemaphoreSlim workers = new(1, 1);
    private Survey? survey;
    private int selected, percent = 100, height = 40;
    private int? comparison;
    private long request;
    private bool contrast;
    private TerrainField Field => (TerrainField)this.field.Selected;
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly Color Accent = new("7EE3C7");

    private static T Add<T>(Control parent, T node) where T : Control
    {
        parent.AddChild(node);
        return node;
    }
    private T Target<T>(Control parent, T node, string title) where T : Control
    {
        node.AccessibilityName = title;
        node.CustomMinimumSize = new Vector2(0, height);
        targets.Add(node);
        return Add(parent, node);
    }
    private static Label Text(Control parent, string title = "", bool heading = false)
    {
        var label = Add(parent, new Label { Text = title, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        if (heading) label.AddThemeColorOverride("font_color", Accent);
        return label;
    }
    private Button ActionButton(Control parent, string title, Action click)
    {
        var b = Target(parent, new Button { Text = title }, title);
        b.Pressed += click;
        return b;
    }
    private LineEdit Input(Control parent, string name, string value)
    {
        Text(parent, name);
        return Target(parent, new LineEdit { Text = value, ExpandToTextLength = false }, name);
    }
    private OptionButton Choose(Control parent, string name, string[] entries, Action<int> picked)
    {
        Text(parent, name);
        var picker = Target(parent, new OptionButton { FitToLongestItem = false, ClipText = true }, name);
        foreach (var entry in entries) picker.AddItem(entry);
        picker.ItemSelected += i => picked((int)i);
        return picker;
    }
    private static StyleBoxFlat Surface(string fill, string edge, int line = 1)
    {
        var box = new StyleBoxFlat { BgColor = new Color(fill), BorderColor = new Color(edge) };
        box.SetBorderWidthAll(line);
        box.SetCornerRadiusAll(6);
        box.ContentMarginLeft = 10; box.ContentMarginRight = 10;
        box.ContentMarginTop = 6; box.ContentMarginBottom = 6;
        return box;
    }
    private void Style()
    {
        skin.DefaultFontSize = 16 * percent / 100;
        skin.SetColor("font_color", "Label", new Color(contrast ? "FFFFFF" : "ECF2F5"));
        foreach (string type in new[] { "Button", "OptionButton", "LineEdit" })
        {
            skin.SetStylebox("normal", type, Surface(contrast ? "0C131B" : "1A2733", contrast ? "FFFFFF" : "8199A8"));
            skin.SetStylebox("hover", type, Surface("273A47", "7EE3C7"));
            skin.SetStylebox("pressed", type, Surface("28413F", "7EE3C7"));
            var focus = Surface("0C131B", "FFFFFF", 3);
            focus.DrawCenter = false;
            skin.SetStylebox("focus", type, focus);
            skin.SetColor("font_color", type, new Color("ECF2F5"));
            skin.SetColor("font_disabled_color", type, new Color("AFC2CE"));
        }
        foreach (var target in targets) target.CustomMinimumSize = new(0, height);
        foreach (string type in new[] { "BoxContainer", "VBoxContainer", "HBoxContainer" })
            skin.SetConstant("separation", type, 10);
        if (survey != null) map.LoadTerrain(survey.Data, contrast);
        if (valleyMap.HasTerrain) PaintValley();
        ShowOrigin();
        Reflow(Size.X);
    }
    private void Reflow(float width)
    {
        float effective = width * 100 / percent;
        shell.Vertical = effective < 1280;
        workspace.Vertical = effective < 940;
        map.CustomMinimumSize = new(0, Mathf.Clamp(width * (workspace.Vertical ? .46f : shell.Vertical ? .3f : .23f), 180, 560));
    }
    private void Error(string message)
    {
        if (failures.Count == 4) failures.Dequeue();
        failures.Enqueue(message);
        errors.Text = string.Join("\n", failures);
        status.Text = message;
    }
    public override void _Ready()
    {
        string[] args = OS.GetCmdlineUserArgs();
        worldOnly = args is not ["--history-smoke", _] and not ["--render-trial"] and not ["--resident"];
        Theme = skin;
        var scroll = Add(this, new ScrollContainer { FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled });
        scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var margin = Add(scroll, new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        foreach (string side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride("margin_" + side, 16);
        var body = Add(margin, new VBoxContainer());
        var bar = Add(body, new HFlowContainer());
        var brand = Add(bar, new Label { Text = "STRATA   /   Physical survey", VerticalAlignment = VerticalAlignment.Center });
        brand.AddThemeColorOverride("font_color", Accent);
        explore = ActionButton(bar, "Create world & explore", () => _ = ExploreLand());
        optionsButton = ActionButton(bar, "Options", ToggleOptions);
        StreetShortcut(bar);
        Add(body, options);
        ReadingOptions();
        status = Text(body, "Choose World atlas to inspect the planet or Generate land to create a regional survey.");
        status.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        BuildHistory(body, bar);
        Add(body, shell);
        Add(shell, setup); Add(shell, workspace);
        Add(workspace, atlas); Add(workspace, inspector);
        foreach (var pane in new BoxContainer[] { setup, workspace, atlas, inspector })
            pane.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        workspace.SizeFlagsStretchRatio = 2.8f;
        atlas.SizeFlagsStretchRatio = 1.85f;
        BuildSettings();
        BuildAtlas();
        BuildInspector();
        BuildValley();
        BuildRoutes();
        errors = Text(body);
        errors.AddThemeColorOverride("font_color", new Color("FFAA96"));
        BuildWorldAtlas(scroll, bar);
        ApplyVisibility();
        Style();
        Resized += HandleResize;
        optionsButton.GrabFocus();
        if(args.Length>0 && args[0] is "--world-init" or "--climate-init" or "--climate-basin" or "--world-worker" or "--world-households")GetTree().Quit(WorldJobs.Run(args));
        else if(args is ["--river-basins"] or ["--river-smoke"]){PickMode(SurveyMode.WorldBuilder);OpenRiver(2,args[0]=="--river-smoke");}
        else if(args is ["--climate"]){PickMode(SurveyMode.WorldBuilder);StartStreet(climate:true);}
        else if(args is ["--production"]){PickMode(SurveyMode.WorldBuilder);StartStreet(climate:true,production:true);}
        else if(args is ["--city-knowledge"] or ["--knowledge-smoke"])
        {
            PickMode(SurveyMode.WorldBuilder);
            StartStreet(climate:true,production:true,people:true);
        }
        else if(args is ["--fields"]){PickMode(SurveyMode.WorldBuilder);StartStreet(climate:true,atField:true);}
        else if(args is ["--wilds"])OpenWilds(false);
        else if(args is ["--wilds-smoke"] or ["--wilds-preview",_])OpenWilds(true,args.Length==2?args[1]:null);
        else if(args is ["--people"]){PickMode(SurveyMode.WorldBuilder);StartStreet(climate:true,people:true);}
        else if(args is ["--climate-preview",var weatherShots]){PickMode(SurveyMode.WorldBuilder);StartStreet(weatherShots,climate:true);}
        else if (args is ["--farm-test"]) FarmTests();
        else if (args is ["--fps-preview", var fpsFolder]){PickMode(SurveyMode.WorldBuilder);StartStreet(fpsFolder);}
        else if (args is ["--skelwick",var art]){PickMode(SurveyMode.WorldBuilder);StartStreet(collection:art);}
            else if (args is ["--skelwick-houses",var homes]){PickMode(SurveyMode.WorldBuilder);StartStreet(collection:homes,houses:true);}
            else if (args is ["--skelwick-interiors",var interiors]){PickMode(SurveyMode.WorldBuilder);StartStreet(collection:interiors,interiors:true);}
        else if (args is ["--skelwick-wildlife",var nature]){PickMode(SurveyMode.WorldBuilder);StartStreet(collection:nature,wildlife:true);}
        else if (args is ["--skelwick-objects",var objects]){PickMode(SurveyMode.WorldBuilder);StartStreet(collection:objects,objects:true);}
        else if (args is ["--skelwick-preview",var exhibits,var artCaptures]){PickMode(SurveyMode.WorldBuilder);StartStreet(artCaptures,collection:exhibits);}
        else if (args is ["--fps"]){PickMode(SurveyMode.WorldBuilder);StartStreet();}
        else if (args is ["--world",var realm]){PickMode(SurveyMode.WorldBuilder);StartStreet(null,realm);}
        else if (args is ["--world-preview",var saved,var worldCaptures]){PickMode(SurveyMode.WorldBuilder);StartStreet(worldCaptures,saved);}
        else if (args is ["--walks-preview", var walkFolder]) MillenniumPreview(walkFolder,walking:true);
        else if (args is ["--buildings-preview", var facilityFolder]) MillenniumPreview(facilityFolder,buildings:true);
        else if (args is ["--transport-preview", var haulFolder]) MillenniumPreview(haulFolder,transport:true);
        else if (args is ["--cultures-preview", var customsFolder]) MillenniumPreview(customsFolder,true);
        else if (args is ["--millennium-preview", var imperialFolder]) MillenniumPreview(imperialFolder);
        else if (args is ["--trades-preview", var tradesFolder]) TradesPreview(tradesFolder);
        else if (args is ["--economy-preview", var econFolder]) EconomyPreview(econFolder);
        else if (args is ["--country-preview", var countryFolder]) CountryPreview(countryFolder);
        else if (args is ["--food-preview", var foodFolder]) FoodPreview(foodFolder);
        else if (args is ["--terrain-preview", var terrainFolder]) FarmPreview(terrainFolder,true);
        else if (args is ["--farm-preview", var location]) FarmPreview(location);
        else if (args is ["--explorer-preview", var captures]) ExplorerPreview(captures);
        else if (args is ["--explorer-test"]) ExplorerSmoke();
        else if (args is ["--village-preview", var output]) VillagePreview(output);
        else if (args is ["--resident"]) _ = ExploreLand();
        else if (args is ["--render-trial"]) RenderTrial();
        else if (args is ["--history-smoke", var tempFolder]) HistorySmoke(tempFolder);
        else if (args is ["--smoke", var rift, var basin]) Smoke(rift, basin);
        else if (args is ["--crossing-smoke", var folder]) CrossingSmoke(folder);
        else if (args is ["--valley-smoke", var work]) ValleySmoke(work);
        else if (args is ["--transfer-smoke", var original, var ocean, var directory]) TransferSmoke(original, ocean, directory);
        else
        {
            PickMode(SurveyMode.WorldBuilder);
            if (args is ["--open", var path]) { file.Text = path; _ = RequestSurvey(true, true); }
            else if (args is ["--atlas"]) _ = ReturnToAtlas();
            else if (args is ["--landworks"]) _=OpenValley(6,100,report:1);
            else if (args is ["--cities"]) _=OpenValley(6,50,report:9);
            else if (args is ["--plans"]) _=OpenValley(6,50,report:12);
            else if (args is ["--society"]) _=OpenValley(6,50,report:12,society:true);
            else if (args is ["--walks"]) OpenWalks();
            else if (args is ["--buildings"]) OpenBuildings();
            else if (args is ["--transport"]) OpenTransport();
            else if (args is ["--cultures"]) OpenCustoms();
            else if (args is ["--millennium"]) ShowEmpire();
            else if (args is ["--trades"]) _=OpenTrades();
            else if (args is ["--economy"]) _=OpenEconomy();
            else if (args is ["--city-life"]) _=OpenCityLife();
            else if (args is ["--country"]) _=OpenValley(6,305,report:9,country:true);
            else if (args is ["--field-walk"]) _=OpenFieldWalk();
            else if (args is ["--inheritance"]) _=OpenInheritance();
            else if (args is ["--resettle"]) _=OpenReturns();
            else if (args is ["--food"]) _=OpenValley(1,107,report:13);
            else if (args is ["--realm"]) _=OpenValley(6,110,report:12,realm:true);
            else if (args is ["--quarters"]) _=OpenValley(6,50,report:12,quarters:true);
            else if (args is ["--growth"]) _=OpenValley(6,1,report:12,growth:true);
            else if (args is ["--homestead",var s,var y,var a] && int.TryParse(s,out int farmSeed) &&
                farmSeed is >=1 and <=999999 && int.TryParse(y,out int farmYear) && int.TryParse(a,out int farmSite))
                _=OpenValley(farmSeed,farmYear,farmSite);
            else if (args is ["--village-seed",var number] && int.TryParse(number,out int villageSeed) &&
                villageSeed is >=1 and <=999999) _=OpenValley(villageSeed);
            else _ = OpenExplorer();
        }
    }
    private void HandleResize() => Reflow(Size.X);
    public override void _ExitTree()
    {
        atlasLifetime.Cancel();
        chronicle?.Dispose();
        request++;
        Resized -= HandleResize;
        map.Inspect = null;
        valleyMap.Inspect = null;
        originMap.Inspect = null;
        plainJob?.Cancel();
        valleyRevision++;
    }
    private void ToggleOptions()
    {
        options.Visible = !options.Visible;
        if (options.Visible) options.GetChild<Button>(0).GrabFocus();
        else optionsButton.GrabFocus();
    }
    public override void _UnhandledKeyInput(InputEvent input)
    {
        if (explorerScreen.Visible)
        {
            if (input is InputEventKey { Pressed: true, Keycode: Key.Escape, Echo: false })
            {
                if (timeDirection!=0) PlayHistory(0);
                else if (!explorerMap.HasFocus()) explorerMap.GrabFocus();
                else ToggleDetails();
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (villageScreen.Visible)
        {
            if (input is InputEventKey { Pressed: true, Keycode: Key.Escape, Echo: false })
            {
                if (villagePlan.Mode == VillageMode.Village) CloseVillages(); else BackToWard();
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (residentActive || atlasScreen.Visible) return;
        if (input is InputEventKey { Pressed: true, Echo: false, CtrlPressed: true, Keycode: Key.Z }
            && earthPanel.IsVisibleInTree() && !options.Visible)
        {
            _ = UndoEarth();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (input is not InputEventKey { Pressed: true, Keycode: Key.Escape }) return;
        if (options.Visible) ToggleOptions();
        else if (pending != null) CancelImport();
        else optionsButton.GrabFocus();
        GetViewport().SetInputAsHandled();
    }
    private void ReadingOptions()
    {
        options.Visible = false;
        ActionButton(options, "Close options", ToggleOptions);
        Choose(options, "Type size", ["100%", "125%", "150%", "175%", "200%"], i => { percent = 100 + 25 * i; Style(); });
        Choose(options, "Density", ["Standard", "Compact", "Generous"], i => { height = i == 0 ? 40 : i == 1 ? 32 : 48; Style(); });
        Choose(options, "Contrast", ["Atlas", "High contrast"], i => { contrast = i == 1; Style(); });
        binding = Choose(options, "Compare key on map", ["C", "P", "M", "Enter · reserved"], i =>
        {
            if (i == 3)
            {
                binding.Select(map.CompareKey == Key.C ? 0 : map.CompareKey == Key.P ? 1 : 2);
                Error("Enter is assigned to Inspect. Choose C, P or M.");
                return;
            }
            map.CompareKey = i == 0 ? Key.C : i == 1 ? Key.P : Key.M;
            MapHelp();
        });
        Text(options, "The atlas is stationary. Choose reduced motion in resident setup. Escape closes Options.");
    }
    private void BuildSettings()
    {
        Text(setup, "01    /    Survey area", true);
        BuildAccess();
        presets = Choose(location, "Location", ["Edrin rift", "Sedimentary basin", "Western strait", "Custom"], i =>
        {
            if (i == 3) return;
            (latitude.Text, longitude.Text) = i switch
            {
                0 => ("-16.33250803", "-139.69979153"),
                1 => ("-28.91899411", "52.13955291"),
                _ => ("-8", "-126.75")
            };
            Invalidate();
        });
        seed = Input(setup, "Planet seed · 0 to 4294967295", "5062");
        latitude = Input(location, "Latitude · −90 to 90°", "-16.33250803");
        longitude = Input(location, "Longitude · −180 to 180°", "-139.69979153");
        foreach (var input in new[] { seed, latitude, longitude })
            input.TextChanged += _ => { presets.Select(3); Invalidate(); };
        extentChoice = Choose(setup, "Physical survey", ["Survey · 400 × 200 km", "Country · 200 × 140 km", "Large · 600 × 400 km"], _ => Invalidate());
        apply = ActionButton(setup, "Generate land", () => Run(false));
        terrainButton = ActionButton(setup, "Terrain rules", () => advanced.Visible = !advanced.Visible);
        Add(setup, advanced);
        advanced.Visible = false;
        field = Choose(advanced, "Setting", Enum.GetValues<TerrainField>().Select(f => TerrainRules.Describe(f).Label).ToArray(), _ => Refresh());
        detail = Text(advanced);
        edit = Input(advanced, "Proposed value", "100");
        worldButton = ActionButton(advanced, "Set world", () => Set(false));
        pin = ActionButton(advanced, "Pin region", () => Set(true));
        reset = ActionButton(advanced, "Inherit world", () => Change(() => draft.Reset(Field)));
        lockButton = ActionButton(advanced, "Lock", () => Change(() => draft.ToggleLock(Field)));
        undo = ActionButton(advanced, "Undo rule", () => Change(() => field.Select((int)draft.Undo())));
        BuildDraws();
        Refresh();
        BuildTransfers();
    }
    private void Invalidate()
    {
        request++;
        CancelPending();
        draftChanged = true;
        saveCopy.Disabled = true;
        status.Text = Mode == SurveyMode.Discovery ? "Draft changed. Generate before saving." : "Draft changed. Generate land to update the map. Existing results stay visible until then.";
    }
    private void Set(bool regional)
    {
        if (!int.TryParse(edit.Text, NumberStyles.Integer, Inv, out int value)) { Error("Enter a whole number within the displayed bounds."); return; }
        Change(() => draft.Set(Field, value, regional));
    }
    private void Change(Action change)
    {
        if (Mode != SurveyMode.WorldBuilder) { Error("Choose World builder to edit terrain."); return; }
        try { change(); Refresh(); Invalidate(); }
        catch (ArgumentException ex) { Error(ex.Message); }
        catch (InvalidOperationException ex) { Error(ex.Message); }
    }
    private void Refresh()
    {
        var spec = TerrainRules.Describe(Field);
        var v = draft[Field];
        detail.Text = $"{spec.Label} · {spec.Minimum} to {spec.Maximum} {spec.Unit}\n{v.Effective} {spec.Unit} · {v.Source} · world {v.Parent} {spec.Unit}\n{spec.Effect}";
        edit.Text = v.Effective.ToString(Inv);
        lockButton.Text = lockButton.AccessibilityName = v.Locked ? "Unlock" : "Lock";
        bool restricted = draft.Protected(Field);
        if (restricted) detail.Text += "\nThis preset protects the shoreline.";
        worldButton.Disabled = lockButton.Disabled = restricted;
        pin.Disabled = reset.Disabled = addDraw.Disabled = v.Locked || restricted;
        foreach (var draw in v.Draws)
            detail.Text += $"\nOrder {draw.Order} · {draw.Min} to {draw.Max} {spec.Unit} · seed {draw.Seed} → {draw.Resolved} {spec.Unit}";
        if (v.Locked) detail.Text += "\nUnlock to change this pin.";
        undo.Disabled = !draft.CanUndo;
        if (undo.Disabled) detail.Text += "\nNo rule edits to undo.";
    }
    private void BuildAtlas()
    {
        Text(atlas, "02    /    Local ground", true);
        summary = Text(atlas, "400 × 200 km   ·   1 km cells   ·   64 km buffer");
        map.FocusMode = FocusModeEnum.All;
        map.TextureFilter = TextureFilterEnum.Nearest;
        map.AccessibilityName = "Local terrain";
        map.Inspect = Inspect;
        map.FocusEntered += map.QueueRedraw;
        map.FocusExited += map.QueueRedraw;
        Add(atlas, map);
        var zoom = Add(atlas, new HFlowContainer());
        ActionButton(zoom, "−", () => Zoom(map.Zoom / 2)).AccessibilityName = "Zoom out";
        ActionButton(zoom, "Fit", () => Zoom(1));
        ActionButton(zoom, "+", () => Zoom(map.Zoom * 2)).AccessibilityName = "Zoom in";
        scale = Text(atlas);
        Zoom(1);
        Text(atlas, "○ Selection   □ Comparison   ·   Dashes mark water, stripes mark blocked slopes. A local cost alone cannot prove a complete crossing.");
        help = Text(atlas);
        MapHelp();
    }
    private void MapHelp() => map.AccessibilityDescription = help.Text = $"Arrows move one cell, Shift moves ten. Enter inspects. {map.CompareKey} or Shift-click pins a comparison. Escape returns to Options.";
    private void Zoom(int factor)
    {
        map.Magnify(factor);
        scale.Text = $"{map.Zoom}×   ·   {(survey?.Width ?? Grid.Width) / (double)map.Zoom:0.##} km across   ·   1 km per cell";
    }
    private void BuildInspector()
    {
        Text(inspector, "03    /    Field notes", true);
        features = Choose(inspector, "Candidate sites", [], i => { if (survey != null && (uint)i < survey.Sites.Length) Inspect(survey.Sites[i].Cell, false); });
        cellRange = Text(inspector, "");
        cell = Input(inspector, "Cell number", "0");
        cell.TextSubmitted += _ => Jump();
        ActionButton(inspector, "Inspect cell", Jump);
        ActionButton(inspector, "Compare", () => Inspect(selected, true));
        ActionButton(inspector, "Clear pin", () => { comparison = null; Inspect(selected, false); });
        facts = Text(inspector, "Generate or open land to enable site and cell inspection.");
        facts.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        edgeNote = Text(inspector);
        useCenter = ActionButton(inspector, "Use as new centre", StageCenter);
        EnableInspector(false);
    }
    private void EnableInspector(bool enabled)
    {
        foreach (var child in inspector.GetChildren())
            if (child is Button b) b.Disabled = !enabled;
        features.Disabled = !enabled || features.ItemCount == 0;
        cell.Editable = enabled;
    }
    private void Jump()
    {
        if (ReadCell(cell, out int i)) Inspect(i, false);
        else Error("Choose a cell in the displayed range.");
    }
    private void Inspect(int i, bool asPin)
    {
        if (survey == null) return;
        if (asPin) comparison = i;
        else selected = i;
        features.Select(Array.FindIndex(survey.Sites, site => site.Cell == selected));
        cell.Text = selected.ToString(Inv);
        var d = survey.Data;
        var l = survey.Legend;
        string Describe(int k)
        {
            string walk = d.Cost[k] == 0 ? "Blocked" : $"{d.Cost[k]} min base cost";
            string geography = d.Geology == null ? "" : d.Geology.Measurements(k) + "\n";
            return geography + $"Cell {k} · {d.Height[k]} m\n{l.Rocks[d.Rock[k]]} · {l.Water[d.Water[k]]}\n{l.Biomes[d.Biome[k]]} · {d.Rain[k]} mm/yr\n{l.Soils[d.Soil[k]]} · {d.SoilDepth[k]} cm\n{l.Minerals[d.Mineral[k]]} · {d.Stock[k]} units\n{walk}";
        }
        facts.Text = Describe(selected) + (comparison is int other ? $"\n\nComparison\n{Describe(other)}\nElevation change {d.Height[selected] - d.Height[other]:+0;-0;0} m" : "");
        map.Mark(selected, comparison);
        InspectEdges(survey, selected);
    }
    private void Run(bool open) => _ = RequestSurvey(open);
    private static string Impact(Survey? old, Survey next)
    {
        if (old == null) return "First survey.";
        if (old.Center != next.Center || old.Seed != next.Seed || old.Width != next.Width || old.Rows != next.Rows) return "New geography. Cell numbers are local to this survey.";
        var a = old.Data; var b = next.Data;
        int different = 0;
        for (int i = 0; i < next.Data.Length; i++)
            if (a.Height[i] != b.Height[i] || a.Rock[i] != b.Rock[i] || a.Water[i] != b.Water[i] ||
               a.SoilDepth[i] != b.SoilDepth[i] || a.Stock[i] != b.Stock[i] || a.Fracture[i] != b.Fracture[i] ||
               a.Mineral[i] != b.Mineral[i] || a.Cover[i] != b.Cover[i]) different++;
        return different == 0 ? "Same measured ground here. Check pins, local geology and rounding." :
            $"{different:N0} cells changed in elevation, geology, water, soil depth or deposits.";
    }
    private void ShowSurvey(Survey next)
    {
        long water = WaterBudget.Check(next.Data);
        string impact = Impact(survey, next);
        bool same = survey?.Id == next.Id;
        ClearEvidence();
        survey = next;
        cellRange.Text = $"Cells 0 to {next.Data.Length - 1} · {next.Width} × {next.Rows} km";
        Zoom(same ? map.Zoom : 1);
        map.LoadTerrain(next.Data, contrast);
        features.Clear();
        foreach (var site in next.Sites) features.AddItem($"{site.Cell} · {next.Legend.Sites[site.Type]}");
        EnableInspector(true);
        int index = Array.FindIndex(next.Sites, s => s.Id == next.Start);
        if (index >= 0) features.Select(index);
        if (!same) comparison = null;
        Inspect(same ? selected : index >= 0 ? next.Sites[index].Cell : next.Data.Length / 2, false);
        LoadEvidence(next);
        valleyBox.Visible = Mode == SurveyMode.WorldBuilder;
        SyncHistory();
        string start = next.Start ?? "No connected start";
        summary.Text = $"{next.Id}\n{start} · {next.Sites.Length} sites · {next.Routes.Length} possible corridors\n{water:N0} thousand m³/year · 0 residents · 0 roads";
        status.Text = impact + (next.Version == 2 ? " Regional survey v2." : next.Format == "strata-preview" ? " Edited terrain." : " Original v1 survey.") +
            (next.Sites.Length == 0 ? " No suitable sites. Inspect by cell instead." : "");
    }

    private async void Smoke(string rift, string basin)
    {
        try
        {
            Survey first = PhysicalFile.Open(rift, Territory.Generate);
            foreach (var (land, id, routes, total) in new[] { (first, "cell-35790", 52, 10425971), (PhysicalFile.Open(basin, Territory.Generate), "cell-43055", 57, 1481810) })
            {
                ShowSurvey(land);
                Require(land.Start == id && land.Sites.Length == 28 && land.Routes.Length == routes && WaterBudget.Check(land.Data) == total, "Survey mismatch.");
                Require(summary.Text.Contains(id) && facts.Text.Contains(id[5..]) && map.Zoom == 1, "Wrong focus or scale.");
                GD.Print($"READ {land.Id} {land.Start} {land.Sites.Length} {land.Routes.Length} {total}");
            }
            ShowSurvey(first);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var times = new List<double>();
            var frameTimes = new List<double>();
            for (int i = 0; i < 100; i++)
            {
                long start = Stopwatch.GetTimestamp();
                Inspect((i * 787) % Grid.Count, false);
                times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                frameTimes.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            }
            times.Sort();
            frameTimes.Sort();
            GD.Print($"TO_NEXT_PROCESS100 p95_ms={frameTimes[94]:F4}");
            GD.Print($"INSPECT100 p95_ms={times[94]:F4} median_ms={(times[49] + times[50]) / 2:F4}");
            Inspect(29000, true); Zoom(4); Inspect(51000, false);
            Require(comparison == 29000 && facts.Text.Contains("51000") && facts.Text.Contains("29000"), "Pin lost.");
            ToggleOptions();
            binding.EmitSignal(OptionButton.SignalName.ItemSelected, 1L);
            binding.EmitSignal(OptionButton.SignalName.ItemSelected, 3L);
            Require(map.CompareKey == Key.P && binding.Selected == 1, "Conflict changed binding.");
            ToggleOptions();
            Require(optionsButton.HasFocus(), "Lost options focus.");
            PickMode(SurveyMode.WorldBuilder);
            ShowSurvey(first);
            advanced.Visible = true;
            var originalSize = Size;
            SetAnchorsPreset(LayoutPreset.TopLeft, true);
            foreach (int size in new[] { 100, 200 })
            {
                percent = size; Style();
                foreach (int width in new[] { 939, 940, 1279, 1280 })
                {
                    Size = new Vector2(width * size / 100f, 900);
                    for (int frame = 0; frame < 4; frame++)
                        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    Require(shell.Vertical == (width < 1280) && workspace.Vertical == (width < 940), "Reflow mismatch.");
                    Require(shell.Size.X <= Size.X && map.Size.X >= 200, "Horizontal overflow or collapsed map.");
                    foreach (var target in targets.Where(t => t.IsVisibleInTree()))
                        Require(target.Size.Y >= height && target.AccessibilityName.Length > 0, "Unlabelled or small target.");
                    GD.Print($"LAYOUT {size}% {width} map={map.Size} shell={shell.Size.X}");
                }
            }
            Size = originalSize;
            cell.Text = "29000";
            Jump();
            using var compare = new InputEventKey { Pressed = true, Keycode = Key.P };
            using var right = new InputEventKey { Pressed = true, Keycode = Key.Right };
            map._GuiInput(compare);
            map._GuiInput(right);
            Require(comparison == 29000 && selected == 29001, "Keyboard failed to retain pin.");
            features.EmitSignal(OptionButton.SignalName.ItemSelected, 1L);
            Require(selected == first.Sites[1].Cell && comparison == 29000, "Site list lost pin.");
            Zoom(1);
            for (int frame = 0; frame < 4; frame++)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            float span = Mathf.Min(map.Size.X - 8, 2 * (map.Size.Y - 8));
            Vector2 Pixel(int cellIndex) => map.Size / 2 + new Vector2(cellIndex % Grid.Width - 199.5f, cellIndex / Grid.Width - 99.5f) * (span / Grid.Width);
            using var pointer = new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left, Position = Pixel(29001) };
            map._GuiInput(pointer);
            pointer.ShiftPressed = true;
            pointer.Position = Pixel(29000);
            map._GuiInput(pointer);
            Require(comparison == 29000 && selected == 29001, "Pointer and keyboard comparison differ.");
            advanced.Visible = false;
            Zoom(1);
            Run(false);
            await workers.WaitAsync();
            workers.Release();
            Require(status.Text.Contains("Original v1"), "Background generation failed.");
            Run(false);
            Invalidate();
            await workers.WaitAsync();
            workers.Release();
            Require(status.Text.StartsWith("Draft changed"), "Stale preview replaced draft.");
            SurveyChecks.Edits(first);
            GD.Print("STRATA_SMOKE_OK");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            GetTree().Quit(1);
        }
    }
}
