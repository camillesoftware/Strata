using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Strata.Contracts;
using Strata.Core;
using Strata.Simulation;
using Strata.Storage;

internal static class HistoryScale
{
    private const string LandFile = "land.strata", PresentFile = "present.country";
    private const int Years = 500, Present = 300;
    private static double Ms(long start) => Math.Round(Stopwatch.GetElapsedTime(start).TotalMilliseconds, 3);
    private static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static readonly object Hardware = new
    {
        Cpu = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "unknown",
        Cores = Environment.ProcessorCount, OS = Environment.OSVersion.ToString(),
        Runtime = Environment.Version.ToString(), AvailableBytes = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes
    };

    public static int Run(string mode, string seedText, string areaText, string folder)
    {
        if (!uint.TryParse(seedText, out uint seed) || !int.TryParse(areaText, out int area) || area is not (28000 or 240000))
            throw new ArgumentException("Supply a numeric seed and area of 28000 or 240000.");
        using var process = Process.GetCurrentProcess();
        long start = Stopwatch.GetTimestamp();
        var name = $"{seed}-{area}";
        try
        {
            object report = mode == "--history-export"
                ? Export(seed, area, Path.Combine(folder, "offline", name), Path.Combine(folder, "author", name))
                : Inspect(seed, area, Path.Combine(folder, name));
            process.Refresh();
            double totalMs = Ms(start);
            bool within = process.PeakWorkingSet64 <= 24_000_000_000L && totalMs <= TimeSpan.FromHours(72).TotalMilliseconds;
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                Hardware, Seed = seed, Area = area, Mode = mode, TotalMs = totalMs, PeakBytes = process.PeakWorkingSet64,
                WithinBudget = within, Result = report
            }));
            return within ? 0 : 1;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(JsonSerializer.Serialize(new
            {
                Hardware, Seed = seed, Area = area, Mode = mode, TotalMs = Ms(start), PeakBytes = process.PeakWorkingSet64,
                Failure = error.Message
            }));
            return 1;
        }
    }

    private static object Export(uint seed, int area, string destination, string author)
    {
        if (Directory.Exists(destination) || Directory.Exists(author)) throw new IOException("Choose a new benchmark folder.");
        Directory.CreateDirectory(destination);
        Directory.CreateDirectory(author);
        int width = area == 28000 ? 200 : 600, height = area / width;
        long start = Stopwatch.GetTimestamp();
        var setup = new SurveyDraft().Capture(seed, Territory.Generate(seed, 5).Center);
        var package = SurveyPackage.Create(setup, SurveyMode.Selection,
            (s, c, rules) => Territory.PreviewSized(s, c, rules, width, height));
        var land = package.VisibleLand!;
        double physical = Ms(start);

        start = Stopwatch.GetTimestamp();
        var inputs = new WorldInput?[area / 400];
        var options = new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 4) };
        Parallel.For(0, inputs.Length, options, district =>
        {
            // Choose the first channel in local map order, then the first non-marine, non-lake cell.
            int x = district % (width / 20) * 20, y = district / (width / 20) * 20;
            int match = -1;
            for (int j = 0; j < 400; j++)
            {
                int i = (y + j / 20) * width + x + j % 20;
                if (land.Data.Water[i] is 1 or 2) continue;
                if (match < 0) match = i;
                if (land.Data.Water[i] is 3 or 4) { match = i; break; }
            }
            if (match < 0) return;
            var natural = new NaturalRun(NaturalRun.From(land, match, new(seed)));
            natural.Advance(Years * NaturalRun.Year, 16);
            inputs[district] = natural.Arrival;
        });
        double naturalMs = Ms(start);
        int populated = inputs.Count(i => i != null);
        start = Stopwatch.GetTimestamp();
        var history = LongHistory.CountryByDistrict(land, inputs, seed, 8);
        long opening = history.State.Districts.Sum(d => (long)d.People);
        if (opening != populated * 100L) throw new InvalidDataException("Density differs.");
        long scratch = 0;
        CountryCopy? last = null;
        var run = new CountryRunner(history, new(Present, false, CountryEvent.None), Guid.NewGuid().ToString("N"), copy =>
        {
            string path = CountryFiles.Publish(author, copy.Id, copy.Sequence, CountryRunner.Kind, copy);
            scratch += new FileInfo(path).Length;
            last = copy;
        });
        run.Pump(25);
        long pop25 = run.Last!.Population;
        run.Pump(75);
        long pop100 = run.Last!.Population;
        run.Pump(200);
        if (last == null || run.VerifiedYear != Present || run.Reasons != CountryStop.Target || run.Sequence < 60)
            throw new InvalidDataException("Unfinished country run. " + run.Notice);
        double human = Ms(start);

        start = Stopwatch.GetTimestamp();
        var terrain = Path.Combine(destination, LandFile);
        string checkpoint = Path.Combine(destination, PresentFile);
        package.Save(terrain);
        HistoryFile.Save(checkpoint, CountryRunner.Kind, last);
        double export = Ms(start);

        start = Stopwatch.GetTimestamp();
        var reference = LongHistory.Open(last.History);
        for (int i = 0; i < 10; i++) reference.Step();
        string expected = Hash(reference.Save());
        for (int i = 0; i < 90; i++) reference.Step();
        string future = Path.Combine(author, "reference.history");
        HistoryFile.Save(future, "reference", reference.Save());
        double referenceMs = Ms(start);
        if (run.Snapshot != last.History) throw new InvalidOperationException("Reference modified present.");
        return new
        {
            PhysicalMs = physical, NatureMs = naturalMs, HumanWithSavesMs = human, ExportMs = export, ReferenceMs = referenceMs,
            NatureMsPerDecade = naturalMs / 50, HumanMsPerDecade = human / 30, ReferenceMsPerDecade = referenceMs / 10,
            Districts = inputs.Length, NaturalHistories = populated, Workers = options.MaxDegreeOfParallelism,
            Pop0 = opening, Pop25 = pop25, Pop100 = pop100, Pop300 = run.Last!.Population,
            Pop400 = reference.State.Districts.Sum(d => (long)d.People),
            TerrainBytes = new FileInfo(terrain).Length, PresentBytes = new FileInfo(checkpoint).Length,
            Checkpoints = run.Sequence, CheckpointBytes = scratch, ReferenceBytes = new FileInfo(future).Length,
            Year310Digest = expected
        };
    }

    private static object Inspect(uint seed, int area, string folder)
    {
        long start = Stopwatch.GetTimestamp();
        var package = SurveyPackage.Open(Path.Combine(folder, LandFile), SurveyMode.Selection, Territory.Preview, Territory.PreviewSized);
        Survey land = package.VisibleLand ?? throw new InvalidDataException("Missing visible land.");
        var copy = HistoryFile.Read<CountryCopy>(Path.Combine(folder, PresentFile), CountryRunner.Kind);
        var recovered = CountryRunner.Recover(copy, _ => throw new InvalidOperationException("Unexpected import write."), inspect: true);
        if (land.Id != recovered.Land || land.Seed != seed || land.Data.Length != area ||
            recovered.Year != Present || recovered.Reasons != CountryStop.Target || recovered.Last == null)
            throw new InvalidDataException("Benchmark country, opening date or physical source differs.");
        var continuation = LongHistory.Open(recovered.Snapshot);
        if (continuation.State.Districts.Length != area / 400 || continuation.State.Founders != seed ||
            continuation.State.Weather != seed || continuation.State.LossPercent != 8)
            throw new InvalidDataException("District count or assumptions differ.");
        double import = Ms(start);
        start = Stopwatch.GetTimestamp();
        for (int year = 0; year < 10; year++) continuation.Step();
        double continued = Ms(start);
        string digest = Hash(continuation.Save());
        if (continuation.State.Year != 310 || recovered.Snapshot != copy.History) throw new InvalidDataException("Present changed.");
        return new
        {
            ImportMs = import, ContinuedMsPerDecade = continued,
            Pop300 = recovered.Last.Population, Pop310 = continuation.State.Districts.Sum(d => (long)d.People),
            Year310Digest = digest
        };
    }
}
