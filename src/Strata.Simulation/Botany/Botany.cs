using Strata.Contracts;
using static System.Math;

namespace Strata.Simulation;

public enum PlantWeather { Normal, Drought, Wet, Frost }
public readonly record struct PlantFit(double Suitability, double Rate, string Reason)
{
    public bool Possible => Suitability > 0;
}

// Rates are mature, annual-average monthly outputs per worker under normal conditions.
// Invalid sites have no output. A good site does not imply that a plant has reached it.
public static class Botany
{
    private static PlantFit No(string why) => new(0, 0, why);
    private static double Unit(double value) => Clamp(value, 0, 1);
    public static double Summer(Grid d, int i) => (d.Temp[i] + d.Range[i]) / 10d;
    private static double Water(Grid d, int i) => d.Rain[i] + d.Aquifer[i] * 1.5 + 110d / (1 + d.Fresh[i]);

    public static PlantFit Evaluate(Grid d, int i, Plant p)
    {
        if (p.Name is "Wheat" or "Barley" or "Oats" or "Rye" or "Millet" or "Beans" or "Apple")
            return Legacy(d, i, p);
        var habitat = p.Habitat;
        bool sea = d.Water[i] == 1, lake = d.Water[i] == 2;
        bool wet = habitat is PlantHabitat.Marsh or PlantHabitat.Marine or PlantHabitat.Coast;
        if (habitat == PlantHabitat.Marine)
        {
            if (!sea || d.Height[i] < -30) return No("Needs shallow coastal water within 30 m of the surface.");
        }
        else if (habitat == PlantHabitat.Coast)
        {
            if (d.Coast[i] == 0 || d.Height[i] > 30 || sea || lake) return No("Needs a low shoreline.");
        }
        else if (sea) return No("Salt water.");
        else if (habitat == PlantHabitat.Marsh)
        {
            if (lake && d.Surface[i] - d.Height[i] > 4) return No("Lake bed is too deep.");
            if (p.Name is "Rice" or "Taro" && (lake || d.Water[i] == 4 || d.Slope[i] > 6))
                return No("Needs gentle, wet ground away from open water.");
            if (d.Water[i] == 0 && d.Flood[i] < 40 && d.Soil[i] != 5) return No("Requires wet ground or shallow fresh water.");
        }
        else if (lake) return No("Open lake.");
        if (!wet && d.Soil[i] == 5) return No("Waterlogged root zone.");
        if (!lake && !sea && d.SoilDepth[i] < p.MinDepth) return No("Soil is too shallow.");
        if (d.Slope[i] > p.MaxSlope) return No("Slope exceeds tolerance.");
        if (d.Flood[i] > p.MaxFlood) return No("Flood exposure exceeds tolerance.");
        double summer = Summer(d, i), tempGap = Abs(summer - p.Summer);
        double window = habitat switch { PlantHabitat.Alpine => 8, PlantHabitat.Field => 10, _ => 12 };
        if (tempGap >= window) return No(summer < p.Summer ? "Summer too cool." : "Summer too hot.");
        if (p.Summer >= 28 && !p.Annual && (d.Temp[i] - d.Range[i]) / 10d < -3) return No("Winter is too cold.");
        double ratio = Water(d, i) / p.Rain;
        if (!wet && ratio < .32) return No("Too dry even with available groundwater.");
        if (!wet && ratio > (habitat == PlantHabitat.Desert ? 1.9 : 2.6)) return No("Too wet for this plant.");
        double heat = 1 - .87 * tempGap / window;
        double moisture = wet ? 1 : Unit(1 - Abs(1 - ratio) * (ratio < 1 ? 1.18 : .55));
        double soil = wet ? 1 : (.66 + .34 * Unit(d.SoilDepth[i] / (p.MinDepth + 25d))) *
            (d.Soil[i] == p.FavouredSoil ? 1 : .91) * (1 - .25 * d.Slope[i] / p.MaxSlope);
        double light = habitat switch
        {
            PlantHabitat.Wood => .65 + .35 * d.Timber[i] / 100,
            PlantHabitat.Grass => 1 - d.Timber[i] * .006,
            PlantHabitat.Scrub when p.Group == "Forest floor" => .28 + .72 * d.Timber[i] / 100,
            _ => 1
        };
        double fit = Unit(heat * moisture * soil * light);
        double output = p.Output * fit * (wet ? 1 : .74 + d.Food[i] * .0026);
        string reason = fit >= .75 ? "Good match for local conditions." :
            light <= Min(heat, Min(moisture, soil)) ? "Limited by canopy cover." :
            heat <= Min(moisture, soil) ? "Limited by summer temperature." :
            moisture <= soil ? "Limited by moisture balance." : "Limited by soil or slope.";
        return new(fit, output, reason);
    }

    // The seven field and orchard profiles reproduce farming.js suitability and weather.
    private static PlantFit Legacy(Grid d, int i, Plant p)
    {
        string k = p.Name;
        double summer = Summer(d, i), water = Water(d, i);
        int rain = d.Rain[i], soil = d.Soil[i], slope = d.Slope[i], depth = d.SoilDepth[i];
        if (d.Water[i] is 1 or 2) return No("Open water.");
        if (soil is 0 or 5) return No("Bare or waterlogged soil.");
        if (depth < p.MinDepth) return No("Soil is too shallow.");
        if (slope > p.MaxSlope) return No("Slope exceeds tolerance.");
        if (d.Flood[i] > p.MaxFlood) return No("Flood exposure exceeds tolerance.");
        int low = k switch { "Rye" => 9, "Oats" => 10, "Barley" => 11, "Millet" => 21, "Apple" => 17, _ => 15 };
        if (summer < low) return No("Summer too cool.");
        if (k == "Oats" && summer > 28 || k == "Rye" && summer > 26) return No("Summer too hot.");
        if (water < (k == "Millet" ? 275 : 400)) return No("Not enough available water.");
        if (k == "Millet" && rain > 1580 || k == "Wheat" && rain > 1680) return No("Excess rainfall.");
        bool favoured = soil switch
        {
            2 => k is "Millet" or "Rye" or "Barley", 4 or 7 => k is "Beans" or "Oats",
            6 => k is "Wheat" or "Apple", _ => k is "Wheat" or "Barley"
        };
        double fit = 1 - Abs(p.Summer - summer) * .028 - Abs(p.Rain - rain) * .00024 +
            (favoured ? .085 : 0) - (k == "Beans" ? .065 : 0) + (k == "Apple" ? .025 : 0)
            - (k == "Wheat" ? Max(0, rain - 1330) * .00034 : 0);
        double rate = (1.24 + d.Food[i] * .028) * Clamp(fit, .35, 1.12) * Clamp(depth / 76d, .5, 1) *
            (1 - slope * .022) * Clamp(water / (p.Rain * .67), .38, 1);
        return new(Unit(rate / 4.5248), rate, favoured ? "Favoured soil. Climate and depth affect harvest." :
            "Workable soil. Climate and depth affect harvest.");
    }

    public static double Weather(Grid d, int i, Plant p, PlantWeather weather)
    {
        if (weather == PlantWeather.Normal) return 1;
        if (weather == PlantWeather.Frost) return p.Summer <= 16 ? .87 : p.Summer >= 28 ? .28 : .58;
        if (weather == PlantWeather.Wet) return d.Flood[i] > p.MaxFlood * .75 ? .65 : 1.1;
        double sensitivity = p.Name switch
        {
            "Wheat" => 1.13, "Barley" => .77, "Oats" => 1.15, "Rye" => .79, "Millet" => .60,
            "Beans" => 1.18, "Apple" => .96, _ => Clamp(p.Rain / 1400d, .35, 1.3)
        };
        double buffer = (d.Aquifer[i] / 100d + .6 / (1 + d.Fresh[i])) * .13;
        return Unit(1 - .65 * (sensitivity - buffer));
    }

    // The four shares sum to one. Local spring begins in model month 3.
    public static double Share(Plant p, Season season)
    {
        if (p.Product == PlantUse.Timber) return .25;
        int peak = (p.PeakMonth + 9) % 12 / 3;
        int offset = ((int)season - peak + 4) % 4;
        return offset switch { 0 => .7, 1 => .1, 3 => .2, _ => 0 };
    }

    public static double Yield(Grid d, int i, Plant p, PlantFit fit, PlantWeather weather, Season? season = null) =>
        fit.Rate * 12 * Weather(d, i, p, weather) * (season.HasValue ? Share(p, season.Value) : 1);
}
