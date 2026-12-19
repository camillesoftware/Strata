using Strata.Contracts;
using static System.Math;
using static Strata.Core.Geography;

namespace Strata.Simulation;

public static class Territory
{
    public static Survey Generate(uint seed, int setting)
    {
        var planet = new Planet(seed);
        return Build(seed, planet, planet.Example(setting));
    }

    public static Survey Generate(uint seed, Position center) => Build(seed, new Planet(seed), Normalize(center));

    public static Survey Preview(uint seed, Position center, TerrainRules rules)
    {
        var land = Build(seed, new Planet(seed, rules), Normalize(center));
        if (rules.Standard || rules.Evolved) return land;
        return land with { Format = "strata-preview", Id = $"preview/1/{rules.Fingerprint}/{land.Id}" };
    }

    public static Survey PreviewSized(uint seed, Position center, TerrainRules rules, int columns, int rows)
    {
        if ((columns, rows) == (Grid.Width, Grid.Rows)) return Preview(seed, center, rules);
        if ((columns, rows) is not ((200, 140) or (600, 400)))
            throw new ArgumentOutOfRangeException(nameof(columns), "Use 400 × 200, 200 × 140 or 600 × 400 cells.");
        return Build(seed, new Planet(seed, rules), Normalize(center), columns, rows);
    }

    private static Survey Build(uint seed, Planet planet, Position center, int columns = Grid.Width, int rows = Grid.Rows)
    {
        var grid = new Watershed(planet, center, columns, rows).Run();
        var sites = FindSites(grid);
        var routes = Corridors(grid, sites);
        string? start = sites.FirstOrDefault(s => routes.Any(r => r.From == s.Id || r.To == s.Id))?.Id;
        bool legacy = !planet.Rules.Evolved && columns == Grid.Width && rows == Grid.Rows;
        string id = legacy ? Identity(seed, center) : FormattableString.Invariant(
            $"2/{columns}x{rows}/{planet.Rules.Fingerprint}/{seed}/{Coordinate(center.Lat)}/{Coordinate(center.Lon)}");
        return new(legacy ? "strata-physical" : "strata-region", legacy ? 1 : 2, planet.Rules.Evolved ? 2 : 1, seed, id, center, columns, rows, 1, Watershed.Pad,
            "azimuthal equidistant", new Legend(), grid, sites, routes, start)
        {
            SampleElevation = position => planet.Sample(position).Height
        };
    }

    public static int Step(Grid d, int i, int j)
    {
        if ((uint)i >= d.Length || (uint)j >= d.Length || Abs(i % d.Columns - j % d.Columns) > 1 || d.Cost[j] == 0 || d.Cost[i] == 0) return 0;
        int delta = Abs(i - j);
        bool diagonal = delta == d.Columns + 1 || delta == d.Columns - 1;
        if (!diagonal && delta != d.Columns && delta != 1) return 0;
        if (diagonal && (d.Cost[i + Sign(j % d.Columns - i % d.Columns)] == 0 || d.Cost[i + Sign(j - i) * d.Columns] == 0)) return 0;
        return Nearest((d.Cost[i] + d.Cost[j]) * (diagonal ? .7071 : .5));
    }

    private static int DistanceSquared(Grid d, int i, int j)
    {
        int x = i % d.Columns - j % d.Columns, y = i / d.Columns - j / d.Columns;
        return x * x + y * y;
    }

    internal static Survey WithValley(Survey source, Grid grid, string id)
    {
        var sites = FindSites(grid);
        var routes = Corridors(grid, sites);
        string? start = sites.FirstOrDefault(s => routes.Any(r => r.From == s.Id || r.To == s.Id))?.Id;
        return source with { Format = "strata-valley", Id = id, Data = grid, Sites = sites, Routes = routes, Start = start };
    }

    private static Site[] FindSites(Grid d)
    {
        List<Site> proposals = [];
        int[] neighbors = Ecology.Neighbors(d.Columns);
        int[] stamps = new int[d.Length], queue = new int[81];
        Array.Fill(stamps, -1);
        for (int i = 0; i < d.Length; i++)
        {
            if (d.Geology is { } geo && (geo.Wet[i] != Wetland.None || geo.Form[i] is Landform.Sinkhole or Landform.SaltFlat)) continue;
            if (d.Cost[i] == 0 || d.Water[i] != 0 || d.Fresh[i] > 2 || d.Flood[i] > 60 || d.Slope[i] > 7 ||
               d.Temp[i] + d.Range[i] < 100 || d.Temp[i] < -25 || d.SoilDepth[i] < 20) continue;
            int count = 1, food = 0, wood = 0, game = 0, fish = 0, pasture = 0, stone = 0, ore = 0, source = -1;
            bool coast = false;
            List<int> shoreline = [];
            queue[0] = stamps[i] = i;
            for (int a = 0; a < count; a++)
            {
                int j = queue[a];
                food += d.Food[j]; wood += d.Timber[j]; game += d.Game[j]; pasture += d.Pasture[j];
                stone += d.Stone[j];
                if (d.Mineral[j] is > 0 and < 5) ore++;
                if (d.Coast[j] != 0) coast = true;
                if (d.Water[j] >= 3) fish += d.Fish[j];
                foreach (int offset in neighbors)
                {
                    int k = j + offset;
                    if ((uint)k >= d.Length || Abs(k % d.Columns - j % d.Columns) > 1 || stamps[k] == i) continue;
                    int r2 = DistanceSquared(d, k, i);
                    if (r2 > 16) continue;
                    if (r2 <= 4 && d.Water[k] >= 2 && source < 0) source = k;
                    if (d.Water[k] is 1 or 2)
                    {
                        stamps[k] = i;
                        fish += d.Fish[k];
                        shoreline.Add(k);
                        continue;
                    }
                    if (Step(d, j, k) == 0) continue;
                    stamps[k] = i;
                    queue[count++] = k;
                }
            }
            if (source < 0 || count < 24 || food < 360 || wood + stone < 600) continue;
            int support = Nearest((food + pasture * .35 + game * .18 + fish * .8) / 49);
            if (support < 26) continue;
            double[] options = [food / 38d, wood / 55d, pasture / 39d, fish / 10d, ore * 13];
            int type = Array.IndexOf(options, options.Max());
            int score = Nearest(support + Min(9, wood / 200d) + Min(8, ore * 2) + (coast ? 4 : 0) - d.Slope[i] - d.Flood[i] / 7d - d.Fresh[i]);
            proposals.Add(new($"cell-{i}", i, type, score, source, coast, support,
                new(count, food, pasture, wood, stone, game, fish, ore, queue[..count], shoreline.ToArray())));
        }
        List<Site> result = [];
        foreach (var p in proposals.OrderByDescending(s => s.Score).ThenBy(s => s.Cell))
        {
            if (result.All(q => DistanceSquared(d, q.Cell, p.Cell) >= 32 * 32)) result.Add(p);
            if (result.Count == 28) break;
        }
        return result.ToArray();
    }

    private static Corridor[] Corridors(Grid d, Site[] sites)
    {
        int[] neighbors = Ecology.Neighbors(d.Columns);
        int[] origin = new int[d.Length], prev = new int[d.Length], time = new int[d.Length];
        Array.Fill(origin, -1); Array.Fill(prev, -1); Array.Fill(time, int.MaxValue);
        var heap = new Frontier();
        for (int k = 0; k < sites.Length; k++)
        {
            int i = sites[k].Cell;
            origin[i] = k; time[i] = 0; heap.Push(i, 0);
        }
        while (heap.Count > 0)
        {
            var (i, key) = heap.Pop();
            if (time[i] != key) continue;
            foreach (int offset in neighbors)
            {
                int j = i + offset, travel = Step(d, i, j);
                if (travel == 0 || key + travel >= time[j]) continue;
                time[j] = key + travel; prev[j] = i; origin[j] = origin[i];
                heap.Push(j, time[j]);
            }
        }
        // Keep first encounter order even when a cheaper meeting replaces a pair.
        List<(int A, int B)> order = [];
        Dictionary<(int A, int B), (int I, int J, int Cost)> pairs = [];
        for (int i = 0; i < d.Length; i++)
        {
            int a = origin[i];
            if (a < 0) continue;
            foreach (int offset in neighbors)
            {
                int j = i + offset;
                if ((uint)j >= d.Length || a >= origin[j]) continue;
                int travel = Step(d, i, j);
                if (travel == 0) continue;
                int cost = time[i] + time[j] + travel;
                var key = (a, origin[j]);
                if (!pairs.TryGetValue(key, out var old)) order.Add(key);
                else if (old.Cost <= cost) continue;
                pairs[key] = (i, j, cost);
            }
        }
        List<Corridor> routes = [];
        foreach (var pair in order)
        {
            var (left, right, cost) = pairs[pair];
            List<int> path = [];
            for (int i = left; i >= 0; i = prev[i]) path.Add(i);
            path.Reverse();
            for (int j = right; j >= 0; j = prev[j]) path.Add(j);
            routes.Add(new(sites[pair.A].Id, sites[pair.B].Id, cost, path.ToArray(),
                path.Where(k => d.Water[k] is 3 or 4).ToArray()));
        }
        return routes.ToArray();
    }
}
