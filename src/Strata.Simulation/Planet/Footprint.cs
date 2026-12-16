using Strata.Contracts;

namespace Strata.Simulation;

public readonly record struct Inlet(int From, int To, int Flow);
public readonly record struct CellWindow(int X, int Y, int Width, int Height);

// A read-only view within one projection. Cropping does not run a new flood,
// truncate a river or turn a neighbour into a sea outlet.
public sealed class Footprint
{
    private readonly bool[] included;
    public string SurveyId { get; }
    public int Land { get; }
    public int Water { get; }
    public int Area => Land + Water;
    public long Runoff { get; }
    public long Incoming { get; }
    public long Outgoing { get; }
    public Inlet[] Inlets { get; }
    public bool Contains(int cell) => (uint)cell < included.Length && included[cell];

    // The physical projection stays fixed across edits. Reuse the exact
    // selected cells, but account for the new drainage across their boundary.
    public Footprint OnVariant(Survey variant)
    {
        if (variant.Format != "strata-valley" || variant.Data.Length != included.Length ||
            !variant.Id.StartsWith($"valley/1/{SurveyId}/", StringComparison.Ordinal))
            throw new ArgumentException("Select a variant of this survey before transferring walking limits.");
        return new(variant, included);
    }

    private Footprint(Survey survey, bool[] mask)
    {
        SurveyId = survey.Id;
        included = mask;
        var d = survey.Data;
        var inlets = new List<Inlet>();
        for (int i = 0; i < mask.Length; i++)
        {
            int j = d.Down[i];
            if (!included[i])
            {
                if (Contains(j) && d.Flow[i] > 0) inlets.Add(new(i, j, d.Flow[i]));
                continue;
            }
            if (d.Water[i] is 1 or 2) Water++; else Land++;
            Runoff += d.Runoff[i];
            if (d.Inflow[i] > 0) inlets.Add(new(-1, i, d.Inflow[i]));
            if (!Contains(j)) Outgoing += d.Flow[i];
        }
        Inlets = inlets.OrderByDescending(l => l.Flow).ThenBy(l => l.To).ThenBy(l => l.From).ToArray();
        Incoming = Inlets.Sum(l => (long)l.Flow);
        if (Runoff + Incoming != Outgoing) throw new InvalidDataException("Window water budget mismatch.");
    }

    public static Footprint Rectangle(Survey s, int x, int y, int width, int height) => Union(s, [new(x, y, width, height)]);

    public static Footprint Union(Survey s, IReadOnlyList<CellWindow> windows)
    {
        if (windows.Count is 0 or > 64) throw new ArgumentException("Use 1 to 64 rectangles.");
        bool[] selected = new bool[s.Data.Length];
        foreach (var rect in windows)
        {
            if (rect.Width <= 0 || rect.Height <= 0 || rect.X < 0 || rect.Y < 0 || rect.X > s.Width - rect.Width || rect.Y > s.Rows - rect.Height)
                throw new ArgumentException("Every rectangle must fit inside this survey.");
            for (int row = rect.Y; row < rect.Y + rect.Height; row++)
                Array.Fill(selected, true, row * s.Width + rect.X, rect.Width);
        }
        return new(s, selected);
    }

    // Group only components bounded by known sea. A coastline leaving
    // the survey could belong to a mainland, so it is deliberately excluded.
    public static Footprint Islands(Survey s)
    {
        int length = s.Data.Length;
        bool[] seen = new bool[length], selected = new bool[length];
        int[] queue = new int[length], offsets = [-s.Width, -1, 1, s.Width];
        for (int i = 0; i < length; i++)
        {
            if (seen[i] || s.Data.Water[i] == 1) continue;
            bool touchesBoundary = false;
            int count = 1; queue[0] = i; seen[i] = true;
            for (int k = 0; k < count; k++)
            {
                int cell = queue[k];
                foreach (int offset in offsets)
                {
                    int j = cell + offset;
                    if ((uint)j >= length || Math.Abs(cell % s.Width - j % s.Width) > 1)
                    {
                        touchesBoundary = true;
                        continue;
                    }
                    if (seen[j] || s.Data.Water[j] == 1) continue;
                    seen[j] = true; queue[count++] = j;
                }
            }
            if (!touchesBoundary)
                for (int k = 0; k < count; k++) selected[queue[k]] = true;
        }
        return new(s, selected);
    }
}
