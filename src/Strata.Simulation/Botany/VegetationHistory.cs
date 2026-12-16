using Strata.Contracts;
using static System.Math;

namespace Strata.Simulation;

// A 90-day model season. These response curves are game assumptions.
// The stand keeps its original habitat and seed pool. Drought and standing
// water change vigour within that pool, without moving a habitat boundary.
internal readonly record struct GrowingSeason(double RainMm, double MeanStoredMm, int DryDays, double BurnFraction)
{
    public double Response(Plant p)
    {
        if (p.Habitat == PlantHabitat.Marine) return 1;
        double available = RainMm + Min(100, MeanStoredMm);
        double ratio = available / (p.Rain / 4d);
        double sensitivity = Clamp(p.Rain / 1400d, .35, 1);
        double deficit = Max(0, 1 - ratio) * .65 + DryDays / 90d * .35;
        double waterlogging = p.Habitat is PlantHabitat.Marsh or PlantHabitat.Coast ? 0 :
            Clamp((MeanStoredMm - 100) / 140, 0, 1) * (1 - p.MaxFlood / 100d);
        return Clamp(1 + .1 * Clamp(ratio - 1, 0, 1) - sensitivity * deficit - waterlogging, .03, 1.1);
    }
}

public sealed record PlantObservation(int Day, double RainMm, double YearToDateMm, double MeanStoredMm,
    int DryDays, double Cover, int Richness, string Dominant, double LeadingCover);

public sealed class VegetationHistory
{
    public NaturalRun Source { get; }
    private readonly PlantStand stand;
    private readonly List<PlantObservation> samples = [];
    public IReadOnlyList<PlantObservation> Samples => samples;
    private long annualRain;

    public VegetationHistory(Survey land, NaturalRun source)
    {
        if (NaturalRun.From(land, source.Plan.Cell, source.Plan.Rules) != source.Plan)
            throw new ArgumentException("The plant history requires the matching survey and climate.");
        Source = source;
        stand = new(land.Data, source.Plan.Cell, land.Seed);
    }

    // Consume only complete seasons. Reading an earlier month never supplies future rain.
    public void Update()
    {
        while (samples.Count * 3 + 3 <= Source.Months.Count)
        {
            int first = samples.Count * 3;
            if (first % 12 == 0) annualRain = 0;
            long rain = 0, stored = 0;
            int dry = 0;
            double survival = 1;
            for (int i = first; i < first + 3; i++)
            {
                var month = Source.Months[i];
                var water = Source.PlantMonths[i];
                stored += water.StorageSum; dry += water.DryDays; rain += month.Rain;
                if (water.Burned > 0) survival *= 1 - Min(1, water.Burned / (double)Max(1, month.Wood.Open));
            }
            annualRain += rain;
            var season = new GrowingSeason(rain / 1000d, stored / 90000d, dry, 1 - survival);
            stand.AdvanceObserved(season);
            string leader = "Bare";
            double leading = 0;
            int count = 0;
            foreach (var plant in Flora.All)
            {
                double cover = stand.Cover(plant);
                if (cover >= .001) count++;
                if (cover > leading) { leader = plant.Name; leading = cover; }
            }
            samples.Add(new((first + 3) * 30, season.RainMm, annualRain / 1000d, season.MeanStoredMm,
                dry, stand.Total, count, leader, leading));
        }
    }

    public PlantObservation? AtDay(int day)
    {
        if (day < 0 || day > Source.State.Day) throw new ArgumentOutOfRangeException(nameof(day));
        Update();
        return day < 90 ? null : samples[day / 90 - 1];
    }
}
