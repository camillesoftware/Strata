using System.Diagnostics;
using Strata.Contracts;
using Strata.Core;
using Strata.Simulation;
using Strata.Storage;

static void Require(bool ok, string reason)
{
    if (!ok) throw new InvalidOperationException(reason);
}
var setup = new SurveyDraft().Capture(5062, new Position(-8, -126.75));
var package = SurveyPackage.Create(setup, SurveyMode.Selection, Territory.Preview);
var s = package.VisibleLand!;
Require(package.PhysicalHash == "5b127b1cd9387755ba6bd6a2768254bf9731351d9738d1bef8ca396899934444", "Changed strait bytes.");
var (coarse, fine) = Crossing.Samples(s);
Require(coarse.Cells.Select(c => c.Id).SequenceEqual([140506, 141226]) && coarse.Cells.Select(c => c.Height).SequenceEqual([16, 52]) && coarse.SharedEdge, "720 samples");
Require(fine.Cells.Select(c => c.Height).SequenceEqual([-4, 359, -178, 142, 14, -26, -61, -277]) && !fine.SharedEdge, "1440 samples");
foreach (var (a, b, count) in new[] { (29000, 51000, 31799), (51000, 29000, 28528) })
{
    var blocked = Crossing.Walk(s, a, b);
    Require(blocked.State == Passage.Blocked && blocked.Reached == count && blocked.Barrier == 32200 && blocked.Path.Length == 0, "Incorrect component.");
    Require(s.Data.Height[32200] == -6 && s.Data.Water[32200] == 1, "Barrier is not sea.");
}
Require(Crossing.Walk(s, 32200, 51000).State == Passage.Inaccessible, "Blocked endpoint.");
Require(Crossing.Walk(s, 29000, 29000).Path.SequenceEqual([29000]), "Stationary traveller.");
var walk = Crossing.Walk(s, 11220, 6474);
Require(walk.State == Passage.Passable && walk.Path.Length == 55 && walk.Minutes == 1375, "Missing corridor.");
int total = 0;
for (int n = 1; n < walk.Path.Length; n++)
{
    int step = Territory.Step(s.Data, walk.Path[n - 1], walk.Path[n]);
    Require(step > 0, "Illegal step.");
    total += step;
}
Require(total == 1375 && walk.Path.Zip(walk.Path.Skip(1)).Contains((7639, 7240)) && Territory.Step(s.Data, 7639, 7240) == 30, "Cross-edge cost.");
Require(Territory.Step(s.Data, 399, 400) == 0 && Territory.Step(s.Data, 0, -1) == 0, "Row wrap.");
var west = Footprint.Rectangle(s, 0, 0, 40, 200);
var east = Footprint.Rectangle(s, 40, 0, 360, 200);
Require(west.Inlets.Where(i => i.From >= 0).Sum(i => i.Flow) == 107379 && east.Inlets.Where(i => i.From >= 0).Sum(i => i.Flow) == 97256, "Adjoining drainage lost.");
var window = Footprint.Rectangle(s, 28, 13, 25, 20);
Require(window.Area == 500 && window.Land == 498 && window.Water == 2 && window.Runoff == 39158 && window.Incoming == 11227 && window.Outgoing == 50385, "Window budget.");
Require(window.Inlets.Length == 16 && window.Inlets[0] == new Inlet(8427, 8028, 5724), "Inlet names or order.");
var islands = Footprint.Islands(s);
Require(islands.Contains(47817) && islands.Contains(59108) && !islands.Contains(32200), "Sea-bounded islands.");
Require(Crossing.Walk(s, 47817, 59108, islands).State != Passage.Passable, "Artificial island shortcut.");
var shape = Footprint.Union(s, [new(28, 13, 25, 20), new(28, 13, 40, 10)]);
Require(shape.Area == 650 && shape.Runoff + shape.Incoming == shape.Outgoing, "Irregular overlap double counted.");
var edge = Crossing.Edge(s, 399, 1, 0);
Require(edge.To == null && edge.Minutes == null, "Outside a saved boundary must remain unknown.");
var known = Crossing.Edge(s, 7639, 1, -1);
Require(known.To == 7240 && known.Minutes == 30, "Known cross-edge link lost.");
var rift = Territory.Generate(5062, 5);
Require(Crossing.Edge(rift, 6021, 0, 1).Minutes == 33 && Crossing.Edge(rift, 14537, 1, 0).Minutes == 0, "Rift step evidence.");
var corner = new Grid();
corner.Cost[0] = corner.Cost[401] = corner.Cost[1] = 20;
Require(Territory.Step(corner, 0, 401) == 0, "Corner cutting.");
try { Crossing.Walk(s, 0, 80000); Require(false, "Outside endpoint accepted."); } catch (ArgumentOutOfRangeException) { }
var region = Directory.CreateTempSubdirectory("strata-walk-");
var file = Path.Combine(region.FullName, "source.strata");
package.Save(file);
var original = File.ReadAllBytes(file);
var reopened = SurveyPackage.Open(file, SurveyMode.Selection, Territory.Preview);
var moved = Territory.Generate(5062, new Position(-8, -126.25));
Require(reopened.VisibleLand?.Id == "1/5062/-8/-126.75" && moved.Id == "1/5062/-8/-126.25", "Recentring identity.");
Require(Crossing.Walk(reopened.VisibleLand!, 11220, 6474).Path.SequenceEqual(walk.Path) && File.ReadAllBytes(file).SequenceEqual(original), "Reload changed source.");
File.Delete(file); region.Delete();
var timings = new List<double>();
for (int n = 0; n < 100; n++)
{
    var start = Stopwatch.GetTimestamp();
    _ = Crossing.Walk(s, 29000, 51000);
    timings.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
}
timings.Sort();
Console.WriteLine($"PASS · samples, paths, immutable reload, windows, masks and edges. Search p95 {timings[94]:F2} ms. Island cells {islands.Area}.");
