using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Strata.Contracts;
using Strata.Simulation;
using Strata.Storage;
using static SurveyChecks;

public partial class SurveyView
{
    private readonly VBoxContainer naturePanel = new(), natureTuning = new();
    private readonly Dictionary<string, LineEdit> climate = [];
    private NaturalRun? nature;
    private VegetationHistory? vegetation;
    private Label natureReadout = null!, natureLedger = null!, natureMessage = null!, natureRecovery = null!;
    private OptionButton natureSpeed = null!, monthRow = null!, naturalCopies = null!, natureSource = null!;
    private LineEdit naturalTarget = null!, naturalFolder = null!;
    private readonly List<(string File, NaturalCheckpoint Copy)> naturalList = [];
    private readonly Stopwatch sinceSave = new();
    private int lastSaved, natureTicket;
    private bool writingNatural;

    private void BuildNature(VBoxContainer parent)
    {
        ActionButton(parent, "Run natural history", () => naturePanel.Visible = !naturePanel.Visible);
        Add(parent, naturePanel);
        naturePanel.Visible = false;
        Text(naturePanel, "Before arrival · one surveyed catchment and its outlet. Each year has twelve 30-day months. Weather and life controls apply to a new trial.", true);
        natureSource = Choose(naturePanel, "Source", ["Branching reach", "Selected cell", "Woodland"], _ => { });
        ActionButton(naturePanel, "Weather, species and events", () => natureTuning.Visible = !natureTuning.Visible);
        Add(naturePanel, natureTuning); natureTuning.Visible = false;
        void Field(string key, string label, int? value) => climate[key] = Input(natureTuning, label, value?.ToString(Inv) ?? "");
        Field("seed", "Weather seed", 5062);
        foreach (string k in new[] { "Rain", "Wind", "Groundwater", "Erosion", "Competition", "Habitat", "Predation", "Disturbance" })
            Field(k, k + " · 0–300%", k == "Disturbance" ? 0 : 100);
        Field("temp", "Temperature change · −30 to +30 °C", 0);
        Field("season", "Wet season · 30–360 days", 210);
        Field("prey", "Prey · blank inherits habitat", null);
        Field("pack", "Predators · blank follows prey", null);
        Field("in", "Monthly prey from neighbouring habitat · 0–100", 0);
        Field("take", "Monthly prey removed by external pressure · 0–1000", 0);
        Field("pump", "External water loss · 0–50000 µm/day", 0);
        Field("closed", "Closed basin · 1 yes, 0 no", 0);
        Field("fire", "Woodland fire day · 0 off", 0);
        Field("shift", "Channel shift day · 0 off", 0);
        Field("invalid", "Missing seed source event day · 0 off", 0);
        var buttons = Add(naturePanel, new HFlowContainer());
        ActionButton(buttons, "New trial", StartNature);
        ActionButton(buttons, "Compare 0, 50, 500 years", () => _ = CompareNature());
        natureSpeed = Choose(naturePanel, "Playback", ["1×", "4×", "16×"], _ => { });
        naturalTarget = Input(naturePanel, "Target day · 1 to 360000", "360");
        var time = Add(naturePanel, new HFlowContainer());
        foreach (var step in new[] { 1, 30, 360 })
            ActionButton(time, $"+{step} d", () => RunNature(step));
        ActionButton(time, "Run to day", () => RunNature(0));
        ActionButton(time, "Pause and save", () => _ = SaveNatural(true));
        natureMessage = Text(naturePanel); natureMessage.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        natureReadout = Text(naturePanel);
        monthRow = Choose(naturePanel, "Monthly accounts · selected month", [], _ => InspectLife());
        natureLedger = Text(naturePanel);
        ActionButton(naturePanel, "Use for arrivals", () =>
        {
            if (nature == null || nature.Playing) { natureMessage.Text = "Stop at a committed date first."; return; }
            AdoptNature(nature);
            natureMessage.Text = $"Arrival landscape set at day {nature.State.Day}. Human time has not started.";
        });
        Text(naturePanel, "Automatic checkpoints every five years or 15 minutes of running time. Resume requires the same survey or variant.");
        naturalFolder = Input(naturePanel, "Checkpoint folder", ProjectSettings.GlobalizePath("user://natural"));
        ActionButton(naturePanel, "Verify checkpoints", () => _ = ScanNatural());
        naturalCopies = Choose(naturePanel, "Verified natural histories", [], _ => { });
        ActionButton(naturePanel, "Resume selected", ResumeNatural);
        natureRecovery = Text(naturePanel);
    }

    private void ClearNature()
    {
        natureTicket++; nature = null; vegetation = null; writingNatural = false; lastSaved = 0; sinceSave.Reset();
        naturePanel.Visible = false;
        monthRow.Clear(); naturalCopies.Clear(); naturalList.Clear();
        natureRecovery.Text = natureReadout.Text = natureMessage.Text = natureLedger.Text = "";
    }

    private NaturalPlan NatureInput()
    {
        int Read(string k) => int.TryParse(climate[k].Text, out int v) ? v : throw new ArgumentException($"Enter a whole number for {k}.");
        int? Optional(string k) => string.IsNullOrWhiteSpace(climate[k].Text) ? null : Read(k);
        if (Read("closed") is not (0 or 1) || !uint.TryParse(climate["seed"].Text, out uint weather))
            throw new ArgumentException("Use an unsigned weather seed and 0 or 1 for closed basin.");
        var s = ValleyLand ?? throw new InvalidOperationException("Generate land in World builder first.");
        int cellIndex = natureSource.Selected switch
        {
            0 => NaturalRun.Landing(s),
            1 => selected,
            _ => Array.FindIndex(s.Data.Timber, v => v > 60)
        };
        return NaturalRun.From(s, cellIndex, new(weather, Read("Rain"), Read("Wind"), Read("temp"),
            Read("Groundwater"), Read("Erosion"), Read("season"), Read("Disturbance"), Read("Competition"), Read("Habitat"),
            Read("Predation"), Optional("prey"), Optional("pack"), Read("fire"), Read("shift"), Read("invalid"),
            Read("pump"), Read("take"), Read("in"), Read("closed") == 1));
    }

    private void StartNature()
    {
        if (writingNatural) return;
        try
        {
            var next = new NaturalRun(NatureInput());
            nature = next; natureTicket++; lastSaved = 0; sinceSave.Reset(); monthRow.Clear();
            natureMessage.Text = "Day zero. Choose a step or run to a target day.";
            natureRecovery.Text = natureLedger.Text = "";
            DrawNature();
        }
        catch (Exception ex) { natureMessage.Text = ex.Message; }
    }

    private async Task CompareNature()
    {
        int ticket = natureTicket;
        try
        {
            var plan = NatureInput();
            natureMessage.Text = "Comparing equal weather on shared dates…";
            var comparison = await Task.Run(() =>
            {
                var a = new NaturalRun(plan); var b = new NaturalRun(plan);
                string Row(NaturalRun r) => $"Day {r.State.Day} · stored {r.State.Stored} µm · wood {r.State.Forest} · prey {r.State.Prey} · predators {r.State.Predators}";
                string zero = Row(a);
                a.Advance(50 * 360, 4); b.Advance(500 * 360, 16);
                bool equal = a.Months.SequenceEqual(b.Months.Take(a.Months.Count));
                return $"{zero}\n{Row(a)}\n{Row(b)}\n{a.Months.Count} common monthly records · {(equal ? "matched" : "diverged")} · {b.Stop}";
            });
            if (ticket == natureTicket) natureMessage.Text = comparison;
        }
        catch (Exception ex) { if (ticket == natureTicket) natureMessage.Text = ex.Message; }
    }

    private void RunNature(int step)
    {
        if (writingNatural) return;
        if (nature == null) StartNature();
        if (nature == null) return;
        try
        {
            int targetDay = step > 0 ? nature.State.Day + step : int.Parse(naturalTarget.Text, Inv);
            nature.Play(targetDay, 1 << (2 * natureSpeed.Selected)); sinceSave.Start();
            natureMessage.Text = $"Running to day {targetDay} · {nature.Speed}×";
        }
        catch (Exception ex) { nature.Pause(); sinceSave.Stop(); natureMessage.Text = ex.Message; }
    }

    public override void _Process(double delta)
    {
        if (nature is not { Playing: true } run || writingNatural) return;
        try
        {
            for (int i = 0; i < 15 && run.Playing; i++)
            {
                run.Pump(1, lastSaved + 1800);
                if (run.State.Day - lastSaved >= 1800 || sinceSave.Elapsed.TotalMinutes >= 15)
                {
                    _ = SaveNatural(false); break;
                }
            }
            if (!run.Playing) { sinceSave.Stop(); natureMessage.Text = run.Stop; }
            DrawNature();
        }
        catch (Exception ex) { run.Pause(); sinceSave.Stop(); natureMessage.Text = ex.Message; }
    }
    private void DrawNature()
    {
        if (nature is not { } r) return;
        var s = r.State;
        string water = string.Join("\n", r.Water.Select(w => $"{w.Interval} · {w.Open} + {w.Rain} rain + {w.Inflow} in = {w.Close} stored + {w.Deep} deep + {w.Evaporation} evaporated + {w.Extraction} drawn + {w.Runoff} out"));
        natureReadout.Text = $"Day {s.Day} · cell {r.Plan.Cell} · {r.Channel} · people 0\n" +
            $"Former outlet {r.Plan.Next} · now {s.Outlet} · soil {s.SoilMm} mm · moving sediment {s.Sediment} mm · deposited {s.BankMm} mm · exported {s.Exported} mm\n" +
            $"Standing wood {s.Forest} · age {s.AgeMonths} months · prey {s.Prey} · predators {s.Predators}\nWater · µm over the cell · deep store {s.DeepStorage}\n{water}\n" +
            string.Join("\n", r.Causes.TakeLast(6).Select(e => $"Day {e.Day} · {e.Cell} · {e.Kind} · {e.Detail}"));
        if (monthRow.ItemCount != r.Months.Count)
        {
            if (monthRow.ItemCount > r.Months.Count) monthRow.Clear();
            for (int i = monthRow.ItemCount; i < r.Months.Count; i++)
                monthRow.AddItem($"Year {i / 12 + 1} · month {i % 12 + 1}");
            if (monthRow.ItemCount > 0) monthRow.Select(monthRow.ItemCount - 1);
            InspectLife();
        }
    }

    private void InspectLife()
    {
        if (nature is not { } run || monthRow.Selected < 0) { natureLedger.Text = ""; return; }
        int index = monthRow.Selected;
        if (index >= run.Months.Count) { natureLedger.Text = ""; return; }
        var m = run.Months[index];
        string Row(string name, LifeAccount a) => $"{name} · {a.Open} + {a.Growth} growth + {a.Births} born + {a.Arrivals} in − {a.Deaths} died − {a.Harvest} taken − {a.Departures} out = {a.Close}";
        natureLedger.Text = string.Join("\n", Row("Wood", m.Wood), Row("Prey", m.Prey), Row("Predators", m.Predators)) +
            $"\nRain {m.Rain} µm · minimum depth {m.MinimumDepthMm} mm · peak current {m.CurrentCm} cm/s · obstruction {m.Obstruction}";
        if (vegetation?.Source != run) vegetation = new VegetationHistory(ValleyLand!, run);
        if (vegetation.AtDay(m.Day) is { } plants)
        {
            natureLedger.Text += $"\nWild plants through day {plants.Day} · cover {plants.Cover:P1} · {plants.Richness} types at ≥0.1% · dominant {plants.Dominant} ({plants.LeadingCover:P1})" +
                $"\nLast 90 days · {plants.RainMm:F1} mm rain · {plants.MeanStoredMm:F1} mm mean storage · {plants.DryDays} days under 5 mm · {plants.YearToDateMm:F1} mm rain since year start";
        }
        else natureLedger.Text += "\nWild plant history begins after 90 days.";
        try
        {
            var passage = run.Passage(ValleyLand!, index / 12 + 1);
            var result = passage.Assess(new(.50m, .20m, 1.20m, false, false), [index % 12 + 1]);
            natureLedger.Text += $"\nSimulated passage at the original landing · {result.Physical} {result.FirstBlock?.Problem}. Physical test only.";
        }
        catch (ArgumentException ex) { natureLedger.Text += "\n" + ex.Message; }
    }

    private async Task SaveNatural(bool manual)
    {
        if (nature is not { } run) return;
        if (manual) { run.Pause(); sinceSave.Stop(); natureMessage.Text = run.Stop; }
        if (writingNatural) return;
        writingNatural = true;
        int ticket = natureTicket;
        var dir = naturalFolder.Text.Trim();
        natureRecovery.Text = "Writing a verified checkpoint…";
        try
        {
            string path = await Task.Run(() =>
            {
                Directory.CreateDirectory(dir);
                var fileName = Path.Combine(dir, $"day-{run.State.Day}-{Guid.NewGuid():N}.natural");
                HistoryFile.Save(fileName, "natural", run.Capture());
                return fileName;
            });
            if (ticket != natureTicket) return;
            lastSaved = run.State.Day; sinceSave.Reset(); if (run.Playing) sinceSave.Start();
            natureRecovery.Text = $"Durable day {lastSaved} · {path}";
            if (manual) natureMessage.Text = "Manual pause";
        }
        catch (Exception ex)
        {
            if (ticket == natureTicket)
            {
                run.Pause(); sinceSave.Stop();
                natureRecovery.Text = $"Save failed. {ex.Message} Last checkpoint day {lastSaved}. {run.State.Day - lastSaved} days at risk. Choose a writable folder and retry.";
            }
        }
        finally { if (ticket == natureTicket) writingNatural = false; }
    }

    private async Task ScanNatural()
    {
        if (ValleyLand is not { } source || writingNatural) return;
        int ticket = natureTicket;
        string dir = naturalFolder.Text.Trim();
        naturalList.Clear(); naturalCopies.Clear(); natureRecovery.Text = "Checking replay and geography…";
        try
        {
            var rows = await Task.Run(() =>
            {
                var good = new List<(string File, NaturalCheckpoint Copy)>();
                int bad = 0;
                foreach (string path in Directory.EnumerateFiles(dir, "*.natural"))
                {
                    try
                    {
                        var item = HistoryFile.Read<NaturalCheckpoint>(path, "natural");
                        if (item.Plan.LandId != source.Id) continue;
                        if (item.Plan != NaturalRun.From(source, item.Plan.Cell, item.Plan.Rules)) throw new InvalidDataException();
                        NaturalRun.Resume(item);
                        good.Add((path, item));
                    }
                    catch (Exception) { bad++; }
                }
                return (good, bad);
            });
            if (ticket != natureTicket || !ReferenceEquals(ValleyLand, source)) return;
            naturalList.AddRange(rows.good.OrderByDescending(row => row.Copy.State.Day));
            foreach (var row in naturalList) naturalCopies.AddItem($"Day {row.Copy.State.Day} · {row.Copy.Plan.Cell} · {Path.GetFileName(row.File)}");
            int durable = naturalList.Where(x => x.Copy.Plan == nature?.Plan).Select(x => x.Copy.State.Day).DefaultIfEmpty().Max();
            natureRecovery.Text = $"{naturalList.Count} verified · {rows.bad} damaged copies retained. " +
                (nature == null ? "Choose a verified date." : $"Latest matching day {durable}. Current date exceeds it by {Math.Max(0, nature.State.Day - durable)} days.");
        }
        catch (Exception ex) { if (ticket == natureTicket) natureRecovery.Text = ex.Message + " Choose a readable checkpoint folder."; }
    }

    private void ResumeNatural()
    {
        if (writingNatural || (uint)naturalCopies.Selected >= naturalList.Count) return;
        try
        {
            var row = naturalList[naturalCopies.Selected];
            var copy = HistoryFile.Read<NaturalCheckpoint>(row.File, "natural");
            if (row.Copy != copy || copy.Plan.LandId != ValleyLand?.Id) throw new InvalidDataException("Copy changed. Verify again.");
            var restored = NaturalRun.Resume(copy);
            nature = restored; lastSaved = restored.State.Day; sinceSave.Reset(); natureTicket++;
            monthRow.Clear(); natureLedger.Text = "";
            natureMessage.Text = $"Restored day {lastSaved}. Earlier landscape retained.";
            DrawNature();
        }
        catch (Exception ex) { natureRecovery.Text = ex.Message + " Reverify before resuming."; }
    }
}
