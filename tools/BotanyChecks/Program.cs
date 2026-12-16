using Strata.Contracts;
using Strata.Simulation;

if (args is ["--catalogue", var path])
{
    using var file = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write));
    file.WriteLine("Plant,Group,Habitat,Occurrence,Product,Preferred summer C,Preferred rain mm per year,Minimum soil cm,Maximum slope percent,Maximum flood index,Maturity years,Life years,Peak local month,Spread,Reach km,Toxic tag,Medicinal tag");
    foreach (var p in Flora.All)
        file.WriteLine($"{p.Name},{p.Group},{p.Habitat},{p.Origin},{p.Product},{p.Summer},{p.Rain},{p.MinDepth},{p.MaxSlope},{p.MaxFlood},{p.Maturity},{p.Life},{p.PeakMonth},{p.Spread},{p.Reach},{p.Toxic},{p.Medicinal}");
    return;
}

int checks = 0;
void Check(bool actual, string message)
{
    if (!actual) throw new InvalidOperationException(message);
    checks++;
}

Check(Flora.All.Length == 180 && Flora.All.Select(p => p.Name).Distinct().Count() == 180, "Catalogue");
foreach (var p in Flora.All)
{
    Check(p.Maturity is > 0 && p.Life >= p.Maturity && p.Rain > 0 && p.Output > 0 && p.PeakMonth is >= 1 and <= 12, p.Name);
    Check(Math.Abs(Enum.GetValues<Season>().Sum(s => Botany.Share(p, s)) - 1) < .00001, "Seasonal balance");
    var habitat = new Grid(1, 1);
    habitat.Soil[0] = p.FavouredSoil; habitat.SoilDepth[0] = 120; habitat.Food[0] = 65;
    habitat.Temp[0] = p.Summer * 10; habitat.Rain[0] = p.Rain;
    if (p.Habitat == PlantHabitat.Marine) { habitat.Water[0] = 1; habitat.Height[0] = -3; }
    if (p.Habitat == PlantHabitat.Coast) habitat.Coast[0] = 1;
    if (p.Habitat == PlantHabitat.Marsh) habitat.Flood[0] = 50;
    Check(Botany.Evaluate(habitat, 0, p).Rate > 0, $"Unreachable plant {p.Name}");
    habitat.Height[0] = -400; habitat.Water[0] = 1;
    Check(!Botany.Evaluate(habitat, 0, p).Possible, $"Deep ocean {p.Name}");
}

// Reference sums from farming.js on edrin-rift.json. Apple uses Fruit.
(string name,int count,double rate,double dry)[] expected = [
    ("Wheat",43442,105837.28379067658,36908.41388585737),
    ("Barley",58180,131764.48645694822,76558.93097599904),
    ("Oats",25213,59574.90315605418,20108.47007495901),
    ("Rye",14863,33334.07106257754,19053.333293420263),
    ("Millet",35852,86144.60791268235,59750.9710442042),
    ("Beans",58180,143147.65223502115,44889.860380960046),
    ("Apple",55145,147870.45064307228,67492.50360837078)
];
var land = Territory.Generate(5062, 5);
var d = land.Data;
foreach (var (name, count, rate, dry) in expected)
{
    var p = Flora.Named(name);
    int n = 0; double normal = 0, drought = 0;
    for (int i = 0; i < d.Length; i++)
    {
        var fit = Botany.Evaluate(d, i, p);
        if (!fit.Possible) continue;
        n++; normal += fit.Rate; drought += fit.Rate * Botany.Weather(d, i, p, PlantWeather.Drought);
    }
    Check(n == count && Math.Abs(normal - rate) < .00001 && Math.Abs(drought - dry) < .00001, $"{name} · {n} · {normal} · {drought}");
    Console.WriteLine($"{name} · {n} suitable cells · {normal:F2} normal · {drought:F2} dry");
}
var wheat = Flora.Named("Wheat");
var apple = Flora.Named("Apple");
int cell = Enumerable.Range(0, d.Length).First(i => Botany.Evaluate(d, i, wheat).Possible && Botany.Evaluate(d, i, apple).Possible);
var a = new PlantStand(d, cell, land.Seed);
var b = new PlantStand(d, cell, land.Seed);
Check(a.StartTrial(wheat) && !a.StartTrial(apple) && a.Cover(wheat) == 0, "Plot separation");
a.Advance(PlantWeather.Normal, 4);
Check(a.Trial == null && a.Fertility == 88 && Math.Abs(a.TrialOutput - a.Fit(wheat).Rate * 12) < 1e-7, "Harvest");
for (int i = 0; i < 2; i++) { Check(a.StartTrial(wheat), "Rotation"); a.Advance(PlantWeather.Normal, 4); }
Check(!a.StartTrial(wheat) && a.CerealYears == 3, "Rest required");
a.Advance(PlantWeather.Normal, 4);
Check(a.Fertility == 87 && a.StartTrial(Flora.Named("Beans")), "Fallow");
a.Advance(PlantWeather.Normal, 4);
Check(a.Fertility == 100, "Beans");
b.Advance(PlantWeather.Normal, 20);
Check(Flora.All.All(p => a.Cover(p) == b.Cover(p) && a.Age(p) == b.Age(p)), "Seasonal replay");
Check(b.StartTrial(apple), "Plant apple");
b.Advance(PlantWeather.Normal, 4);
double first = b.TrialOutput;
b.Advance(PlantWeather.Normal, 12);
double earlier = b.TrialOutput;
b.Advance(PlantWeather.Normal, 4);
Check(b.TrialOutput - earlier > 10 * first, "Orchard failed to mature");
for (int i = 0; i < d.Length; i += 677)
{
    var local = new PlantStand(d, i, land.Seed);
    local.Advance(PlantWeather.Drought, 20);
    local.Advance(PlantWeather.Normal, 20);
    Check(local.Total >= 0 && local.Total <= 1 && Flora.All.All(p => local.Cover(p) == 0 || p.Natural && local.Fit(p).Possible), "Wild cover");
}
Console.WriteLine($"BOTANY_OK · {checks} assertions · 180 profiles · 7 crop regressions");
