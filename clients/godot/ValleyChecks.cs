using System;
using System.IO;
using System.Linq;
using Godot;
using Strata.Contracts;
using Strata.Simulation;
using Strata.Storage;
using static SurveyChecks;

public partial class SurveyView
{
    private async void ValleySmoke(string folder)
    {
        try
        {
            PickMode(SurveyMode.WorldBuilder);
            await RequestSurvey(false);
            Require(survey?.Id == "1/5062/-16.33250803/-139.69979153" && valleyBox.Visible, "No builder valley.");
            CheckPlainSearch();
            CheckBoat();
            destination.Text = folder;
            earthPanel.Visible = true;
            Visit(38531);
            LockSelected();
            Visit(37339);
            LockSelected();
            Require(valleyLock == 38531 && earthNotice.Text.Contains("cannot move"), "Lock moved.");
            operation.Select((int)Earthwork.Regenerate);
            earthValue.Text = "42";
            await PreviewEarth();
            Require(trial != null && changed.Length > 0, earthNotice.Text);
            KeepEarth();
            var a = CurrentDraft!;
            SetArea(1);
            var region = map.Area!.OnVariant(ValleyLand!);
            Require(region.Area == 500 && region.Contains(selected), "Selected area changed across drafts.");
            _ = PlainSearch.Find(ValleyLand!, new(), region);
            SetArea(0);
            await PublishEarth();
            string pathA = Directory.GetFiles(folder, "valley-A-*.valley").Single();
            earthSlot.Select(1);
            ShowEarth("Draft B");
            Require(ValleyLand == survey && CurrentDraft == null, "Sibling inherited edits.");
            boatPanel.Visible = true;
            boatStart.Text = "70";
            boatCount.Text = "3";
            TraceBoat(false);
            boatDepth.Text = "0.83";
            WriteBoat();
            var custom = boatRoute;
            boatCount.Text = "bad";
            TraceBoat(false);
            Require(custom != null && boatRoute == custom && boatControls.Visible, "Rejected trace discarded the old route.");
            operation.Select((int)Earthwork.Brush);
            earthValue.Text = "-40";
            earthCell.Text = "37339";
            earthRadius.Text = "200";
            await PreviewEarth();
            Require(trial == null && earthNotice.Text.Contains("unsupported"), "Radius accepted.");
            earthRadius.Text = "500";
            await PreviewEarth();
            Require(trial != null && earthInfo.Text.Contains("Estimated footprint"), earthNotice.Text);
            string handId = ValleyLand!.Id;
            CancelEarth();
            Require(ValleyLand == survey && variants[0] == a, "Cancel lost sibling.");
            Require(boatRoute == custom && boatDepth.Text == "0.83" && boatPanel.Visible, "Cancel lost custom readings.");
            await PreviewEarth();
            Require(ValleyLand!.Id == handId, "Numeric preview changed.");
            KeepEarth();
            valleyMap.Magnify(8);
            for (int frame = 0; frame < 4; frame++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            using var click = new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left, Position = valleyMap.CellPoint(37339) };
            Probe(37338);
            valleyMap._GuiInput(click);
            Require(earthCell.Text == "37339", "Pointer and numeric target differ.");
            for (int layer = 0; layer < 6; layer++)
            {
                impactLayer.Select(layer);
                PaintValley();
                Require(earthFacts.Text.Contains("Estimated draft") && changeSummary.Text.Contains("highlighted"), "Missing layer evidence.");
            }
            operation.Select((int)Earthwork.RequireDrain);
            earthValue.Text = "37340";
            await PreviewEarth();
            Require(trial == null && earthNotice.Text.Contains("ridge") && ValleyLand!.Id == handId, "Invalid ridge changed draft.");
            operation.Select((int)Earthwork.Brush);
            earthValue.Text = "-40";
            await PreviewEarth();
            Require(trial != null, earthNotice.Text);
            KeepEarth();
            await UndoEarth();
            Require(ValleyLand!.Id == handId && variants[0] == a, "Failed edit undo.");
            await PreviewEarth();
            using var key = new InputEventKey { Keycode = Key.Z, CtrlPressed = true, Pressed = true };
            _UnhandledKeyInput(key);
            Require(trial == null && ValleyLand!.Id == handId && Directory.GetFiles(folder, "*.valley").Length == 1, "Ctrl+Z published a preview.");
            var savingB = PublishEarth();
            await UndoEarth();
            await savingB;
            Require(status.Text.Contains("earlier version") && CurrentDraft == null, "Save reported newer revision.");
            string pathB = Directory.GetFiles(folder, "valley-B-*.valley").Single();
            foreach (var (path, expected) in new[] { (pathA, a.Result.Land.Id), (pathB, handId) })
            {
                file.Text = path;
                await RequestSurvey(true);
                Require(pendingValley != null && importNote.Text.Contains(ValleyFile.FirstEffect), "Missing import preview.");
                CommitImport();
                Require(ValleyLand!.Id == expected && valleyLock == 38531 && survey == document!.VisibleLand, "Wrong import.");
            }
            PickMode(SurveyMode.Discovery);
            Require(!valleyBox.Visible && !valleyMap.HasTerrain && ValleyLand == null && earthFacts.Text == "" &&
                plainFacts.Text == "" && boatReport.Text == "" && variants.All(s => s == null), "Discovery retained evidence.");
            file.Text = pathB;
            await RequestSurvey(true);
            Require(pendingValley == null && pending == null && ValleyLand == null, "Discovery read variant.");
            GD.Print("STRATA_VALLEY_OK");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
