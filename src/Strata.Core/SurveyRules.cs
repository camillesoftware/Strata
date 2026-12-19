using System.Collections.Immutable;
using Strata.Contracts;

namespace Strata.Core;

public sealed partial class SurveyDraft
{
    public bool ProtectCoast { get; }
    public SurveyDraft(bool protectCoast = false) => ProtectCoast = protectCoast;
    public bool Protected(TerrainField field) => ProtectCoast && field is TerrainField.Sea or TerrainField.Separation;
    private void Allow(TerrainField field)
    {
        if (Protected(field)) throw new InvalidOperationException("This preset protects sea level and continent separation.");
    }

    // Independent draws never consume planet randomness. The largest explicit
    // order wins. All earlier values remain inspectable after an import.
    public void AddRange(TerrainField field, int min, int max, uint seed, int order)
    {
        Allow(field);
        var old = fields[field];
        if (old.Locked) throw new InvalidOperationException("Unlock this region before adding a range.");
        if (min > max || order < 1 || old.Draws.Length >= 32)
            throw new ArgumentException("Use an ascending range, positive order and at most 32 edits.");
        _ = new TerrainRules().With(field, min).With(field, max);
        if (old.Draws.Any(d => d.Order == order))
            throw new InvalidOperationException("Two regional edits have the same order. Choose a unique order.");
        int resolved = min + (int)(new WorldRandom(seed).Next() * (max - min + 1));
        var draws = old.Draws.Add(new(order, min, max, seed, resolved)).OrderBy(d => d.Order).ToImmutableArray();
        Change(field, old with { Pin = draws[^1].Resolved, Draws = draws });
    }

    public SurveyPlan Capture(uint seed, Position center)
    {
        var plans = Enum.GetValues<TerrainField>().Select(field =>
        {
            var value = fields[field];
            return new FieldPlan(field, TerrainRules.Describe(field).Unit, value.Parent, value.Pin, value.Locked,
                value.Draws.ToArray(), value.Effective);
        });
        return new(seed, Geography.Normalize(center), ProtectCoast, plans.ToArray()) { Evolved = Evolved };
    }

    public static SurveyDraft Restore(SurveyPlan plan)
    {
        var expected = Enum.GetValues<TerrainField>();
        if (plan.Fields == null || plan.Fields.Length != expected.Length || plan.Center != Geography.Normalize(plan.Center))
            throw new InvalidDataException("Missing fields or noncanonical survey centre.");
        var draft = new SurveyDraft(plan.ProtectCoast) { Evolved = plan.Evolved };
        foreach (var field in expected)
        {
            var item = plan.Fields[(int)field];
            if (item == null || item.Field != field || item.Unit != TerrainRules.Describe(field).Unit || item.Draws == null ||
                item.Draws.Length > 32 || item.Draws.Any(d => d == null))
                throw new InvalidDataException("Unexpected field order, units or regional edits.");
            if (!draft.Protected(field))
            {
                draft.Set(field, item.Parent, false);
                if (item.Draws.Length == 0 && item.Pin is int pin) draft.Set(field, pin, true);
                foreach (var draw in item.Draws) draft.AddRange(field, draw.Min, draw.Max, draw.Seed, draw.Order);
                if (item.Locked) draft.ToggleLock(field);
            }
            var value = draft[field];
            if (value.Parent != item.Parent || value.Pin != item.Pin || value.Effective != item.Effective ||
                value.Locked != item.Locked || !value.Draws.SequenceEqual(item.Draws))
                throw new InvalidDataException("Saved rules disagree with the preset, order or seeded result.");
        }
        draft.history.Clear();
        draft.Revision = 0;
        return draft;
    }
}
