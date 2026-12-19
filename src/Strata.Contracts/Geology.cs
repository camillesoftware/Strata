namespace Strata.Contracts;

public enum Landform : byte
{
    Sea, Lake, Plain, Hills, Foothills, YoungRange, AncientRange, Volcano, Pass,
    RiftValley, RiverValley, Gorge, Canyon, Floodplain, Plateau, Mesa, Escarpment, Highlands,
    Glacier, GlacialValley, Cirque, Moraine, Fjord, Delta, Estuary, Lagoon, BarrierIsland,
    Karst, Sinkhole, Dunes, SaltFlat, Wadi, Badlands
}

public enum Wetland : byte { None, Marsh, Swamp, Bog, Fen, Mangrove, SaltMarsh }

// Historical measurements survive earthworks. Landforms and habitats are re-evaluated.
public sealed class Geology(int length)
{
    public int[] RangeAgeMa { get; } = new int[length];
    public int[] IceCut { get; } = new int[length];
    public int[] Till { get; } = new int[length];
    public Landform[] Form { get; } = new Landform[length];
    public Wetland[] Wet { get; } = new Wetland[length];

    public static string Name(Landform form) => form switch
    {
        Landform.YoungRange => "Young mountains", Landform.AncientRange => "Ancient mountains",
        Landform.Pass => "Mountain pass", Landform.RiftValley => "Rift valley",
        Landform.RiverValley => "V-shaped river valley", Landform.GlacialValley => "U-shaped glacial valley",
        Landform.BarrierIsland => "Barrier island", Landform.SaltFlat => "Salt flat",
        _ => form.ToString()
    };

    public static string Name(Wetland wet) => wet switch
    {
        Wetland.SaltMarsh => "Salt marsh", Wetland.Swamp => "Forested swamp", _ => wet.ToString()
    };

    public string Describe(int cell)
    {
        string name = Name(Form[cell]);
        return Wet[cell] == Wetland.None ? name : name + " · " + Name(Wet[cell]);
    }

    public string Measurements(int cell)
    {
        string text = Describe(cell);
        if (RangeAgeMa[cell] > 0) text += $"\nLast uplift about {RangeAgeMa[cell]} million years ago";
        if (IceCut[cell] > 0 || Till[cell] > 0)
        {
            text += $"\nIce erosion {IceCut[cell]} m · Till {Till[cell]} m";
        }
        return text;
    }
}
