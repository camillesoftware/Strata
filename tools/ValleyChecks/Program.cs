using Strata.Contracts;
using Strata.Core;
using Strata.Diagnostics;
using Strata.Simulation;
using Strata.Storage;
using System.Security.Cryptography;
using System.Text.Json;

static void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}
static void Reject(Action run, string phrase)
{
    try { run(); }
    catch (InvalidDataException error) when (error.Message.Contains(phrase, StringComparison.OrdinalIgnoreCase)) { return; }
    throw new Exception($"Expected refusal for {phrase}");
}
static string Hash(object v) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(v)));
try
{
    var parent = SurveyPackage.Create(new SurveyDraft().Capture(5062, Territory.Generate(5062, 5).Center),
        SurveyMode.WorldBuilder, Territory.Preview);
    var land = parent.VisibleLand!;
    var d = land.Data;
    var before = Hash(land);
    var sample = PlainSearch.Find(land, new()).Matches.First();
    int anchor = sample.Cell, ore = sample.Ore, amount = d.Stock[ore];
    int saddle = Enumerable.Range(anchor - 2000, 4000).First(i =>
        Math.Abs(i % d.Columns - anchor % d.Columns) is >= 5 and < 15 &&
        d.Height[i] > 90 && d.Height[i - 1] > d.Height[i] && d.Height[i + 1] > d.Height[i] &&
        d.Height[i - d.Columns] < d.Height[i] && d.Height[i + d.Columns] < d.Height[i]);
    Console.WriteLine($"Lock {anchor} · saddle {saddle} · ore {ore} · {amount} units");
    ValleyResult Solve(params ValleyEdit[] edits) => ValleyEditor.Solve(land, new(), new(anchor, edits));
    var a = new ValleyPlan(anchor, [new(Earthwork.Regenerate, anchor, 42)]);
    var b = new ValleyPlan(anchor, [new(Earthwork.Brush, saddle, -40, 500)]);
    var dir = Directory.CreateTempSubdirectory("strata-valley-").FullName;
    ValleyCopy Open(string path, SurveyMode mode = SurveyMode.WorldBuilder) =>
        ValleyFile.Open(path, mode, Territory.Preview, Territory.PreviewSized, ValleyEditor.Solve);
    foreach (var (name, plan) in new[] { ("ring", a), ("saddle", b) })
    {
        var result = Solve(plan.Edits);
        var t = result.Land.Data;
        Check(t.Height[anchor] == d.Height[anchor] && t.Water[anchor] == 0 && t.Slope[anchor] <= 3, "Changed plain");
        Check(!t.Height.SequenceEqual(d.Height) && t.Stock.SequenceEqual(d.Stock), "Inactive or destructive edit");
        Check(WaterBudget.Check(t) == WaterBudget.Check(d), "Lost water");
        var bySink = result.Balances.ToDictionary(x => x.Outlet);
        foreach (var group in Enumerable.Range(0, d.Length).GroupBy(i => result.OutletByCell[i]))
        {
            var basin = bySink[group.Key];
            Check(t.Down[group.Key] < 0 && basin.Cells == group.Count() && basin.Inflow == group.Sum(i => (long)d.Inflow[i]) &&
                basin.Runoff == group.Sum(i => (long)d.Runoff[i]) && basin.StorageChange == 0 &&
                basin.Outflow == t.Flow[group.Key] && basin.Inflow + basin.Runoff == basin.Outflow, "Basin accounting");
            Check(group.All(i => t.Down[i] < 0 ? group.Key == i : result.OutletByCell[t.Down[i]] == group.Key), "Wrong catchment");
        }
        var path = Path.Combine(dir, name + ".valley");
        ValleyFile.Save(path, parent, plan, ValleyEditor.Solve);
        var reopened = Open(path);
        Check(reopened.Parent.PhysicalHash == parent.PhysicalHash && Hash(reopened.Plan) == Hash(plan) &&
            Hash(reopened.Result) == Hash(result), "Replayed variant differs");
        Reject(() => Open(path, SurveyMode.Selection), "World builder");
        try { ValleyFile.Save(path, parent, a, ValleyEditor.Solve); throw new Exception("Overwrite"); } catch (IOException) { }
        var tampered = File.ReadAllBytes(path);
        tampered[20] ^= 1;
        File.WriteAllBytes(path + ".bad", tampered);
        Reject(() => Open(path + ".bad"), "checksum");
        Console.WriteLine($"{name} · {bySink.Count} catchments · {WaterBudget.Check(t)} thousand m³/yr · " +
            $"{Enumerable.Range(0, d.Length).Count(i => t.Down[i] != d.Down[i])} changed edges");
    }
    Check(Open(Path.Combine(dir, "ring.valley")).Result.Land.Id != Open(Path.Combine(dir, "saddle.valley")).Result.Land.Id, "Siblings aliased");
    foreach (int radius in new[] { 100, 500, 2000 })
    {
        var cells = ValleyEditor.Footprint(d, saddle, radius, -40);
        Check(cells.SequenceEqual(ValleyEditor.Footprint(d, saddle, radius, -40)), "Numeric footprint");
        var result = Solve(new ValleyEdit(Earthwork.Brush, saddle, -40, radius));
        Check(cells.All(c => result.Land.Data.Height[c.Cell] == d.Height[c.Cell] + c.Change), "Brush mismatch");
    }
    Reject(() => ValleyEditor.ValidateLock(d, saddle, anchor), "cannot move");
    Reject(() => Solve(new ValleyEdit(Earthwork.Brush, anchor, -40, 100)), "locked");
    Reject(() => Solve(new ValleyEdit(Earthwork.Brush, saddle, 40, 250)), "unsupported");
    Reject(() => Solve(new ValleyEdit(Earthwork.RequireDrain, saddle, saddle + 1)), "ridge");
    ValleyEdit cap = new(Earthwork.InitialLimit, ore, amount), take = new(Earthwork.Extract, ore, amount);
    var depleted = Solve(cap, take, cap, a.Edits[0]).Land.Data;
    Check(depleted.Stock[ore] == 0, "Initial limit refilled depleted stock");
    Check(Solve(new(Earthwork.MaintainMinimum, ore, 3), take).Land.Data.Stock[ore] == 3, "Continuing intervention");
    var untouched = Solve(cap).Land.Data;
    Check(untouched.Flow.SequenceEqual(d.Flow) && untouched.Down.SequenceEqual(d.Down) && untouched.Soil.SequenceEqual(d.Soil), "Stock-only edit changed terrain");
    Check(Hash(land) == before, "Parent mutated");
    Console.WriteLine("VALLEY_OK " + dir);
}
catch (Exception e) { Console.Error.WriteLine(e); Environment.ExitCode = 1; }
