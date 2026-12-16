using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Strata.Contracts;
using Strata.Core;
using Strata.Diagnostics;
using Strata.Simulation;
using Strata.Storage;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args is ["--history-export" or "--history-import", var seedArg, var areaArg, var folderArg])
    return HistoryScale.Run(args[0], seedArg, areaArg, folderArg);
if (args.Length != 2 || !int.TryParse(args[0], out int columns) || !int.TryParse(args[1], out int rows) ||
    (columns, rows) is not ((200, 140) or (600, 400)))
{
    Console.Error.WriteLine("Run each extent in a fresh process: ScaleChecks 200 140 or ScaleChecks 600 400");
    return 2;
}

const uint seed = 5062;
var center = new Position(-8, -126.75);
var setup = new SurveyDraft().Capture(seed, center);
var root = Directory.CreateTempSubdirectory("strata-scale-");
var path = Path.Combine(root.FullName, "survey.strata");
using var process = Process.GetCurrentProcess();
Console.WriteLine($"pid={process.Id} runtime={Environment.Version} logicalCpus={Environment.ProcessorCount} seed={seed} center={center.Lat},{center.Lon} km2={columns * rows}");
try
{
    long timer = Stopwatch.GetTimestamp();
    var source = SurveyPackage.Create(setup, SurveyMode.Selection,
        (s, c, rules) => Territory.PreviewSized(s, c, rules, columns, rows));
    Report("construct", timer);
    var before = Land(source);

    timer = Stopwatch.GetTimestamp();
    source.Save(path);
    Report("save", timer);
    string digest = FileDigest(path);
    Console.WriteLine($"fileBytes={new FileInfo(path).Length} fileSha256={digest}");

    timer = Stopwatch.GetTimestamp();
    var reopened = SurveyPackage.Open(path, SurveyMode.Selection, Territory.Preview, Territory.PreviewSized);
    Report("reload", timer);
    var after = Land(reopened);
    Require(FileDigest(path) == digest, "Reopening changed the source file.");
    Require(source.PhysicalHash is { Length: 64 } && source.PhysicalHash == reopened.PhysicalHash &&
        source.Created == reopened.Created && before.Id == after.Id &&
        before.Projection == after.Projection && before.BufferKm == after.BufferKm, "Package identity changed.");
    Console.WriteLine($"id={after.Id} physicalSha256={reopened.PhysicalHash}");

    var fields = typeof(Grid).GetProperties().Where(p => p.PropertyType == typeof(int[])).ToArray();
    Require(fields.Length >= 35, "Missing physical fields.");
    foreach (var field in fields)
    {
        var a = (int[])field.GetValue(before.Data)!;
        var b = (int[])field.GetValue(after.Data)!;
        Require(!ReferenceEquals(a, b) && a.Length == columns * rows && a.AsSpan().SequenceEqual(b),
            $"Changed or aliased {field.Name} grid.");
    }
    Require(before.Start == after.Start && JsonSerializer.Serialize(before.Legend) == JsonSerializer.Serialize(after.Legend) &&
        JsonSerializer.Serialize(before.Sites) == JsonSerializer.Serialize(after.Sites) &&
        JsonSerializer.Serialize(before.Routes) == JsonSerializer.Serialize(after.Routes),
        "Legend, recommendation, site or route changed.");
    long input = WaterBudget.Check(before.Data);
    Require(input > 0 && WaterBudget.Check(after.Data) == input, "Water budget changed or empty.");
    Console.WriteLine($"fields={fields.Length} sites={after.Sites.Length} routes={after.Routes.Length} inputAndOutputThousandM3PerYear={input}");
    AuditWindows(after);
}
catch
{
    Console.Error.WriteLine($"Failed. Evidence retained in {root.FullName}");
    throw;
}
File.Delete(path);
root.Delete();
Console.WriteLine("PASS: physical round trip and internal window boundaries.");
return 0;

Survey Land(SurveyPackage package)
{
    var land = package.VisibleLand ?? throw new InvalidDataException("Selection returned no terrain.");
    Require(land.Seed == seed && land.Center == center && land.CellKm == 1 && land.Width == columns && land.Rows == rows &&
        land.Data.Columns == columns && land.Data.RowCount == rows && land.Data.Length == columns * rows,
        "Incorrect physical extent or location.");
    return land;
}

void Report(string operation, long start)
{
    double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    process.Refresh();
    // Peak is cumulative per process. The original stays in memory for comparison.
    Console.WriteLine($"{operation} ms={elapsed:F2} residentBytes={process.WorkingSet64} peakToDateBytes={process.PeakWorkingSet64}");
}

static string FileDigest(string path)
{
    using var stream = File.OpenRead(path);
    return Convert.ToHexStringLower(SHA256.HashData(stream));
}

static void Require(bool ok, string reason)
{
    if (!ok) throw new InvalidDataException(reason);
}

// Cut the original graph into adjoining 25 x 20 km views. Each window has to
// balance separately. Never regenerate a neighbour or treat a cut as a sink.
static void AuditWindows(Survey land)
{
    const int width = 25, height = 20;
    var d = land.Data;
    int w = d.Columns, h = d.RowCount;
    int Window(int i) => (i / w / height) * (w / width) + i % w / width;
    long[] balances = new long[(w / width) * (h / height)];
    int changes = 0, pairs = 0, links = 0, unknownOutlets = 0, walked = 0;
    long transfer = 0;
    void Adjacent(int i, int j)
    {
        if (Window(i) == Window(j)) return;
        pairs++;
        if (d.Rock[i] != d.Rock[j]) changes++;
        Require(Territory.Step(d, i, j) == Territory.Step(d, j, i), "Asymmetric walking edge.");
    }

    for (int i = 0; i < d.Length; i++)
    {
        int x = i % w, y = i / w, j = d.Down[i], region = Window(i);
        if (x + 1 < w) Adjacent(i, i + 1);
        else if (i + 1 < d.Length) Require(Territory.Step(d, i, i + 1) == 0, "Walking edge wrapped to next row.");
        if (y + 1 < h) Adjacent(i, i + w);
        else Require(Territory.Step(d, i, x) == 0, "Walking edge wrapped to first row.");

        bool perimeter = x == 0 || y == 0 || x == w - 1 || y == h - 1;
        Require(perimeter || (j != -2 && d.Inflow[i] == 0), "Artificial internal outlet or inflow.");
        balances[region] += (long)d.Runoff[i] + d.Inflow[i];
        if (j < 0)
        {
            if (j == -2) unknownOutlets++;
            balances[region] -= d.Flow[i];
        }
        else if (region != Window(j))
        {
            links++;
            transfer += d.Flow[i];
            balances[region] -= d.Flow[i];
            balances[Window(j)] += d.Flow[i];
        }
    }

    var sites = land.Sites.ToDictionary(s => s.Id, s => s.Cell);
    foreach (var route in land.Routes)
    {
        var path = route.Path;
        Require(path.Length > 1 && path[0] == sites[route.From] && path[^1] == sites[route.To], "Incorrect endpoints.");
        int minutes = 0;
        for (int k = 1; k < path.Length; k++)
        {
            int i = path[k - 1], j = path[k];
            int step = Territory.Step(d, i, j);
            Require(step > 0 && Math.Abs(i % w - j % w) <= 1 && Math.Abs(i / w - j / w) <= 1, "Illegal route step.");
            if (Window(i) != Window(j)) walked++;
            minutes += step;
        }
        Require(minutes == route.Minutes && route.Crossings.SequenceEqual(path.Where(i => d.Water[i] is 3 or 4)),
            "Incorrect walking time or water crossings.");
    }

    Console.WriteLine($"windows={balances.Length} seamPairs={pairs} rockChanges={changes} drainageLinks={links} transferredThousandM3PerYear={transfer} routeStepsAcrossCuts={walked} unknownOutlets={unknownOutlets}");
    Require(balances.All(v => v == 0), "A window lost or created water.");
    Require(pairs == (w / width - 1) * h + (h / height - 1) * w && changes > 0 &&
        links > 0 && transfer > 0 && walked > 0 && unknownOutlets > 0, "Boundary evidence incomplete.");
}
