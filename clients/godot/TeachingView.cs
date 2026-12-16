using System;
using System.Linq;
using Godot;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private CraftState? workshop;
    private Label craftReport = null!, craftNotice = null!;
    private Button startWorkshop = null!, makeJar = null!, adoptWorkshop = null!;
    private OptionButton jarRoute = null!;

    private void ClearTeaching()
    {
        workshop = null;
        if (craftReport == null) return;
        craftReport.Text = "Start with the selected settlement. Changes stay in this trial until adopted.";
        craftNotice.Text = "";
        adoptWorkshop.Disabled = true;
    }

    private void BuildTeaching(VBoxContainer parent)
    {
        Text(parent, "The potter’s household", true);
        startWorkshop = ActionButton(parent, "New workshop trial", () => Work(_ => Teaching.Begin(CurrentCraft), true));
        craftReport = Text(parent);
        craftNotice = Text(parent, "", true);
        adoptWorkshop = ActionButton(parent, "Adopt this workshop", () =>
        {
            if (workshop == null || workshop.Input != CurrentCraft) { ClearTeaching(); return; }
            AcceptCraft(workshop);
            craftNotice.Text = "Workshop adopted.";
        });
        var panels = new[] { new VBoxContainer(), new VBoxContainer(), new VBoxContainer(), new VBoxContainer() };
        Choose(parent, "Inspect and change", ["Jar and custody", "School and patron", "Magic and events", "Evidence"],
            i => { for (int j = 0; j < panels.Length; j++) panels[j].Visible = j == i; });
        foreach (var panel in panels) { Add(parent, panel); panel.Visible = panel == panels[0]; }
        var jars = panels[0];
        var school = panels[1];
        var supply = panels[2];
        var history = panels[3];
        OptionButton Pick<T>(VBoxContainer box, string name) where T : struct, Enum =>
            Choose(box, name, Enum.GetNames<T>(), _ => { });
        CheckBox Toggle(VBoxContainer box, string name, bool value = true) =>
            Target(box, new CheckBox { Text = name, ButtonPressed = value }, name);
        static int Number(LineEdit entry, int min = 0, int max = 10000)
        {
            if (!int.TryParse(entry.Text, out int n) || n < min || n > max)
                throw new ArgumentException($"{entry.AccessibilityName} must be {min}–{max}.");
            return n;
        }
        jarRoute = Pick<JarRoute>(jars, "Source of method or jar");
        var seller = Input(jars, "External seller for import", "");
        var kiln = Toggle(jars, "Working kiln");
        var access = Toggle(jars, "Access to workshop");
        var witness = Toggle(jars, "Apprentice present");
        var shared = Toggle(jars, "Shared language");
        var secret = Toggle(jars, "Secret method", false);
        var shards = Toggle(jars, "Use two shards for clay", false);
        makeJar = ActionButton(jars, "Try a jar sale", () => Work(s => Teaching.TryJar(s,
            new((JarRoute)jarRoute.Selected, kiln.ButtonPressed, access.ButtonPressed, witness.ButtonPressed,
                shared.ButtonPressed, secret.ButtonPressed, shards.ButtonPressed, seller.Text.Trim()))));
        ActionButton(jars, "Record a potter’s death", () => Work(Teaching.LosePotter));
        var keeper = Input(jars, "New custodian", "Guild");
        var store = Input(jars, "Storage site", "Guild hall");
        ActionButton(jars, "Store latest jar", () => Work(s => Teaching.Store(s, keeper.Text, store.Text)));
        ActionButton(jars, "Record abandonment", () => Work(s => Teaching.Store(s, "", "", true)));

        var patron = Input(school, "Sponsoring family", "Kiln household");
        var funds = Input(school, "Declared purse · replaces balance", "480");
        var group = Pick<Succession>(school, "Succession");
        var allies = Input(school, "Allies", "1");
        var legitimacy = Input(school, "Legitimacy", "1");
        var debt = Input(school, "Obligations", "0");
        var power = Toggle(school, "Authority to sponsor");
        var site = Toggle(school, "Teaching site");
        var rights = Toggle(school, "Teaching rights");
        var language = Toggle(school, "Shared language");
        var shipment = Toggle(school, "Shipment arrived");
        ActionButton(school, "Set patron and review", () => Work(s => Teaching.Charter(s,
            new(patron.Text, Number(funds), Number(debt), Number(allies), Number(legitimacy), power.ButtonPressed,
                site.ButtonPressed, language.ButtonPressed, rights.ButtonPressed, shipment.ButtonPressed, (Succession)group.Selected))));
        var route = Pick<StudyRoute>(school, "Practice route");
        var months = Input(school, "Months to attempt", "1");
        var aptitude = Input(school, "Aptitude %", "100");
        var quality = Input(school, "Quality %", "100");
        var decay = Input(school, "Idle loss in points", "0");
        var feedback = Toggle(school, "Feedback");
        var harder = Toggle(school, "Increasing difficulty");
        var proof = Pick<Achievement>(school, "Achievement");
        var evidence = Input(school, "Evidence reference", "");
        Text(school, "Sell a jar as the apprentice to demonstrate a result. One funded lesson uses two coins and one portion.");
        ActionButton(school, "Run practice", () => Work(s =>
        {
            int count = Number(months, 1, 360);
            var task = new SkillMonth((StudyRoute)route.Selected, Number(aptitude, 75, 125) / 100m,
                Number(quality, 0, 200) / 100m, feedback.ButtonPressed, harder.ButtonPressed,
                Decay: Number(decay, 0, 100), Achievement: (Achievement)proof.Selected, Evidence: evidence.Text);
            for (int i = 0; i < count; i++)
            {
                int before = s.Month;
                s = Teaching.Study(s, task);
                if (s.Month == before) break;
            }
            return s;
        }));

        var mode = Pick<SupplyMode>(supply, "Source regime");
        var gate = Toggle(supply, "Allow extraction");
        var fall = Toggle(supply, "Enable decline");
        var onset = Input(supply, "Decline start year", "0");
        var initial = Input(supply, "Initial creatures", "10");
        var habitat = Input(supply, "Habitat capacity", "20");
        var replenishment = Input(supply, "Replenishment per year", "0");
        var extraction = Input(supply, "Extraction per year", "5");
        ActionButton(supply, "Apply rules", () => Work(s => s with { Resources = Teaching.Configure(s.Resources,
            new((SupplyMode)mode.Selected, gate.ButtonPressed, Number(initial), Number(habitat),
                Number(replenishment), Number(extraction), Number(onset), fall.ButtonPressed)) }));
        var traveller = Toggle(supply, "Traveller present");
        var cargo = Input(supply, "Declared plant cargo", "1");
        var destination = Toggle(supply, "Destination exists");
        ActionButton(supply, "Set trip and cargo", () => Work(s => s with { Resources = s.Resources with {
            Journey = new(traveller.ButtonPressed, Number(cargo), destination.ButtonPressed) } }));
        var kind = Pick<Intervention>(supply, "Event on this land");
        var scope = Pick<PopulationScope>(supply, "Population scope");
        var visibility = Pick<Audience>(supply, "Who learns of it");
        var origin = Input(supply, "Origin or cause", "");
        var due = Input(supply, "First year", "1");
        var duration = Input(supply, "Duration in years", "1");
        var recurrence = Input(supply, "Repeat every N years", "1");
        var severity = Input(supply, "Amount per occurrence", "1");
        Change Draft(SupplyState state) => new(state.Schedule.Length + 1, (Intervention)kind.Selected, state.Land,
            Number(due, 1), Number(duration, 1), Number(recurrence, 1), Number(severity, 1), origin.Text,
            (Audience)visibility.Selected, (PopulationScope)scope.Selected);
        ActionButton(supply, "Preview eligible subjects", () => Work(s =>
        {
            var change = Draft(s.Resources);
            Teaching.Plan(s.Resources, change);
            return s;
        }, preview: s => $"Eligible now · {Teaching.Eligible(s.Resources, Draft(s.Resources))}. Rechecked when due."));
        ActionButton(supply, "Schedule event", () => Work(s => s with {
            Resources = Teaching.Plan(s.Resources, Draft(s.Resources)) }));
        var cancel = Input(supply, "Event number", "1");
        ActionButton(supply, "Cancel event", () => Work(s => s with {
            Resources = Teaching.Cancel(s.Resources, Number(cancel, 1)) }));
        var years = Input(supply, "Scenario years to advance", "1");
        ActionButton(supply, "Advance scenario", () => Work(s =>
        {
            int count = Number(years, 1, 300);
            var scenario = s.Resources;
            for (int i = 0; i < count; i++) scenario = Teaching.Advance(scenario);
            return s with { Resources = scenario };
        }));
        Text(history, "The author can inspect private entries. Select an earlier page to follow an older jar.");
        var page = Input(history, "Page from newest", "1");
        var section = Choose(history, "Record", ["Workshop", "Jar custody", "Schedule", "Event results"], _ => { });
        ActionButton(history, "Read ten records", () => Work(s => s, preview: s =>
        {
            var lines = section.Selected switch {
                0 => s.Ledger.Select(f => $"M{f.Month} · {f.Actor} · {f.Detail}"),
                1 => s.Sales.SelectMany(j => j.Trail.Select(t =>
                    $"{j.Id} · {j.Maker} · {j.Effect} · {j.Cost} · M{t.Month} · owner {t.Owner}, keeper {t.Custodian} at {t.Place} · {t.Evidence}")),
                2 => s.Resources.Schedule.Select(c => $"#{c.Id} {c.Kind} · {c.Origin} · year {c.FirstYear}, every {c.Every} for {c.Duration} · {c.Severity} · {c.Scope}, {c.Visibility} · {(c.Cancelled ? "cancelled" : "planned")}"),
                _ => s.Resources.Reports(true, false).Select(n => $"Y{n.Year} · #{n.EventId} · {n.Detail} · {n.Visibility}")
            };
            return string.Join("\n", lines.Reverse().Skip((Number(page, 1) - 1) * 10).Take(10).DefaultIfEmpty("No records here."));
        }));
        ClearTeaching();
    }

    private void Work(Func<CraftState, CraftState> operation, bool resetTrial = false, Func<CraftState, string>? preview = null)
    {
        try
        {
            if (!resetTrial && (workshop == null || workshop.Input != CurrentCraft))
            {
                ClearTeaching();
                craftNotice.Text = "Start a new trial for this settlement.";
                return;
            }
            var next = operation(workshop ?? Teaching.Begin(CurrentCraft));
            var r = next.Resources;
            var p = next.Pupil;
            craftNotice.Text = preview?.Invoke(next) ?? (next.Ledger.IsEmpty ? "Trial ready." : next.Ledger[^1].Detail);
            craftReport.Text = $"Month {next.Month} · {next.Potters} potters · {next.Staff} staff · {next.Clay} clay · {next.Fuel} fuel · {next.Shards} shards\n" +
                $"Jars {next.Sales.Length} · latest maker {(!next.Sales.IsEmpty ? next.Maker : "unknown")} · apprentice {(next.Trained ? "trained" : "untaught")}\n" +
                $"{next.Sponsor.Name} · {Teaching.School(next)} · {next.Sponsor.Funds} coins · {next.Food} portions · {next.Missed} missed\n" +
                $"{p.Specialty} {p.Score:0.###} · {p.Months} months · {p.Lessons} lessons · {p.Experiments} trials · {p.Standing}\n" +
                $"Scenario Y{r.Year} · {r.Residents} residents · {r.Rule.Mode} · output {r.Output}, stock {r.Stock}, drawn {r.Drawn}, creatures {r.Creatures} · {r.Plants} plants · cargo {r.Journey.Cargo} · {r.Schedule.Length} events";
            workshop = next;
            adoptWorkshop.Disabled = false;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or OverflowException)
        {
            craftNotice.Text = ex.Message;
        }
    }

    private void CheckTeaching()
    {
        startWorkshop.EmitSignal(Button.SignalName.Pressed);
        Require(workshop != null && !adoptWorkshop.Disabled && !workshop.Magic, "Workshop did not open.");
        jarRoute.Select((int)JarRoute.Unreadable);
        makeJar.EmitSignal(Button.SignalName.Pressed);
        Require(workshop!.Month == 0 && workshop.Ledger.Length == 1, "Denied trial spent time.");
        jarRoute.Select((int)JarRoute.Potter);
        makeJar.EmitSignal(Button.SignalName.Pressed);
        Require(workshop.Ledger.Length == 2 && craftReport.Text.Contains("Scenario"), "Missing workshop evidence.");
        if (workshop.Input.Potters > 0 && workshop.Staff > 0 && workshop.Input.Clay > 0 && workshop.Input.Fuel > 0)
            Require(workshop.Sales.Length == 1, "Potter failed to sell a jar.");
        adoptWorkshop.EmitSignal(Button.SignalName.Pressed);
        GD.Print("TEACHING workshop, recipe, sale review and adoption");
    }
}
