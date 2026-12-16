using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Strata.Contracts;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private readonly VBoxContainer plainOptions = new(), plainDetails = new();
    private LineEdit riverTarget = null!, riverTolerance = null!;
    private OptionButton landingChoice = null!, accessChoice = null!, plainScope = null!, plainList = null!;
    private Label plainStatus = null!, plainFacts = null!;
    private CancellationTokenSource? plainJob;
    private PlainMatch[] displayedPlains = [];
    private Survey? plainSource;
    private Footprint? plainBounds;

    private void BuildPlainSearch(VBoxContainer parent)
    {
        ActionButton(parent, "Find a plain", () => plainOptions.Visible = !plainOptions.Visible);
        Add(parent, plainOptions);
        plainOptions.Visible = false;
        Text(plainOptions, "Search existing ground", true);
        Text(plainOptions, "A 1 km² dry bank draining to a stream or river, above its surface, with slope ≤3% and flood score ≤60. Metal ore must be in the channel or drain directly to it.");
        riverTarget = Input(plainOptions, "Ore upstream · river km", "5");
        riverTolerance = Input(plainOptions, "Tolerance · ± km", "1");
        riverTarget.TextChanged += _ => ResetPlainResults();
        riverTolerance.TextChanged += _ => ResetPlainResults();
        plainScope = Choose(plainOptions, "Plain location", ["Any eligible bank", "Selected cell only"], _ => ResetPlainResults());
        accessChoice = Choose(plainOptions, "Walk from plain to ore", ["Require a route", "Allow blocked walks"], _ => ResetPlainResults());
        landingChoice = Choose(plainOptions, "Landing", ["No preference", "Prefer low bank"], _ => ResetPlainResults());
        Text(plainOptions, "Fit starts at 100. Deduct 10 per km from target, 15 for a blocked walk and 20 for missing a preferred low bank. A low bank rises ≤8 m, with slope ≤2% and flood score ≤40. Seasonal boat access remains unknown.");
        ActionButton(plainOptions, "Rank plains", StartPlainSearch);
        plainStatus = Text(plainOptions);
        plainStatus.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        Add(plainOptions, plainDetails);
        plainList = Choose(plainDetails, "Ranked banks", [], ShowPlain);
        plainFacts = Text(plainDetails);
        plainFacts.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        var actions = Add(plainDetails, new HFlowContainer());
        ActionButton(actions, "Inspect plain", () => VisitPlain(m => m.Cell));
        ActionButton(actions, "Inspect ore", () => VisitPlain(m => m.Ore));
        ActionButton(actions, "Inspect bank", () => VisitPlain(m => m.Bank));
        ActionButton(actions, "Inspect ore reach", () => VisitPlain(m => m.Head));
        ClearPlainSearch();
    }

    private void ResetPlainResults()
    {
        plainJob?.Cancel();
        plainJob = null;
        displayedPlains = [];
        plainSource = null;
        plainBounds = null;
        plainDetails.Visible = false;
        plainList.Clear();
        plainStatus.Text = plainFacts.Text = "";
    }

    private void ClearPlainSearch()
    {
        if (plainList == null) return;
        ResetPlainResults();
        plainOptions.Visible = false;
    }

    private bool CurrentPlainSource(Survey source, Footprint? mask) =>
        IsInsideTree() && Mode == SurveyMode.WorldBuilder && ReferenceEquals(source, ValleyLand)
        && ReferenceEquals(mask, map.Area);

    private async void StartPlainSearch()
    {
        ResetPlainResults();
        var source = ValleyLand;
        if (source == null || Mode != SurveyMode.WorldBuilder)
        {
            plainStatus.Text = "Open a physical survey in World builder to rank banks.";
            return;
        }
        if (!double.TryParse(riverTarget.Text, NumberStyles.Float, Inv, out double target) ||
            !double.TryParse(riverTolerance.Text, NumberStyles.Float, Inv, out double tolerance))
        {
            plainStatus.Text = "Enter a distance and tolerance in km using decimal numbers.";
            return;
        }

        var bounds = map.Area;
        var query = new PlainQuery(target, tolerance, landingChoice.Selected == 1,
            accessChoice.Selected == 0, plainScope.Selected == 1 ? selected : null);
        using var job = new CancellationTokenSource();
        plainJob = job;
        plainStatus.Text = "Tracing channels and checking walking routes…";
        try
        {
            var ranking = await Task.Run(() => PlainSearch.Find(source, query,
                bounds == null || bounds.SurveyId == source.Id ? bounds : bounds.OnVariant(source), job.Token), job.Token);
            if (job.IsCancellationRequested || !CurrentPlainSource(source, bounds)) return;
            PresentPlains(source, bounds, query, ranking);
        }
        catch (OperationCanceledException) when (job.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (!job.IsCancellationRequested && CurrentPlainSource(source, bounds))
                plainStatus.Text = "Search stopped. " + ex.Message;
        }
        finally
        {
            if (plainJob == job) plainJob = null;
        }
    }

    private void PresentPlains(Survey source, Footprint? bounds, PlainQuery query, PlainRanking ranking)
    {
        plainSource = source;
        plainBounds = bounds;
        string scope = query.FixedPlain is int pin ? $"Pinned cell {pin}" : "All banks";
        plainStatus.Text = $"{scope} · {query.TargetKm:G} ± {query.ToleranceKm:G} river km\n{ranking.Explanation}";
        displayedPlains = ranking.Matches;
        if (ranking.Alternative is PlainMatch other)
        {
            displayedPlains = [other];
            plainStatus.Text += "\nNearest alternative only. Change the location or distance to include it.";
        }
        if (displayedPlains.Length == 0)
        {
            plainStatus.Text += " Try wider bounds, another bank or less restrictive criteria.";
            return;
        }
        plainDetails.Visible = true;
        foreach (var match in displayedPlains)
            plainList.AddItem($"Cell {match.Cell} · {match.Fit:F1}/100");
        plainList.Select(0);
        ShowPlain(0);
    }

    private void ShowPlain(int index)
    {
        if (plainSource == null || !CurrentPlainSource(plainSource, plainBounds) ||
            (uint)index >= displayedPlains.Length) return;
        var m = displayedPlains[index];
        var d = plainSource.Data;
        string ore = plainSource.Legend.Minerals[d.Mineral[m.Ore]];
        string walk = m.WalkMinutes is int time ? $"{time:N0} min" : "Blocked in these bounds";
        plainFacts.Text = $"Plain {m.Cell} · 1 km² · fit {m.Fit:F1}/100\n" +
            $"{ore} at {m.Ore} · {d.Stock[m.Ore]:N0} units\n" +
            $"Water · {m.Head} → {m.Bank} · {m.RiverKm:F2} river km\n" +
            $"Walk · {m.Cell} → {m.Ore} · {walk}\n" +
            $"Bank rise {d.Height[m.Cell] - d.Surface[m.Bank]} m · slope {d.Slope[m.Cell]}% · flood {d.Flood[m.Cell]}/100\n" +
            $"{(m.Landing ? "Low bank" : "Outside landing preference")} · {m.Outlet}";
    }

    private void VisitPlain(Func<PlainMatch, int> pick)
    {
        if (plainSource == null || !CurrentPlainSource(plainSource, plainBounds) ||
            (uint)plainList.Selected >= displayedPlains.Length) return;
        Visit(pick(displayedPlains[plainList.Selected]));
    }

    private void CheckPlainSearch()
    {
        var source = ValleyLand ?? throw new InvalidOperationException("Missing survey for search.");
        int before = selected;
        ClearPlainSearch();
        plainOptions.Visible = true;
        var query = new PlainQuery(PreferLanding: true);
        var ranking = PlainSearch.Find(source, query, map.Area);
        PresentPlains(source, map.Area, query, ranking);
        Require(displayedPlains.Length > 0 && plainFacts.Text.Contains("river km") &&
            plainFacts.Text.Contains("min") && plainFacts.Text.Contains("fit"), "Missing ranked plain evidence.");
        VisitPlain(m => m.Cell);
        Require(selected == displayedPlains[0].Cell, "The chosen plain was not inspected.");
        Visit(before);
        ClearPlainSearch();
        Require(plainFacts.Text.Length == 0 && plainList.ItemCount == 0, "Plain results retained on clear.");
    }
}
