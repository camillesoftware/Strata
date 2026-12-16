using System.IO;
using System.Linq;
using Godot;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private void CheckPlantAtlas(string folder)
    {
        static void SelectOption(OptionButton box, int index)
        {
            box.Select(index);
            box.EmitSignal(OptionButton.SignalName.ItemSelected, (long)index);
        }
        static void Press(Button b) => b.EmitSignal(Button.SignalName.Pressed);
        Press(lenses.Single(b => b.Text == "Plants"));
        Require(PlantLayer && plantPane.Visible && plantPicker.ItemCount == 180, "Missing flora layer");
        SelectOption(plantGroup, 3);
        Require(species.Name == "Wheat" && bestCell >= 0, "Lost wheat profile");
        Press(bestGround);
        int here = regionIndex;
        Require(stand?.Cell == here && !sow.Disabled && plantResult.Text.Contains("Wheat"), "Best crop site");
        Press(sow);
        TrialStep(t => t.Advance(PlantWeather.Normal, 4));
        Require(stand!.TrialOutput > 0 && stand.Fertility == 88, "Plot harvest missing");
        InspectAtlas(here, true);
        int ocean = System.Array.FindIndex(region!.Data.Height, h => h < -100);
        Require(ocean >= 0, "Reference survey needs ocean");
        InspectAtlas(ocean, false);
        Require(plantResult.Text.Contains("Open water") && plantCompare.Text.Contains("Pinned") && sow.Disabled, "Ocean comparison");
        InspectAtlas(here, false);
        Require(stand!.TrialOutput > 0 && stand.Fertility == 88, "Plot lost on selection");
        SelectOption(plantPeriod, 1);
        string normal = plantResult.Text;
        using (var image = RenderPlants())
            Require(image.SavePng(Path.Combine(folder, "wheat.png")) == Godot.Error.Ok, "Crop image");
        SelectOption(plantWeather, 1);
        Require(plantResult.Text != normal && Conditions == PlantWeather.Drought, "Weather comparison");
        SelectOption(plantGroup, 2);
        Require(species.Farmable && stand!.Fit(species).Possible, "Unsuitable crop in shortlist");
        int woodland = System.Array.FindIndex(region.Data.Timber, wood => wood > 60);
        Require(woodland >= 0, "Reference forest");
        InspectAtlas(woodland, false);
        SelectOption(plantGroup, 1);
        Require(stand!.Cover(species) > 0 && !plantLocal.Text.Contains("Absent"), "Wild atlas missing");
        SelectOption(plantPeriod, 6);
        Press(bestGround);
        Require(stand!.Cover(species) > 0 && plantHint.Text.Contains("Present"), "Wild map disagrees with stand");
        using (var image = RenderPlants())
            Require(image.SavePng(Path.Combine(folder, "wild.png")) == Godot.Error.Ok, "Wild image");
        SelectOption(plantGroup, 0);
        SelectOption(plantPicker, plantPicker.GetItemIndex(Flora.Named("Apple").Id));
        Require(species.Name == "Apple", "Wrong profile ID");
        Require(bestGround.Disabled && plantHint.Text.Contains("cultivated only"), "Crops appeared without cultivation");
        InspectAtlas(here, true);
        ShowAtlasScale(false);
        Require(!plantNames.Visible && !plantPane.Visible && !plantDetails.Visible, "Planet retained plant claims");
        ShowAtlasScale(true);
        InspectAtlas(here, false);
        Require(stand!.Fertility == 88, "Returning to region changed plot");
        globe.ScaleTo(1);
        GD.Print("STRATA_PLANTS_OK filter, overlay, wild flora, planting, seasons, comparison and weather");
    }
}
