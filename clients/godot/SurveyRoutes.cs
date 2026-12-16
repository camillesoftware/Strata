using Godot;
using Strata.Contracts;
using Strata.Simulation;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public partial class SurveyView
{
    private readonly VBoxContainer routePanel = new(), directions = new(), planetDetail = new();
    private readonly List<(int From, int To)> pairs = [];
    private OptionButton routes = null!;
    private LineEdit fromCell = null!, toCell = null!;
    private Label passage = null!, sampleList = null!, directionText = null!, confidence = null!;
    private Button obstructionButton = null!, previousStep = null!, nextStep = null!;
    private WalkResult? result;
    private int stepIndex;

    private void BuildRoutes()
    {
        confidence = Text(atlas, "Load a survey to check travel.", true);
        Add(atlas, routePanel);
        routePanel.Visible = false;
        routes = Choose(routePanel, "Walking route · 1 km grid", [], PickRoute);
        var endpoints = Add(routePanel, new HBoxContainer());
        LineEdit Endpoint(string label)
        {
            var pane = Add(endpoints, new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            var input = Input(pane, label, "");
            input.TextChanged += _ => RouteChanged();
            input.TextSubmitted += _ => CheckWalk();
            ActionButton(pane, "Use selection", () => { input.Text = selected.ToString(Inv); RouteChanged(); }).AccessibilityName = "Set " + label + " to selection";
            return input;
        }
        fromCell = Endpoint("A · start"); toCell = Endpoint("B · destination");
        var actions = Add(routePanel, new HFlowContainer());
        ActionButton(actions, "Check route", CheckWalk);
        ActionButton(actions, "Inspect A", () => VisitEndpoint(fromCell));
        ActionButton(actions, "Inspect B", () => VisitEndpoint(toCell));
        passage = Text(routePanel);
        passage.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        obstructionButton = ActionButton(routePanel, "Inspect barrier", () => { if (result?.Barrier is int k) Visit(k); });
        Add(routePanel, directions);
        directionText = Text(directions);
        var steps = Add(directions, new HFlowContainer());
        previousStep = ActionButton(steps, "Previous step", () => VisitStep(stepIndex - 1));
        nextStep = ActionButton(steps, "Next step", () => VisitStep(stepIndex + 1));
        ActionButton(routePanel, "Planet samples", () => planetDetail.Visible = !planetDetail.Visible);
        Add(routePanel, planetDetail);
        sampleList = Text(planetDetail);
        planetDetail.Visible = false;
        BuildAreas();
    }

    private void ClearEvidence()
    {
        routePanel.Visible = obstructionButton.Visible = directions.Visible = planetDetail.Visible = false;
        routes.Clear(); pairs.Clear();
        fromCell.Text = toCell.Text = passage.Text = sampleList.Text = directionText.Text = confidence.Text = "";
        result = null;
        map.ShowRoute(null, null, null);
        ClearArea();
        ClearValley();
        ClearHistory();
    }

    private static string DescribeSamples(PlanetFootprint footprint)
    {
        string cells = string.Join("\n", footprint.Cells.Select(c =>
            FormattableString.Invariant($"#{c.Id} · column {c.Column}, row {c.Row} · {c.Center.Lat:0.###}°, {c.Center.Lon:0.###}° · {c.Height} m")));
        string link = footprint.SharedEdge ? "Dry cells share an edge" : "No shared dry edge";
        return $"{footprint.Width} px · {link}\n{cells}";
    }

    private void LoadEvidence(Survey s)
    {
        routePanel.Visible = true;
        var (coarse, fine) = Crossing.Samples(s);
        confidence.Text = "Global passage uncertain · Planet samples cannot confirm a walk.";
        sampleList.Text = "At the survey centre · zero-based columns and rows. Global passage uncertain.\n" +
            DescribeSamples(coarse) + "\n" + DescribeSamples(fine);
        void AddPair(string label, int from, int to)
        {
            pairs.Add((from, to));
            routes.AddItem($"{label} · {from} → {to}");
        }
        if (s.Id == "1/5062/-8/-126.75") AddPair("Strait", 29000, 51000);
        if (s.Id == "1/5062/-16.33250803/-139.69979153")
        {
            AddPair("Rift step", 6021, 6421);
            AddPair("River edge", 14537, 14538);
        }
        foreach (var route in s.Routes.OrderByDescending(r => r.From == "cell-11220" && r.To == "cell-6474"))
            AddPair("Corridor", route.Path[0], route.Path[^1]);
        routes.AddItem("Custom endpoints");
        routes.Select(0);
        fromCell.Text = toCell.Text = selected.ToString(Inv);
        PickRoute(0);
        SetArea(0);
    }
    private void PickRoute(int index)
    {
        if ((uint)index < pairs.Count)
        {
            var (a, b) = pairs[index];
            fromCell.Text = a.ToString(Inv); toCell.Text = b.ToString(Inv);
        }
        RouteChanged(false);
    }
    private bool ReadCell(LineEdit input, out int i) =>
        int.TryParse(input.Text, NumberStyles.None, Inv, out i) && survey != null && i < survey.Data.Length;
    private void Visit(int i)
    {
        Inspect(i, false);
        map.GrabFocus();
    }
    private void VisitEndpoint(LineEdit input)
    {
        if (ReadCell(input, out int i)) Visit(i);
        else Error("Enter an in-range cell from this survey.");
    }
    private void RouteChanged(bool custom = true)
    {
        if (survey == null) return;
        if (custom) routes.Select(pairs.Count);
        result = null;
        obstructionButton.Visible = directions.Visible = false;
        directionText.Text = "";
        if (!ReadCell(fromCell, out int a) || !ReadCell(toCell, out int b))
        {
            passage.Text = $"Choose cells 0 to {survey.Data.Length - 1}.";
            map.ShowRoute(null, null, null);
            return;
        }
        passage.Text = "Local passage uncertain · The dashed line only connects A and B. Check the selected bounds before relying on it.";
        map.ShowRoute(a, b, null);
    }
    private void CheckWalk()
    {
        var s = survey;
        if (s == null || !ReadCell(fromCell, out int a) || !ReadCell(toCell, out int b)) { RouteChanged(false); return; }
        result = Crossing.Walk(s, a, b, map.Area);
        map.ShowRoute(a, b, result);
        string direct = "";
        if (a != b && Math.Abs(a % s.Width - b % s.Width) <= 1 && Math.Abs(a / s.Width - b / s.Width) <= 1)
        {
            int step = Territory.Step(s.Data, a, b);
            direct = step == 0 ? "Direct terrain edge blocked. " : $"Direct terrain edge · {step} min. ";
        }
        obstructionButton.Visible = result.Barrier.HasValue;
        directions.Visible = result.State == Passage.Passable;
        if (directions.Visible)
        {
            passage.Text = direct + $"Passable on foot · {result.Path.Length - 1} steps · {result.Minutes:N0} minutes. Solid line shows verified local ground.";
            VisitStep(0, false);
            return;
        }
        string reason = result.State == Passage.Inaccessible ? "Inaccessible endpoint." :
            $"No walking route within these bounds. Searched all {result.Reached:N0} reachable cells.";
        if (result.Barrier is int k)
        {
            string cause = map.Area != null && !map.Area.Contains(k) ? "Outside selected bounds" :
                $"{s.Legend.Water[s.Data.Water[k]]} · {s.Data.Height[k]} m · {BlockReason(s.Data, k)}";
            reason += $"\nCell {k} · {cause}.";
        }
        passage.Text = direct + reason + " Travel beyond the survey remains unknown.";
    }
    private static string BlockReason(Grid d, int k) => d.Water[k] switch
    {
        1 or 2 => "open water",
        4 when d.Flow[k] > 850000 => $"river flow {d.Flow[k]:N0} exceeds 850,000 thousand m³/year",
        _ => "slope exceeds the walking limit"
    };
    private void VisitStep(int index, bool focus = true)
    {
        if (result == null || survey == null || (uint)index >= result.Path.Length) return;
        stepIndex = index;
        var path = result.Path;
        int i = path[index];
        string cost = index == 0 ? "Start" : $"{Territory.Step(survey.Data, path[index - 1], i)} min from {path[index - 1]}";
        directionText.Text = $"Step {index} of {path.Length - 1} · cell {i} · {cost}";
        previousStep.Disabled = index == 0;
        nextStep.Disabled = index == path.Length - 1;
        if (focus) Inspect(i, false);
    }
}
