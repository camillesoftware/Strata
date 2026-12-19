using System.Security.Cryptography;
using System.Text.Json;
using Strata.Contracts;
using static System.Math;

namespace Strata.Simulation;

public readonly record struct BrushCell(int Cell, int Samples, int Change);

public static class ValleyEditor
{
    public const int Limit = 128;
    public static void ValidateLock(Grid d, int cell, int? previous = null)
    {
        if (previous is int old && cell != old)
            throw new InvalidDataException($"Lock at {old} cannot move to {cell}. Both drafts share this lock. Save your variants, undo all edits in both drafts, then release the lock.");
        if ((uint)cell >= d.Length || d.Water[cell] != 0 || d.Cost[cell] <= 0)
            throw new InvalidDataException($"Cell {cell} is outside dry walking ground. Select a dry plain on the parent map.");
    }

    // One-kilometre mean elevations. Integrate a disc using 20 × 20 samples
    // in each square. Never present the samples as observed terrain.
    public static BrushCell[] Footprint(Grid d, int center, int radius, int delta)
    {
        if ((uint)center >= d.Length) throw new InvalidDataException($"Cell {center} is outside this survey. Pick a cell on the map.");
        if (radius is not (100 or 500 or 2000))
            throw new InvalidDataException($"Radius {radius} m at {center} unsupported on the 1 km grid. Choose 100, 500 or 2000 m.");
        if (delta is 0 or < -500 or > 500) throw new InvalidDataException($"At {center}, use a nonzero change from −500 to +500 m.");
        var list = new List<BrushCell>();
        int w = d.Columns;
        for (int y = -2; y <= 2; y++)
        for (int x = -2; x <= 2; x++)
        {
            int hits = 0;
            for (int row = -475; row < 500; row += 50)
            for (int col = -475; col < 500; col += 50)
            {
                int dx = x * 1000 + col, dy = y * 1000 + row;
                if (dx * dx + dy * dy <= radius * radius) hits++;
            }
            if (hits == 0) continue;
            int i = center + y * w + x;
            if ((uint)(center % w + x) >= w || (uint)i >= d.Length)
                throw new InvalidDataException($"Brush at {center} crosses the survey edge. Move inward or reduce the radius.");
            int metres = (int)Round(delta * hits / 400d, MidpointRounding.AwayFromZero);
            list.Add(new(i, hits, metres));
        }
        if (list.All(c => c.Change == 0))
            throw new InvalidDataException($"At {center} the mean change rounds to zero metres. Increase the height change or radius.");
        return list.ToArray();
    }

    private static bool Interior(Grid d, int i) =>
        i % d.Columns != 0 && i % d.Columns != d.Columns - 1 && i >= d.Columns && i < d.Length - d.Columns;

    private static void Alter(Grid d, int cell, int delta, int anchor)
    {
        if (cell == anchor) throw new InvalidDataException($"The footprint overlaps locked cell {anchor}. Move the brush or use a smaller radius.");
        if (!Interior(d, cell) || d.Height[cell] <= 0 || d.Height[cell] + delta is < 1 or > 12000)
            throw new InvalidDataException($"Cell {cell} would change the coast, boundary or supported height. Choose inland ground and keep it at 1–12000 m.");
        d.Height[cell] += delta;
    }

    private static void Regenerate(Grid d, int anchor, int seed)
    {
        int changed = 0, w = d.Columns;
        for (int y = -6; y <= 6; y++)
        for (int x = -6; x <= 6; x++)
        {
            int i = anchor + y * w + x;
            if (x*x + y*y is < 4 or > 36 || (uint)(anchor % w + x) >= w ||
                (uint)i >= d.Length || !Interior(d, i) || d.Height[i] <= 0) continue;
            uint h = unchecked((uint)i * 2654435761u + (uint)seed * 2246822519u);
            h = unchecked((h ^ (h >> 16)) * 3266489917u);
            int delta = Clamp((int)((h ^ (h >> 13)) % 41) - 20, 1 - d.Height[i], 12000 - d.Height[i]);
            if (delta == 0) continue;
            Alter(d, i, delta, anchor);
            changed++;
        }
        if (changed == 0) throw new InvalidDataException($"No editable land 2–6 km around {anchor}. Try another anchor on a new draft.");
    }

    private static void RequireDrain(Grid d, int cell, int target)
    {
        int w = d.Columns;
        if ((uint)target >= d.Length || cell == target || Abs(cell % w - target % w) > 1 || Abs(cell / w - target / w) > 1)
            throw new InvalidDataException($"Cell {target} is not a neighbour of {cell}. Pick an adjacent lower cell.");
        if (d.Down[cell] == target) return;
        string reason = d.Height[target] > d.Surface[cell] ? "an uphill ridge" : $"the surveyed outlet toward {d.Down[cell]}";
        throw new InvalidDataException($"Drain {cell} → {target} conflicts with {reason}. Lower the saddle first or choose the natural outlet.");
    }

    public static ValleyResult Solve(Survey parent, TerrainRules rules, ValleyPlan plan)
    {
        Grid p = parent.Data;
        int anchor = plan.Anchor;
        ValidateLock(p, anchor);
        if (parent.CellKm != 1 || plan.Edits is not { Length: >= 1 and <= Limit })
            throw new InvalidDataException($"Use a 1 km survey and 1–{Limit} edits per variant.");

        var d = new Grid(p.Columns, p.RowCount) { Geology = p.Geology == null ? null : new Geology(p.Length) };
        // Copy only primary measurements. Secondary layers start empty so
        // cells changing from dry ground to lake lose their old walking costs.
        static void Copy(int[] src, int[] dst) => src.CopyTo(dst, 0);
        Copy(p.Height,d.Height); Copy(p.Rain,d.Rain); Copy(p.Temp,d.Temp);
        Copy(p.Range,d.Range); Copy(p.Runoff,d.Runoff); Copy(p.Inflow,d.Inflow);
        Copy(p.Cover,d.Cover); Copy(p.Cut,d.Cut); Copy(p.Setting,d.Setting);
        Copy(p.Basement,d.Basement); Copy(p.Fracture,d.Fracture); Copy(p.Silt,d.Silt);
        if (p.Geology is { } history && d.Geology is { } geo)
        {
            Copy(history.RangeAgeMa, geo.RangeAgeMa);
            Copy(history.IceCut, geo.IceCut);
            Copy(history.Till, geo.Till);
        }
        var stock = (int[])p.Stock.Clone();
        var floors = new Dictionary<int,int>();
        foreach (var e in plan.Edits)
        {
            if (e == null || (uint)e.Cell >= d.Length || e.Kind != Earthwork.Brush && e.Radius != 0)
                throw new InvalidDataException("Invalid cell or radius. Select an in-bounds cell and apply a radius only to a brush.");
            int i = e.Cell;
            switch (e.Kind)
            {
                case Earthwork.Regenerate:
                    ValidateLock(p, i, anchor);
                    Regenerate(d, i, e.Value);
                    break;
                case Earthwork.Brush:
                    foreach (var c in Footprint(d, i, e.Radius, e.Value))
                        Alter(d, c.Cell, c.Change, anchor);
                    break;
                case Earthwork.RequireDrain: break;
                case Earthwork.InitialLimit:
                case Earthwork.Extract:
                case Earthwork.MaintainMinimum:
                    if (p.Mineral[i] == 0 || e.Value < 0 || e.Value > p.Stock[i])
                        throw new InvalidDataException($"Cell {i} needs a known deposit. Choose 0–{p.Stock[i]} units at an existing deposit.");
                    if (e.Kind == Earthwork.InitialLimit) stock[i] = Min(stock[i], e.Value);
                    if (e.Kind == Earthwork.Extract)
                    {
                        if (stock[i] < e.Value) throw new InvalidDataException($"Only {stock[i]} units remain at {i}. Reduce extraction.");
                        stock[i] -= e.Value;
                    }
                    if (e.Kind == Earthwork.MaintainMinimum) floors[i] = e.Value;
                    if (floors.TryGetValue(i, out int minimum)) stock[i] = Max(stock[i], minimum);
                    break;
                default: throw new InvalidDataException("Unknown edit. Reopen a supported variant.");
            }
        }
        var (balances, outlets) = ValleyWater.Route(d, p);
        foreach (var e in plan.Edits)
            if (e.Kind == Earthwork.RequireDrain) RequireDrain(d, e.Cell, e.Value);
        Ecology.Develop(d, [], [], rules, p);
        Copy(p.Mineral, d.Mineral);
        Copy(stock, d.Stock);
        if (d.Water[anchor] != 0 || d.Cost[anchor] == 0 || p.Slope[anchor] <= 3 && d.Slope[anchor] > 3 ||
            p.Flood[anchor] <= 60 && d.Flood[anchor] > 60)
            throw new InvalidDataException($"Changes flood or steepen locked ground at {anchor}. Move the edit farther away or try another seed.");
        string hash = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(plan)));
        return new(Territory.WithValley(parent, d, $"valley/1/{parent.Id}/{hash}"), balances, outlets);
    }
}
