using Strata.Contracts;
using static System.Math;
using static Strata.Core.Geography;

namespace Strata.Simulation;

internal static class Ecology
{
    internal static int[] Neighbors(int columns) => [-1, 1, -columns, columns, -columns - 1, -columns + 1, columns - 1, columns + 1];
    private static readonly double[] Permeability = [.6, .18, .15, .85, .96, .12, .2, .48];
    private static readonly double[] Forest = [0, 0, .04, 0, .03, .1, .54, .84, 1, .36, .76];
    private static readonly int[] Yield = [0, 31, 17, 2, 47, 60];
    private static int Score(double value) => Nearest(Unit(value) * 100);

    public static void Develop(Grid d, int[] intrusion, int[] prospects, TerrainRules rules, Grid? parent = null)
    {
        Array.Fill(d.Fresh, 255);
        int[] neighbors = Neighbors(d.Columns);
        int[] queue = new int[d.Length];
        int count = 0;
        for (int i = 0; i < d.Length; i++)
        {
            if (parent == null) d.Cover[i] = Max(0, d.Cover[i] - d.Cut[i]);
            int rock = d.Rock[i] = d.Cover[i] switch
            {
                > 1180 => 3,
                > 865 => 5,
                > 380 => 4,
                > 0 => 3,
                _ => d.Basement[i]
            };
            bool sea = d.Height[i] <= 0, lake = !sea && d.Surface[i] > d.Height[i];
            double aquifer = Unit(d.Rain[i] / 1100d) * Unit(.14 + .78 * Permeability[rock] + .003 * d.Fracture[i]);
            d.Aquifer[i] = sea ? 0 : Score(aquifer);
            bool spring = parent != null ? parent.Water[i] == 5 && d.Flow[i] > 1700 :
                aquifer > .52 && prospects[i] > 86 && d.Flow[i] > 1700 && d.Temp[i] > -40;
            d.Water[i] = sea ? 1 : lake ? 2 : d.Flow[i] >= 105000 ? 4 : d.Flow[i] >= 15000 ? 3 : spring ? 5 : 0;
            if (d.Water[i] >= 2) { d.Fresh[i] = 0; queue[count++] = i; }
        }
        // Distance to fresh water is a four-neighbour search over land.
        for (int k = 0; k < count; k++)
        {
            int i = queue[k];
            for (int t = 0; t < 4; t++)
            {
                int j = i + neighbors[t];
                if ((uint)j >= d.Length || Abs(j % d.Columns - i % d.Columns) > 1 || d.Fresh[j] != 255 || d.Water[j] == 1) continue;
                d.Fresh[j] = Min(254, d.Fresh[i] + 1);
                queue[count++] = j;
            }
        }
        for (int i = 0; i < d.Length; i++)
        {
            Habitat(d, i, parent == null ? intrusion[i] : 0, parent == null ? prospects[i] : 0, rules, neighbors);
            if (parent != null) d.Cave[i] = parent.Cave[i];
        }
        if (d.Geology is { } geo) Landscapes.Develop(d, geo);
    }

    private static void Habitat(Grid d, int i, int intrusion, int prospect, TerrainRules rules, int[] neighbors)
    {
        int kind = d.Water[i], rock = d.Rock[i], rain = d.Rain[i];
        double temp = d.Temp[i] / 10d, summer = temp + d.Range[i] / 10d, wet = rain / (460 + Max(0, temp) * 38);
        if (kind is 1 or 2)
        {
            d.Fish[i] = Score((kind == 1 ? Clamp(1 + d.Height[i] / 1200d, .15, 1) : .82) * Unit((summer + 3) / 14));
            return;
        }
        double slope = 0, flood = kind == 4 ? .93 : kind == 3 ? .7 : 0;
        for (int m = 0; m < 8; m++)
        {
            int j = i + neighbors[m];
            if ((uint)j >= d.Length || Abs(j % d.Columns - i % d.Columns) > 1) continue;
            slope = Max(slope, Abs(d.Height[i] - d.Surface[j]) * (m < 4 ? 1 : .707));
            if (d.Water[j] == 1) d.Coast[i] = 1;
            if (d.Water[j] is >= 2 and <= 4)
            {
                double rise = Max(0, d.Height[i] - d.Surface[j]);
                flood = Max(flood, (d.Water[j] == 4 ? .88 : .56) * Unit(1 - rise / 16));
            }
        }
        d.Slope[i] = Nearest(Clamp(slope / 10, 0, 100));
        d.Flood[i] = Score(flood);
        double gentle = Unit(1 - slope / 170), warmth = Unit((summer - 4) / 14) * Unit((temp + 7) / 13);
        double moisture = Unit(wet + .22 / (1 + d.Fresh[i]) + .13 * d.Aquifer[i] / 100);
        double rich = Unit(.49 + (rock is 7 or 0 ? .18 : rock == 3 ? -.17 : 0) + .24 * wet + .22 * flood);
        double depth = Clamp(1.18 - slope / 135, .04, 1) * Clamp(.34 + .48 * wet, .12, 1);
        double soil = rules.Factor(TerrainField.Soil);
        d.SoilDepth[i] = Nearest((142 * depth + Min(65, d.Silt[i] * 18)) * soil);
        depth = Unit(depth * soil);
        d.Soil[i] = depth < .06 ? 0 : depth < .22 ? 1 : flood > .75 ? 5 : d.Silt[i] > 0 || flood > .32 ? 4 :
            rock is 0 or 7 ? 6 : rock == 3 ? 2 : rock == 5 ? 7 : 3;
        int biome = d.Biome[i] = summer < 1 || slope > 360 ? 1 : summer < 8 ? 2 : wet < .23 ? 3 : flood > .7 && wet > .85 ? 9 :
            wet < .46 ? 4 : wet < .67 ? 5 : temp < 4 ? 10 : wet < .95 ? 6 : temp > 19 && wet > 1.37 ? 8 : 7;
        double forest = Forest[biome];
        d.Timber[i] = Score(forest * (.62 + .38 * depth));
        d.Game[i] = Score((.2 + .5 * forest + .35 * moisture) * Unit(summer / 13) * (.6 + .4 * gentle));
        d.Pasture[i] = Score((1 - .82 * forest) * Unit((summer - 2) / 11) * moisture * gentle);
        d.Food[i] = Score(warmth * moisture * rich * gentle * Unit(depth + .26) * (1 - .74 * flood));
        d.Fish[i] = kind is 3 or 4 ? Score(Clamp(d.Flow[i] / 130000d, .22, 1) * Unit(summer / 12)) : 0;
        d.Stone[i] = Score((rock == 5 ? .32 : rock is 4 or 3 ? .95 : .72) * Unit(1 - d.Silt[i] / 8d));
        d.Cave[i] = rock == 4 && d.Cover[i] > 20 && rain > 370 && d.Fresh[i] < 4 && prospect > 74 && prospect + d.Fracture[i] * .4 > 95 ? 1 : 0;
        prospect = Min(100, Nearest(prospect * rules.Factor(TerrainField.Grade)));
        int mineral = d.Mineral[i] = prospect >= 99 && (d.Fracture[i] > 48 || intrusion > 93) ? 3 :
            prospect >= 86 && (rock == 7 || intrusion > 68) ? 2 :
            prospect >= 84 && rock is 0 or 1 or 2 or 6 ? 1 :
            prospect >= 83 && rock is 5 or 3 && d.Setting[i] == 9 ? 4 :
            prospect >= 63 && (d.Silt[i] > 0 || rock == 5) ? 5 : 0;
        if (mineral != 0)
        {
            d.Stock[i] = Nearest((prospect - 60) * Yield[mineral] * rules.Factor(TerrainField.Amount));
            if (d.Stock[i] == 0) d.Mineral[i] = 0;
        }
        d.Cost[i] = slope > 320 || kind == 4 && d.Flow[i] > 850000 ? 0 :
            Nearest(12 + slope * .23 + forest * 8 + flood * 12 + (kind == 4 ? 76 : kind == 3 ? 14 : 0));
    }
}
