using Godot;
using Strata.Contracts;
using Strata.Core;
using Strata.Simulation;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

// World pixels are point samples of the physical generator. Only a watershed survey
// has enough resolution to describe watercourses, ecology or a site's catchment.
internal sealed class WorldRelief
{
    internal const int Width = 800, Height = 400;
    internal readonly Planet.Point[] Points = new Planet.Point[Width * Height];
    internal readonly Planet Planet;
    internal readonly SurveyPlan Setup;
    internal readonly Legend Names = new();
    internal readonly int Summit, Trench;
    internal readonly double LandPercent;

    internal WorldRelief(SurveyPlan setup, CancellationToken token)
    {
        Setup = setup;
        Planet = new Planet(setup.Seed, SurveyDraft.Restore(setup).Snapshot());
        Parallel.For(0, Height, new ParallelOptions
        {
            CancellationToken = token, MaxDegreeOfParallelism = Math.Clamp(System.Environment.ProcessorCount - 2, 1, 8)
        }, y =>
        {
            for (int i = y * Width; i < (y + 1) * Width; i++) Points[i] = Planet.Sample(At(i));
        });
        double area = 0, land = 0;
        for (int i = 0; i < Points.Length; i++)
        {
            if (Points[i].Height > Points[Summit].Height) Summit = i;
            if (Points[i].Height < Points[Trench].Height) Trench = i;
            double weight = Math.Cos(At(i).Lat * Geography.Rad);
            area += weight;
            if (Points[i].Height > 0) land += weight;
        }
        LandPercent = 100 * land / area;
    }

    internal static Strata.Contracts.Position At(int i) =>
        new(90 - (i / Width + .5) * 180 / Height, (i % Width + .5) * 360 / Width - 180);
    internal static int Index(Strata.Contracts.Position p) =>
        Math.Clamp((int)((90 - p.Lat) * Height / 180), 0, Height - 1) * Width +
        Math.Clamp((int)((Geography.Wrap(p.Lon) + 180) * Width / 360), 0, Width - 1);

    private static readonly int[] Biome = [0x237997,0xdbe3dc,0xa7b598,0xe3bc73,0xb6ad60,0x95b361,0x56955c,0x237658,0x115543,0x61b6a8,0x42665b];
    private static readonly int[] Rock = [0x475578,0xe69e87,0x9286ae,0xd3aa64,0x94b8a0,0x668792,0xa27984,0xd16445];
    private static readonly int[] Minerals = [0x47544d,0xdc8867,0x5dd4ab,0xffdc65,0x24222e,0xbb8adc];
    private static int Mix(int a, int b, double ratio)
    {
        double t = Math.Clamp(ratio, 0, 1);
        int Channel(int shift) => (int)(((a >> shift) & 255) * (1 - t) + ((b >> shift) & 255) * t);
        return Channel(16) << 16 | Channel(8) << 8 | Channel(0);
    }

    private static int Relief(int h) => h switch
    {
        < -3200 => Mix(0x07192f,0x113753,(h + 6800) / 3600d),
        < -900 => Mix(0x113753,0x186087,(h + 3200) / 2300d),
        <= 0 => Mix(0x186087,0x53b5be,(h + 900) / 900d),
        < 90 => Mix(0xe3d599,0x729c64,h / 90d),
        < 720 => Mix(0x729c64,0x437c53,(h - 90) / 630d),
        < 1400 => Mix(0x437c53,0xb2a363,(h - 720) / 680d),
        < 2600 => Mix(0xb2a363,0x956f59,(h - 1400) / 1200d),
        _ => Mix(0x956f59,0xfffdf1,(h - 2600) / 1700d)
    };

    private static int RangeColor(int age, int height) => age switch
    {
        0 => height <= 0 ? Relief(height) : 0x43534D,
        <= 65 => Mix(0xffce73, 0xde603a, age / 65d),
        _ => Mix(0xb4a0df, 0x7853a4, (age - 180) / 520d)
    };

    private static int FormColor(Geology geo, int i, int h) => geo.Form[i] switch
    {
        Landform.Sea => Relief(h), Landform.Lake => 0x307DA4,
        Landform.Glacier => 0xf3feff, Landform.GlacialValley or Landform.Cirque => 0x94d9ec,
        Landform.Moraine => 0x8c9eac, Landform.Fjord => 0x4698b1,
        Landform.RiverValley or Landform.RiftValley => 0x269782,
        Landform.Gorge or Landform.Canyon => 0x275767,
        Landform.Delta or Landform.Floodplain => 0x79c697,
        Landform.Estuary or Landform.Lagoon => 0x51bdc3,
        Landform.YoungRange or Landform.AncientRange => RangeColor(geo.RangeAgeMa[i], h),
        Landform.Pass => 0xffe885, Landform.Volcano => 0xb74338,
        Landform.Karst or Landform.Sinkhole => 0x566f39,
        Landform.Dunes or Landform.SaltFlat or Landform.BarrierIsland => 0xe9d18a,
        Landform.Wadi or Landform.Badlands => 0xb57b51,
        Landform.Escarpment or Landform.Mesa => 0x785242,
        Landform.Plateau or Landform.Highlands => 0xba9464,
        Landform.Hills or Landform.Foothills => 0x968d5e,
        _ => 0x7ca26a
    };

    internal Image Render(Survey? region, string layer, double[]? plantValues = null)
    {
        var d = region?.Data;
        int w = region?.Width ?? Width, rows = region?.Rows ?? Height;
        var pixels = new byte[w * rows * 3];
        int H(int i) => d == null ? Points[i].Height : d.Height[i];
        for (int i = 0; i < w * rows; i++)
        {
            int h = H(i), west = i % w == 0 ? i : i - 1, north = i < w ? i : i - w;
            int water = d == null ? h <= 0 ? 1 : 0 : d.Water[i];
            int c = layer switch
            {
                "Rock" => Rock[d?.Rock[i] ?? Points[i].Rock],
                "Range age" => RangeColor(d?.Geology?.RangeAgeMa[i] ?? (d == null ? Points[i].RangeAgeMa : 0), h),
                "Landforms" when d?.Geology != null => FormColor(d.Geology, i, h),
                "Wetlands" when d?.Geology != null => d.Geology.Wet[i] switch
                {
                    Wetland.Marsh => 0x69d6bd, Wetland.Swamp => 0x079762,
                    Wetland.Bog => 0xcc91c5, Wetland.Fen => 0xd1df75,
                    Wetland.SaltMarsh => 0xf1be80, Wetland.Mangrove => 0x8aec54,
                    _ => 0x384742
                },
                "Fractures" => Mix(0x16314a,0xffa252,(d?.Fracture[i] ?? Points[i].Fracture) / 100d),
                "Biome" => Biome[d!.Biome[i]],
                "Water" => Mix(0x433d36,0x91b887,d!.Aquifer[i] / 100d),
                "Food" => Mix(0x533d45,0xd1ee74,d!.Food[i] / 100d),
                "Deposits" => Minerals[d!.Mineral[i]],
                "Rain" => Mix(0xb56b42,0x60d9eb,d!.Rain[i] / 1800d),
                _ => Relief(h)
            };
            if (water > 0 && layer is not ("Rock" or "Fractures" or "Landforms" or "Range age" or "Wetlands"))
                c = water switch
                {
                    1 => Relief(Math.Min(0,h)), 2 => 0x207ba3, 3 => 0x58bcd6, 4 => 0x85efff, _ => 0xb9fcf0
                };
            if (plantValues != null)
            {
                double value = plantValues[i];
                c = value <= 0 ? water is 1 or 2 ? 0x0B2338 : water >= 3 ? 0x38768F : 0x39404B :
                    value < .55 ? Mix(0x11545C, 0x50BE92, value / .55) : Mix(0x50BE92, 0xFFDA67, (value - .55) / .45);
            }
            if (layer == "Wetlands" && water != 0 && d?.Geology?.Wet[i] == Wetland.None)
                c = water is 1 or 2 ? 0x112e46 : 0x225773;
            double shade = Math.Clamp((H(west) + H(north) - 2d * h) / (d == null ? 4300 : 410), -.29, .24);
            if (layer != "Relief") shade *= .4;
            if (water > 0) shade *= .32;
            if (h > 0 && (H(west) <= 0 || H(north) <= 0) && layer == "Relief") c = 0xe2d79c;
            int Channel(int shift) => Math.Clamp((int)(((c >> shift) & 255) * (1 + shade)), 0, 255);
            pixels[3 * i] = (byte)Channel(16); pixels[3 * i + 1] = (byte)Channel(8); pixels[3 * i + 2] = (byte)Channel(0);
        }
        return Image.CreateFromData(w, rows, false, Image.Format.Rgb8, pixels);
    }
}
