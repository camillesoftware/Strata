using Strata.Contracts;

namespace Strata.Core;

public sealed partial class SurveyDraft
{
    public sealed record Value(int Parent, int? Pin = null, bool Locked = false)
    {
        public System.Collections.Immutable.ImmutableArray<RegionalDraw> Draws { get; init; } = [];
        public int Effective => Pin ?? Parent;
        public string Source => Locked ? "Region lock" : Pin.HasValue ? "Region pin" : "World";
    }
    private readonly Dictionary<TerrainField, Value> fields = Enum.GetValues<TerrainField>()
        .ToDictionary(f => f, f => new Value(TerrainRules.Describe(f).Default));
    private readonly Stack<(TerrainField Field, Value Previous)> history = new();
    public long Revision { get; private set; }
    public Value this[TerrainField field] => fields[field];
    public bool CanUndo => history.Count > 0;
    public void Set(TerrainField field, int value, bool regional)
    {
        Allow(field);
        var old = fields[field];
        if (regional && old.Locked) throw new InvalidOperationException("Unlock the region before editing its value.");
        _ = new TerrainRules().With(field, value);
        Change(field, regional ? old with { Pin = value, Draws = [] } : old with { Parent = value });
    }
    public void Reset(TerrainField field)
    {
        Allow(field);
        var old = fields[field];
        if (old.Locked) throw new InvalidOperationException("Unlock the region before restoring inheritance.");
        Change(field, old with { Pin = null, Draws = [] });
    }
    public void ToggleLock(TerrainField field)
    {
        Allow(field);
        var old = fields[field];
        Change(field, old with { Pin = old.Effective, Locked = !old.Locked });
    }
    private void Change(TerrainField field, Value next)
    {
        if (next == fields[field]) return;
        history.Push((field, fields[field]));
        fields[field] = next;
        Revision++;
    }
    public TerrainField Undo()
    {
        var (field, previous) = history.Pop();
        fields[field] = previous;
        Revision++;
        return field;
    }
    public bool Evolved { get; init; }
    public TerrainRules Snapshot() => fields.Aggregate(new TerrainRules { Evolved = Evolved }, (r, p) => r.With(p.Key, p.Value.Effective));
}
