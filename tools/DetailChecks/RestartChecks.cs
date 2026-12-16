using System.Diagnostics;
using System.Reflection;
using Strata.Contracts;
using Strata.Core;
using Strata.Simulation;
using Strata.Storage;

// Each test stops only its own fixture process. The inspector starts without a live simulation.
internal static class RestartChecks
{
    private const int Interruption = 86;
    private const string Opening = "opening";
    private const string Result = "completed";
    private static readonly CountryPlan Plan = new(30, false, CountryEvent.None);

    private static void Launch(string operation, string folder, int boundary, int expected)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
        if (Path.GetFileNameWithoutExtension(start.FileName).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        start.ArgumentList.Add(operation);
        start.ArgumentList.Add(folder);
        start.ArgumentList.Add(boundary.ToString());
        using var child = Process.Start(start) ?? throw new InvalidOperationException("Cannot launch verification child.");
        child.WaitForExit();
        if (child.ExitCode != expected) throw new InvalidDataException($"{operation} returned {child.ExitCode}, expected {expected}.");
    }

    public static void Run(Survey land, LongHistory country)
    {
        var root = Directory.CreateTempSubdirectory("strata-restart-");
        Console.WriteLine($"Restart test files · {root.FullName}");
        var package = SurveyPackage.Create(new SurveyDraft().Capture(land.Seed, land.Center), SurveyMode.Selection,
            (seed, center, rules) => Territory.PreviewSized(seed, center, rules, land.Width, land.Rows));
        if (package.VisibleLand?.Id != country.State.Land) throw new InvalidDataException("Wrong opening land.");
        package.Save(Path.Combine(root.FullName, "region.strata"));
        HistoryFile.Save(Path.Combine(root.FullName, Opening), Opening, country.Save());
        var control = LongHistory.Open(country.Save());
        while (control.State.Year < Plan.Target) control.Step();
        foreach (int year in new[] { 5, 6, 7 })
        {
            var folder = root.CreateSubdirectory($"year-{year}");
            Launch("--stop-worker", folder.FullName, year, Interruption);
            var stages = folder.GetFiles(".strata-*.tmp");
            if (stages.Length != (year == 7 ? 1 : 0)) throw new InvalidDataException("Unexpected staging files.");
            long start = Stopwatch.GetTimestamp();
            Launch("--inspect-worker", folder.FullName, year, 0);
            var duration = Stopwatch.GetElapsedTime(start);
            if (duration.TotalSeconds > 60) throw new TimeoutException("Inspection took longer than 60 seconds.");
            if (HistoryFile.Read<string>(Path.Combine(folder.FullName, Result), Result) != control.Save())
                throw new InvalidDataException("Recovery altered the subsequent history.");
            if (stages.Any(file => !File.Exists(file.FullName))) throw new InvalidDataException("Interrupted stage was removed.");
            Console.WriteLine($"Y{year} fresh-process import, inspection, continuation and exit {duration.TotalMilliseconds:F1} ms");
        }
        // The test exclusively owns this newly allocated scratch tree. Failures leave all evidence intact.
        root.Delete(true);
        Console.WriteLine("Three process interruptions matched the uninterrupted year-30 state.");
    }

    public static void Worker(string operation, string folder, int boundary)
    {
        if (boundary is not (5 or 6 or 7)) throw new ArgumentOutOfRangeException(nameof(boundary));
        string root = Directory.GetParent(folder)!.FullName;
        if (operation == "--stop-worker")
        {
            var opening = LongHistory.Open(HistoryFile.Read<string>(Path.Combine(root, Opening), Opening));
            TimeSpan elapsed = TimeSpan.Zero;
            void Store(CountryCopy copy)
            {
                CountryFiles.Publish(folder, copy.Id, copy.Sequence, CountryRunner.Kind, copy, () =>
                {
                    if (boundary == 7 && copy.Last?.Year == 12) Environment.Exit(Interruption);
                });
            }
            var run = new CountryRunner(opening, Plan, Guid.NewGuid().ToString("N"), Store, () => elapsed);
            run.Pump(5);
            if (boundary == 6)
            {
                run.Pump();
                elapsed = TimeSpan.FromMinutes(15);
                run.Pump(0);
            }
            if (boundary == 7)
            {
                run.Pump(2);
                run.Pause();
                run.Resume(Plan);
                run.Pump(5);
                throw new InvalidOperationException("Pre-publication interruption did not run.");
            }
            run.Pump(2);
            if (run.Year != boundary + 2 || run.VerifiedYear != boundary)
                throw new InvalidOperationException("Unsaved history boundary mismatch.");
            Environment.Exit(Interruption);
        }
        var survey = SurveyPackage.Open(Path.Combine(root, "region.strata"), SurveyMode.Selection, Territory.Preview, Territory.PreviewSized);
        var (path, recovered, _) = CountryFiles.Latest<CountryRunner>(folder, file =>
        {
            var copy = HistoryFile.Read<CountryCopy>(file, CountryRunner.Kind);
            var run = CountryRunner.Recover(copy, c => CountryFiles.Publish(folder, c.Id, c.Sequence, CountryRunner.Kind, c), inspect: true);
            return run.Land == survey.VisibleLand?.Id ? run : null;
        });
        var source = HistoryFile.Read<CountryCopy>(path, CountryRunner.Kind);
        if (source.Trigger != (boundary switch { 5 => "five years", 6 => "15 minutes", _ => "manual pause" }) ||
            recovered.Running || !recovered.Inspecting || recovered.Last?.Year != boundary)
            throw new InvalidDataException("Uninspectable recovery.");
        recovered.Pump(10);
        if (recovered.Year != boundary) throw new InvalidDataException("Inspected copy auto-advanced.");
        Console.WriteLine($"Inspected {source.Trigger} · {recovered.Last}");
        recovered.Resume(Plan);
        recovered.Pump(100);
        if (recovered.Reasons != CountryStop.Target || recovered.Year != Plan.Target ||
            HistoryFile.Read<CountryCopy>(path, CountryRunner.Kind) != source)
            throw new InvalidDataException("Source changed or continuation stopped early.");
        HistoryFile.Save(Path.Combine(folder, Result), Result, recovered.Snapshot);
    }
}
