using System;
using System.IO;
using System.Linq;
using Godot;
using Strata.Simulation;
using Strata.Storage;
using static SurveyChecks;

public partial class SurveyView
{
    private RegionalDetail? districtTrial, districtParent;
    private CountryRunner? longTrial;
    private readonly Godot.Timer countryPulse = new() { WaitTime = 0.15 };
    private Label detailReport = null!, countryReport = null!;
    private Button detailStart = null!, detailApply = null!, detailAdvance = null!;
    private OptionButton regionalPreset = null!;
    private Action? checkCountry;

    private void ClearDetail()
    {
        countryPulse.Stop();
        districtParent = districtTrial = null;
        longTrial = null;
        if (detailReport == null) return;
        detailReport.Text = "Open the adopted market to inspect its carrier.";
        countryReport.Text = "Create a separate country experiment or recover a verified file.";
    }

    private void BuildDetail(VBoxContainer parent)
    {
        var body = Add(parent, new VBoxContainer());
        Text(body, "Regional detail and recovery", true);
        var regional = Add(body, new VBoxContainer());
        var timed = Add(body, new VBoxContainer());
        void Guard(Label report, Action action)
        {
            try { action(); }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException or OverflowException or
                InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException or NotSupportedException)
            {
                report.Text = ex.Message;
            }
        }
        detailReport = Text(regional);
        regionalPreset = Choose(regional, "Review frequency", ["Maximum fidelity", "Balanced", "Lightweight", "Custom"], _ => { });
        var intervals = Input(regional, "Custom days · people, animals, vegetation, markets, water, history", "1 3 7 2 1 7");
        var label = Input(regional, "New regional variant", "Lower bank");
        RegionProfile ReadProfile()
        {
            var mode = (Fidelity)regionalPreset.Selected;
            return RegionProfile.Preview(mode, mode == Fidelity.Custom ?
                intervals.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(v => int.TryParse(v, out int n) ? n : 0).ToArray() : []);
        }
        ActionButton(regional, "Preview review costs", () => Guard(detailReport, () =>
        {
            var preview = ReadProfile();
            detailReport.Text = "Baseline evaluations per 30 days. Reconsideration can add work.\n" +
                string.Join("\n", preview.Rules.Select(r =>
                    $"{r.Layer} · every {r.Days}d · retain {r.MemoryDays}d · plan {r.PlanDays}d · {r.EvaluationsPerMonth} reviews · reconsider on {r.Reconsider}"));
        }));
        var view = Choose(regional, "Market presentation", ["Detailed", "Grouped"], _ => { });
        var low = Target(regional, new CheckBox { Text = "Compact graphics" }, "Compact graphics");
        var batch = Choose(regional, "Playback batch", ["1×", "4×", "16×"], _ => { });
        var days = Input(regional, "Market days", "1");
        RegionalDetail Active() => districtTrial ?? throw new InvalidOperationException("Open the market first.");
        void ShowLot()
        {
            var trial = Active();
            var lot = trial.Inspect(view.Selected == 0, low.ButtonPressed);
            detailReport.Text = $"{trial.Variant} · {trial.Profile.Mode} · first change {trial.FirstEffect?.ToString() ?? "none"}\n" +
                $"D{lot.Day} · {lot.Carrier} · {lot.District} · elapsed {lot.Elapsed}d · {lot.Cargo} grain · owner {lot.Owner}, keeper {lot.Custody} · " +
                $"paid {lot.Paid}, debt {lot.Debt}, receipts {lot.Receipts}\n{lot.Detail}\n{trial.Evaluations} evaluations · " +
                string.Join(", ", trial.Memory.GroupBy(r => r.Layer).Select(g => $"{g.Key} {g.Last().Value} D{g.Last().Day}"));
        }
        detailStart = ActionButton(regional, "Open market copy", () => Guard(detailReport, () =>
        {
            districtTrial = new(CurrentPresent, Shipment.Open(CurrentMarket.Freight.Save()));
            districtParent = null;
            ShowLot();
        }));
        detailApply = ActionButton(regional, "Start named variant", () => Guard(detailReport, () =>
        {
            var child = Active().Fork(ReadProfile(), label.Text);
            districtParent = districtTrial;
            districtTrial = child;
            ShowLot();
        }));
        ActionButton(regional, "Switch parent and child", () => Guard(detailReport, () =>
        {
            if (districtParent == null) throw new InvalidOperationException("Create a variant first.");
            (districtTrial, districtParent) = (districtParent, districtTrial);
            ShowLot();
        }));
        ActionButton(regional, "Inspect without advancing", () => Guard(detailReport, ShowLot));
        detailAdvance = ActionButton(regional, "Advance carrier", () => Guard(detailReport, () =>
        {
            Active().Advance(int.TryParse(days.Text, out int n) ? n : 0, new[] { 1, 4, 16 }[batch.Selected]);
            ShowLot();
        }));

        Text(timed, "Unattended history", true);
        Text(timed, "Save every five years or fifteen minutes, on pause and at a stop. A 500-year natural history enables country districts. Other openings use regional cohorts.");
        countryReport = Text(timed);
        var target = Input(timed, "End year · 1–400", "100");
        var shortfall = Target(timed, new CheckBox { Text = "Stop at shortage" }, "Stop at shortage");
        var selectedEvent = Choose(timed, "Stop event", Enum.GetNames<CountryEvent>(), _ => { });
        var path = Input(timed, "Checkpoint folder", ProjectSettings.GlobalizePath("user://country"));
        var resume = Input(timed, "Verified file to recover", "");
        Text(timed, "Recovery pauses for inspection. Resume starts a new series and preserves all earlier files. Latest uses file time across runs on this land.");
        CountryPlan Plan() => new(int.TryParse(target.Text, out int year) && year > 0 ? year : -1,
            shortfall.ButtonPressed, (CountryEvent)selectedEvent.Selected);
        CountryRunner Runner() => longTrial ?? throw new InvalidOperationException("Start a country first.");
        Action<CountryCopy> Publisher(string folder)
        {
            string destination = Path.GetFullPath(folder);
            Directory.CreateDirectory(destination);
            return copy =>
            {
                resume.Text = CountryFiles.Publish(destination, copy.Id, copy.Sequence, CountryRunner.Kind, copy);
            };
        }
        void Status()
        {
            var run = Runner();
            if (!run.Running) countryPulse.Stop();
            string state = run.Running ? "Running" : run.Reasons == CountryStop.None ? "Paused" : run.Reasons.ToString();
            countryReport.Text = $"Year {run.Year} · verified {run.VerifiedYear} · {state} · {run.Notice}\n{run.Last}";
            if (run.Inspecting)
                countryReport.Text += run.Year == 400 ? "\nEnd of the reference horizon." :
                    "\nInspecting a recovered run. Choose a later end year and resume when ready.";
        }
        timed.AddChild(countryPulse);
        countryPulse.Timeout += () => Guard(countryReport, () => { Runner().Pump(); Status(); });
        void Stopped()
        {
            if (longTrial?.Running == true) throw new InvalidOperationException("Pause the current run first.");
        }
        var startRun = ActionButton(timed, "Start country trial", () => Guard(countryReport, () =>
        {
            Stopped();
            var world = CurrentWorld;
            var history = world.NaturalYears == 500 && ValleyLand != null
                ? LongHistory.Country(ValleyLand, world, world.Seed, 8)
                : LongHistory.Regional(world, CurrentCommunity, world.Seed, world.Seed, 8);
            longTrial = new(history, Plan(), Guid.NewGuid().ToString("N"), Publisher(path.Text));
            resume.Text = "";
            countryPulse.Start();
            Status();
        }));
        var pauseRun = ActionButton(timed, "Pause and save", () => Guard(countryReport, () => { Runner().Pause(); Status(); }));
        ActionButton(timed, "Retry same save once", () => Guard(countryReport, () => { Runner().Retry(); Status(); }));
        void Recover(bool latest)
        {
            Stopped();
            var land = ValleyLand?.Id ?? throw new InvalidOperationException("Open the matching country first.");
            var publish = Publisher(path.Text);
            CountryRunner? Read(string source)
            {
                var copy = HistoryFile.Read<CountryCopy>(source, CountryRunner.Kind);
                var run = CountryRunner.Recover(copy, publish, inspect: true);
                return run.Land == land ? run : null;
            }
            var (file, recovered, rejected) = latest
                ? CountryFiles.Latest(path.Text, Read)
                : (resume.Text, Read(resume.Text) ?? throw new InvalidDataException("Open the matching country first."), 0);
            longTrial = recovered;
            resume.Text = file;
            target.Text = recovered.Plan.Target.ToString();
            selectedEvent.Select((int)recovered.Plan.Watch);
            shortfall.ButtonPressed = recovered.Plan.Shortage;
            Status();
            if (rejected > 0) countryReport.Text += $"\nSkipped {rejected} unreadable or invalid files. All copies retained.";
        }
        ActionButton(timed, "Recover selected file", () => Guard(countryReport, () => Recover(false)));
        var findLatest = ActionButton(timed, "Inspect latest verified checkpoint", () => Guard(countryReport, () => Recover(true)));
        var resumeRun = ActionButton(timed, "Resume with conditions", () => Guard(countryReport, () =>
        {
            Stopped();
            Runner().Resume(Plan());
            countryPulse.Start();
            Status();
        }));
        checkCountry = () =>
        {
            string previous = path.Text;
            var folder = Directory.CreateTempSubdirectory("strata-inspect-");
            path.Text = folder.FullName;
            startRun.EmitSignal(Button.SignalName.Pressed);
            Require(longTrial?.Running == true, countryReport.Text);
            Runner().Pump(5);
            string periodic = resume.Text;
            Require(File.Exists(periodic), countryReport.Text);
            Runner().Pump(1);
            pauseRun.EmitSignal(Button.SignalName.Pressed);
            string manual = resume.Text;
            Require(File.Exists(manual) && manual != periodic && Runner().VerifiedYear == 6, countryReport.Text);
            // Mimic loss of the most recent publication in this isolated test folder.
            File.WriteAllText(manual, "interrupted");
            File.SetLastWriteTimeUtc(manual, File.GetLastWriteTimeUtc(periodic).AddSeconds(2));
            findLatest.EmitSignal(Button.SignalName.Pressed);
            Require(Runner().Inspecting && Runner().Year == 5 && countryPulse.IsStopped() &&
                resume.Text == periodic && countryReport.Text.Contains("Skipped 1"), countryReport.Text);
            resumeRun.EmitSignal(Button.SignalName.Pressed);
            pauseRun.EmitSignal(Button.SignalName.Pressed);
            Require(resume.Text != manual && resume.Text != periodic && File.ReadAllText(manual) == "interrupted" &&
                Runner().Reasons == CountryStop.Manual, countryReport.Text);
            File.Delete(periodic);
            File.Delete(manual);
            File.Delete(resume.Text);
            folder.Delete();
            path.Text = previous;
            resume.Text = "";
            GD.Print("COUNTRY checkpoint, manual pause, retained damage and fresh continuation");
        };
        ClearDetail();
    }

    private void CheckDetail()
    {
        detailStart.EmitSignal(Button.SignalName.Pressed);
        Require(districtTrial != null, detailReport.Text);
        regionalPreset.Select(2);
        detailApply.EmitSignal(Button.SignalName.Pressed);
        Require(districtParent != null && districtTrial!.ShipmentSave == districtParent.ShipmentSave, detailReport.Text);
        detailAdvance.EmitSignal(Button.SignalName.Pressed);
        Require(districtTrial!.Day == districtParent!.Day + 1 && CurrentMarket.Freight.Day == districtParent.Day, detailReport.Text);
        GD.Print("DETAIL carrier and variant retained");
        checkCountry!();
    }
}
