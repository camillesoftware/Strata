using Godot;
using Strata.Contracts;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;

public partial class SurveyView
{
    private readonly ScrollContainer villageScreen = new();
    private readonly VillagePlan villagePlan = new();
    private VillageBook? villageBook;
    private Button villageEntry = null!, findBook = null!;
    private Label villageTitle = null!, houseTitle = null!, houseInfo = null!, shelfText = null!;
    private OptionButton villageDate = null!, villageTown = null!, villageWard = null!, dwelling = null!, holding = null!;
    private VillageYear Page => villageBook!.Years[villageDate.Selected];
    private VillageTown Town => Page.Towns[villageTown.Selected];

    private void BuildVillages(Control nav)
    {
        villageEntry = ActionButton(nav, "Villages · Edrin", OpenVillages);
        Add(this, villageScreen);
        villageScreen.Visible = false;
        villageScreen.FollowFocus = true;
        villageScreen.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        villageScreen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var frame = Add(villageScreen, new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        foreach (var edge in new[] { "left", "right", "top", "bottom" }) frame.AddThemeConstantOverride("margin_" + edge, 18);
        var root = Add(frame, new VBoxContainer());
        var bar = Add(root, new HFlowContainer());
        ActionButton(bar, "Back to atlas", CloseVillages);
        StreetShortcut(bar);
        Text(bar, "EDRIN    /    SETTLEMENT ARCHIVE", true).AutowrapMode = TextServer.AutowrapMode.Off;
        findBook = ActionButton(bar, "Next building with records", NextRepository);
        Text(root, "Independent examples · seed 5062. Inspection leaves your survey and clock unchanged.");
        var tools = Add(root, new HFlowContainer());
        VBoxContainer Group(int width) => Add(tools, new VBoxContainer { CustomMinimumSize = new(width, 0) });
        villageDate = Choose(Group(220), "Example", [], i => SetVillageYear(i, villageTown.Text));
        villageTown = Choose(Group(230), "Village", [], i => SetTown(i));
        villageWard = Choose(Group(240), "District", [], i => SetWard(i));
        var modes = Add(tools, new HFlowContainer { SizeFlagsVertical = SizeFlags.ShrinkEnd, CustomMinimumSize = new(252,0) });
        landButton = ActionButton(modes, "Fields", ToggleLand);
        roofButton = ActionButton(modes, "Hide roofs", ToggleRoof);
        villageTitle = Text(root, "", true);
        var row = Add(root, new BoxContainer());
        var left = Add(row, new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 2.45f });
        villagePlan.FocusMode = FocusModeEnum.All;
        villagePlan.AccessibilityName = "Village plan. Arrows cycle buildings. Home and End select the first and last.";
        villagePlan.Pick = SetHouse;
        villagePlan.PickPlot = ShowPlot;
        villagePlan.PickItem = ShowFixture;
        villagePlan.OpenHouse = InspectHome;
        villagePlan.PickWard = SetWard;
        villagePlan.ClipContents = true;
        villagePlan.FocusEntered += villagePlan.QueueRedraw;
        villagePlan.FocusExited += villagePlan.QueueRedraw;
        Add(left, villagePlan);
        planHint = Text(left);
        var panel = Add(row, new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkBegin });
        panel.AddThemeStyleboxOverride("panel", Surface("14232B", "415B65"));
        var stack = Add(panel, new VBoxContainer());
        var side = homePanel = Add(stack, new VBoxContainer());
        dwelling = Choose(side, "Building", [], SetHouse);
        homeButton = ActionButton(side, "See inside", InspectHome);
        houseTitle = Text(side, "", true);
        fixtures = Add(side, new VBoxContainer());
        fixtureList = Choose(fixtures, "Interior", [], ShowFixture);
        fixtureText = Text(fixtures);
        fixtureText.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        homeNote = Text(fixtures, "", true);
        householdLand = Text(side);
        linkedField = ActionButton(side, "Show household field", JumpToPlot);
        houseInfo = Text(side);
        houseInfo.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        registerBox = Add(side, new VBoxContainer());
        holding = Choose(registerBox, "Surviving records", [], ShowPage);
        shelfText = Text(registerBox);
        shelfText.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        farmPanel = Add(stack, new VBoxContainer());
        plotList = Choose(farmPanel, "Holding", [], ShowPlot);
        plotTitle = Text(farmPanel, "", true);
        plotInfo = Text(farmPanel);
        plotInfo.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        linkedHome = ActionButton(farmPanel,"Find household", JumpToHome);
        sameFarmer = ActionButton(farmPanel,"Next field of this household", NextManagedPlot);
        farmTotal = Text(farmPanel, "", true);
        farmExplanation = Text(farmPanel);
        void Arrange()
        {
            row.Vertical = Size.X * 100 / percent < 1000;
            panel.CustomMinimumSize = new(row.Vertical ? 0 : 340 * percent / 100, 0);
            villagePlan.CustomMinimumSize = new(0, Math.Max(140, left.Size.X / 2));
        }
        left.Resized += Arrange;
        Resized += Arrange;
        villageScreen.VisibilityChanged += Arrange;
        Arrange();
    }

    private void OpenVillages()
    {
        if (atlasBusy || !atlasScreen.Visible || Mode != SurveyMode.WorldBuilder) return;
        try
        {
            if (villageBook == null)
            {
                using var stream = typeof(SurveyView).Assembly.GetManifestResourceStream("Strata.Edrin")
                    ?? throw new InvalidDataException("The Edrin village collection is missing.");
                villageBook = JsonSerializer.Deserialize<VillageBook>(stream) ?? throw new InvalidDataException("Empty village collection.");
                foreach (string label in new[] { "Year 26 · Founding", "Year 185 · Hamlets", "Year 185 · Farms" })
                    villageDate.AddItem(label);
                SetVillageYear(0, "Heatherwood");
            }
            villagePlan.Contrast = contrast;
            atlasScreen.Visible = false;
            villageScreen.Visible = true;
            villagePlan.GrabFocus();
        }
        catch (Exception e) { atlasStatus.Text = "Cannot open Edrin. " + e.Message; }
    }

    private void CloseVillages()
    {
        villageScreen.Visible = false;
        atlasScreen.Visible = true;
        villageEntry.GrabFocus();
    }

    private void SetVillageYear(int index, string town)
    {
        villageDate.Select(index);
        villageTown.Clear();
        foreach (var t in Page.Towns) villageTown.AddItem(t.Name);
        findBook.Disabled = !Page.Towns.Any(t => t.Districts.Any(d => d.Buildings.Any(b => b.Records.Length > 0)));
        SetTown(Math.Max(0, Array.FindIndex(Page.Towns, t => t.Name == town)));
    }

    private void SetTown(int index)
    {
        bool fields = villagePlan.Mode == VillageMode.Fields;
        villageTown.Select(index);
        villagePlan.Settlement = Town;
        villagePlan.Fields = new VillageFields(Town);
        villagePlan.SelectedPlot = -1;
        plotList.Clear();
        int i = 0;
        foreach (var p in Town.Farm.Plots) plotList.AddItem($"{++i} · {p.Label} · {Ha(p.Area)}");
        villageWard.Clear();
        foreach (var district in Town.Districts) villageWard.AddItem(district.Name);
        SetWard(0);
        if (fields) ShowPlot(0);
    }

    private void SetWard(int index)
    {
        villagePlan.Mode = VillageMode.Village;
        villagePlan.District = index;
        villageWard.Select(index);
        var ward = Town.Districts[index];
        villagePlan.Ward = ward;
        dwelling.Clear();
        foreach (var b in ward.Buildings) dwelling.AddItem(b.Label + (b.Records.Length > 0 ? " · records" : ""));
        SetHouse(ward.Buildings.Length == 0 ? -1 : Math.Max(0, Array.FindIndex(ward.Buildings, b => b.Kind == "Home" && b.Occupied)));
    }

    private void SetHouse(int index)
    {
        bool inside = villagePlan.Mode == VillageMode.Inside;
        villagePlan.Mode = VillageMode.Village;
        villagePlan.Chosen = index;
        villagePlan.InteriorSelection = -1;
        fixtureList.Clear();
        fixtureText.Text = homeNote.Text = householdLand.Text = "";
        linkedField.Visible = householdLand.Visible = homeButton.Visible = false;
        dwelling.Select(index);
        holding.Clear();
        holding.Visible = false;
        shelfText.Text = "";
        if (index < 0)
        {
            houseTitle.Text = "Open land";
            houseInfo.Text = villagePlan.AccessibilityDescription = "No buildings recorded in this district.";
            RefreshPlan();
            return;
        }
        var b = villagePlan.Ward!.Buildings[index];
        homeButton.Visible = VillagePlan.CanOpen(b);
        if (b.Demand > 0)
        {
            var f = Town.Farm;
            householdLand.Visible = true;
            int footprint = 4*b.W*b.H;
            householdLand.Text = $"Home · {footprint} m²   /   Food · {b.Demand} rations a year";
            if (f.Worked > 0 && f.Harvest > 0)
            {
                double need = (double)b.Demand*f.Worked / f.Harvest;
                householdLand.Text += $"\nAt local field yield, feeding this household alone takes about {Ha(need)} · {need/footprint:N0}× the house footprint.";
            }
            linkedField.Visible = PlotFor(b) >= 0;
            if (linkedField.Visible)
            {
                var managed = f.Plots.Where(p=>p.House == b.Name && p.Workers > 0).ToArray();
                householdLand.Text += $"\nWorked by this household · {Ha(managed.Sum(p=>p.Area))} · {managed.Sum(p=>p.Harvest)} rations";
                linkedField.Text = managed.Length == 1 ? "Show household field" : $"Explore {managed.Length} household fields";
                linkedField.AccessibilityName = linkedField.Text;
            }
        }
        houseTitle.Text = b.Label;
        houseInfo.Text = $"{b.Material} · {2*b.W} × {2*b.H} m · built {b.Built}\nCondition {b.Condition}% · {(b.Occupied ? "Occupied" : "Vacant")}\n" +
            (b.Residents.Length > 0 ? string.Join("\n", b.Residents) : "No household listed here.");
        villagePlan.AccessibilityDescription = $"{b.Label} · {houseInfo.Text} · {b.Records.Length} surviving records";
        for (int i = 0; i < b.Records.Length; i++) holding.AddItem($"Entry {i+1} of {b.Records.Length}");
        holding.Visible = b.Records.Length > 0;
        if (holding.Visible) ShowPage(0);
        else shelfText.Text = "No surviving records here.";
        if (inside && homeButton.Visible) InspectHome();
        else RefreshPlan();
    }

    private void ShowPage(int index)
    {
        holding.Select(index);
        shelfText.Text = villagePlan.Ward!.Buildings[villagePlan.Chosen].Records[index];
    }

    private void NextRepository()
    {
        var sites = Page.Towns.SelectMany((t,i) => t.Districts.SelectMany((d,j) =>
            d.Buildings.Select((b,k) => (Town:i, Ward:j, House:k, Book:b.Records.Length>0)))).ToArray();
        int start = Array.FindIndex(sites, x => x.Town == villageTown.Selected && x.Ward == villageWard.Selected && x.House == villagePlan.Chosen);
        for (int n = 1; n <= sites.Length; n++)
        {
            var next = sites[(start+n)%sites.Length];
            if (!next.Book) continue;
            villagePlan.Mode = VillageMode.Village;
            SetTown(next.Town); SetWard(next.Ward); SetHouse(next.House);
            holding.GrabFocus();
            return;
        }
    }

    private async void VillagePreview(string output)
    {
        try
        {
            if (!Directory.Exists(output) || DisplayServer.GetName() == "headless")
                throw new InvalidOperationException("Choose a rendered session and a fresh output directory.");
            PickMode(SurveyMode.WorldBuilder);
            await ReturnToAtlas();
            OpenVillages();
            if (!villageScreen.Visible) throw new InvalidOperationException(atlasStatus.Text);
            async System.Threading.Tasks.Task SaveView(string fileName)
            {
                for (int i = 0; i < 5; i++)
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var shot = GetViewport().GetTexture().GetImage();
                using var file = new FileStream(Path.Combine(output, fileName), FileMode.CreateNew, System.IO.FileAccess.Write);
                file.Write(shot.SavePngToBuffer());
            }
            await SaveView("Heatherwood.png");
            ToggleLand(); await SaveView("Fields.png"); ToggleLand();
            ToggleRoof(); await SaveView("RoofsOff.png"); ToggleRoof();
            InspectHome(); ShowFixture(1); await SaveView("Inside.png"); BackToWard();
            SetVillageYear(2, Town.Name);
            ShowPlot(0); await SaveView("Farms.png"); BackToWard();
            SetVillageYear(1, Town.Name);
            NextRepository();
            await SaveView("Repository.png");
            GD.Print("VILLAGE_RENDER_OK");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
    }
}
