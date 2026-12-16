using System;
using System.Linq;
using Godot;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private MatchedTrials? matches;
    private Label experimentStatus = null!, experimentRows = null!;
    private OptionButton experimentYear = null!, experimentPair = null!;
    private Button compareTrials = null!;

    private void ClearExperiments()
    {
        matches = null;
        if (experimentStatus == null) return;
        experimentStatus.Text = "Each arm uses the current founding population. Only annual spoilage changes.";
        experimentRows.Text = "";
    }

    private void BuildExperiments(VBoxContainer parent)
    {
        Text(parent, "Tools    /    Matched histories", true);
        Text(parent, "Ten consecutive paired seeds · 300 years. These annual district cohorts are a separate experiment. They do not replace the adopted country.");
        var founder = Input(parent, "First founder seed", "5062");
        var weather = Input(parent, "First weather seed", "9173");
        var a = Input(parent, "A · storage loss %", "8");
        var b = Input(parent, "B · storage loss %", "28");
        foreach (var line in new[] { founder, weather, a, b }) line.TextChanged += _ => ClearExperiments();
        compareTrials = ActionButton(parent, "Run ten paired trials", () =>
        {
            try
            {
                if (!uint.TryParse(founder.Text, out uint f) || !uint.TryParse(weather.Text, out uint w) ||
                    !int.TryParse(a.Text, out int left) || !int.TryParse(b.Text, out int right))
                    throw new ArgumentException("Enter whole-number seeds and storage percentages.");
                matches = MatchedTrials.Run(CurrentWorld, CurrentCommunity, f, w, left, right);
                experimentStatus.Text = matches.Summary;
                ShowExperimentRows();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                ClearExperiments();
                experimentStatus.Text = ex.Message;
            }
        });
        experimentStatus = Text(parent, "", true);
        experimentYear = Choose(parent, "Sample year", ["25", "100", "300"], _ => ShowExperimentRows());
        experimentPair = Choose(parent, "Inspect pairing", new[] { "All pairs" }.Concat(
            Enumerable.Range(1, 10).Select(i => $"Pair {i}")).ToArray(), _ => ShowExperimentRows());
        experimentRows = Text(parent);
        ClearExperiments();
    }

    private void ShowExperimentRows()
    {
        if (matches == null) return;
        int year = new[] { 25, 100, 300 }[experimentYear.Selected];
        string Render(TrialOutcome t) => t.Summary + "\n" +
            (t.Samples.FirstOrDefault(r => r.Year == year)?.ToString() ?? "No measurement.");
        experimentRows.Text = string.Join("\n\n", matches.Pairs.Where((_, i) =>
            experimentPair.Selected == 0 || experimentPair.Selected == i + 1).Select(p =>
            $"{Render(p.A)}\n{Render(p.B)}\n{p.Divergence}"));
    }

    private void CheckExperiments()
    {
        compareTrials.EmitSignal(Button.SignalName.Pressed);
        Require(matches?.Pairs.Length == 10 && matches.Outcomes.All(t => t.Samples.Length == 3), experimentStatus.Text);
        experimentYear.Select(2);
        ShowExperimentRows();
        Require(experimentRows.Text.Contains("Y300"), "Missing final history rows.");
    }
}
