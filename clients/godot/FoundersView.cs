using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private FounderState? founderDraft;
    private FounderScenario founderPlan = FounderScenario.TwoBanks();
    private Label founderNotice = null!, founderSummary = null!, founderDetail = null!;
    private LineEdit founderYear = null!, founderDay = null!, founderDays = null!, founderHomeDays = null!;
    private OptionButton founderScope = null!, founderPerson = null!, founderInspect = null!, founderPort = null!;
    private Button founderAdopt = null!;
    private TextEdit founderJson = null!;

    private void BuildFounders(VBoxContainer parent)
    {
        var panel = new VBoxContainer();
        ActionButton(parent, "Two banks · founders", () => panel.Visible = !panel.Visible);
        Add(parent, panel);
        panel.Visible = false;
        Text(panel, "Founding census", true);
        Text(panel, "20 coastal years precede scenario years 1–100 (human 21–120). Preview departure, crossing and arrival on the selected land. Later dates show founding balances before settlement production.");
        founderYear = Input(panel, "Scenario year · 1–100", "1");
        founderDay = Input(panel, "Day · 1–360", "1");
        founderPort = Choose(panel, "Port at opening", ["Allow an empty port", "Require occupation"], _ => FounderDirty());
        founderScope = Choose(panel, "Edit arrival", [], _ => LoadFounderWave());
        founderDays = Input(panel, "Group food days", "30");
        founderHomeDays = Input(panel, "Household 1 · food days, blank inherits", "");
        founderPerson = Choose(panel, "Household 1 · person 1", ["Keep skill", "Pin potter", "Inherit skill"], _ => FounderDirty());
        foreach (var field in new[] { founderYear, founderDay, founderDays, founderHomeDays })
            field.TextChanged += _ => FounderDirty();
        var buttons = Add(panel, new HFlowContainer());
        ActionButton(buttons, "Preview census", () => PreviewFounders(false));
        ActionButton(buttons, "New trial", () => PreviewFounders(true));
        ActionButton(buttons, "Undo draft edits", () => LoadFounderPlan(founderDraft?.Scenario ?? FounderScenario.TwoBanks()));
        founderNotice = Text(panel);
        founderNotice.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        founderSummary = Text(panel);
        founderInspect = Choose(panel, "Inspect household or remains", [], _ => InspectFounder());
        founderDetail = Text(panel);
        founderAdopt = ActionButton(panel, "Use this population", () =>
        {
            if (founderDraft is not { Accepted: true } state || state.World != CurrentWorld || founderAdopt.Disabled)
            {
                FounderDirty();
                return;
            }
            AcceptFounders(state);
            founderNotice.Text = $"Adopted {state.Residents} residents · {state.Origin}";
        });
        var editor = new VBoxContainer();
        ActionButton(panel, "Edit full scenario", () => editor.Visible = !editor.Visible);
        Add(panel, editor);
        editor.Visible = false;
        Text(editor, "The last loaded rules appear below. Apply replaces the quick edits above and previews this date. Set Port.Source to Snapshot and HumanYear to 21 for a declared port. Use zero for its travel days. See FOUNDERS.md for roster fields.");
        founderJson = Add(editor, new TextEdit { AccessibilityName = "Founder rules JSON", CustomMinimumSize = new(0, 280) });
        founderJson.TextChanged += FounderDirty;
        ActionButton(editor, "Apply rules and preview", () =>
        {
            try
            {
                var plan = Founders.Parse(founderJson.Text);
                _ = Founders.Preview(CurrentWorld, plan);
                LoadFounderPlan(plan);
                PreviewFounders(false);
            }
            catch (Exception e) when (e is JsonException or InvalidDataException or InvalidOperationException)
            { FounderError(e.Message); }
        });
        ClearFounders();
    }

    private void FounderDirty()
    {
        founderAdopt.Disabled = true;
        founderNotice.Text = "Preview the changes before adoption. The previous census is unchanged.";
    }

    private void FounderError(string error)
    {
        founderAdopt.Disabled = true;
        founderNotice.Text = error + " Correct the draft or undo edits.";
    }

    private void ClearFounders()
    {
        if (founderAdopt == null) return;
        founderDraft = null;
        founderYear.Text = founderDay.Text = "1";
        founderInspect.Clear();
        founderSummary.Text = founderDetail.Text = "";
        LoadFounderPlan(FounderScenario.TwoBanks());
        founderNotice.Text = "Preview this land before adoption.";
    }

    private void LoadFounderPlan(FounderScenario plan)
    {
        founderPlan = plan;
        founderJson.Text = Founders.Describe(plan);
        founderPort.Select(plan.RequirePort ? 1 : 0);
        int index = Math.Max(0, founderScope.Selected);
        founderScope.Clear();
        foreach (var w in plan.Waves) founderScope.AddItem($"{w.Name} · human {w.HumanYear}");
        if (plan.Waves.Length > 0) founderScope.Select(Math.Min(index, plan.Waves.Length - 1));
        LoadFounderWave();
    }

    private void LoadFounderWave()
    {
        FounderDirty();
        int index = founderScope.Selected;
        founderDays.Editable = founderHomeDays.Editable = index >= 0;
        founderPerson.Disabled = index < 0;
        founderPerson.Select(0);
        founderDays.Text = index < 0 ? "" : founderPlan.Waves[index].FoodDays.ToString(Inv);
        founderHomeDays.Text = index < 0 ? "" : founderPlan.Waves[index].Home(1).FoodDays?.ToString(Inv) ?? "";
    }

    private void PreviewFounders(bool retry)
    {
        try
        {
            if (!int.TryParse(founderYear.Text, out int year) || year is < 1 or > 100 ||
                !int.TryParse(founderDay.Text, out int day) || day is < 1 or > Founders.DaysPerYear)
                throw new InvalidDataException("Use scenario year 1–100 and day 1–360.");
            var waves = founderPlan.Waves.ToArray();
            int i = founderScope.Selected;
            if (i >= 0)
            {
                int homeDays = 0;
                bool inherit = string.IsNullOrWhiteSpace(founderHomeDays.Text);
                if (!int.TryParse(founderDays.Text, out int days) || !inherit && !int.TryParse(founderHomeDays.Text, out homeDays))
                    throw new InvalidDataException("Use whole food days.");
                var wave = waves[i] with { FoodDays = days };
                var h = wave.Home(1);
                if (!inherit || h.FoodDays.HasValue) wave = wave.SetHome(h with { FoodDays = inherit ? null : homeDays });
                if (founderPerson.Selected > 0)
                {
                    var pin = h.People?.FirstOrDefault(p => p.Slot == 1) ?? new PersonPin(1);
                    wave = wave.SetPerson(1, pin with { Skill = founderPerson.Selected == 1 ? Calling.Pottery : null });
                }
                waves[i] = wave;
            }
            var plan = founderPlan with { Waves = waves, RequirePort = founderPort.Selected == 1 };
            var world = CurrentWorld;
            var prior = founderDraft?.World == world ? founderDraft.History : [];
            if (retry) plan = plan with { Trial = checked(plan.Trial + 1) };
            else if (prior.Length > 0 && !prior[^1].Failed && prior[^1].Trial == plan.Trial) prior = prior[..^1];
            var state = Founders.Preview(world, plan, Founders.FirstDay(year + 20) + day - 1, prior);
            founderDraft = state;
            LoadFounderPlan(plan);
            founderAdopt.Disabled = !state.Accepted;
            founderNotice.Text = string.Join("\n", state.History.TakeLast(6).Select(t => $"Trial {t.Trial} · {t.Reason}"));
            founderSummary.Text = $"{state.Origin} · day {day}\n{state.Residents} people · {state.Potters} potters · {state.Food} portions\n" +
                string.Join("\n", state.Homes.SelectMany(h => h.People).GroupBy(p => p.Language).Select(g => $"{g.Key} · {g.Count()} speakers")) +
                "\n" + string.Join("\n", state.Journeys.Select(j =>
                    $"{j.Wave.Name} · scenario {j.Wave.HumanYear - 20} / human {j.Wave.HumanYear} · {j.Wave.Homes} households · {j.Wave.FoodDays} food days\n" +
                    $"{j.Stage} · {j.Location} · {j.Load}/{j.Wave.Capacity} kg · {j.Departed} + {j.Births} births − {j.Deaths} deaths = {j.Living}\n" +
                    $"{j.PackedFood} packed − {j.Consumed} consumed = {j.RemainingFood} · {j.Wave.Source} · {j.SourceFood} at source\n" +
                    string.Join("\n", j.Log))) + "\n" + string.Join("\n", state.Warnings.Take(8));
            founderInspect.Clear();
            foreach (var plot in state.Plots) founderInspect.AddItem(plot.Home);
            InspectFounder();
        }
        catch (Exception e) when (e is InvalidDataException or InvalidOperationException or OverflowException)
        { FounderError(e.Message); }
    }

    private void InspectFounder()
    {
        if (founderDraft is not { } s || (uint)founderInspect.Selected >= s.Plots.Length) { founderDetail.Text = "No plots."; return; }
        var plot = s.Plots[founderInspect.Selected];
        var home = s.Homes.FirstOrDefault(h => h.Id == plot.Home);
        founderDetail.Text = $"2 m grid · {plot.Path} · {plot.Visits} passages\n" +
            (plot.AbandonedDay is int d ? $"Abandoned · human day {d}\n" : "") +
            string.Join("\n", s.Facts.Where(f => f.Subject == plot.Home).Select(f => $"Human day {f.FirstHumanDay} · {f.Value} · {f.Origin}"));
        if (home == null) return;
        founderDetail.Text += $"\n{home.Source} · {home.DutyHours} duty hours";
        foreach (var p in home.People)
        {
            var w = s.Work.First(a => a.Person == p.Id);
            founderDetail.Text += $"\n{p.Id} · {p.Source} · {p.Age} · {p.Sex} · health {p.Health} · {p.Language} · parent {(p.Parent == "" ? "unknown" : p.Parent)}\n" +
                $"{w.Job} · {w.Hours} h + {w.Duties} duty · expected {w.Expected} / accessible {w.Accessible} points · {w.Why}";
        }
    }

    private void CheckFounders()
    {
        ClearFounders();
        founderPerson.Select(1);
        PreviewFounders(false);
        Require(founderDraft is { Accepted: true, HumanYear: 21, Potters: 1 } && !founderAdopt.Disabled,
            "Founder pin failed. " + founderNotice.Text);
        founderYear.Text = "6";
        PreviewFounders(false);
        Require(founderDraft is { HumanYear: 26, Potters: 1 } && founderDraft.Journeys[1].Stage == JourneyStage.Arrived,
            "Founder arrival or inherited skill failed.");
        ClearFounders();
    }
}
