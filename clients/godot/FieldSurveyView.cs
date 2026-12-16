using System;
using Godot;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private StreamTrial? streamTrial;
    private FieldSketchMap fieldMap = null!;
    private OptionButton settlementPanel = null!, fieldReach = null!, fieldGuess = null!, fieldCitation = null!;
    private Button fieldFollow = null!, fieldSubmit = null!, fieldReview = null!;
    private Label surveyReadout = null!, surveyResult = null!;
    private LineEdit fieldReason = null!;

    private void BuildFieldSurvey(Control box)
    {
        Text(box, "Follow a training sketch through year 8. Each point appears on the map and in the list. The adopted settlement stays unchanged.");
        fieldReach = Choose(box, "Blind survey", ["Reach 1", "Reach 2", "Site 3"], _ => ShowFieldSketch());
        fieldMap = Add(box, new FieldSketchMap { CustomMinimumSize = new Vector2(0, 172) });
        surveyReadout = Text(box);
        surveyReadout.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        fieldFollow = ActionButton(box, "Trace next point", () =>
        {
            streamTrial?.Follow(fieldReach.Selected);
            ShowFieldSketch();
        });
        fieldCitation = Choose(box, "Cite a point", [], _ => { });
        fieldGuess = Choose(box, "Your prediction", ["Choose an answer", "Yes", "No"], _ => { });
        fieldReason = Input(box, "How does the clue support your prediction?", "");
        fieldReason.MaxLength = 400;
        fieldSubmit = ActionButton(box, "Record and reveal", () =>
        {
            if (streamTrial == null) return;
            if (fieldGuess.Selected < 1 || fieldCitation.Selected < 1 || string.IsNullOrWhiteSpace(fieldReason.Text))
            {
                surveyResult.Text = "Select a point, choose yes or no and explain the inference.";
                return;
            }
            var answer = streamTrial.Record(fieldReach.Selected, fieldGuess.Selected == 1,
                fieldReason.Text.Trim(), fieldCitation.Selected - 1);
            surveyResult.Text = answer.ToString();
            fieldSubmit.Disabled = true;
            fieldReview.Disabled = false;
        });
        fieldReview = ActionButton(box, "Review observations", () =>
        {
            if (streamTrial != null) surveyResult.Text = string.Join("\n\n", streamTrial.Answers);
        });
        ActionButton(box, "Clear answer and try again", ShowFieldSketch);
        surveyResult = Text(box);
        surveyResult.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
    }

    private void StartFieldSurvey(uint? seed)
    {
        streamTrial = seed is uint value ? new StreamTrial(value) : null;
        fieldReach.Select(0);
        ShowFieldSketch();
    }

    private void ShowFieldSketch()
    {
        surveyResult.Text = fieldReason.Text = "";
        fieldGuess.Select(0);
        var view = streamTrial?.Sketch(fieldReach.Selected);
        fieldMap.ShowSketch(view);
        surveyReadout.Text = view?.MapLabel ?? "Start a new market trial to inspect the land.";
        fieldCitation.Clear();
        fieldCitation.AddItem("Choose a point");
        if (view != null)
            for (int i = 0; i < view.Points.Length; i++) fieldCitation.AddItem(view.Citation(i));
        fieldCitation.Select(0);
        fieldFollow.Disabled = view == null || view.Points.Length == 3;
        bool complete = view?.Points.Length == 3;
        fieldCitation.Disabled = fieldGuess.Disabled = fieldSubmit.Disabled = !complete;
        fieldReason.Editable = complete;
        fieldReview.Disabled = streamTrial == null || streamTrial.Answers.Count == 0;
    }

    private void CheckFieldSurvey()
    {
        static void SelectItem(OptionButton box, int index)
        {
            box.Select(index);
            box.EmitSignal(OptionButton.SignalName.ItemSelected, (long)index);
        }
        string before = marketTrial!.Save();
        SelectItem(settlementPanel, 4);
        Require(fieldMap.IsVisibleInTree() && fieldReview.Disabled, "Training map failed to open.");
        for (int reach = 0; reach < 3; reach++)
        {
            SelectItem(fieldReach, reach);
            Require(fieldGuess.Selected == 0 && fieldCitation.Selected == 0 && fieldReason.Text == "" &&
                surveyResult.Text == "" && fieldSubmit.Disabled, "Prior answer remained visible.");
            for (int point = 0; point < 3; point++)
            {
                if (point > 0) fieldFollow.EmitSignal(Button.SignalName.Pressed);
                Require(fieldMap.AccessibilityName == surveyReadout.Text && fieldCitation.ItemCount == point + 2 &&
                    !surveyReadout.Text.Contains("Old field") && !surveyReadout.Text.Contains("occupants") &&
                    !surveyReadout.Text.Contains("unoccupied"), "Marker, list or accessible name leaked the outcome.");
            }
            Require(!fieldSubmit.Disabled && fieldFollow.Disabled, "Missing prediction controls.");
            fieldSubmit.EmitSignal(Button.SignalName.Pressed);
            Require(streamTrial!.Answers.Count == reach, "Accepted an empty prediction.");
            fieldCitation.Select(2);
            fieldGuess.Select(2);
            fieldReason.Text = "Water alone cannot establish land use.";
            fieldSubmit.EmitSignal(Button.SignalName.Pressed);
            Require(fieldSubmit.Disabled && !fieldReview.Disabled &&
                surveyResult.Text.Contains(fieldCitation.GetItemText(2)), "Missing cited evidence.");
        }
        fieldReview.EmitSignal(Button.SignalName.Pressed);
        Require(streamTrial!.Answers.Count == 3 && surveyResult.Text.Contains("Missed") &&
            surveyResult.Text.Contains("Y8 unoccupied") && surveyResult.Text.Contains("Y8 six occupants") &&
            surveyResult.Text.Contains("fallow") && marketTrial.Save() == before, "Observation log or market changed.");
        SelectItem(settlementPanel, 0);
        GD.Print("FIELD_SURVEY concealed views, citations, incorrect answers and unchanged market");
    }
}
