using Godot;
using System;
using System.Globalization;
using System.Linq;
using Strata.Contracts;
using Strata.Simulation;
using Strata.Core;

public partial class SurveyView
{
    private OptionButton areas = null!, inlets = null!, extentChoice = null!;
    private Label budget = null!, edgeNote = null!, cellRange = null!;
    private readonly VBoxContainer customBounds = new(), areaBody = new();
    private LineEdit rectangles = null!;
    private Button inspectInlet = null!, useCenter = null!;
    private Footprint? footprint;
    private int appliedArea;

    private void BuildAreas()
    {
        Text(routePanel, "04    /    Playable bounds", true);
        budget = Text(routePanel);
        ActionButton(routePanel, "Inspect bounds", () => areaBody.Visible = !areaBody.Visible);
        Add(routePanel, areaBody);
        areaBody.Visible = false;
        areas = Choose(areaBody, "Walking limits", ["Full survey", "Valley · 25 × 20 km", "Island group", "Custom shape"], i =>
        {
            customBounds.Visible = i == 3;
            if (i != 3) SetArea(i);
        });
        Add(areaBody, customBounds);
        Text(customBounds, "Join up to 64 rectangles. Use column, row, width, height in cells from the top left. Separate rectangles with a slash. Apply to update the active bounds.");
        rectangles = Input(customBounds, "Rectangles", "28,13,25,20 / 28,13,40,10");
        ActionButton(customBounds, "Apply bounds", () => SetArea(3));
        ActionButton(areaBody, "Valley at selection", () => SetArea(1));
        Text(areaBody, "Striped background is outside the walking limits. Water and ground remain those of the full survey. Moving the selection keeps these bounds.");
        inlets = Choose(areaBody, "Incoming drainage · thousand m³/year", [], _ => ShowInlet());
        inspectInlet = ActionButton(areaBody, "Inspect inlet", ShowInlet);
    }

    private void ClearArea()
    {
        footprint = null;
        map.Area = null;
        areas.Select(0);
        appliedArea = 0;
        inlets.Clear();
        budget.Text = edgeNote.Text = "";
        customBounds.Visible = areaBody.Visible = false;
    }

    private static CellWindow ParseWindow(string text)
    {
        var parts = text.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != 4 || !parts.All(v => int.TryParse(v, NumberStyles.None, Inv, out _)))
            throw new ArgumentException("Use four nonnegative integers per rectangle.");
        var values = parts.Select(v => int.Parse(v, Inv)).ToArray();
        return new(values[0], values[1], values[2], values[3]);
    }

    private void SetArea(int index)
    {
        var s = survey;
        if (s == null) return;
        int x = Math.Clamp(selected % s.Width - 12, 0, s.Width - 25), y = Math.Clamp(selected / s.Width - 10, 0, s.Rows - 20);
        Footprint next;
        try
        {
            next = index switch
            {
                0 => Footprint.Rectangle(s, 0, 0, s.Width, s.Rows),
                1 => Footprint.Rectangle(s, x, y, 25, 20),
                2 => Footprint.Islands(s),
                3 => Footprint.Union(s, rectangles.Text.Split('/').Select(ParseWindow).ToArray()),
                _ => throw new ArgumentException("Choose valid bounds.")
            };
        }
        catch (ArgumentException ex)
        {
            Error(ex.Message + " Existing walking limits retained.");
            return;
        }
        bool repaint = index != 0 || map.Area != null;
        appliedArea = index;
        footprint = next;
        areas.Select(index);
        customBounds.Visible = index == 3;
        map.Area = index == 0 ? null : next;
        ClearPlainSearch();
        if (repaint) map.LoadTerrain(s.Data, contrast);
        string name = index switch { 0 => "Full survey", 1 => $"Valley at column {x}, row {y}", 2 => "Sea-bounded islands", _ => "Custom shape" };
        budget.Text = $"{name} · {next.Area:N0} km² playable · {next.Land:N0} land · {next.Water:N0} sea and lakes\n" +
            $"Water · {next.Runoff:N0} runoff + {next.Incoming:N0} incoming = {next.Outgoing:N0} outgoing and sea sinks · thousand m³/year";
        if (next.Area == 0) budget.Text += "\nNo fully enclosed islands here. Choose different bounds.";
        inlets.Clear();
        foreach (var inlet in next.Inlets)
            inlets.AddItem($"{(inlet.From < 0 ? "Outside survey" : inlet.From.ToString(Inv))} → {inlet.To} · {inlet.Flow:N0}");
        inspectInlet.Disabled = inlets.Disabled = next.Inlets.Length == 0;
        if (inlets.Disabled) budget.Text += "\nNo incoming water in these bounds.";
        InspectEdges(s, selected);
        RouteChanged(false);
    }

    private void ShowInlet()
    {
        if (footprint != null && (uint)inlets.Selected < footprint.Inlets.Length)
            Visit(footprint.Inlets[inlets.Selected].To);
    }

    private void InspectEdges(Survey s, int i)
    {
        var d = s.Data;
        var point = Crossing.PositionAt(s, i);
        string flow = d.Down[i] switch
        {
            -1 => "Sea sink",
            -2 => "Leaves survey · continuation unknown",
            int j => $"Drains to {j}" + (map.Area?.Contains(j) == false ? " beyond these bounds" : "")
        };
        string Side(string label, int dx, int dy)
        {
            var edge = Crossing.Edge(s, i, dx, dy);
            if (edge.To is not int to) return label + " · unknown beyond survey";
            string state = edge.Minutes == 0 ? "blocked" : $"{edge.Minutes} min";
            return $"{label} → {to} · {state}" + (map.Area?.Contains(to) == false ? " · outside bounds" : "");
        }
        edgeNote.Text = FormattableString.Invariant($"{point.Lat:F6}°, {point.Lon:F6}° · column {i % s.Width}, row {i / s.Width}") +
            $"\n{flow} · {d.Flow[i]:N0} thousand m³/year\nDirect terrain edges\n" +
            string.Join("\n", Side("North", 0, -1), Side("East", 1, 0), Side("South", 0, 1), Side("West", -1, 0));
    }

    private void StageCenter()
    {
        if (survey == null || Mode == SurveyMode.Discovery) return;
        var point = Geography.Normalize(Crossing.PositionAt(survey, selected));
        latitude.Text = Geography.Coordinate(point.Lat);
        longitude.Text = Geography.Coordinate(point.Lon);
        presets.Select(3);
        Invalidate();
        status.Text = "Proposed new centre. Generate land creates a separate survey. The displayed one is unchanged.";
        latitude.GrabFocus();
    }
}
