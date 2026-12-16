using Strata.Contracts;
using static System.Math;

namespace Strata.Simulation;

internal static class ValleyWater
{
    // Keep all external inlets and known exit levels fixed. New exits at the
    // rectangular crop would drain inland basins into imaginary seas.
    internal static (CatchmentBalance[], int[]) Route(Grid d, Grid parent)
    {
        int n = d.Length, w = d.Columns;
        int[] order = new int[n], rank = new int[n], depth = new int[n];
        // Match Watershed.Drain's north-first tie break, including on
        // unedited terrain where several slopes have the same drop.
        int[] offsets = [-w, -1, 1, w, -w - 1, -w + 1, w - 1, w + 1];
        var queue = new PriorityQueue<int, (int Level, int Depth, int Cell)>();
        Array.Fill(d.Down, -3);
        // On unchanged flats the surveyed downstream cell must be taken first.
        // Reuse our order buffer as a stack before beginning the flood.
        for (int i = 0; i < n; i++)
        {
            int top = 0, k = i;
            while (k >= 0 && depth[k] == 0)
            {
                if (top == n) throw new InvalidDataException("Cyclic source drainage. Reopen a verified survey.");
                order[top++] = k;
                k = parent.Down[k];
            }
            int steps = k < 0 ? 0 : depth[k];
            while (top > 0) depth[order[--top]] = ++steps;
            if (parent.Down[i] >= 0) continue;
            d.Down[i] = parent.Down[i];
            d.Surface[i] = parent.Surface[i];
            queue.Enqueue(i, (d.Surface[i], depth[i], i));
        }
        int count = 0;
        while (queue.TryDequeue(out int i, out _))
        {
            rank[i] = count;
            order[count++] = i;
            foreach (int offset in offsets)
            {
                int j = i + offset;
                if ((uint)j >= n || d.Down[j] != -3 || Abs(i % w - j % w) > 1) continue;
                d.Down[j] = i;
                d.Surface[j] = Max(d.Surface[i], d.Height[j]);
                queue.Enqueue(j, (d.Surface[j], depth[j], j));
            }
        }
        if (count != n) throw new InvalidDataException("No known outlet. Expand the source survey.");
        var basins = new Dictionary<int, int>();
        var totals = new List<CatchmentBalance>();
        int[] outlets = new int[n];
        foreach (int i in order)
        {
            d.Flow[i] = checked(d.Inflow[i] + d.Runoff[i]);
            if (d.Down[i] < 0)
            {
                outlets[i] = i;
                basins.Add(i, totals.Count);
                totals.Add(new(i, 0, 0, 0, 0, 0));
                continue;
            }
            int prior = parent.Down[i];
            if (rank[prior] < rank[i]) d.Down[i] = prior;
            long best = 0;
            for (int m = 0; m < offsets.Length; m++)
            {
                int j = i + offsets[m];
                if ((uint)j >= n || Abs(i % w - j % w) > 1 || rank[j] >= rank[i]) continue;
                long grade = (long)(d.Surface[i] - d.Surface[j]) * (m < 4 ? 10000 : 7071);
                if (grade > best) { best = grade; d.Down[i] = j; }
            }
            outlets[i] = outlets[d.Down[i]];
        }
        // Annual equilibrium. Lake level is a static spill elevation, not a
        // historical volume increment. Account for every inland and sea cell.
        for (int t = n - 1; t >= 0; t--)
        {
            int i = order[t], j = d.Down[i];
            if (j >= 0) d.Flow[j] = checked(d.Flow[j] + d.Flow[i]);
            int b = basins[outlets[i]];
            var a = totals[b];
            totals[b] = a with { Cells = a.Cells + 1, Inflow = a.Inflow + d.Inflow[i],
                Runoff = a.Runoff + d.Runoff[i], Outflow = j < 0 ? d.Flow[i] : a.Outflow };
        }
        if (totals.Any(b => b.Inflow + b.Runoff != b.StorageChange + b.Outflow))
            throw new InvalidDataException("Unbalanced catchment. Cancel the preview and review the outlets.");
        return (totals.ToArray(), outlets);
    }
}
