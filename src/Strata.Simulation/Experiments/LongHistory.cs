using System.Diagnostics;
using Strata.Contracts;

namespace Strata.Simulation;

// One cohort per 20 km square in the scale trial. Food is in adult-day portions.
// Weather never consumes a shared random stream, so changed policy leaves the paired draws intact.
public sealed record Cohort(int People, long Grain, int Specialists, int Masters, int Forest,
    int OpeningForest, int Productivity, long Wealth);
public sealed record CountryHistory(string Land, uint Founders, uint Weather, int LossPercent, int Year,
    Cohort[] Districts);
public sealed record HistoryReading(int Year, long Population, long Hunger, long Deaths, long Departures,
    double? WealthTopTenth, double? SpecialistShare, double? MasterShare, double? ImportShare,
    double? HabitatLost, int Methods, long Stock, long Spoiled)
{
    private static string Rate(double? value) => value?.ToString("P2", System.Globalization.CultureInfo.InvariantCulture) ?? "n/a";
    public override string ToString() =>
        $"Y{Year} · population {Population}{(Population == 0 ? " (empty)" : "")}, unmet days {Hunger}, " +
        $"deaths {Deaths}, departures {Departures}, top tenth wealth {Rate(WealthTopTenth)}, " +
        $"specialists {Rate(SpecialistShare)}, mastery {Rate(MasterShare)}, imports {Rate(ImportShare)}, " +
        $"habitat lost {Rate(HabitatLost)}, pottery districts {Methods}, grain {Stock}, spoiled {Spoiled}";
}

public sealed class LongHistory
{
    public CountryHistory State { get; private set; }
    public LongHistory(CountryHistory state)
    {
        if (state is null || string.IsNullOrWhiteSpace(state.Land) || state.Year is < 0 or > 400 ||
            state.LossPercent is < 0 or > 100 || state.Districts is not { Length: >= 1 and <= 1000 } ||
            state.Districts.Any(c => c is null || c.People is < 0 or > 1000000 ||
                c.Specialists < 0 || c.Specialists > c.People || c.Masters < 0 || c.Masters > c.Specialists ||
                c.Grain < 0 || c.Wealth < 0 || c.OpeningForest is < 0 or > 1000 ||
                c.Forest < 0 || c.Forest > c.OpeningForest || c.Productivity is < 0 or > 700))
            throw new ArgumentException("Invalid long-history checkpoint.");
        State = state with { Districts = state.Districts.ToArray() };
    }

    private static int Draw(uint seed, int year, int district, int process, int range)
    {
        uint x = unchecked(seed ^ (uint)year * 0x9e3779b9u ^ (uint)district * 0x85ebca6bu ^ (uint)process);
        x = unchecked((x ^ (x >> 16)) * 0x7feb352du);
        x = unchecked((x ^ (x >> 15)) * 0x846ca68bu);
        return (int)((x ^ (x >> 16)) % (uint)range);
    }

    public static LongHistory Regional(WorldInput world, CommunityInput community, uint founder, uint weather, int loss)
    {
        if (world.LandId != community.LandId || world.Seed != community.Seed || community.Residents < 0 ||
            community.Potters < 0 || community.Potters > community.Residents || community.Food < 0)
            throw new ArgumentException("Select matching terrain and community.");
        int sites = Math.Clamp(community.Residents / 25, 1, 10);
        int Part(int count, int i) => count / sites + (i < count % sites ? 1 : 0);
        var initial = new Cohort[sites];
        for (int i = 0; i < sites; i++)
        {
            int people = Part(community.Residents, i);
            int specialists = Part(community.Potters, i);
            int quality = Math.Clamp(community.Soil + community.Water / 3 + world.Forest / 20, 0, 180);
            int yield = 280 + quality + Draw(founder, 0, i, 12, 80);
            int forest = Math.Clamp(world.Forest, 0, 1000);
            initial[i] = new(people, Part(community.Food, i), specialists,
                (specialists + 2) / 3, forest, forest, yield, people * (10L + Draw(founder, 0, i, 5, 30)));
        }
        return new(new(world.LandId, founder, weather, loss, 0, initial));
    }

    public static LongHistory Country(Survey survey, WorldInput evolved, uint weather, int loss)
    {
        if (survey.Id != evolved.LandId || survey.Seed != evolved.Seed ||
            survey.Width % 20 != 0 || survey.Rows % 20 != 0 || evolved.NaturalYears != 500)
            throw new ArgumentException("Use a matching 500-year country and full 20 km districts.");
        return Assemble(survey, _ => evolved, weather, loss, false);
    }

    // North-to-south rows, west-to-east within each row. Sea-only districts have no arrival.
    public static LongHistory CountryByDistrict(Survey survey, IReadOnlyList<WorldInput?> arrivals, uint weather, int loss)
    {
        if (survey.Width % 20 != 0 || survey.Rows % 20 != 0 || arrivals.Count != survey.Width / 20 * (survey.Rows / 20))
            throw new ArgumentException("Supply one position per full 20 km district.");
        return Assemble(survey, i => arrivals[i], weather, loss, true);
    }

    private static LongHistory Assemble(Survey survey, Func<int, WorldInput?> arrival, uint weather, int loss, bool local)
    {
        var cells = survey.Data;
        var districts = new List<Cohort>();
        for (int y = 0; y < survey.Rows; y += 20)
        for (int x = 0; x < survey.Width; x += 20)
        {
            int soil = 0, water = 0, wood = 0, land = 0;
            for (int row = y; row < y + 20; row++)
            for (int col = x; col < x + 20; col++)
            {
                int i = row * survey.Width + col;
                if (cells.Water[i] is 1 or 2) continue;
                soil += Math.Clamp(cells.SoilDepth[i], 0, 100);
                water += Math.Clamp(cells.Rain[i] / 20, 0, 90);
                wood += Math.Clamp(cells.Timber[i] * 10, 0, 1000);
                land++;
            }
            var evolved = arrival(districts.Count);
            if (local && (land == 0 ? evolved != null :
                evolved == null || evolved.LandId != survey.Id || evolved.Seed != survey.Seed ||
                evolved.NaturalYears != 500 || evolved.NaturalDay != 500 * NaturalRun.Year ||
                (uint)evolved.Cell >= cells.Length || cells.Water[evolved.Cell] is 1 or 2 ||
                evolved.Cell % survey.Width / 20 != x / 20 || evolved.Cell / survey.Width / 20 != y / 20))
                throw new ArgumentException($"District {districts.Count} needs its own matching 500-year reading.");
            if (land == 0)
            {
                districts.Add(new(0, 0, 0, 0, 0, 0, 0, 0));
                continue;
            }
            int people = 100;
            int forest = (wood / land * 3 + evolved!.Forest) / 4;
            int quality = 310 + (soil + water) / land + Math.Clamp(evolved.Water / 4, 0, 50);
            districts.Add(new(people, people * 90L, people / 20, people / 50, forest, forest,
                quality, people * (20L + Draw(evolved.Seed, 0, districts.Count, 6, 30))));
        }
        return new(new(survey.Id, survey.Seed, weather, loss, 0, districts.ToArray()));
    }

    public HistoryReading Step()
    {
        if (State.Year >= 400) throw new InvalidOperationException("End of reference horizon.");
        int year = State.Year + 1;
        long hunger = 0, deaths = 0, departures = 0, imports = 0, consumed = 0, spoiled = 0;
        var next = new Cohort[State.Districts.Length];
        for (int i = 0; i < next.Length; i++)
        {
            Cohort c = State.Districts[i];
            int pop = c.People;
            if (pop == 0) { next[i] = c; continue; }
            int Roll(int process, int bound) => Draw(State.Founders, year, i, process, bound);
            int weather = 60 + Draw(State.Weather, year, i, 2, 81);
            int workers = pop - c.Specialists;
            // Above 100 workers fixed plots give diminishing returns.
            long effective = Math.Min(100, workers) + Math.Max(0, workers - 100) / 3;
            long harvest = effective * (c.Productivity + c.Forest / 20) * weather / 100;
            long food = checked(c.Grain + harvest);
            long loss = checked(food * State.LossPercent) / 100;
            food -= loss;
            long need = pop * 360L;
            long bought = Math.Min(Math.Max(0, need - food), Math.Min(c.Wealth, c.Specialists * 240L));
            long eaten = Math.Min(need, food + bought);
            long deficit = need - eaten;
            long closing = food + bought - eaten;
            if (c.Grain + harvest + bought != loss + eaten + closing) throw new InvalidDataException("Food imbalance.");
            int mortality = (int)Math.Min(pop, (pop * 18L + Roll(3, 1000)) / 1000 + (deficit + Roll(4, 1500)) / 1500);
            int leaving = (int)Math.Min(pop - mortality, (deficit + Roll(5, 3500)) / 3500);
            int survivors = pop - mortality - leaving;
            int births = survivors < 2 ? 0 : (int)((survivors * (deficit > 0 ? 12L : 33L) + Roll(6, 1000)) / 1000);
            int population = survivors + births;
            int trained = c.Masters > 0 && closing >= 360 && c.Specialists < population / 10 ? 1 : 0;
            int specialists = Math.Min(survivors, Math.Max(0, c.Specialists - (int)((c.Specialists *
                (long)(mortality + leaving) + Roll(7, pop)) / pop)) + trained);
            int masters = Math.Min(specialists, Math.Max(0, c.Masters - (int)((c.Masters *
                (long)(mortality + leaving) + Roll(8, pop)) / pop)) + (trained > 0 && year % 4 == 0 ? 1 : 0));
            int forest = Math.Clamp(c.Forest + weather / 35 - workers / 25 - c.Specialists / 3, 0, c.OpeningForest);
            long wealth = checked(c.Wealth - bought + specialists * 80L + closing / 100);
            next[i] = new(population, closing, specialists, masters, forest, c.OpeningForest, c.Productivity, wealth);
            hunger += deficit;
            deaths += mortality;
            departures += leaving;
            imports += bought;
            consumed += eaten;
            spoiled += loss;
        }
        State = State with { Year = year, Districts = next };
        long total = next.Sum(c => (long)c.People);
        long canopy = next.Sum(c => (long)c.OpeningForest);
        long[] wealths = next.Where(c => c.People > 0).Select(c => c.Wealth).OrderDescending().ToArray();
        static double? Share(long n, long basis) => basis == 0 ? null : (double)n / basis;
        return new(year, total, hunger, deaths, departures,
            Share(wealths.Take((wealths.Length + 9) / 10).Sum(), wealths.Sum()),
            Share(next.Sum(c => (long)c.Specialists), total), Share(next.Sum(c => (long)c.Masters), total),
            Share(imports, consumed), Share(canopy - next.Sum(c => (long)c.Forest), canopy),
            next.Count(c => c.Specialists > 0), next.Sum(c => c.Grain), spoiled);
    }

    public string Save() => Settlements.Pack(State);
    public static LongHistory Open(string data) => new(Settlements.Read<CountryHistory>(data));
}
