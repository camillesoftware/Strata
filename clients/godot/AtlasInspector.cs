using System;
using System.Linq;
using Strata.Contracts;
using Strata.Core;
using Strata.Simulation;

public partial class SurveyView
{
    private static string Coords(Strata.Contracts.Position p) =>
        $"{Math.Abs(p.Lat):0.###}° {(p.Lat < 0 ? "S" : "N")}    {Math.Abs(p.Lon):0.###}° {(p.Lon < 0 ? "W" : "E")}";

    private string AtlasHint(int i)
    {
        if (relief == null) return "";
        if (!localScale)
        {
            var sample = relief.Points[i];
            return $"{relief.Names.Settings[sample.Setting]}  ·  {sample.Height:N0} m\n{Coords(WorldRelief.At(i))}";
        }
        var s = region!;
        var site = s.Sites.FirstOrDefault(p => p.Cell == i);
        var d = s.Data;
        if (PlantLayer)
        {
            var fit = Botany.Evaluate(d, i, species);
            return $"{species.Name} · {fit.Suitability:P0} fit · #{i}\n{fit.Reason}";
        }
        string kind = site != null ? $"{s.Legend.Sites[site.Type]} site" : d.Water[i] != 0 ?
            s.Legend.Water[d.Water[i]] : s.Legend.Biomes[d.Biome[i]];
        return $"{kind}  ·  {d.Height[i]:N0} m  ·  #{i}";
    }

    private void NextAtlasSite()
    {
        if (region is not { Sites.Length: > 0 }) return;
        int n = Array.FindIndex(region.Sites, p => p.Cell == regionIndex);
        InspectAtlas(region.Sites[(n + 1) % region.Sites.Length].Cell, false);
    }

    private void InspectAtlas(int cellIndex, bool pin)
    {
        if (relief == null) return;
        globe.Select(cellIndex, pin);
        int i = globe.Selected;
        comparisonText.Text = "";
        pinPoint.Text = pinPoint.AccessibilityName = globe.Pin == null ? "Pin selection" : "Clear pin";
        if (!localScale)
        {
            globalIndex = i;
            var p = relief.Points[i];
            var names = relief.Names;
            placeName.Text = names.Settings[p.Setting];
            coordinates.Text = Coords(WorldRelief.At(i));
            featureText.Text = p.Height > 0 ? $"Land    ·    {p.Height:N0} m above sea level" : $"Ocean    ·    {Math.Abs(p.Height):N0} m deep";
            measurements.Text = $"Surface rock    {names.Rocks[p.Rock]}\nBasement    {names.Rocks[p.Basement]}\nSediment cover    {p.Cover:N0} m\n\nFractures    {p.Fracture} / 100\nIgneous intrusion    {p.Intrusion} / 100\nMineral potential    {p.Prospect} / 100";
            deposits.Text = "Each sample is 0.45° apart. Regional surveys resolve smaller features and test for deposits.";
            if (globe.Pin is int other)
            {
                var b = relief.Points[other];
                comparisonText.Text = $"Pinned · {names.Settings[b.Setting]}\n{Coords(WorldRelief.At(other))}\nElevation difference    {p.Height - b.Height:+#,0;-#,0;0} m";
            }
            return;
        }
        regionIndex = i;
        ShowPlants();
        var s = region!;
        var d = s.Data; var l = s.Legend;
        var site = s.Sites.FirstOrDefault(p => p.Cell == i);
        placeName.Text = site != null ? l.Sites[site.Type] + " site" :
            d.Water[i] != 0 ? l.Water[d.Water[i]] : l.Biomes[d.Biome[i]];
        coordinates.Text = $"{Coords(Geography.Project(s.Center, i % s.Width, i / s.Width, s.Width, s.Rows))}    ·    #{i}";
        nextSiteButton.Disabled = s.Sites.Length == 0;
        downstream.Disabled = d.Down[i] < 0;
        string outlet = d.Down[i] switch { -1 => "Local outlet", -2 => "Beyond survey", _ => $"Flows to #{d.Down[i]}" };
        featureText.Text = site != null ?
            $"Candidate only    ·    Score {site.Score}    ·    Support {site.Support}\n{site.Catchment.Cells} nearby cells    ·    Water at #{site.Source}\n{site.Catchment.Food} food    ·    {site.Catchment.Wood} timber    ·    {site.Catchment.Ore} ore cells" :
            $"{l.Biomes[d.Biome[i]]}    ·    {l.Water[d.Water[i]]}    ·    {d.Height[i]:N0} m";
        measurements.Text = $"{l.Settings[d.Setting[i]]}    ·    {l.Rocks[d.Rock[i]]}\n" +
            $"Elevation    {d.Height[i]:N0} m    ·    Slope {d.Slope[i]}%\n" +
            $"Temperature    {d.Temp[i] / 10d:F1} °C\nRainfall    {d.Rain[i]:N0} mm / year\n" +
            $"{l.Soils[d.Soil[i]]} soil    ·    {d.SoilDepth[i]} cm\n\n" +
            $"Flow    {d.Flow[i] * 1000L:N0} m³ / year\n{outlet}\nAquifer    {d.Aquifer[i]} / 100    ·    Flood {d.Flood[i]} / 100";
        deposits.Text = $"Food {d.Food[i]}    ·    Pasture {d.Pasture[i]}    ·    Timber {d.Timber[i]}\n" +
            $"Game {d.Game[i]}    ·    Fish {d.Fish[i]}    ·    Stone {d.Stone[i]}\n" +
            (d.Mineral[i] == 0 ? "No mapped deposit" : $"{l.Minerals[d.Mineral[i]]}    ·    {d.Stock[i]:N0} units");
        if (globe.Pin is int otherCell)
            comparisonText.Text = $"Compared with #{otherCell}\nElevation    {d.Height[i] - d.Height[otherCell]:+0;-0;0} m    ·    Rain    {d.Rain[i] - d.Rain[otherCell]:+0;-0;0} mm/yr\nFood    {d.Food[i] - d.Food[otherCell]:+0;-0;0}    ·    Timber    {d.Timber[i] - d.Timber[otherCell]:+0;-0;0}";
    }
}
