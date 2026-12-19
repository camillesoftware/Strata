using System.Text.Json.Serialization;

namespace Strata.Contracts;

public readonly record struct Position(double Lat, double Lon);

public sealed record Catchment(int Cells, int Food, int Pasture, int Wood, int Stone, int Game,
    int Fish, int Ore, int[] Land, int[] Shoreline);
public sealed record Site(string Id, int Cell, int Type, int Score, int Source, bool Coast,
    int Support, Catchment Catchment);
public sealed record Corridor(string From, string To, int Minutes, int[] Path, int[] Crossings);

public sealed record Legend
{
    public string[] Rocks { get; init; } = ["Basalt", "Granite", "Gneiss", "Sandstone", "Limestone", "Shale", "Schist", "Andesite"];
    public string[] Settings { get; init; } = ["Ocean floor", "Continental shelf", "Stable interior", "Fold belt", "Ancient range", "Rift valley", "Volcanic arc", "Deep trench", "Ocean ridge", "Sedimentary basin", "Fault zone"];
    public string[] Water { get; init; } = ["Dry ground", "Sea", "Lake", "Stream", "River", "Spring"];
    public string[] Biomes { get; init; } = ["Open water", "Ice & rock", "Tundra", "Desert", "Steppe", "Grassland", "Woodland", "Forest", "Rainforest", "Wetland", "Boreal forest"];
    public string[] Minerals { get; init; } = ["None", "Iron", "Copper", "Gold", "Coal", "Clay"];
    public string[] Soils { get; init; } = ["Bare", "Thin", "Sandy", "Loam", "Alluvial", "Waterlogged", "Volcanic", "Clay-rich"];
    public string[] Sites { get; init; } = ["Farm valley", "Woodland", "Pasture", "Fishing", "Minerals"];
}

// Property order is the v1 physical JSON wire order. The generator owns the
// arrays until publication. UI code receives rendered pixels and cell records.
public sealed class Grid
{
    public const int Width = 400, Rows = 200, Count = Width * Rows;
    [JsonIgnore] public int Columns { get; }
    [JsonIgnore] public int RowCount { get; }
    [JsonIgnore] public int Length { get; }

    public Grid(int columns = Width, int rowCount = Rows)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rowCount);
        Columns = columns;
        RowCount = rowCount;
        Length = checked(columns * rowCount);
        Height = new int[Length];
        Rain = new int[Length];
        Temp = new int[Length];
        Range = new int[Length];
        Runoff = new int[Length];
        Cover = new int[Length];
        Cut = new int[Length];
        Rock = new int[Length];
        Setting = new int[Length];
        Basement = new int[Length];
        Fracture = new int[Length];
        Silt = new int[Length];
        Surface = new int[Length];
        Flow = new int[Length];
        Inflow = new int[Length];
        Down = new int[Length];
        Water = new int[Length];
        Slope = new int[Length];
        Aquifer = new int[Length];
        Flood = new int[Length];
        Soil = new int[Length];
        SoilDepth = new int[Length];
        Biome = new int[Length];
        Food = new int[Length];
        Pasture = new int[Length];
        Timber = new int[Length];
        Game = new int[Length];
        Fish = new int[Length];
        Mineral = new int[Length];
        Cave = new int[Length];
        Stone = new int[Length];
        Cost = new int[Length];
        Fresh = new int[Length];
        Coast = new int[Length];
        Stock = new int[Length];
    }

    public int[] Height { get; init; }
    public int[] Rain { get; init; }
    public int[] Temp { get; init; }
    public int[] Range { get; init; }
    public int[] Runoff { get; init; }
    public int[] Cover { get; init; }
    public int[] Cut { get; init; }
    public int[] Rock { get; init; }
    public int[] Setting { get; init; }
    public int[] Basement { get; init; }
    public int[] Fracture { get; init; }
    public int[] Silt { get; init; }
    public int[] Surface { get; init; }
    public int[] Flow { get; init; }
    public int[] Inflow { get; init; }
    public int[] Down { get; init; }
    public int[] Water { get; init; }
    public int[] Slope { get; init; }
    public int[] Aquifer { get; init; }
    public int[] Flood { get; init; }
    public int[] Soil { get; init; }
    public int[] SoilDepth { get; init; }
    public int[] Biome { get; init; }
    public int[] Food { get; init; }
    public int[] Pasture { get; init; }
    public int[] Timber { get; init; }
    public int[] Game { get; init; }
    public int[] Fish { get; init; }
    public int[] Mineral { get; init; }
    public int[] Cave { get; init; }
    public int[] Stone { get; init; }
    public int[] Cost { get; init; }
    public int[] Fresh { get; init; }
    public int[] Coast { get; init; }
    public int[] Stock { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Geology? Geology { get; init; }
}

public sealed record Survey(string Format, int Version, int PlanetVersion, uint Seed,
    string Id, Position Center, int Width, int Rows, int CellKm, int BufferKm,
    string Projection, Legend Legend, Grid Data, Site[] Sites, Corridor[] Routes, string? Start)
{
    [JsonIgnore] public Func<Position, int>? SampleElevation { get; init; }
}
