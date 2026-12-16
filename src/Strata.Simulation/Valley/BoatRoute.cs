using Strata.Contracts;

namespace Strata.Simulation;

public enum BoatPassage { Suitable, Blocked, Uncertain }
public enum BoatProblem { Depth, Current, Obstruction, MissingObservation }
public readonly record struct BoatReach(int From, int To);
public readonly record struct BoatReading(decimal? DepthM, decimal? CurrentMps, bool? Obstructed);
public readonly record struct BoatInputs(decimal DraftM, decimal ClearanceM, decimal MaxCurrentMps,
    bool HasVessel, bool HasCrew)
{
    public decimal RequiredM => DraftM + ClearanceM;
}

public sealed record BoatIssue(int Month, int Reach, BoatProblem Problem, BoatReading Reading);
public sealed record BoatResult(BoatInputs Inputs, int Checked, BoatIssue? FirstBlock, BoatIssue? FirstGap)
{
    public BoatPassage Physical => FirstBlock != null ? BoatPassage.Blocked :
        FirstGap != null ? BoatPassage.Uncertain : BoatPassage.Suitable;
    public bool CanTravel => Physical == BoatPassage.Suitable && Inputs.HasVessel && Inputs.HasCrew;
}

// Opening-season planning only. A reach follows one surveyed downstream link.
// The local observations are external inputs, never inferred from annual flow.
public sealed class BoatRoute
{
    public const int RulesVersion = 1;
    private readonly BoatReading[,] readings;
    public string SurveyId { get; }
    public IReadOnlyList<BoatReach> Reaches { get; }

    private BoatRoute(string surveyId, BoatReach[] reaches)
    {
        SurveyId = surveyId;
        Reaches = Array.AsReadOnly(reaches);
        readings = new BoatReading[reaches.Length, 12];
    }

    private static bool Channel(Grid d, int cell) =>
        (uint)cell < d.Length && d.Water[cell] is 3 or 4;

    public static BoatRoute Trace(Survey survey, int start, int count)
    {
        var d = survey.Data;
        if (count < 1 || count >= d.Length)
            throw new ArgumentOutOfRangeException(nameof(count), $"Choose 1 to {d.Length - 1} downstream reaches.");
        if (!Channel(d, start))
            throw new ArgumentException("Select a stream or river cell, or load the example route.");
        var reaches = new BoatReach[count];
        var seen = new HashSet<int> { start };
        int i = start;
        for (int r = 0; r < count; r++)
        {
            int j = d.Down[i];
            if (j == -2)
                throw new ArgumentException($"Reach {r + 1} at cell {i} leaves the survey. Its continuation is unknown. Shorten the route or survey more land.");
            if (!Channel(d, j))
                throw new ArgumentException($"Reach {r + 1} after cell {i} has no surveyed river link. Shorten the route or select another channel.");
            if (!seen.Add(j) || Math.Abs(i % d.Columns - j % d.Columns) > 1 || Math.Abs(i / d.Columns - j / d.Columns) > 1)
                throw new InvalidDataException($"Invalid drainage link at cell {i}. Reopen verified terrain.");
            reaches[r] = new(i, j);
            i = j;
        }
        return new BoatRoute(survey.Id, reaches);
    }

    public static BoatRoute Example(Survey survey)
    {
        var d = survey.Data;
        for (int start = 0; start < d.Length; start++)
        {
            if (d.Water[start] != 4) continue;
            int i = start;
            for (int r = 0; r < 3 && Channel(d, i); r++) i = d.Down[i];
            if (!Channel(d, i)) continue;
            var route = Trace(survey, start, 3);
            route.Prescribe();
            return route;
        }
        throw new ArgumentException("No three-reach river example here. Try a shorter stream route or open another valley.");
    }

    // This prescribed scenario is a test input, not a forecast. New custom
    // routes start with no readings until the planner supplies them.
    public void Prescribe()
    {
        for (int r = 1; r <= Reaches.Count; r++)
            for (int m = 1; m <= 12; m++)
                Set(r, m, new(.90m, .80m, false));
        Set(1, 1, new(.70m, .80m, false));
        Set(Math.Min(2, Reaches.Count), 4, new(.69m, .80m, false));
    }

    public void Clear() => Array.Clear(readings);

    public BoatReading Get(int reach, int month)
    {
        if (reach < 1 || reach > Reaches.Count) throw new ArgumentOutOfRangeException(nameof(reach));
        if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month));
        return readings[reach - 1, month - 1];
    }

    public void Set(int reach, int month, BoatReading value)
    {
        _ = Get(reach, month);
        if (value.DepthM < 0 || value.CurrentMps < 0)
            throw new ArgumentException("Use non-negative depth and current speed, or leave missing readings blank.");
        readings[reach - 1, month - 1] = value;
    }

    // Month order follows the requested season, including December to January.
    // Within a month inspect upstream first. Report a definite block and the
    // first unknown independently, even when the gap occurs earlier.
    public BoatResult Assess(BoatInputs boat, IReadOnlyList<int> months)
    {
        if (boat.DraftM <= 0 || boat.ClearanceM < 0 || boat.MaxCurrentMps < 0 ||
            boat.DraftM > decimal.MaxValue - boat.ClearanceM)
            throw new ArgumentException("Use a positive draft, non-negative clearance and a non-negative speed limit.");
        if (months.Count == 0 || months.Any(m => m is < 1 or > 12) || months.Distinct().Count() != months.Count)
            throw new ArgumentException("Choose distinct month numbers from 1 to 12 in voyage order.");
        BoatIssue? block = null, gap = null;
        int checkedCount = 0;
        foreach (int month in months)
        {
            for (int r = 1; r <= Reaches.Count; r++)
            {
                var value = Get(r, month);
                checkedCount++;
                if (value.DepthM < boat.RequiredM)
                    block ??= new(month, r, BoatProblem.Depth, value);
                else if (value.CurrentMps > boat.MaxCurrentMps)
                    block ??= new(month, r, BoatProblem.Current, value);
                else if (value.Obstructed == true)
                    block ??= new(month, r, BoatProblem.Obstruction, value);
                if (value.DepthM == null || value.CurrentMps == null || value.Obstructed == null)
                    gap ??= new(month, r, BoatProblem.MissingObservation, value);
            }
        }
        return new(boat, checkedCount, block, gap);
    }
}
