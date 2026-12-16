using System;
using System.Linq;
using Strata.Contracts;
using Strata.Core;
using Strata.Diagnostics;
using Strata.Simulation;
using Strata.Storage;

internal static class SurveyChecks
{
    public static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static void Edits(Survey original)
    {
        var draft = new SurveyDraft();
        const TerrainField field = TerrainField.Sea;
        draft.Set(field, 50, true);
        var frozen = draft.Snapshot();
        long requested = draft.Revision;
        draft.Set(field, 25, false);
        Require(draft[field].Effective == 50 && draft[field].Parent == 25, "Parent leaked through pin.");
        draft.Reset(field);
        Require(draft[field].Effective == 25 && draft[field].Pin == null, "Reset did not inherit.");
        draft.Undo();
        Require(draft[field].Pin == 50 && draft.Revision != requested, "Undo revived a stale request.");
        draft.ToggleLock(field);
        draft.Set(field, 10, false);
        try { draft.Reset(field); Require(false, "Cleared a lock."); }
        catch (InvalidOperationException ex) when (ex.Message.StartsWith("Unlock")) { }
        try { draft.Set(field, 501, false); Require(false, "Accepted invalid level."); }
        catch (ArgumentOutOfRangeException) { }
        Require(draft[field].Effective == 50 && draft[field].Parent == 10 && frozen[field] == 50, "Lock or snapshot mutated.");
        draft.ToggleLock(field);
        draft.Set(field, 0, true);
        Require(draft[field].Pin == 0 && draft.Snapshot().Standard, "Explicit zero lost.");
        foreach (var f in Enum.GetValues<TerrainField>())
        {
            var rules = new TerrainRules().With(f, TerrainRules.Describe(f).Maximum);
            // The archived rift has no active transform fault. Use the same
            // planet's fault-zone example to exercise that parameter.
            var baseline = f == TerrainField.Faults ? Territory.Generate(original.Seed, 10) : original;
            Survey edited = Territory.Preview(baseline.Seed, baseline.Center, rules);
            Require(edited.Id != baseline.Id && edited.Format != "strata-physical", "Edited survey aliased v1.");
            WaterBudget.Check(edited.Data);
            var a = baseline.Data;
            var b = edited.Data;
            bool changed = f switch
            {
                TerrainField.Grade => !a.Mineral.SequenceEqual(b.Mineral),
                TerrainField.Amount => !a.Stock.SequenceEqual(b.Stock),
                TerrainField.Soil => !a.SoilDepth.SequenceEqual(b.SoilDepth),
                TerrainField.Rock => !a.Rock.SequenceEqual(b.Rock),
                TerrainField.Faults => !a.Fracture.SequenceEqual(b.Fracture) || !a.Height.SequenceEqual(b.Height),
                _ => !a.Height.SequenceEqual(b.Height)
            };
            Require(changed, $"No measured effect for {f} in this test area.");
        }
    }
}
