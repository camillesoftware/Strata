namespace Strata.Contracts;

public enum TerrainField { Separation, Sea, Relief, Faults, Rock, Soil, Grade, Amount }

public sealed record Setting(string Label, string Unit, int Minimum, int Maximum, int Default, string Effect);

public sealed record TerrainRules
{
    public static Setting Describe(TerrainField field) => field switch
    {
        TerrainField.Separation => new("Continent separation", "%", 50, 150, 100, "Wider gaps lower the shelf near the coast."),
        TerrainField.Sea => new("Sea level", "m", -500, 500, 0, "Higher water submerges low ground."),
        TerrainField.Relief => new("Relief", "%", 25, 200, 100, "Scales elevation before erosion."),
        TerrainField.Faults => new("Fault strength", "%", 0, 200, 100, "Changes uplift and fracturing along faults."),
        TerrainField.Rock => new("Sedimentary cover", "%", 0, 200, 100, "Changes exposed rock and water retention."),
        TerrainField.Soil => new("Soil depth", "%", 0, 200, 100, "Affects roots, food and suitable sites."),
        TerrainField.Grade => new("Ore grade", "%", 0, 200, 100, "Changes which mineral deposits qualify."),
        TerrainField.Amount => new("Deposit size", "%", 0, 200, 100, "Scales remaining units in finite deposits."),
        _ => throw new ArgumentOutOfRangeException(nameof(field))
    };

    private readonly int[] values;
    public bool Evolved { get; init; }
    public TerrainRules() : this(Enum.GetValues<TerrainField>().Select(f => Describe(f).Default).ToArray()) { }
    private TerrainRules(int[] values) => this.values = values;
    public int this[TerrainField field] => values[(int)field];
    public double Factor(TerrainField field) => this[field] / 100d;
    public TerrainRules With(TerrainField field, int value)
    {
        var spec = Describe(field);
        if (value < spec.Minimum || value > spec.Maximum)
            throw new ArgumentOutOfRangeException(nameof(value), $"{spec.Label} requires {spec.Minimum} to {spec.Maximum} {spec.Unit}.");
        int[] next = (int[])values.Clone();
        next[(int)field] = value;
        return new(next) { Evolved = Evolved };
    }
    public string Fingerprint => (Evolved ? "geo2-" : "") + string.Join("-", values);
    public bool Standard => Enum.GetValues<TerrainField>().All(f => this[f] == Describe(f).Default);
}
