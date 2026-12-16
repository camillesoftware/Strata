using Strata.Contracts;
using static System.Math;

namespace Strata.Simulation;

// One local succession trial. Neighbouring cells are an unmodified source of seed.
// No state is written back to a survey, history checkpoint or settlement inventory.
public sealed class PlantStand
{
    private readonly Grid d;
    public int Cell { get; }
    public int Elapsed { get; private set; }
    public Season Season => (Season)(Elapsed % 4);
    public int Year => Elapsed / 4 + 1;
    public Plant? Trial { get; private set; }
    public double TrialOutput { get; private set; }
    public int TrialSeasons { get; private set; }
    public int Fertility { get; private set; } = 100;
    public int CerealYears { get; private set; }
    public string Report { get; private set; } = "Initial vegetation from local habitat and seed sources.";
    private readonly PlantFit[] fits = new PlantFit[Flora.All.Length];
    private readonly double[] cover = new double[Flora.All.Length], seedBank = new double[Flora.All.Length];
    private readonly int[] age = new int[Flora.All.Length];
    private readonly bool[] incoming = new bool[Flora.All.Length];
    public PlantFit Fit(Plant plant) => fits[plant.Id];
    public double Cover(Plant plant) => cover[plant.Id];
    public int Age(Plant plant) => age[plant.Id];
    public double Total => cover.Sum();

    private static double Sample(uint seed, int x, int y, int id)
    {
        unchecked
        {
            uint v = seed ^ (uint)x * 0x9e3779b9u ^ (uint)y * 0x85ebca6bu ^ (uint)(id + 1) * 0xc2b2ae35u;
            v = (v ^ v >> 16) * 0x7feb352du;
            v = (v ^ v >> 15) * 0x846ca68bu;
            return (v ^ v >> 16) / 4294967296d;
        }
    }

    public static bool Established(Grid data, int index, uint worldSeed, Plant p, PlantFit fit) =>
        Source(data, index, worldSeed, p, fit) > 0;

    private static double Source(Grid d, int i, uint seed, Plant p, PlantFit fit)
    {
        if (!p.Natural || fit.Suitability < .12) return 0;
        int x = i % d.Columns, y = i / d.Columns;
        // Interpolate regional seed pressure so patches have no square tile boundaries.
        static double Smooth(double u) => u * u * (3 - 2 * u);
        static double Mix(double a, double b, double t) => a + (b - a) * t;
        int a = x / 9, b = y / 9;
        double fx = Smooth(x % 9 / 9d), fy = Smooth(y % 9 / 9d);
        double north = Mix(Sample(seed, a, b, p.Id), Sample(seed, a + 1, b, p.Id), fx);
        double south = Mix(Sample(seed, a, b + 1, p.Id), Sample(seed, a + 1, b + 1, p.Id), fx);
        double draw = .88 * Mix(north, south, fy) + .12 * Sample(seed + 5, x, y, p.Id);
        double threshold = .16 + .56 * fit.Suitability;
        return draw >= threshold ? 0 : fit.Suitability * (threshold - draw);
    }

    public PlantStand(Grid data, int i, uint worldSeed)
    {
        if ((uint)i >= data.Length) throw new ArgumentOutOfRangeException(nameof(i));
        d = data; Cell = i;
        ReadOnlySpan<int> offsets = [-1, 1, d.Columns, -d.Columns];
        foreach (var p in Flora.All)
        {
            int k = p.Id;
            fits[k] = Botany.Evaluate(d, i, p);
            cover[k] = Source(d, i, worldSeed, p, fits[k]);
            if (cover[k] > 0)
            {
                age[k] = p.Annual ? 0 : (int)(Sample(worldSeed + 1, i, 17, k) * p.Life * 4);
                seedBank[k] = cover[k] * .4;
            }
            if (!p.Natural || !fits[k].Possible) continue;
            for (int distance = 1; distance <= p.Reach && !incoming[k]; distance++)
            foreach (int offset in offsets)
            {
                int j = i + distance * offset;
                if ((uint)j >= d.Length || Abs(offset) == 1 && j / d.Columns != i / d.Columns) continue;
                if (p.Spread == SeedRoute.Water && d.Water[j] == 0 && d.Flood[j] < 40) continue;
                if (Source(d, j, worldSeed, p, Botany.Evaluate(d, j, p)) > 0) { incoming[k] = true; break; }
            }
        }
        LimitCover(.9);
    }

    private void LimitCover(double ceiling)
    {
        double total = Total;
        if (total <= ceiling) return;
        for (int k = 0; k < cover.Length; k++) cover[k] *= ceiling / total;
    }

    public string Stage(Plant p)
    {
        int k = p.Id;
        if (cover[k] == 0) return seedBank[k] > .0001 ? "Dormant seed" : incoming[k] ? "Nearby seed source" : "Absent";
        if (Season == Season.Winter && p.Summer < 27) return "Dormant";
        if (age[k] == 0) return "Seedling";
        if (!p.Annual && age[k] < p.Maturity * 4) return "Juvenile";
        return Botany.Share(p, Season) >= .7 ? "Seed set" : "Mature";
    }

    public bool StartTrial(Plant p)
    {
        if (Trial != null || !p.Farmable || !Fit(p).Possible || Season != Season.Spring ||
            CerealYears >= 3 || Fertility < 62) return false;
        Trial = p;
        TrialOutput = 0; TrialSeasons = 0;
        Report = $"Planted {p.Name} on a separate test plot.";
        return true;
    }

    public void ClearTrial()
    {
        Trial = null; TrialSeasons = 0; TrialOutput = 0;
        Report = "Test plot left fallow. Fertility recovers after winter.";
    }

    public void Advance(PlantWeather weather, int seasons = 1) => Grow(weather, seasons, null);

    internal void AdvanceObserved(GrowingSeason observed) => Grow(PlantWeather.Normal, 1, observed);

    private void Grow(PlantWeather weather, int seasons, GrowingSeason? observed)
    {
        if (seasons is < 1 or > 400 || !Enum.IsDefined(weather)) throw new ArgumentOutOfRangeException();
        int arrivals = 0, losses = 0;
        double gained = 0;
        var planted = Trial;
        for (int t = 0; t < seasons; t++)
        {
            double open = Max(.02, 1 - Total), canopy = 0;
            foreach (var p in Flora.All)
                if (p.Habitat is PlantHabitat.Wood or PlantHabitat.Grove) canopy += cover[p.Id];
            foreach (var p in Flora.All)
            {
                int k = p.Id;
                if (!p.Natural || !fits[k].Possible) continue;
                double previous = cover[k], climate = observed?.Response(p) ?? Botany.Weather(d, Cell, p, weather);
                if (observed is { BurnFraction: > 0 } fire)
                {
                    cover[k] *= 1 - fire.BurnFraction * (p.Habitat is PlantHabitat.Wood or PlantHabitat.Grove ? 1 : .5);
                    if (cover[k] == 0) age[k] = 0;
                }
                double shade = p.Habitat == PlantHabitat.Grass ? 1 - .85 * canopy :
                    p.Group == "Forest floor" ? .65 + canopy : 1;
                double vigour = fits[k].Suitability * climate * shade;
                double immigrants = incoming[k] ? .003 * p.Reach : 0;
                if (Season == Season.Spring)
                {
                    cover[k] += (seedBank[k] + immigrants) * vigour * open;
                    seedBank[k] *= .4;
                }
                if (cover[k] > 0)
                {
                    double growth = Season == Season.Winter && p.Summer < 27 ? 0 :
                        vigour * open * (p.Annual ? 2.6 : .9);
                    double mortality = (1 - Min(1, vigour)) * .095 + 1d / (p.Life * 10);
                    cover[k] *= Max(0, 1 + growth - mortality);
                    age[k]++;
                    if (p.Annual || age[k] >= p.Maturity * 4)
                        seedBank[k] = Min(.15, seedBank[k] + cover[k] * Botany.Share(p, Season) * climate * 2);
                    if (age[k] >= p.Life * 4 || cover[k] < .00001)
                    {
                        seedBank[k] = Min(.15, seedBank[k] + cover[k] * .25);
                        cover[k] = 0; age[k] = 0;
                    }
                }
                if (previous == 0 && cover[k] > 0) arrivals++;
                if (previous > 0 && cover[k] == 0) losses++;
            }
            LimitCover(.98);
            if (Trial is Plant crop)
            {
                double maturity = crop.Annual ? 1 : Clamp((TrialSeasons / 4) / (double)crop.Maturity, .08, 1);
                double yield = Botany.Yield(d, Cell, crop, Fit(crop), weather, Season) * maturity * Fertility / 100;
                gained += yield; TrialOutput += yield; TrialSeasons++;
                if (Season == Season.Winter)
                {
                    bool cereal = crop.Group == "Field staples" && crop.Name is not ("Beans" or "Apple");
                    CerealYears = cereal ? CerealYears + 1 : 0;
                    Fertility = Clamp(Fertility + (cereal ? -12 : crop.Name == "Beans" || crop.Group == "Pulses" ? 13 : 4), 0, 100);
                    if (TrialSeasons >= crop.Life * 4) Trial = null;
                }
            }
            else if (Season == Season.Winter) { Fertility = Min(100, Fertility + 23); CerealYears = 0; }
            Elapsed++;
        }
        Report = $"{seasons} season(s) · {weather} · {arrivals} new stands · {losses} lost" +
            (planted == null ? "" : $"\n{planted.Name} · {gained:F2} {planted.Unit} this step · {TrialOutput:F2} total" +
                (Trial == null ? " · plot cleared" : ""));
    }
}
