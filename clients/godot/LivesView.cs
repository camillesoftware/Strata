using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Strata.Contracts;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private readonly DistrictMap streets = new();
    private readonly VBoxContainer residentSetup = new(), residentPlay = new();
    private readonly List<LifeReplay> lifeArchive = [];
    private readonly AudioStreamPlayer districtAudio = new();
    private Button districtEntry = null!, lifeCommit = null!, lifeCompare = null!;
    private OptionButton lifeRole = null!, lifeAge = null!, lifeTrade = null!, lifeSeason = null!, lifeLayout = null!,
        lifePalette = null!, lifeDifficulty = null!, lifeDeadline = null!, lifeAction = null!, lifeSound = null!, lifeSaved = null!;
    private Label lifeStatus = null!, lifeHere = null!, lifeJournal = null!, lifePreview = null!, lifeAccount = null!,
        lifeRate = null!, lifeHint = null!, lifeLegend = null!;
    private LineEdit lifeWeight = null!, lifeStop = null!, lifeKeys = null!;
    private DistrictRun? district;
    private LifeQuote? lifeQuote;
    private LifeSettings districtSetup = new();

    private readonly SurveyMap originMap = new();
    private Label originText = null!;
    private Button dawnButton = null!, explore = null!, suggestedSite = null!, nextSite = null!;
    private int? chosenOrigin;
    private DistrictScenery localScene;
    private static bool OpenOrigin(Survey source, int i) =>
        (uint)i < source.Data.Length && source.Data.Cost[i] > 0 && source.Data.Water[i] is not (1 or 2);

    private static int SuggestedOrigin(Survey source)
    {
        var site = source.Sites.FirstOrDefault(s => s.Id == source.Start && OpenOrigin(source, s.Cell))
            ?? source.Sites.FirstOrDefault(s => OpenOrigin(source, s.Cell));
        if (site != null) return site.Cell;
        for (int i = 0; i < source.Data.Length; i++) if (OpenOrigin(source, i)) return i;
        return -1;
    }

    private async System.Threading.Tasks.Task ExploreLand()
    {
        if (worldOnly || document != null || Mode == SurveyMode.Discovery || pending != null) return;
        PickMode(SurveyMode.WorldBuilder);
        long ticket = request + 1;
        await RequestSurvey(false);
        if (ticket != request || ValleyLand == null || !lifeHome.Visible || district != null) return;
        residentSetup.Visible = true;
        lifeCompare.Visible = true;
        ShowOrigin();
        originMap.GrabFocus();
    }

    private void ChooseOrigin(int cellIndex)
    {
        if (ValleyLand is not Survey s || acceptedNature != null || activeBranch != null) return;
        if (!OpenOrigin(s, cellIndex))
        {
            originText.Text = "That point is blocked. Choose open ground. Your starting marker has stayed in place.";
            return;
        }
        chosenOrigin = cellIndex;
        ShowOrigin(false);
    }

    private void ShowOrigin(bool reload = true)
    {
        if (ValleyLand is not Survey s || !residentSetup.Visible) return;
        int i = acceptedNature?.Plan.Cell ?? chosenOrigin ?? SuggestedOrigin(s);
        if (reload) originMap.LoadTerrain(s.Data, contrast);
        bool locked = acceptedNature != null || activeBranch != null;
        suggestedSite.Disabled = locked || i < 0;
        nextSite.Disabled = locked || !s.Sites.Any(site => site.Cell != i && OpenOrigin(s, site.Cell));
        dawnButton.Disabled = i < 0 && activeBranch == null;
        if (i < 0)
        {
            originText.Text = "No open land here. Try another location or open a different survey.";
            return;
        }
        originMap.Mark(i, null);
        string hint = locked ? "This history fixes the starting location." : "Click open ground or use the arrow keys to choose a starting point.";
        originText.Text = $"{s.Width} × {s.Rows} km   /   Gold ring · cell {i}   /   {s.Legend.Biomes[s.Data.Biome[i]]} · {s.Data.Height[i]} m · {s.Data.Rain[i]} mm/yr\n" +
            $"{hint} The local village and bridge use the district layout below.";
        originMap.AccessibilityDescription = originText.Text;
    }

    private void BuildOrigin()
    {
        originMap.CustomMinimumSize = new(0, 300);
        originMap.TextureFilter = TextureFilterEnum.Nearest;
        originMap.FocusMode = FocusModeEnum.All;
        originMap.AccessibilityName = "Starting region. Arrow keys to move the gold marker. Shift moves ten kilometres.";
        originMap.Inspect = (i, _) => ChooseOrigin(i);
        Add(residentSetup, originMap);
        originText = Text(residentSetup);
        originText.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        var nav = Add(residentSetup, new HFlowContainer());
        dawnButton = ActionButton(nav, "Start at dawn", () => StartDistrict(null));
        suggestedSite = ActionButton(nav, "Suggested site", () =>
        {
            if (ValleyLand is Survey s) ChooseOrigin(SuggestedOrigin(s));
        });
        nextSite = ActionButton(nav, "Next site", () =>
        {
            if (ValleyLand is not Survey s) return;
            int current = chosenOrigin ?? SuggestedOrigin(s);
            int index = Array.FindIndex(s.Sites, site => site.Cell == current);
            for (int n = 1; n <= s.Sites.Length; n++)
            {
                int cellIndex = s.Sites[(index + n) % s.Sites.Length].Cell;
                if (OpenOrigin(s, cellIndex)) { ChooseOrigin(cellIndex); break; }
            }
        });
        ActionButton(nav, "Zoom in", () => originMap.Magnify(originMap.Zoom * 2));
        ActionButton(nav, "Zoom out", () => originMap.Magnify(originMap.Zoom / 2));
    }

    private void BuildLives(VBoxContainer parent)
    {
        districtEntry = ActionButton(parent, "Play · one resident", () =>
        {
            residentSetup.Visible = !residentSetup.Visible;
            lifeCompare.Visible = Mode == SurveyMode.WorldBuilder;
            if (residentSetup.Visible) { ShowOrigin(); originMap.GrabFocus(); }
        });
        Add(parent, residentSetup);
        Add(parent, residentPlay);
        Text(residentSetup, "One life   /   The market bank", true);
        BuildOrigin();
        Text(residentSetup, "Ordinary · local reading, regular fares, 8 coins, standard competition and full recovery. Demanding · trained reading, 20% more travel time before rounding, 2 coins, earlier rivals and partial recovery.");
        var setupRow = Add(residentSetup, new HFlowContainer());
        OptionButton Pick(string name, string[] values)
        {
            var col = Add(setupRow, new VBoxContainer { CustomMinimumSize = new(230, 0) });
            return Choose(col, name, values, _ => { });
        }
        lifeRole = Pick("Household", Enum.GetNames<HouseholdRole>());
        lifeAge = Pick("Age", Enum.GetNames<LifeAge>());
        lifeTrade = Pick("Trade", Enum.GetNames<LifeTrade>());
        lifeDifficulty = Pick("Conditions", ["Ordinary", "Demanding"]);
        lifeDeadline = Pick("Ending", ["Free sandbox", "Inquiry · day 5 dawn"]);
        lifeLayout = Pick("District", ["Street", "Port", "Green"]);
        lifePalette = Pick("Ground", ["Meadow", "Ochre"]);
        lifeSeason = Pick("Season", Enum.GetNames<LifeSeason>());
        var motion = Pick("Walking animation", ["Smooth", "Reduced motion"]);
        motion.ItemSelected += i => streets.ReducedMotion = i == 1;
        lifeSaved = Choose(residentSetup, "Retained lives · this session", [], _ => { });
        ActionButton(residentSetup, "Resume selected", () =>
        {
            if (lifeSaved.Selected >= 0) StartDistrict(lifeArchive[lifeSaved.Selected]);
        });
        lifeCompare = ActionButton(residentSetup, "Creator · compare last two", () =>
        {
            if (Mode != SurveyMode.WorldBuilder || district != null) return;
            if (lifeArchive.Count < 2) { lifeAccount.Text = "Retain two lives with matching dates and rules."; return; }
            try
            {
                lifeAccount.Text = string.Join("\n", DistrictRules.Compare(DistrictRun.Resume(lifeArchive[^2]), DistrictRun.Resume(lifeArchive[^1]), true));
            }
            catch (InvalidOperationException e) { lifeAccount.Text = e.Message; }
        });
        lifeAccount = Text(residentSetup);
        lifeStatus = Text(residentPlay, "", true);
        var layout = Add(residentPlay, new BoxContainer());
        var streetColumn = Add(layout, new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.5f });
        var controls = Add(layout, new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        void Arrange()
        {
            layout.Vertical = layout.Size.X * 100 / percent < 940;
            streets.CustomMinimumSize = new(0, Mathf.Clamp(streetColumn.Size.X * 7 / 13, 170, 510));
        }
        layout.Resized += Arrange;
        streetColumn.Resized += Arrange;
        streets.FocusMode = FocusModeEnum.All;
        streets.TextureFilter = TextureFilterEnum.Nearest;
        streets.TravelNotice = message => lifeHere.Text = message;
        streets.AccessibilityName = "District. Click to walk or use movement keys. Escape stops walking.";
        streets.MoveRequested = MoveInDistrict;
        streets.Report = report => lifeRate.Text = report;
        streets.FocusEntered += streets.QueueRedraw;
        streets.FocusExited += streets.QueueRedraw;
        Add(streetColumn, streets);
        lifeHere = Text(streetColumn);
        lifeHere.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        lifeLegend = Text(streetColumn);
        movement = Add(streetColumn, new HFlowContainer());
        foreach (var dir in new[] { DistrictAction.North, DistrictAction.West, DistrictAction.South, DistrictAction.East })
            ActionButton(movement, dir.ToString(), () => MoveInDistrict(dir));
        BuildInteraction(controls);
        lifeAction = Choose(advancedLife, "Local action · reading pauses time", [], _ => ReviewLife());
        lifePreview = Text(advancedLife);
        lifePreview.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        lifeCommit = ActionButton(advancedLife, "Confirm action", DoLife);
        ActionButton(advancedLife, "Review cost", ReviewLife);
        var load = Add(advancedLife, new VBoxContainer { Visible = false });
        lifeWeight = Input(load, "5 km circuit · extra kg", "0");
        lifeStop = Input(load, "Interrupt wait or travel after minutes · blank for full duration", "");
        lifeWeight.TextChanged += _ => ReviewLife();
        lifeStop.TextChanged += _ => ReviewLife();
        ActionButton(advancedLife, "Load and interruption", () => load.Visible = !load.Visible);
        lifeHint = Text(controls);
        var journal = new VBoxContainer { Visible = false };
        ActionButton(controls, "Journal and attributes", () => journal.Visible = !journal.Visible);
        Add(controls, journal);
        lifeJournal = Text(journal);
        var optionsPanel = new VBoxContainer { Visible = false };
        ActionButton(controls, "Controls and recording", () => optionsPanel.Visible = !optionsPanel.Visible);
        Add(controls, optionsPanel);
        lifeKeys = Input(optionsPanel, "Movement keys · north, east, south, west", "WDSA");
        ActionButton(optionsPanel, "Use movement keys", SetLifeKeys);
        lifeSound = Choose(optionsPanel, "Local sounds · captions always on", ["Muted", "Quiet", "Full"], _ => districtAudio.Stop());
        residentPlay.AddChild(districtAudio);
        ActionButton(optionsPanel, "Toggle walking animation", () =>
        {
            streets.ReducedMotion = !streets.ReducedMotion;
            motion.Select(streets.ReducedMotion ? 1 : 0);
            lifeRate.Text = streets.ReducedMotion ? "Reduced motion" : "Smooth walking";
        });
        Text(optionsPanel, "No camera motion. Change type, contrast and density in Options before entering.");
        ActionButton(optionsPanel, "Start or stop recording", streets.ToggleRecording);
        lifeRate = Text(optionsPanel);
        ActionButton(controls, "Retain life and leave", LeaveDistrict);
        ClearLives();
    }

    private void SetLifeKeys()
    {
        var values = lifeKeys.Text.ToUpperInvariant();
        if (values.Length != 4 || values.Distinct().Count() != 4 || values.Any(c => c < 'A' || c > 'Z'))
        { lifeRate.Text = "Choose four different letters."; return; }
        streets.StopWalking();
        streets.Keys = values.Select(c => (Key)c).ToArray();
        streets.AccessibilityName = $"District. Move north, east, south, west with {string.Join(", ", streets.Keys)}. Escape stops walking.";
        lifeRate.Text = "Movement keys updated.";
        ShowLife(); streets.GrabFocus();
    }

    private void ClearLives()
    {
        if (districtEntry == null) return;
        streets.StopRecording(); streets.ResetWalk(); districtAudio.Stop();
        if (district != null) SetResidentMode(false);
        district = null; lifeQuote = null;
        lifeArchive.Clear(); lifeSaved.Clear();
        residentSetup.Visible = residentPlay.Visible = false;
        districtEntry.Visible = true;
        lifeAccount.Text = lifeRate.Text = "";
    }

    private void StartDistrict(LifeReplay? saved)
    {
        if (worldOnly) return;
        districtSetup = saved?.Settings ?? new((HouseholdRole)lifeRole.Selected, (LifeAge)lifeAge.Selected,
            (LifeTrade)lifeTrade.Selected, lifeDifficulty.Selected == 1, lifeLayout.Selected,
            lifePalette.Selected == 1, (LifeSeason)lifeSeason.Selected, lifeDeadline.Selected == 1);
        if (ValleyLand is not Survey s) return;
        if (acceptedNature == null && activeBranch == null)
        {
            int start = chosenOrigin ?? SuggestedOrigin(s);
            if (!OpenOrigin(s, start)) { ShowOrigin(); return; }
            chosenOrigin = start;
        }
        district = saved == null ? new(CurrentLife, districtSetup) : DistrictRun.Resume(saved);
        int i = acceptedNature?.Plan.Cell ?? chosenOrigin ?? SuggestedOrigin(s);
        localScene = i >= 0 ? new(unchecked((int)s.Seed * 397 ^ i), s.Data.Timber[i], s.Data.Biome[i]) : default;
        UpdateHistoryLine();
        lifeWeight.Text = "0"; lifeStop.Text = lifeAccount.Text = lifeRate.Text = "";
        conversing = nearby.Visible = advancedLife.Visible = false;
        districtEntry.Visible = residentSetup.Visible = false;
        SetResidentMode(true);
        residentPlay.Visible = true;
        ShowLife(); streets.GrabFocus();
    }

    private void LeaveDistrict()
    {
        if (district == null) return;
        streets.StopRecording(); streets.ResetWalk(); districtAudio.Stop();
        lifeArchive.Add(district.Replay());
        lifeSaved.AddItem($"Life {lifeArchive.Count} · {DistrictRules.Date(district.View.Minute)} · {district.View.Ending}");
        lifeSaved.Select(lifeArchive.Count - 1);
        district = null; lifeQuote = null;
        residentPlay.Visible = false;
        SetResidentMode(false);
        districtEntry.Visible = residentSetup.Visible = true;
        ShowOrigin();
        districtEntry.GrabFocus();
    }

    private void MoveInDistrict(DistrictAction direction)
    {
        if (district == null) return;
        var q = district.Quote(new(direction));
        if (!district.Commit(q)) { lifeHere.Text = q.Effect; return; }
        conversing = false;
        PlayLocalCue();
        ShowLife();
    }

    private void ReviewLife()
    {
        lifeQuote = null;
        lifeCommit.Disabled = true;
        if (district == null || lifeAction.Selected < 0) { lifePreview.Text = "Run closed. Read the journal or leave."; return; }
        var action = (DistrictAction)lifeAction.GetItemId(lifeAction.Selected);
        int kg = 0, stop = 0;
        bool interrupt = action is DistrictAction.WaitDay or DistrictAction.WaitHour or DistrictAction.Travel &&
            !string.IsNullOrWhiteSpace(lifeStop.Text);
        if (action == DistrictAction.Travel && !int.TryParse(lifeWeight.Text, out kg) || interrupt && !int.TryParse(lifeStop.Text, out stop))
        { lifePreview.Text = "Enter whole kilograms and minutes."; return; }
        var q = district.Quote(new(action, kg, interrupt ? stop : null));
        lifeQuote = q;
        lifeCommit.Disabled = !q.Allowed;
        lifePreview.Text = q.Allowed ? $"{q.Effect} · {q.Minutes} min · {-q.Coins:+0;-0;0} coin" : q.Effect;
    }

    private void DoLife()
    {
        if (district == null || lifeQuote == null || !district.Commit(lifeQuote)) return;
        streets.StopWalking();
        conversing = false;
        lifeQuote = null; streets.CountInteraction(); PlayLocalCue(); ShowLife();
        if (lifeAction.ItemCount > 0) lifeAction.GrabFocus(); else streets.GrabFocus();
    }

    private void ShowLife()
    {
        if (district == null) return;
        var v = district.View;
        var a = v.Actor;
        streets.ShowDistrict(v, districtSetup, contrast, localScene);
        lifeStatus.Text = (district.StartDay > 0 ? $"Branch day {district.StartDay} at opening · " : "") +
            $"{DistrictRules.Date(v.Minute)} · {districtSetup.Season} · {v.Place} {v.Position.X},{v.Position.Y} · {v.Ending}";
        var scene = district.Scene;
        RefreshInteraction(v, scene);
        lifeHere.Text = $"Sound · {v.Caption}";
        int minutes = DistrictRules.TravelMinutes(200, v.HasItem ? 2 : 0, a.Strength, districtSetup.Difficult);
        lifeLegend.Text = v.Inside ? "Walk on the open floor. Click objects to inspect them or a person to talk. Leave through the door · 5 min." :
            $"Click to walk · Right-click to look · Click a speech bubble to talk · Esc to stop · Hold {string.Join(" ", streets.Keys)} clockwise from north · {minutes} min per 200 m\n" +
            $"Arrow · you    Home {district.Plan.Home.X},{district.Plan.Home.Y}    Shop {district.Plan.Shop.X},{district.Plan.Shop.Y}    Planks · bridge at 6,{district.Plan.Landing.Y}" +
            (v.KnowsSite ? $"    Stone arch · sanctuary {district.Plan.Chamber.X},{district.Plan.Chamber.Y}" : "");
        lifeHint.Text = $"{v.Trade} · {v.Coins} coins · {v.Inventory}";
        lifeJournal.Text = $"Strength {a.Strength} · dexterity {a.Dexterity} · endurance {a.Endurance} · reasoning {a.Reasoning} · social {a.Social} · affinity {a.Affinity}\n" +
            $"Skill {a.Skill} · standing {a.Standing} · trust {a.Trust} · duty {a.Duty} · fatigue {a.Fatigue}\n{v.Lead}\n" +
            string.Join("\n", scene.Notes) + "\n" +
            string.Join("\n", v.Journal.Select(c => $"{DistrictRules.Date(c.Learned)} · {c.Source} · {c.EvidenceDate}\n{c.Text}"));
        lifeAction.Clear();
        foreach (var action in v.Actions.Where(a => a > DistrictAction.West && a <= DistrictAction.Rest))
            lifeAction.AddItem(action switch { DistrictAction.DelegateShipment => "Delegate shipment", DistrictAction.WaitDay => "Wait a day",
                DistrictAction.WaitHour => "Wait an hour", DistrictAction.ChangeWork => "Change work", _ => action.ToString() }, (int)action);
        ReviewLife();
    }

    private void PlayLocalCue()
    {
        if (district == null || lifeSound.Selected == 0) return;
        string sound = district.View.Caption;
        if (sound.Contains("quiet", StringComparison.OrdinalIgnoreCase)) { districtAudio.Stop(); return; }
        bool water = sound.Contains("water") || sound.Contains("wind");
        var data = new byte[4000];
        var noise = new Random(11);
        for (int i = 0; i < data.Length / 2; i++)
        {
            double wave = water ? noise.NextDouble() - .5 : Math.Sin(i * (sound.Contains("hammer") ? .22 : .058));
            short sample = (short)(wave * 9500 * Math.Exp(-i / (water ? 900d : 350d)));
            data[2 * i] = (byte)sample; data[2 * i + 1] = (byte)(sample >> 8);
        }
        districtAudio.Stream = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = 11025, Data = data };
        districtAudio.VolumeDb = lifeSound.Selected == 1 ? -16 : -5;
        districtAudio.Play();
    }

    private void CheckLives()
    {
        StartDistrict(null);
        try
        {
            Require(district!.View.Journal.Length == 0 && district.View.Minute == 0 && residentPlay.Visible, "Unclean dawn.");
            MoveInDistrict(DistrictAction.East);
            Require(district.View.Steps == 1 && lifeHere.Text.Contains("Footsteps"), "Movement or captions failed.");
            LeaveDistrict();
            StartDistrict(null);
            Require(district!.View.Steps == 0 && district.View.Minute == 0, "Restart leaked a prior branch.");
        }
        finally { ClearLives(); SetResidentMode(false); }
    }
}
