using System;
using System.Globalization;
using System.Linq;
using Godot;
using Strata.Contracts;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private static readonly string[] BoatMonths = CultureInfo.InvariantCulture.DateTimeFormat.MonthNames[..12];
    private readonly VBoxContainer boatPanel = new(), boatControls = new(), boatReadings = new();
    private BoatRoute? boatRoute;
    private sealed record BoatSession(BoatRoute Route, string Path, int Reach, int Month, bool Open, bool Expanded,
        string Season, string Draft, string Clearance, string Limit, int Supply, (int Reach, int Month, BoatReading Value)? Previous);
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Survey, BoatSession> savedRoutes = new();
    private Survey? boatSource;
    private BoatIssue? boatProblem;
    private LineEdit boatStart = null!, boatCount = null!, boatDraft = null!, boatClearance = null!,
        boatLimit = null!, boatSeason = null!, boatDepth = null!, boatSpeed = null!;
    private OptionButton boatSupply = null!, boatReach = null!, boatMonth = null!, boatBarrier = null!;
    private Label boatPath = null!, boatReport = null!, boatEdge = null!;
    private Button boatRepair = null!;
    private (int Reach, int Month, BoatReading Value)? previousReading;

    private void BuildBoat(VBoxContainer parent)
    {
        ActionButton(parent, "Boat route", () =>
        {
            boatPanel.Visible = !boatPanel.Visible;
            if (boatPanel.Visible && (boatRoute == null || !ReferenceEquals(boatSource, ValleyLand))) TraceBoat(true);
        });
        Add(parent, boatPanel);
        boatPanel.Visible = false;
        Text(boatPanel, "Seasonal passage · downstream", true);
        Text(boatPanel, "The example uses prescribed observations. Custom routes start with unknown conditions. Changing routes replaces these session-only readings.");
        boatStart = Input(boatPanel, "Upstream cell", "");
        boatCount = Input(boatPanel, "Number of reaches", "3");
        var trace = Add(boatPanel, new HFlowContainer());
        ActionButton(trace, "Example route", () => TraceBoat(true));
        ActionButton(trace, "From selection", () => { boatStart.Text = selected.ToString(Inv); TraceBoat(false); });
        ActionButton(trace, "Trace by cell", () => TraceBoat(false));
        boatPath = Text(boatPanel);
        Add(boatPanel, boatControls);
        boatControls.Visible = false;
        boatSeason = Input(boatControls, "Months in order · 1 to 12, comma-separated", "1,2,3");
        var seasons = Add(boatControls, new HFlowContainer());
        ActionButton(seasons, "Jan–Mar", () => { boatSeason.Text = "1,2,3"; AssessBoat(); });
        ActionButton(seasons, "All year", () => { boatSeason.Text = string.Join(",", Enumerable.Range(1, 12)); AssessBoat(); });
        boatSupply = Choose(boatControls, "Travel inputs", ["Vessel and crew", "No vessel", "No crew", "Neither"], _ => AssessBoat());
        var tune = new VBoxContainer { Visible = false };
        ActionButton(boatControls, "Vessel limits", () => tune.Visible = !tune.Visible);
        Add(boatControls, tune);
        boatDraft = Input(tune, "Loaded draft · m", "0.50");
        boatClearance = Input(tune, "Clearance · m", "0.20");
        boatLimit = Input(tune, "Maximum current · m/s", "1.20");
        foreach (var fieldInput in new[] { boatSeason, boatDraft, boatClearance, boatLimit })
        {
            fieldInput.TextChanged += _ => BoatNotice("Trip inputs changed. Check passage to refresh the result.");
            fieldInput.TextSubmitted += _ => AssessBoat();
        }
        ActionButton(boatControls, "Check passage", AssessBoat);
        boatReport = Text(boatControls);
        boatReport.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        boatRepair = ActionButton(boatControls, "Show first issue", () =>
        {
            if (boatProblem is not { } problem) return;
            boatReach.Select(problem.Reach - 1);
            boatMonth.Select(problem.Month - 1);
            boatReadings.Visible = true;
            ReadBoat();
            boatReach.GrabFocus();
        });
        ActionButton(boatControls, "Observations", () => boatReadings.Visible = !boatReadings.Visible);
        Add(boatControls, boatReadings);
        boatReach = Choose(boatReadings, "River reach", [], _ => ReadBoat());
        boatMonth = Choose(boatReadings, "Observation month", BoatMonths, _ => ReadBoat());
        boatEdge = Text(boatReadings);
        ActionButton(boatReadings, "Inspect reach", () =>
        {
            if (CurrentBoat() is { } route) Visit(route.Reaches[boatReach.Selected].From);
        });
        Text(boatReadings, "Leave missing readings blank. Apply a row before changing reach or month.");
        boatDepth = Input(boatReadings, "Minimum depth · m", "");
        boatSpeed = Input(boatReadings, "Current speed · m/s", "");
        boatBarrier = Choose(boatReadings, "Obstruction", ["Unknown", "Clear", "Blocked"], _ => { });
        var editRow = Add(boatReadings, new HFlowContainer());
        ActionButton(editRow, "Apply row", WriteBoat);
        ActionButton(editRow, "Undo row", () =>
        {
            if (CurrentBoat() is not { } route) return;
            if (previousReading is not { } old) { BoatNotice("No observation edit to undo. Check passage to review the current route."); return; }
            route.Set(old.Reach, old.Month, old.Value);
            boatReach.Select(old.Reach - 1);
            boatMonth.Select(old.Month - 1);
            previousReading = null;
            ReadBoat();
            AssessBoat();
        });
    }

    private void ClearBoat()
    {
        boatPanel.Visible = boatControls.Visible = boatReadings.Visible = false;
        boatSource = null;
        boatRoute = null;
        previousReading = null;
        if (boatStart == null) return;
        boatStart.Text = boatDepth.Text = boatSpeed.Text = boatPath.Text = boatEdge.Text = "";
        boatCount.Text = "3";
        boatReach.Clear();
        boatMonth.Select(0);
        boatBarrier.Select(0);
        boatSupply.Select(0);
        boatSeason.Text = "1,2,3";
        boatDraft.Text = "0.50";
        boatClearance.Text = "0.20";
        boatLimit.Text = "1.20";
        BoatNotice("");
    }

    private void BoatNotice(string message, BoatIssue? issue = null)
    {
        boatProblem = issue;
        boatRepair.Visible = issue != null;
        boatReport.Text = message;
    }

    private BoatRoute? CurrentBoat()
    {
        if (boatRoute != null && ReferenceEquals(boatSource, ValleyLand)) return boatRoute;
        ClearBoat();
        return null;
    }

    private void SwitchBoatSource()
    {
        if (ReferenceEquals(boatSource, ValleyLand)) return;
        if (boatSource != null && boatRoute != null)
            savedRoutes.AddOrUpdate(boatSource, new(boatRoute, boatPath.Text, boatReach.Selected, boatMonth.Selected,
                boatPanel.Visible, boatReadings.Visible, boatSeason.Text, boatDraft.Text, boatClearance.Text,
                boatLimit.Text, boatSupply.Selected, previousReading));
        ClearBoat();
        if (ValleyLand is not {} source || !savedRoutes.TryGetValue(source, out var saved)) return;
        savedRoutes.Remove(source);
        boatSeason.Text = saved.Season;
        boatDraft.Text = saved.Draft;
        boatClearance.Text = saved.Clearance;
        boatLimit.Text = saved.Limit;
        boatSupply.Select(saved.Supply);
        boatPanel.Visible = saved.Open;
        previousReading = saved.Previous;
        DisplayBoat(source, saved.Route, saved.Path, saved.Expanded, saved.Reach, saved.Month);
    }

    private void DisplayBoat(Survey source, BoatRoute route, string description, bool expanded, int reach = 0, int month = 0)
    {
        boatSource = source;
        boatRoute = route;
        boatStart.Text = route.Reaches[0].From.ToString(Inv);
        boatCount.Text = route.Reaches.Count.ToString(Inv);
        boatPath.Text = description;
        boatReach.Clear();
        for (int i = 0; i < route.Reaches.Count; i++) boatReach.AddItem($"Reach {i + 1}");
        boatReach.Select(reach);
        boatMonth.Select(month);
        boatControls.Visible = true;
        boatReadings.Visible = expanded;
        ReadBoat();
        AssessBoat();
    }

    private void TraceBoat(bool example)
    {
        if (ValleyLand is not { } source) { ClearBoat(); return; }
        try
        {
            if (!example && (!int.TryParse(boatStart.Text, NumberStyles.None, Inv, out _) ||
                             !int.TryParse(boatCount.Text, NumberStyles.None, Inv, out _)))
                throw new ArgumentException("Enter a whole cell number and a positive reach count.");
            var route = example ? BoatRoute.Example(source) :
                BoatRoute.Trace(source, int.Parse(boatStart.Text, Inv), int.Parse(boatCount.Text, Inv));
            previousReading = null;
            DisplayBoat(source, route, $"{route.SurveyId}\n{(example ? "Prescribed trial" : "Custom route")} · {route.Reaches[0].From} → {route.Reaches[^1].To} · {route.Reaches.Count} reaches", !example);
        }
        catch (Exception ex) when (ex is ArgumentException or System.IO.InvalidDataException)
        {
            if (boatRoute == null) boatPath.Text = ex.Message;
            else BoatNotice(ex.Message + " Kept the previous route and readings. Correct the input and trace again.");
        }
    }

    private static string BoatNumber(decimal? number) => number?.ToString("0.00##########################", Inv) ?? "";
    private static decimal? BoatValue(LineEdit fieldInput)
    {
        if (string.IsNullOrWhiteSpace(fieldInput.Text)) return null;
        if (!decimal.TryParse(fieldInput.Text.Trim(), NumberStyles.AllowDecimalPoint, Inv, out var value))
            throw new ArgumentException($"Enter a non-negative decimal for {fieldInput.AccessibilityName}.");
        return value;
    }
    private void ReadBoat()
    {
        if (CurrentBoat() is not { } route) return;
        var edge = route.Reaches[boatReach.Selected];
        var row = route.Get(boatReach.Selected + 1, boatMonth.Selected + 1);
        boatEdge.Text = $"Downstream · cell {edge.From} → {edge.To}";
        boatDepth.Text = BoatNumber(row.DepthM);
        boatSpeed.Text = BoatNumber(row.CurrentMps);
        boatBarrier.Select(row.Obstructed switch { true => 2, false => 1, _ => 0 });
    }

    private void WriteBoat()
    {
        if (CurrentBoat() is not { } route) return;
        try
        {
            int r = boatReach.Selected + 1, m = boatMonth.Selected + 1;
            var old = route.Get(r, m);
            route.Set(r, m, new(BoatValue(boatDepth), BoatValue(boatSpeed), boatBarrier.Selected switch { 1 => false, 2 => true, _ => null }));
            previousReading = (r, m, old);
            AssessBoat();
        }
        catch (ArgumentException ex) { BoatNotice(ex.Message); }
    }
    private void AssessBoat()
    {
        if (CurrentBoat() is not { } route) return;
        try
        {
            decimal Required(LineEdit input) => BoatValue(input) ?? throw new ArgumentException($"Enter {input.AccessibilityName}.");
            var inputs = new BoatInputs(Required(boatDraft), Required(boatClearance), Required(boatLimit),
                boatSupply.Selected is 0 or 2, boatSupply.Selected is 0 or 1);
            int[] months = boatSeason.Text.Split(',').Select(token =>
                int.TryParse(token.Trim(), NumberStyles.None, Inv, out var month) ? month : 0).ToArray();
            var result = route.Assess(inputs, months);
            string Explain(BoatIssue issue)
            {
                var row = issue.Reading;
                var reason = issue.Problem switch
                {
                    BoatProblem.Depth => $"Depth {BoatNumber(row.DepthM)} m below {BoatNumber(inputs.RequiredM)} m. Reduce draft or wait.",
                    BoatProblem.Current => $"Current {BoatNumber(row.CurrentMps)} m/s exceeds {BoatNumber(inputs.MaxCurrentMps)} m/s. Wait for slower water.",
                    BoatProblem.Obstruction => "Obstructed channel. Use another route or month.",
                    _ => "Incomplete observation. Supply depth, current and obstruction status."
                };
                return $"{BoatMonths[issue.Month - 1]} · reach {issue.Reach} · {reason}";
            }
            var report = $"{result.Physical} · {result.Checked} reach-month checks · minimum {BoatNumber(inputs.RequiredM)} m · limit {BoatNumber(inputs.MaxCurrentMps)} m/s";
            if (result.FirstBlock != null) report += "\n" + Explain(result.FirstBlock);
            if (result.FirstGap != null) report += "\n" + Explain(result.FirstGap);
            report += result.CanTravel ? "\nTravel available for these inputs." : "\nTravel unavailable.";
            if (!inputs.HasVessel) report += " Assign a vessel.";
            if (!inputs.HasCrew) report += " Assign a crew.";
            BoatNotice(report, result.FirstBlock ?? result.FirstGap);
        }
        catch (ArgumentException ex) { BoatNotice(ex.Message); }
    }

    private void CheckBoat()
    {
        ClearBoat();
        boatPanel.Visible = true;
        TraceBoat(true);
        Require(boatReport.Text.Contains("Travel available"), "Prescribed January–March passage failed.");
        boatSeason.Text = string.Join(",", Enumerable.Range(1, 12));
        AssessBoat();
        Require(boatProblem is { Month: 4, Reach: 2, Problem: BoatProblem.Depth } &&
            boatReport.Text.Contains("0.69 m"), "Annual passage missed the April shoal.");
        boatRepair.EmitSignal(Button.SignalName.Pressed);
        Require(boatReach.Selected == 1 && boatMonth.Selected == 3 && boatDepth.Text == "0.69", "Wrong repair row.");
        boatDepth.Text = "0.70";
        WriteBoat();
        Require(boatReport.Text.Contains("Travel available"), "Edited clearance failed at equality.");
        boatSupply.Select(2);
        AssessBoat();
        Require(boatReport.Text.Contains("Suitable") && boatReport.Text.Contains("Assign a crew"), "Crew check missing.");
        boatDepth.Text = "";
        WriteBoat();
        Require(boatProblem?.Problem == BoatProblem.MissingObservation, "Unknown reading became clearance.");
        ClearBoat();
        Require(boatReport.Text.Length == 0 && boatRoute == null && boatReach.ItemCount == 0, "Boat data survived reset.");
    }
}
