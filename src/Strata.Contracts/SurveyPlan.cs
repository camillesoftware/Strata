namespace Strata.Contracts;

// Ordering is a ceiling on disclosure. The local viewer can further restrict it.
public enum SurveyMode { Discovery, Selection, WorldBuilder }

public sealed record RegionalDraw(int Order, int Min, int Max, uint Seed, int Resolved);
public sealed record FieldPlan(TerrainField Field, string Unit, int Parent, int? Pin, bool Locked,
    RegionalDraw[] Draws, int Effective);

public sealed record SurveyPlan(uint Seed, Position Center, bool ProtectCoast, FieldPlan[] Fields)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Evolved { get; init; }
}

public sealed record PhysicalManifest(string Format, int Version, string State, string Content,
    int ContentVersion, int RulesVersion, int PlanetVersion, int PhysicalVersion, SurveyMode Mode,
    DateTimeOffset CreatedUtc, string Id, int Width, int Rows, int CellKm, int BufferKm,
    string Projection, string HeightUnit, string FlowUnit, int Bytes, string Sha256, SurveyPlan Setup);
