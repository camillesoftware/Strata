using System.Diagnostics;
using Strata.Contracts;
using Strata.Simulation;
using Strata.Storage;

static void Check(bool condition, string reason)
{
    if (!condition) throw new InvalidOperationException(reason);
}
const uint seed = 5062;
if (args is ["--stop-worker" or "--inspect-worker", var folderPath, var boundary])
{
    RestartChecks.Worker(args[0], folderPath, int.Parse(boundary));
    return;
}
var land = Territory.PreviewSized(seed, Territory.Generate(seed, 5).Center, new TerrainRules(), 200, 140);
int cell = Array.FindIndex(land.Data.Water, w => w is 3 or 4);
var nature = new NaturalRun(NaturalRun.From(land, cell, new(seed)));
nature.Advance(500 * NaturalRun.Year, 16);
var country = LongHistory.Country(land, nature.Arrival, seed, 8);
if (args is ["--interruptions"])
{
    RestartChecks.Run(land, country);
    return;
}
if (args is ["--real-time"])
{
    // Keep this optional. A single wall-clock threshold takes a real quarter hour.
    var folder = Directory.CreateTempSubdirectory("strata-wall-clock-");
    string filename = Path.Combine(folder.FullName, "timed.country");
    var watch = Stopwatch.StartNew();
    var timed = new CountryRunner(country, new(30, false, CountryEvent.None), Guid.NewGuid().ToString("N"),
        copy => HistoryFile.Save(filename, CountryRunner.Kind, copy));
    timed.Pump(1);
    Console.WriteLine($"Waiting for the wall clock at year {timed.Year} in {folder.FullName}");
    while (timed.Sequence == 0 && timed.Running && watch.Elapsed < TimeSpan.FromMinutes(16))
    {
        Thread.Sleep(200);
        timed.Pump(0);
    }
    var copy = HistoryFile.Read<CountryCopy>(filename, CountryRunner.Kind);
    var verified = CountryRunner.Recover(copy, _ => throw new Exception("Unexpected write during recovery."));
    Check(watch.Elapsed.TotalMinutes >= 15 && copy.Trigger == "15 minutes" && timed.Sequence == 1 &&
        verified.Year == 1 && verified.Snapshot == timed.Snapshot, "Wall clock checkpoint failed.");
    Console.WriteLine($"Real-time recovery passed at {watch.Elapsed.TotalSeconds:F3} seconds, year {verified.Year}.");
    File.Delete(filename);
    folder.Delete();
    return;
}
// The shared-reach opening is unchanged if each district receives the same values.
var inputs = new WorldInput?[land.Width * land.Rows / 400];
for (int i = 0; i < land.Data.Length; i++)
{
    if (land.Data.Water[i] is 1 or 2) continue;
    int district = i / land.Width / 20 * (land.Width / 20) + i % land.Width / 20;
    inputs[district] ??= nature.Arrival with { Cell = i };
}
Check(LongHistory.CountryByDistrict(land, inputs, seed, 8).Save() == country.Save(), "Single-reach compatibility.");
int index = Array.FindIndex(inputs, p => p != null);
var reading = inputs[index]!;
inputs[index] = reading with { Forest = reading.Forest < 500 ? 1000 : 0 };
var changed = LongHistory.CountryByDistrict(land, inputs, seed, 8);
Check(country.State.Districts.Zip(changed.State.Districts).Count(p => p.First != p.Second) == 1 &&
    country.State.Districts[index].Forest != changed.State.Districts[index].Forest, "Local change was not isolated.");
foreach (var invalid in new WorldInput?[] { null, reading with { Seed = seed + 1 },
    reading with { NaturalDay = 499 * NaturalRun.Year }, reading with { Cell = -1 },
    inputs.First(p => p != null && p.Cell != reading.Cell) })
{
    inputs[index] = invalid;
    try { LongHistory.CountryByDistrict(land, inputs, seed, 8); throw new Exception("Invalid reach accepted."); }
    catch (ArgumentException) { }
}
try { LongHistory.CountryByDistrict(land, [], seed, 8); throw new Exception("Empty district list accepted."); }
catch (ArgumentException) { }

var market = Settlements.Begin(new(land.Id, seed, 100, 2000, 2, 50, 50, "bank")).WithTrade(1, TradeTerms.Credit);
Check(market.Freight.Advance(2) && market.Freight.InTransit, "No moving carrier.");
var source = new PresentInput(land.Id, seed, nature.State.Day, 21, 100, "", "", false, market.Save(), 50, "bank",
    NaturalSave: System.Text.Json.JsonSerializer.Serialize(nature.Capture()));
var detail = new RegionalDetail(source, Shipment.Open(market.Freight.Save()));
var original = detail.Inspect(true);
Check(original.Cargo > 0 && original.Debt > 0, "No live debt.");
var light = detail.Fork(RegionProfile.Preview(Fidelity.Lightweight), "Grouped banks");
Check(light.FirstEffect == 3 && detail.FirstEffect == null, "Unlabelled first effect");
foreach (var mode in Enum.GetValues<Fidelity>())
    Check(RegionProfile.Preview(mode, 1, 2, 3, 4, 5, 6).Rules.Length == 6, "Missing regional layer");
for (int i = 0; i < 8; i++)
{
    var grouped = light.Inspect(false, true);
    Check((light.Inspect(true) with { Detail = grouped.Detail }) == grouped &&
        grouped.Carrier == original.Carrier && grouped.Elapsed == original.Elapsed + i && light.ShipmentSave == detail.ShipmentSave,
        "Inspection changed obligations.");
    light.Advance(1, 4);
    detail.Advance(1);
}
light.Advance(22, 16);
detail.Advance(22);
Check(light.ShipmentSave == detail.ShipmentSave && light.Inspect(false).Receipts == 1 &&
    light.Evaluations < detail.Evaluations && market.Freight.Day == 2, "Detail changed shipment or sibling.");
Check(original.Elapsed == 1 && light.Inspect(true).Elapsed == Shipment.Open(detail.ShipmentSave).ArrivalDay - 1,
    "Journey elapsed before dispatch or after receipt.");
Console.WriteLine($"Carrier {original.Carrier}, day {light.Day}, one delivery, evaluations {light.Evaluations}/{detail.Evaluations}");

var dir = Directory.CreateTempSubdirectory("strata-detail-");
string identity = Guid.NewGuid().ToString("N");
var elapsed = TimeSpan.Zero;
var plan = new CountryPlan(30, false, CountryEvent.None);
int attempts = 0;
bool interrupt = false;
string FileName(int index) => Path.Combine(dir.FullName, $"{index:D4}.country");
void Save(CountryCopy copy)
{
    attempts++;
    HistoryFile.Save(FileName(copy.Sequence), CountryRunner.Kind, copy, () =>
    {
        if (interrupt) throw new IOException("Interrupted before publication.");
    });
}
CountryRunner Recover(int index)
{
    var timer = Stopwatch.StartNew();
    var copy = HistoryFile.Read<CountryCopy>(FileName(index), CountryRunner.Kind);
    var restored = CountryRunner.Recover(copy, Save, () => elapsed);
    Check(restored.Last?.Year == restored.Year && restored.Snapshot == copy.History &&
        timer.Elapsed.TotalSeconds <= 60, "Restored view differs or exceeds budget.");
    Console.WriteLine($"Recovery #{index} at Y{restored.Year} via {copy.Trigger} · {timer.Elapsed.TotalMilliseconds:F3} ms");
    return restored;
}
try
{
    var runner = new CountryRunner(country, plan, identity, Save, () => elapsed);
    runner.Pump(4);
    Check(attempts == 0, "Premature checkpoint.");
    runner.Pump(1);
    runner.Pump(2);
    runner = Recover(1);
    Check(runner.Year == 5, "Five-year threshold.");
    runner.Pump(1);
    elapsed = TimeSpan.FromMinutes(15);
    runner.Pump(0);
    runner.Pump(2);
    runner = Recover(2);
    Check(runner.Year == 6, "15-minute threshold.");
    runner.Pump(1);
    runner.Pause();
    runner.Resume(plan);
    interrupt = true;
    runner.Pump(10);
    Check(runner.Year == 12 && runner.Reasons == CountryStop.Storage && !File.Exists(FileName(4)), "Save interruption");
    runner = Recover(3);
    Check(runner.Year == 7 && runner.Reasons == CountryStop.Manual, "Manual pause.");
    runner.Resume(plan);
    runner.Pump(5);
    var held = runner.Snapshot;
    interrupt = false;
    runner.Retry();
    Check(runner.Snapshot == held && runner.VerifiedYear == 12, "Retry recommitted.");
    bool refused = false;
    try { runner.Retry(); } catch (InvalidOperationException) { refused = true; }
    Check(refused, "Unbounded retry.");
    runner.Pump(300);
    var baseline = LongHistory.Open(country.Save());
    while (baseline.State.Year < 30) baseline.Step();
    Check(runner.Snapshot == baseline.Save() && runner.Reasons == CountryStop.Target, "Paid work changed.");
    File.WriteAllText(FileName(99), "damaged");
    try { HistoryFile.Read<CountryCopy>(FileName(99), CountryRunner.Kind); throw new Exception("Corrupt file accepted."); }
    catch (InvalidDataException) { Check(File.Exists(FileName(99)), "Removed damaged file."); }
    Console.WriteLine($"Districts {country.State.Districts.Length}, saved bytes {dir.GetFiles().Sum(f => f.Length)}");

    var isolated = dir.CreateSubdirectory("catalogue");
    string Publish(CountryCopy copy) =>
        CountryFiles.Publish(isolated.FullName, copy.Id, copy.Sequence, CountryRunner.Kind, copy);
    var initial = HistoryFile.Read<CountryCopy>(FileName(1), CountryRunner.Kind);
    string first = Publish(initial);
    Check(first == Publish(initial), "Acknowledgement retry changed path.");
    string broken = Path.Combine(isolated.FullName, $"{initial.Id}-00002.country");
    File.WriteAllText(broken, "partial");
    File.SetLastWriteTimeUtc(broken, File.GetLastWriteTimeUtc(first).AddSeconds(2));
    var (file, inspected, rejected) = CountryFiles.Latest<CountryRunner>(isolated.FullName, path =>
        CountryRunner.Recover(HistoryFile.Read<CountryCopy>(path, CountryRunner.Kind), copy => Publish(copy), inspect: true));
    inspected.Pump(10);
    Check(file == first && rejected == 1 && inspected.Year == 5 && !inspected.Running, "Unverified file or unrequested progress.");
    inspected.Resume(plan);
    inspected.Pause();
    inspected.Pause();
    Check(inspected.Sequence == 1 && isolated.GetFiles().Length == 3 && File.ReadAllText(broken) == "partial" &&
        HistoryFile.Read<CountryCopy>(first, CountryRunner.Kind) == initial, "Recovery collision or duplicate pause.");
    var damaged = initial with { Last = initial.Last! with { Methods = -1 } };
    try { CountryRunner.Recover(damaged, Save); throw new Exception("Invalid census accepted."); }
    catch (InvalidDataException) { }

    elapsed = TimeSpan.Zero;
    var saved = new List<CountryCopy>();
    var boundaryRun = new CountryRunner(country, plan, identity, saved.Add, () => elapsed);
    boundaryRun.Pump(4);
    elapsed = TimeSpan.FromMinutes(15) - TimeSpan.FromTicks(1);
    boundaryRun.Pump(0);
    Check(saved.Count == 0, "Timer fired before 15 minutes.");
    try { boundaryRun.Resume(plan); throw new Exception("Running timer was reset."); }
    catch (InvalidOperationException) { }
    elapsed += TimeSpan.FromTicks(1);
    boundaryRun.Pump(0);
    boundaryRun.Pump(5);
    Check(saved is [{ Trigger: "15 minutes", Last.Year: 4 }, { Trigger: "five years", Last.Year: 9 }],
        "Five-year clock did not restart after timed save.");
}
finally { dir.Delete(true); }

var hungry = new LongHistory(country.State with { LossPercent = 100 });
var publications = new List<CountryCopy>();
var newWatch = new CountryRunner(hungry, new(1, false, CountryEvent.None), identity, publications.Add);
newWatch.Pump();
newWatch.Resume(new(29, true, CountryEvent.None));
newWatch.Pause();
Check(CountryRunner.Recover(publications.Last(), publications.Add).Reasons == CountryStop.Manual,
    "A new shortage watch was incorrectly applied to an earlier reading.");
var invalidWrite = new CountryRunner(country, plan, identity, _ => throw new System.Text.Json.JsonException("Invalid bytes."));
invalidWrite.Pump(12);
invalidWrite.Pump(12);
Check(invalidWrite.Reasons == CountryStop.Integrity && invalidWrite.Sequence == 0 && invalidWrite.Year == 5,
    "Malformed readback allowed progress.");
foreach (var reason in new[] { CountryStop.Target, CountryStop.Shortage, CountryStop.SelectedEvent,
    CountryStop.Integrity, CountryStop.Target | CountryStop.Shortage | CountryStop.SelectedEvent | CountryStop.Integrity })
{
    int writes = 0;
    var config = new CountryPlan(reason.HasFlag(CountryStop.Target) ? 1 : 25, reason.HasFlag(CountryStop.Shortage),
        reason.HasFlag(CountryStop.SelectedEvent) ? CountryEvent.Spoilage : CountryEvent.None);
    var trial = new CountryRunner(hungry, config, identity, _ => writes++, validate: _ => !reason.HasFlag(CountryStop.Integrity));
    trial.Pump(25);
    trial.Pause();
    trial.Pump(4);
    Check(trial.Year == 1 && trial.Reasons == reason && writes == (reason.HasFlag(CountryStop.Integrity) ? 0 : 1),
        $"Stop {reason} got {trial.Reasons}.");
}
Console.WriteLine("Detail and unattended checks passed.");
