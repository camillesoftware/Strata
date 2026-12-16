using Strata.Contracts;
using Strata.Simulation;
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var wild = Flora.All.Where(p => p.Natural).ToArray();
Console.WriteLine($"{wild.Length} natural species, {Flora.All.Length} total");
var parallel = new ParallelOptions { MaxDegreeOfParallelism = 6 };
foreach (int setting in new[] { 5, 9 })
{
    var survey = Territory.Generate(5062, setting);
    var d = survey.Data;
    int[] land = Enumerable.Range(0, d.Length).Where(i => d.Water[i] == 0).ToArray();
    Console.WriteLine($"{survey.Id} {survey.Legend.Settings[setting]} {land.Length} dry ground cells");
    var cells = new Observation[d.Length];
    Parallel.ForEach(land, parallel, i => cells[i] = Observe(new PlantStand(d, i, survey.Seed)));
    // The probability of matching two different random cells is the shuffled-map expectation.
    var planted = land.Where(i => cells[i].Leader != "Bare").ToArray();
    double chance = planted.GroupBy(i => cells[i].Leader).Sum(g => (double)g.Count() * (g.Count() - 1))
        / ((double)planted.Length * (planted.Length - 1));
    var east = planted.Where(i => i % d.Columns < d.Columns - 1 && d.Water[i + 1] == 0 && cells[i + 1].Leader != "Bare").ToArray();
    double adjacent = east.Average(i => cells[i].Leader == cells[i + 1].Leader ? 1d : 0d);
    Console.WriteLine($"Same leading plant for adjacent east-west pairs {adjacent:P1} vs random pairs {chance:P1}");
    foreach (var g in land.GroupBy(i => d.Biome[i]).OrderBy(g => g.Key))
        Describe(survey.Legend.Biomes[g.Key], g.Select(i => cells[i]));
    foreach (var g in land.GroupBy(i => d.Soil[i]).OrderBy(g => g.Key))
        Describe(survey.Legend.Soils[g.Key], g.Select(i => cells[i]));
    Console.WriteLine($"rain {land.Min(i => d.Rain[i])}..{land.Max(i => d.Rain[i])} mm, forest candidates {land.Count(i => d.Timber[i] >= 30)}");
    var random = new Random(5062);
    random.Shuffle(land);
    int[] sample = land.Take(2000).ToArray();
    var scenarios = Enum.GetValues<PlantWeather>();
    var outcomes = new Observation[sample.Length, scenarios.Length, 10];
    Parallel.For(0, sample.Length, parallel, k =>
    {
        int i = sample[k];
        foreach (var weather in scenarios)
        {
            var stand = new PlantStand(d, i, survey.Seed);
            for (int year = 1; year <= 10; year++)
            {
                stand.Advance(year is >= 4 and <= 6 ? weather : PlantWeather.Normal, 4);
                outcomes[k, (int)weather, year - 1] = Observe(stand);
            }
        }
    });
    Console.WriteLine("Annual spring snapshots. Years 4-6 use scenario, all other years normal.");
    var indices = Enumerable.Range(0, sample.Length).ToArray();
    foreach (int year in new[] { 3, 4, 5, 6, 7, 10 })
    foreach (var weather in scenarios)
    {
        Observation At(int k) => outcomes[k, (int)weather, year - 1];
        Observation Normal(int k) => outcomes[k, 0, year - 1];
        if (year == 3 && indices.Any(k => At(k) != Normal(k)))
            throw new InvalidDataException("Pre-treatment observations differ");
        double changed = 100d * indices.Count(k => At(k).Leader != Normal(k).Leader) / sample.Length;
        Console.WriteLine($"Y{year,2} {weather,-8} cover {indices.Average(k => At(k).Cover):F2}% " +
            $"species {indices.Average(k => At(k).Count):F2} different leader vs normal {changed:F2}%");
    }
    var woods = land.Where(i => d.Timber[i] >= 30).Take(300).ToArray();
    if (woods.Length > 0) WaterStudy(survey, woods);
}

// Change one variable at a time on an identical grid with fixed seed pressure.
// These are initial climate comparisons, separate from the year-by-year trials.
Console.WriteLine("Controlled 64x64 plots, 24 C summer, same seed, initial conditions only");
var plot = new Grid(64, 64);
Array.Fill(plot.Temp, 160);
Array.Fill(plot.Range, 80);
Array.Fill(plot.Fresh, 5);
Array.Fill(plot.Timber, 35);
Array.Fill(plot.Food, 50);
void Compare(string label, int rain = 900, int depth = 80, int soil = 3, int slope = 2, int aquifer = 30)
{
    Array.Fill(plot.Rain, rain);
    Array.Fill(plot.SoilDepth, depth);
    Array.Fill(plot.Soil, soil);
    Array.Fill(plot.Slope, slope);
    Array.Fill(plot.Aquifer, aquifer);
    var observations = new Observation[plot.Length];
    Parallel.For(0, plot.Length, parallel, i => observations[i] = Observe(new PlantStand(plot, i, 5062)));
    Describe(label, observations);
}
foreach (int mm in new[] { 300, 600, 900, 1200, 1800, 2400 })
    Compare($"Loam {mm} mm/yr", rain: mm);
Compare("Shallow 10 cm", depth: 10);
Compare("Steep 35%", slope: 35);
Compare("Sandy", soil: 2);
Compare("Waterlogged", soil: 5);
Compare("300 mm aquifer 0", rain: 300, aquifer: 0);
Compare("300 mm aquifer 100", rain: 300, aquifer: 100);

void WaterStudy(Survey survey, int[] woods)
{
    Console.WriteLine($"Daily natural history in {woods.Length} matched wooded cells, fire off, standing wood on a 0-1000 scale.");
    foreach (int rain in new[] { 25, 50, 100, 150 })
    {
        var runs = woods.Select(i => new NaturalRun(NaturalRun.From(survey, i, new WeatherControls(Rain: rain)))).ToArray();
        var driest = new double[woods.Length];
        var wettest = new double[woods.Length];
        Array.Fill(driest, double.PositiveInfinity);
        var dryGrowth = new int[woods.Length];
        var wetGrowth = new int[woods.Length];
        Console.WriteLine($"Rain {rain}% start wood {runs.Average(r => r.State.Forest):F1}");
        for (int year = 1; year <= 10; year++)
        {
            long before = runs.Sum(r => r.State.RainSum);
            Parallel.ForEach(runs, parallel, r => r.Advance(year * NaturalRun.Year, 16));
            if (runs.Any(r => r.State.Day != year * NaturalRun.Year || r.Months.Sum(m => m.Rain) != r.State.RainSum))
                throw new InvalidDataException("Incomplete year or inconsistent rain totals");
            double mm = (runs.Sum(r => r.State.RainSum) - before) / (1000d * woods.Length);
            for (int k = 0; k < runs.Length; k++)
            {
                var months = runs[k].Months.TakeLast(12).ToArray();
                double amount = months.Sum(m => m.Rain) / 1000d;
                int change = months[^1].Wood.Close - months[0].Wood.Open;
                if (amount < driest[k]) { driest[k] = amount; dryGrowth[k] = change; }
                if (amount > wettest[k]) { wettest[k] = amount; wetGrowth[k] = change; }
            }
            Console.WriteLine($"Y{year,2} mean rain {mm:F1} mm wood {runs.Average(r => r.State.Forest):F1} " +
                $"zero wood {runs.Count(r => r.State.Forest == 0)} example cell {woods[0]} " +
                $"{runs[0].Months.TakeLast(12).Sum(m => m.Rain) / 1000d:F0} mm wood {runs[0].State.Forest}");
        }
        Console.WriteLine($"Mean annual rain {runs.Average(r => r.State.RainSum / 10000d):F1} mm. Per-cell driest year " +
            $"{driest.Average():F1} mm net wood {dryGrowth.Average():F1}, wettest {wettest.Average():F1} mm net wood {wetGrowth.Average():F1}");
    }
}

Observation Observe(PlantStand stand)
{
    int count = 0;
    double best = 0;
    string leader = "Bare";
    foreach (var p in wild)
    {
        double cover = stand.Cover(p);
        if (cover >= .001) count++;
        if (cover > best) { leader = p.Name; best = cover; }
    }
    return new(stand.Total * 100, count, leader);
}

void Describe(string label, IEnumerable<Observation> sample)
{
    var a = sample.ToArray();
    string leaders = string.Join(", ", a.GroupBy(x => x.Leader).OrderByDescending(g => g.Count()).Take(3)
        .Select(g => $"{g.Key} {100d * g.Count() / a.Length:F1}%"));
    Console.WriteLine($"{label,-20} n={a.Length,6} mean cover {a.Average(x => x.Cover),5:F1}% species>=0.1% {a.Average(x => x.Count),4:F1} most frequent leaders {leaders}");
}

record struct Observation(double Cover, int Count, string Leader);
