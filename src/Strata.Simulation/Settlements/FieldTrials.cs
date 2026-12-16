using System.Collections.Immutable;

namespace Strata.Simulation;

public sealed record HabitatYear(int Year, int Rain, int Timber, int Fertility, int Cover,
    int Population, int Births, int Deaths, int Movement, string Recovery)
{
    public override string ToString() => $"Y{Year} rain {Rain}, cut {Timber}, fertility {Fertility}, cover {Cover}, " +
        $"animals {Population} (+{Births} births −{Deaths} deaths, migration {Movement}). {Recovery}";
}

public sealed record HabitatTrial(bool Hunt, bool Clear, HabitatYear[] Years)
{
    public static HabitatTrial Run(uint seed, bool hunt, bool clear)
    {
        int cover = 90, fertility = 90, animals = 60;
        var years = new List<HabitatYear>();
        for (int year = 1; year <= 12; year++)
        {
            int rain = (int)((seed + 31u * year) % 11) + 2;
            int timber = clear && year <= 4 ? Math.Min(cover, 26) : 0;
            cover -= timber;
            fertility = Math.Clamp(fertility + (cover >= 20 ? 2 : -5) - timber / 2, 0, 100);
            if (cover >= 10 && fertility >= 20) cover = Math.Min(100, cover + rain / 2);
            int births = Math.Min(animals / 4, cover / 5);
            int deaths = Math.Min(animals, animals / 10 + (hunt && year <= 4 ? 14 : 0));
            int movement = Math.Clamp((cover - animals) / 6, -Math.Min(8, animals - deaths), 4);
            animals += births - deaths + movement;
            string why = year <= 4 ? "Trial" : cover < 10 ? "No seed cover for regrowth." :
                fertility < 20 ? "Soil depleted." : animals < 60 && births + movement <= deaths ?
                "No net recruitment." : "Interventions stopped.";
            years.Add(new(year, rain, timber, fertility, cover, animals, births, deaths, movement, why));
        }
        return new(hunt, clear, years.ToArray());
    }
}

public sealed record FieldObservation(string Subject, bool Prediction, string Evidence, bool Actual, string History)
{
    public string Citation { get; init; } = "";
    public override string ToString() => $"{Subject} · {(Prediction == Actual ? "Matched" : "Missed")}\n" +
        $"Observed · {Citation}\nInferred {(Prediction ? "yes" : "no")} · {Evidence}\n" +
        $"Record {(Actual ? "yes" : "no")} · {History}";
}

// Coordinates are percentages of the training sketch. Only observations cross the map boundary.
public sealed record TracePoint(int X, int Y, string Description);

public sealed record FieldSketch(string Name, string Question, bool FollowsWater, ImmutableArray<TracePoint> Points)
{
    public string Citation(int index) => $"{index + 1} · {Points[index].Description}";
    public string Route => string.Join(" → ", Enumerable.Range(0, Points.Length).Select(Citation));
    public string MapLabel => $"{Name} · {Question} {Route}";
}

public sealed class StreamTrial(uint seed)
{
    private readonly List<FieldObservation> answers = [];
    private readonly int[] progress = [0, 0, 0];
    public IReadOnlyList<FieldObservation> Answers => answers.AsReadOnly();
    private static readonly TracePoint[][] Traces =
    [
        [new(14, 22, "Spring 98 m"), new(45, 72, "Reed bend 91 m"), new(85, 44, "Low bank 87 m")],
        [new(12, 72, "Headwater 112 m"), new(50, 25, "Gravel bar 101 m"), new(84, 62, "Terrace 93 m")],
        [new(17, 34, "Parallel shallow ridges"), new(49, 68, "Dark soil in strips"), new(84, 30, "Stones piled at margin")]
    ];

    public FieldSketch Sketch(int reach)
    {
        if ((uint)reach >= Traces.Length) throw new ArgumentOutOfRangeException(nameof(reach));
        bool water = reach != 2;
        return new(water ? $"Reach {reach + 1}" : "Site 3",
            water ? "Was this reach inhabited by year 8?" : "Was this site cultivated by year 8?",
            water, Traces[reach].Take(progress[reach] + 1).ToImmutableArray());
    }

    public string Inspect(int reach) => Sketch(reach).Route;
    public string Follow(int reach)
    {
        if ((uint)reach >= Traces.Length) throw new ArgumentOutOfRangeException(nameof(reach));
        progress[reach] = Math.Min(Traces[reach].Length - 1, progress[reach] + 1);
        return Inspect(reach);
    }

    public FieldObservation Record(int reach, bool prediction, string evidence, int? point = null)
    {
        var sketch = Sketch(reach);
        if (sketch.Points.Length != Traces[reach].Length || string.IsNullOrWhiteSpace(evidence) || evidence.Length > 400)
            throw new ArgumentException("Follow all three points and cite up to 400 characters of evidence.");
        if (point is int index && (uint)index >= sketch.Points.Length)
            throw new ArgumentOutOfRangeException(nameof(point));
        bool field = reach == 2;
        bool actual = field || reach == seed % 2;
        var answer = new FieldObservation(field ? "Site 3 · Old field" : sketch.Name, prediction, evidence, actual,
            field ? "Y2–6 cereal strips, fallow by Y8." : actual ?
                "Earliest known home Y3. Y8 six occupants, fish and garden." :
                "Y8 unoccupied. No known earlier home or livelihood.")
        { Citation = point is int cited ? sketch.Citation(cited) : sketch.Route };
        answers.Add(answer);
        return answer;
    }
}
