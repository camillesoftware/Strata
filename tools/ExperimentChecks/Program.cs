using System.Diagnostics;
using System.Globalization;
using Strata.Contracts;
using Strata.Core;
using Strata.Simulation;
using Strata.Storage;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
static void Assert(bool condition, string reason)
{
    if (!condition) throw new InvalidDataException(reason);
}

if (args is ["--scale", var seedText, var areaText] && uint.TryParse(seedText, out uint seed) &&
    int.TryParse(areaText, out int area) && area is 28000 or 240000)
{
    Measure(seed, area);
    return;
}
if (args.Length > 0 && args is not ["--report"]) throw new ArgumentException("Use --report or --scale SEED 28000|240000.");

var world = new WorldInput("experiment", 5062, 500, 23, 130, 580, 30, 45, 5);
var community = new CommunityInput(world.LandId, world.Seed, 800, 72000, 48, world.Water, world.Soil, "eight hundred founders");
var batch = MatchedTrials.Run(world, community, 5062, 9173, 8, 28);
Console.WriteLine(batch.Summary);
Assert(batch.Pairs.Length == 10 && batch.Outcomes.Count() == 20, "Sample size");
foreach (var pair in batch.Pairs)
{
    Assert(pair.A.FounderSeed == pair.B.FounderSeed && pair.A.WeatherSeed == pair.B.WeatherSeed &&
        pair.A.Loss != pair.B.Loss && pair.A.Opening == pair.B.Opening, "Mismatch");
    Assert(pair.A.Samples.Select(r => r.Year).SequenceEqual(new[] { 25, 100, 300 }) &&
        pair.B.Samples.Length == 3 && pair.Divergence.Contains("First difference Y1,"), "Missing comparison");
    if (args.Length > 0)
    {
        foreach (var arm in new[] { pair.A, pair.B })
        {
            Console.WriteLine(arm.Summary);
            foreach (var row in arm.Samples) Console.WriteLine(row);
        }
        Console.WriteLine(pair.Divergence);
    }
}
var empty = MatchedTrials.Run(world, community with { Residents = 0, Food = 0, Potters = 0 }, 7, 6, 1, 2);
Assert(empty.Outcomes.All(t => t.Samples.Length == 3 && t.Samples.All(r => r.Population == 0 &&
    r.MasterShare == null && r.SpecialistShare == null)), "Empty histories");
var failed = MatchedTrials.Run(world, community with { LandId = "other" }, 1, 2, 1, 2);
Assert(failed.Outcomes.Count(t => t.Failure.Length > 0) == 20 && failed.Pairs.All(p =>
    p.Divergence.Contains("Missing evidence")), "Failed denominator");
var history = LongHistory.Regional(world, community, 5062, 9173, 8);
try { _ = new LongHistory(history.State with { Year = 500 }); throw new Exception("Invalid year accepted."); }
catch (ArgumentException) { }
for (int year = 1; year <= 100; year++) history.Step();
var copy = LongHistory.Open(history.Save());
for (int year = 101; year <= 300; year++)
{
    var next = history.Step();
    Assert(copy.Step() == next, "Restored mismatch");
    if (year == 300) Assert(next == batch.Pairs[0].A.Samples[^1], "Paired reproducibility");
}
Console.WriteLine("PASS · 10 paired histories, 20 empty, 20 invalid, resumed years 101–300.");

static void Measure(uint seed, int area)
{
    using var process = Process.GetCurrentProcess();
    var directory = Directory.CreateTempSubdirectory("strata-history-");
    var terrain = Path.Combine(directory.FullName, "land.strata");
    var save = Path.Combine(directory.FullName, "present.txt");
    var future = Path.Combine(directory.FullName, "reference.txt");
    var checkpoints = Path.Combine(directory.FullName, "checkpoint.txt");
    int columns = area == 28000 ? 200 : 600, rows = area / columns;
    Console.WriteLine($"seed={seed} area={area} cpu={Environment.ProcessorCount} runtime={Environment.Version} " +
        $"os={Environment.OSVersion} availableBytes={GC.GetGCMemoryInfo().TotalAvailableMemoryBytes}");
    var elapsed = Stopwatch.StartNew();
    var stage = Stopwatch.StartNew();
    void Report(string operation, int decades = 0)
    {
        double ms = stage.Elapsed.TotalMilliseconds;
        Console.WriteLine($"{operation}={ms:F2}ms" + (decades > 0 ? $" msPerDecade={ms / decades:F3}" : ""));
        stage.Restart();
    }
    try
    {
        var center = Territory.Generate(seed, 5).Center;
        var setup = new SurveyDraft().Capture(seed, center);
        var package = SurveyPackage.Create(setup, SurveyMode.Selection,
            (s, c, rules) => Territory.PreviewSized(s, c, rules, columns, rows));
        var land = package.VisibleLand!;
        Assert(land.Data.Length == area, "Extent mismatch");
        Report("physicalWithCenterSearch");
        int cell = Array.FindIndex(land.Data.Water, water => water is 3 or 4);
        if (cell < 0) cell = Array.FindIndex(land.Data.Water, water => water == 0);
        if (cell < 0) throw new InvalidOperationException("No non-marine representative cell.");
        var natural = new NaturalRun(NaturalRun.From(land, cell, new(seed)));
        natural.Advance(500 * NaturalRun.Year, 16);
        Assert(natural.Arrival.NaturalYears == 500, "Short natural history");
        Report("natural", 50);
        var country = LongHistory.Country(land, natural.Arrival, seed, 8);
        long opening = country.State.Districts.Sum(d => (long)d.People);
        var readings = new List<HistoryReading>();
        long checkpointBytes = 0;
        for (int year = 1; year <= 300; year++)
        {
            readings.Add(country.Step());
            if (year % 5 == 0)
            {
                File.WriteAllText(checkpoints, country.Save());
                checkpointBytes += new FileInfo(checkpoints).Length;
            }
        }
        Report("humanAndScratchCheckpoints", 30);
        string clean = country.Save();
        package.Save(terrain);
        File.WriteAllText(save, clean);
        Report("export");
        var reopened = SurveyPackage.Open(terrain, SurveyMode.Selection, Territory.Preview, Territory.PreviewSized);
        var imported = LongHistory.Open(File.ReadAllText(save));
        Assert(reopened.VisibleLand!.Id == imported.State.Land && imported.Save() == clean, "Import mismatch.");
        Report("sameMachineImport");
        var reference = LongHistory.Open(clean);
        for (int y = 0; y < 100; y++) reference.Step();
        File.WriteAllText(future, reference.Save());
        Assert(country.Save() == clean, "Reference modified present");
        Report("referenceAndSave", 10);
        for (int y = 0; y < 10; y++) imported.Step();
        Report("continuedPlay", 1);
        var control = LongHistory.Open(clean);
        for (int y = 0; y < 10; y++) control.Step();
        Assert(imported.Save() == control.Save(), "Continuation diverged.");
        process.Refresh();
        long peak = process.PeakWorkingSet64;
        Console.WriteLine($"districts={country.State.Districts.Length} cell={cell} pop0={opening} " +
            $"pop25={readings[24].Population} pop100={readings[99].Population} pop300={readings[^1].Population} " +
            $"pop400={reference.State.Districts.Sum(c => (long)c.People)}");
        Console.WriteLine($"terrainBytes={new FileInfo(terrain).Length} presentBytes={new FileInfo(save).Length} " +
            $"referenceBytes={new FileInfo(future).Length} cumulativeScratchWriteBytes={checkpointBytes} " +
            $"peakBytes={peak} totalSeconds={elapsed.Elapsed.TotalSeconds:F3} " +
            $"budget={(peak <= 24000000000L && elapsed.Elapsed.TotalHours <= 72 ? "within" : "MISSED")}");
        Console.WriteLine("Clean-machine import, rendered play and ten-minute p95 unmeasured.");
    }
    catch
    {
        Console.Error.WriteLine($"FAILED seed {seed}, {area} km2. Evidence retained in {directory.FullName}.");
        throw;
    }
    foreach (var path in new[] { terrain, save, future, checkpoints }) File.Delete(path);
    directory.Delete();
}
