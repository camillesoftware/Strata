using Strata.Contracts;
using static System.Math;
using static Strata.Core.Geography;

namespace Strata.Simulation;

internal static class Landscapes
{
    // Opposing banks distinguish a valley from a hillside. A saddle needs a
    // second, perpendicular descent. Never treat survey edges as coastlines.
    private readonly record struct Shape(int Walls, int Drop, int Rise, int Saddle,
        int HighSides, int LowSides, int MarineSides, bool Strait, bool NearSea);

    private static Shape Profile(Grid d, int i)
    {
        int x = i % d.Columns, y = i / d.Columns, z = d.Height[i];
        int walls = 0, drop = 0, rise = 0, saddle = 0, high = 0, low = 0, marine = 0;
        bool strait = false, nearSea = false;
        ReadOnlySpan<int> dx = [1, 1, 0, -1, -1, -1, 0, 1];
        ReadOnlySpan<int> dy = [0, 1, 1, 1, 0, -1, -1, -1];
        Span<int> rim = stackalloc int[8];
        Span<bool> sea = stackalloc bool[8];
        for (int n = 0; n < 8; n++)
        {
            int r = 0;
            sea[n] = false;
            for (int step = 1; step <= 4; step++)
            {
                int a = x + dx[n] * step, b = y + dy[n] * step;
                if ((uint)a >= d.Columns || (uint)b >= d.RowCount) break;
                int j = a + b * d.Columns;
                if (d.Water[j] == 1)
                {
                    nearSea = true;
                    if (step <= 2) sea[n] = true;
                }
                r = d.Surface[j] - z;
                rise = Max(rise, r);
                drop = Max(drop, -r);
            }
            rim[n] = r;
            if (r > 70) high++;
            if (r < -70) low++;
            if (sea[n]) marine++;
        }
        for (int n = 0; n < 4; n++)
        {
            int flank = Min(rim[n], rim[n + 4]);
            walls = Max(walls, flank);
            saddle = Max(saddle, Min(flank, -Max(rim[n + 2], rim[(n + 6) % 8])));
            strait |= sea[n] && sea[n + 4];
        }
        return new(walls, drop, rise, saddle, high, low, marine, strait, nearSea);
    }

    private static Landform Classify(Grid d, Geology geo, int i)
    {
        int h = d.Height[i], w = d.Water[i], grade = d.Slope[i], ice = geo.IceCut[i];
        if (w == 1) return ice > 0 ? Landform.Fjord : Landform.Sea;
        var shape = Profile(d, i);
        if (w == 2)
        {
            if (shape.NearSea && d.Surface[i] <= 8 && d.Surface[i] - h <= 6) return Landform.Lagoon;
            if (ice > 0 && shape.HighSides >= 5) return Landform.Cirque;
            return Landform.Lake;
        }
        int summer = d.Temp[i] + d.Range[i];
        bool channel = w is 3 or 4, dry = d.Biome[i] is 3 or 4;
        if (summer < 10 && d.Rain[i] >= 180 && (ice >= 4 || h > 1800)) return Landform.Glacier;
        if (ice >= 8 && shape.HighSides >= 5 && shape.Drop < 65) return Landform.Cirque;
        if (ice >= 6 && shape.Walls >= 50) return Landform.GlacialValley;
        if (geo.Till[i] >= 2) return Landform.Moraine;
        if (d.Coast[i] != 0 && channel)
            return d.Silt[i] > 0 && grade <= 3 ? Landform.Delta : Landform.Estuary;
        if (h <= 12 && !channel && shape.Strait && shape.MarineSides >= 4 && shape.Rise < 30)
            return Landform.BarrierIsland;
        if (dry && !channel)
        {
            if (grade <= 1 && d.Setting[i] == 9 && shape.Drop <= 4 && d.Fresh[i] > 2) return Landform.SaltFlat;
            if (d.Flow[i] >= 2500 && d.Cut[i] > 0) return Landform.Wadi;
            if (grade >= 6 && d.Rock[i] is 3 or 5 && d.Cut[i] > 0) return Landform.Badlands;
            if (grade <= 3 && d.Soil[i] == 2 && d.Biome[i] == 3 && d.Fresh[i] > 2) return Landform.Dunes;
        }
        if (channel && shape.Walls >= 45)
        {
            if (shape.Walls >= 230 && d.Rock[i] is 3 or 4 or 5) return Landform.Canyon;
            return shape.Walls >= 145 ? Landform.Gorge : Landform.RiverValley;
        }
        if (d.Flood[i] >= 40 && grade <= 4) return Landform.Floodplain;
        if (d.Cave[i] != 0 && shape.HighSides >= 4 && shape.Drop < 25) return Landform.Sinkhole;
        if (d.Rock[i] == 4 && d.Rain[i] > 370 && (d.Cave[i] != 0 || d.Fracture[i] >= 30))
            return Landform.Karst;
        if (!channel && shape.Saddle >= 75 && grade <= 18) return Landform.Pass;
        if (h > 300 && grade <= 3 && shape.LowSides >= 6 && d.Rock[i] is 3 or 4) return Landform.Mesa;
        if (grade >= 16 && shape.Drop > 180 && shape.Rise < 90) return Landform.Escarpment;
        if (h >= 850 && grade <= 3 && shape.Rise + shape.Drop <= 145) return Landform.Plateau;
        if (d.Setting[i] == 5) return Landform.RiftValley;
        if (d.Setting[i] == 6 && h > 500) return Landform.Volcano;
        if (geo.RangeAgeMa[i] > 0)
        {
            if (h < 650 || shape.Rise > 300 && h < 1100) return Landform.Foothills;
            return geo.RangeAgeMa[i] >= 180 ? Landform.AncientRange : Landform.YoungRange;
        }
        return h >= 900 ? Landform.Highlands : shape.Rise + shape.Drop >= 130 ? Landform.Hills : Landform.Plain;
    }

    private static Wetland Habitat(Grid d, int i)
    {
        int summer = d.Temp[i] + d.Range[i];
        if (d.Water[i] is 1 or 2 or 3 or 4 || summer < 80 || d.Slope[i] > 5) return Wetland.None;
        double moisture = d.Rain[i] / (460 + Max(0, d.Temp[i]) * 3.8);
        if (d.Coast[i] != 0 && d.Height[i] <= 5 && moisture >= .45)
            return d.Temp[i] - d.Range[i] > 90 && moisture > .85 ? Wetland.Mangrove : Wetland.SaltMarsh;
        bool groundwater = d.Aquifer[i] >= 60 && (d.Fresh[i] <= 1 || d.Water[i] == 5);
        bool stagnant = d.Slope[i] <= 1 && (d.Soil[i] == 7 || d.Rock[i] is 1 or 2 or 5);
        if (stagnant && moisture > 1.25 && d.Temp[i] < 110 && !groundwater) return Wetland.Bog;
        if (groundwater && d.Slope[i] <= 2 && moisture > .8 && d.Flood[i] < 55) return Wetland.Fen;
        if (moisture < .55 || d.Flood[i] < 40 && !(stagnant && moisture > 1.1)) return Wetland.None;
        bool trees = summer >= 155 && d.SoilDepth[i] >= 45 && (d.Timber[i] >= 40 || moisture > 1);
        return trees ? Wetland.Swamp : Wetland.Marsh;
    }

    public static void Develop(Grid d, Geology geo)
    {
        for (int i = 0; i < d.Length; i++)
        {
            var form = geo.Form[i] = Classify(d, geo, i);
            if (d.Water[i] is 1 or 2) continue;
            if (form == Landform.Glacier)
            {
                d.Biome[i] = 1;
                d.Food[i] = d.Pasture[i] = d.Timber[i] = d.SoilDepth[i] = d.Soil[i] = d.Cost[i] = 0;
                continue;
            }
            var wet = geo.Wet[i] = Habitat(d, i);
            if (wet != Wetland.None)
            {
                bool forest = wet is Wetland.Swamp or Wetland.Mangrove;
                d.Biome[i] = 9;
                d.Soil[i] = 5;
                d.Timber[i] = forest ? 72 : 8;
                d.Food[i] /= wet is Wetland.Mangrove or Wetland.SaltMarsh or Wetland.Bog ? 12 : 4;
                d.Pasture[i] /= forest ? 6 : 3;
                d.Game[i] = Min(100, d.Game[i] + 10);
                if (d.Cost[i] > 0) d.Cost[i] += forest || wet == Wetland.Bog ? 32 : 18;
            }
            else if (form is Landform.Dunes or Landform.SaltFlat or Landform.Badlands)
            {
                d.Food[i] /= 5;
                d.Pasture[i] /= 3;
                if (d.Cost[i] > 0) d.Cost[i] += 12;
            }
            else if (form == Landform.Pass && d.Cost[i] > 0) d.Cost[i] = Max(12, d.Cost[i] * 4 / 5);
            else if (form is Landform.Gorge or Landform.Canyon or Landform.Sinkhole && d.Cost[i] > 0) d.Cost[i] += 28;
        }
    }
}
