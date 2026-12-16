using System;
using System.Linq;
using System.Text.Json;
using Godot;
using Strata.Contracts;
using Strata.Simulation;

public partial class SurveyView
{
    private readonly VBoxContainer historyHome = new(), lifeHome = new(), historyContent = new();
    private readonly VBoxContainer[] historyPages = Enumerable.Range(0, 7).Select(_ => new VBoxContainer()).ToArray();
    private Control workshopBar = null!;
    private Label historyLine = null!;
    private bool residentActive;
    private Survey? historyLand;
    private NaturalCheckpoint? acceptedNature;
    private WorldInput? adoptedWorld;
    private FounderState? acceptedFounders;
    private MarketState? acceptedMarket;
    private CraftState? acceptedCraft;
    private LifeInput? activeBranch;

    private WorldInput CurrentWorld
    {
        get
        {
            if (adoptedWorld != null) return adoptedWorld;
            var source = ValleyLand ?? throw new InvalidOperationException("Open land in World builder first.");
            int i = chosenOrigin ?? Array.FindIndex(source.Data.Timber, n => n > 60);
            if (i < 0) i = selected;
            var defaultRun = new NaturalRun(NaturalRun.From(source, i, new(source.Seed)));
            defaultRun.Advance(50 * 360, 16);
            acceptedNature = defaultRun.Capture();
            return adoptedWorld = defaultRun.Arrival;
        }
    }
    private FounderState CurrentFounders => acceptedFounders ??= Founders.Begin(CurrentWorld);
    private CommunityInput CurrentCommunity
    {
        get
        {
            var f = CurrentFounders;
            return new(f.World.LandId, f.World.Seed, f.Residents, f.Food, f.Potters, f.World.Water, f.World.Soil, f.Origin);
        }
    }
    private MarketState CurrentMarket => acceptedMarket ??= Settlements.Begin(CurrentCommunity);
    private CraftInput CurrentCraft
    {
        get
        {
            var m = CurrentMarket; var c = m.Input;
            return new(c.LandId, c.Seed, c.Residents, c.Potters, m.Surplus, m.Workers, m.Clay, m.Fuel, m.Keeper);
        }
    }
    private PresentInput CurrentPresent
    {
        get
        {
            var craft = acceptedCraft ??= Teaching.Begin(CurrentCraft);
            return new(CurrentWorld.LandId, CurrentWorld.Seed, acceptedNature!.State.Day,
                CurrentFounders.HumanYear, craft.Resources.Residents, craft.Maker, craft.Relic, craft.Magic,
                CurrentMarket.Save(), CurrentWorld.Water, CurrentFounders.Origin,
                JsonSerializer.Serialize(craft), JsonSerializer.Serialize(CurrentFounders), JsonSerializer.Serialize(acceptedNature));
        }
    }
    private LifeInput CurrentLife
    {
        get
        {
            if (activeBranch != null) return activeBranch;
            return Branches.Life(Branches.Start(Branches.Freeze(CurrentPresent), "Clean dawn"));
        }
    }

    private void BuildHistory(VBoxContainer body, Control bar)
    {
        workshopBar = bar;
        Add(body, lifeHome); lifeHome.Visible = false;
        Add(body, historyHome); historyHome.Visible = false;
        ActionButton(historyHome, "History and scenarios", () => historyContent.Visible = !historyContent.Visible);
        Add(historyHome, historyContent); historyContent.Visible = false;
        Text(historyContent, "World builder   /   Chronology", true);
        Text(historyContent, "Use a kept draft or its parent. Each adopted result replaces the later in-memory trials. Save work before switching terrain. Without an adopted trial the next chapter uses 50 natural years and the Two banks opening.");
        historyLine = Text(historyContent);
        historyLine.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        var nav = Add(historyContent, new HFlowContainer());
        string[] names = ["Nature", "Founders", "Settlements", "Teaching", "Branches", "Reuse", "Experiments"];
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            ActionButton(nav, names[i], () => ShowHistoryPage(index));
            Add(historyContent, historyPages[i]); historyPages[i].Visible = i == 0;
        }
        BuildNature(historyPages[0]); BuildFounders(historyPages[1]);
        BuildSettlements(historyPages[2]); BuildTeaching(historyPages[3]);
        BuildBranches(historyPages[4]); BuildExperiments(historyPages[6]);
        BuildReuse(historyPages[5]);
        BuildDetail(historyPages[6]);
        BuildLives(lifeHome);
    }

    private void ShowHistoryPage(int index)
    {
        for (int i = 0; i < historyPages.Length; i++) historyPages[i].Visible = i == index;
    }

    private void SetResidentMode(bool active)
    {
        residentActive = active;
        workshopBar.Visible = shell.Visible = status.Visible = errors.Visible = !active;
        if (active) options.Visible = false;
        historyHome.Visible = !active && historyLand != null;
    }

    private void SyncHistory()
    {
        if (trial != null)
        {
            if (nature is { Playing: true }) { nature.Pause(); sinceSave.Stop(); }
            historyHome.Visible = lifeHome.Visible = false;
            return;
        }
        var source = ValleyLand;
        if (!ReferenceEquals(source, historyLand))
        {
            var game = currentGame;
            ClearHistory();
            currentGame = game;
        }
        historyLand = source; historyHome.Visible = source != null;
        lifeHome.Visible = !worldOnly && source != null && currentGame == GameKind.Resident;
        if (source != null) UpdateHistoryLine();
    }

    private void ClearHistory()
    {
        historyLand = null;
        chosenOrigin = null;
        originMap.ClearTerrain();
        ClearNature(); ForgetAfter(0);
        ClearReuse();
        historyLine.Text = "";
        historyHome.Visible = lifeHome.Visible = historyContent.Visible = false;
        ShowHistoryPage(0);
    }

    private void ForgetAfter(int stage)
    {
        if (stage < 1) { acceptedNature = null; adoptedWorld = null; }
        if (stage < 2) { acceptedFounders = null; ClearFounders(); }
        if (stage < 3) { acceptedMarket = null; ClearSettlements(); }
        if (stage < 4) { acceptedCraft = null; ClearTeaching(); }
        if (stage < 5) { activeBranch = null; ClearBranches(); }
        if (stage < 3) ClearExperiments();
        ClearDetail();
        ResetKitReview();
        ClearLives();
    }

    private void UpdateHistoryLine()
    {
        ShowOrigin();
        historyLine.Text = (historyLand == null ? "" : $"Source · {historyLand.Id}") +
            (acceptedNature == null ? "" : $"\nNatural day {acceptedNature.State.Day} · cell {acceptedNature.Plan.Cell}") +
            (acceptedFounders == null ? "" : $" · human year {acceptedFounders.HumanYear} · {acceptedFounders.Residents} residents") +
            (acceptedMarket == null ? "" : $"\nFreight day {acceptedMarket.Freight.Day} · {acceptedMarket.Surplus} spare portions") +
            (acceptedCraft == null ? "" : $" · {acceptedCraft.Sales.Length} recorded sales") +
            (activeBranch == null ? "" : $" · {activeBranch.Branch}");
    }

    private void AdoptNature(NaturalRun run)
    {
        if (run.Plan.LandId != ValleyLand?.Id) return;
        ForgetAfter(1); acceptedNature = run.Capture(); adoptedWorld = run.Arrival; UpdateHistoryLine();
    }
    private void AcceptFounders(FounderState state)
    {
        if (!state.Accepted || state.World != CurrentWorld) return;
        ForgetAfter(2); acceptedFounders = state; UpdateHistoryLine();
    }
    private void AcceptMarket(MarketState state)
    {
        if (state.Input != CurrentCommunity) return;
        ForgetAfter(3); acceptedMarket = state; UpdateHistoryLine();
    }
    private void AcceptCraft(CraftState state)
    {
        if (state.Input != CurrentCraft) return;
        if (currentGame == GameKind.Settlement && state.Magic) { historyLine.Text = "This settlement runs with magic off."; return; }
        ForgetAfter(4); acceptedCraft = state; UpdateHistoryLine();
    }
    private void AcceptBranch(LifeInput input)
    {
        if (input.LandId != ValleyLand?.Id) return;
        activeBranch = input; UpdateHistoryLine();
    }
}
