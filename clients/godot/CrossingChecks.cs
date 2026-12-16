using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Strata.Contracts;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private async Task CheckZoomPaths(int index)
    {
        var current = survey!;
        var original = Crossing.PositionAt(current, index);
        foreach (var levels in new[] { new[] { 1, 2, 4 }, new[] { 1, 8, 4 } })
        {
            Inspect(index, false);
            foreach (int level in levels)
            {
                Inspect(index % current.Width == 0 ? index + 1 : index - 1, false);
                Zoom(level);
                for (int frame = 0; frame < 3; frame++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                using var pointer = new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left, Position = map.CellPoint(index) };
                map._GuiInput(pointer);
                Require(selected == index && survey == current && Crossing.PositionAt(current, selected) == original, "Zoom changed cell identity.");
            }
        }
        GD.Print($"ZOOM {current.Id} {index} {original.Lat:F6} {original.Lon:F6}");
    }

    private async void CrossingSmoke(string folder)
    {
        try
        {
            latitude.Text = "-8"; longitude.Text = "-126.75";
            await RequestSurvey(false);
            Require(survey?.Id == "1/5062/-8/-126.75" && passage.Text.Contains("uncertain") &&
                confidence.Text.Contains("uncertain") && sampleList.Text.Contains("140506"), "No initial uncertainty or samples.");
            CheckWalk();
            Require(result is { State: Passage.Blocked, Reached: 31799, Barrier: 32200 }, "Local barrier missing.");
            Inspect(32200, false);
            Require(facts.Text.Contains("-6 m") && facts.Text.Contains("Sea"), "Wrong barrier facts.");
            await CheckZoomPaths(32200);
            Require(result?.Barrier == 32200, "Zoom invalidated route.");
            int corridor = pairs.FindIndex(p => p == (11220, 6474));
            Require(corridor >= 0, "Missing inland corridor.");
            routes.Select(corridor); PickRoute(corridor);
            Require(result == null && passage.Text.Contains("uncertain"), "Old route shown after switch.");
            CheckWalk();
            Require(result is { State: Passage.Passable, Minutes: 1375, Path.Length: 55 }, "Incorrect corridor.");
            VisitStep(54);
            Require(selected == 6474, "Wrong route endpoint.");
            Inspect(23 * 400 + 40, false);
            SetArea(1);
            Require(footprint is { Area: 500, Land: 498, Water: 2, Incoming: 11227 } && inlets.ItemCount == 16 && result == null, "Lost upstream drainage.");
            ShowInlet();
            Require(selected == 8028, "Inlet selection did not reach correct cell.");
            SetArea(2); Require(footprint?.Area == 8, "Island mask failed.");
            SetArea(3); Require(appliedArea == 3 && footprint?.Area == 650, "Irregular mask failed.");
            rectangles.Text = "0,0,999,10"; SetArea(3);
            Require(footprint?.Area == 650, "Invalid bounds replaced inspection.");
            SetArea(0);
            destination.Text = folder;
            await SaveCopy();
            string original = file.Text;
            var bytes = File.ReadAllBytes(original);
            await RequestSurvey(true); CommitImport();
            Require(survey?.Id == "1/5062/-8/-126.75" && result == null, "Reload restored stale evidence.");
            StageCenter();
            Require(survey?.Id == "1/5062/-8/-126.75", "Staging a centre regenerated the world.");
            latitude.Text = "-8"; longitude.Text = "-126.25";
            await RequestSurvey(false);
            Require(survey?.Id == "1/5062/-8/-126.25" && File.ReadAllBytes(original).SequenceEqual(bytes), "Recenter mutated original.");
            file.Text = original;
            await RequestSurvey(true); CommitImport();
            Require(survey?.Id == "1/5062/-8/-126.75", "Original no longer loadable.");
            extentChoice.Select(1);
            foreach (var (lat, lon) in new[] { ("90", "0"), ("-90", "0"), ("0", "180") })
            {
                latitude.Text = lat; longitude.Text = lon;
                await RequestSurvey(false);
                Require(survey?.Width == 200 && survey.Center.Lat == double.Parse(lat, Inv), "Wrong country scale.");
                await CheckZoomPaths(13999);
                await CheckZoomPaths(14000);
                if (lon == "180")
                {
                    var left = Crossing.PositionAt(survey!, 14099);
                    var right = Crossing.PositionAt(survey!, 14100);
                    Require(left.Lon > 179 && right.Lon < -179, "Date line projection discontinuity.");
                    await CheckZoomPaths(14099);
                    await CheckZoomPaths(14100);
                }
                Inspect(0, false);
                Require(edgeNote.Text.Contains("unknown beyond survey"), "Unknown boundary became a known link.");
            }
            extentChoice.Select(2); latitude.Text = "-8"; longitude.Text = "-126.75";
            await RequestSurvey(false);
            Require(survey?.Data.Length == 240000 && footprint?.Area == 240000, "Large map failed.");
            cell.Text = "239999"; Jump();
            Require(selected == 239999, "Cell entry still uses legacy limits.");
            await CheckZoomPaths(239999);
            await SaveCopy();
            string large = file.Text;
            Require(large != original && File.Exists(large), "Large package not saved.");
            file.Text = original; await RequestSurvey(true); CommitImport();
            file.Text = large; await RequestSurvey(true); CommitImport();
            Require(survey?.Width == 600 && extentChoice.Selected == 2, "Large package reload failed.");
            PickMode(SurveyMode.Discovery);
            Require(!map.HasTerrain && map.Area == null && result == null && !routePanel.Visible && routes.ItemCount == 0 &&
                sampleList.Text == "" && confidence.Text == "" && edgeNote.Text == "" && inlets.ItemCount == 0, "Concealed view leaked.");
            GD.Print("STRATA_CROSSING_OK");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            GetTree().Quit(1);
        }
    }
}
