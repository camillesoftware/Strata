using System;
using System.IO;
using System.Linq;
using Godot;
using Strata.Contracts;
using Strata.Core;
using Strata.Simulation;
using Strata.Storage;
using static SurveyChecks;

public partial class SurveyView
{
    private async void TransferSmoke(string rift, string ocean, string folder)
    {
        try
        {
            file.Text = ocean;
            await RequestSurvey(true);
            Require(survey == null && pending != null, "Import mutated the live view before confirmation.");
            CommitImport();
            Require(survey is { Start: null, Sites.Length: 0, Routes.Length: 0 } && features.Disabled, "Empty survey did not reopen.");
            Require(status.Text.Contains("No suitable sites"), "Missing isolated-land warning.");
            var empty = survey;
            file.Text = rift;
            await RequestSurvey(true);
            CancelImport();
            Require(survey == empty, "Cancel changed the open survey.");
            PickMode(SurveyMode.WorldBuilder);
            Require(file.Text == "", "View transition retained the previous path.");
            file.Text = rift;
            await RequestSurvey(true);
            CommitImport();
            Require(survey?.Start == "cell-35790", "Original did not reopen.");
            PickProtection(true);
            field.Select((int)TerrainField.Sea);
            Refresh();
            Require(pin.Disabled && lockButton.Disabled && reset.Disabled, "Protected controls enabled.");
            try { draft.Set(TerrainField.Sea, 50, true); Require(false, "Changed protected coast."); }
            catch (InvalidOperationException ex) when (ex.Message.Contains("preset")) { }
            field.Select((int)TerrainField.Soil);
            Refresh();
            rangeMin.Text = "110"; rangeMax.Text = "145"; drawSeed.Text = "0"; drawOrder.Text = "2";
            AppendDraw();
            AppendDraw();
            Require(draft[Field].Draws.Length == 1 && status.Text.Contains("order"), "Ambiguous edit accepted.");
            drawOrder.Text = "1"; drawSeed.Text = "123"; AppendDraw();
            Change(() => draft.ToggleLock(Field));
            await RequestSurvey(false);
            var original = draft[Field];
            var editedId = survey!.Id;
            destination.Text = folder;
            await SaveCopy();
            var saved = file.Text;
            Require(File.Exists(saved) && saved.EndsWith(".strata"), "Save did not create a package.");
            file.Text = rift;
            await RequestSurvey(true);
            CommitImport();
            file.Text = saved;
            await RequestSurvey(true);
            CommitImport();
            Require(survey?.Id == editedId && draft.ProtectCoast && draft[Field].Locked &&
                draft[Field].Draws.SequenceEqual(original.Draws) && !draft.CanUndo, "Reopened rules changed.");
            PickProtection(false);
            Require(draft.ProtectCoast && protection.Disabled, "Import allowed removing preset restrictions.");
            Inspect(35790, true);
            string damaged = Path.Combine(folder, SurveyPackage.SuggestName());
            File.WriteAllText(damaged, "invalid");
            file.Text = damaged;
            await RequestSurvey(true);
            Require(pending == null && survey?.Id == editedId && comparison == 35790 && draft[Field].Locked, "Bad import lost context.");

            var stale = RequestSurvey(false);
            PickMode(SurveyMode.Discovery);
            await stale;
            Style();
            Require(survey == null && comparison == null && features.ItemCount == 0 && summary.Text == "" && facts.Text == "" &&
                !workspace.Visible && !advanced.Visible && file.Text == "" && !map.HasTerrain, "Stale terrain leaked.");
            file.Text = rift;
            await RequestSurvey(true);
            Require(!importNote.Text.Contains("5062") && !importNote.Text.Contains("rift"), "Preview leak.");
            CommitImport();
            Require(document?.VisibleLand == null && document?.EditableDraft() == null && survey == null, "Discovery exposed land.");
            await SaveCopy();
            string blind = file.Text;
            Require(Path.GetFileName(blind).StartsWith("survey-") && !blind.Contains("35790"), "Identifying filename.");
            PickMode(SurveyMode.WorldBuilder);
            file.Text = blind;
            await RequestSurvey(true);
            CommitImport();
            Require(Mode == SurveyMode.Discovery && !workspace.Visible && survey == null && !terrainButton.Visible, "Role escalation.");
            Require(status.Text.Contains("concealed") && summary.Text == "" && facts.Text == "", "Discovery leaked summary.");
            file.Text = Path.Combine(folder, "5062-rift-does-not-exist.json");
            await RequestSurvey(true);
            Require(!status.Text.Contains("5062") && !errors.Text.Contains("rift"), "Failed import leaked name.");
            PickMode(SurveyMode.Selection);
            file.Text = saved;
            await RequestSurvey(true);
            CommitImport();
            Require(survey?.Id == editedId && !terrainButton.Visible && document?.EditableDraft() == null, "Selection gained edits.");
            GD.Print("STRATA_TRANSFER_OK");
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            GetTree().Quit(1);
        }
    }
}
