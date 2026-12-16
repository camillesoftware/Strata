using Strata.Contracts;
using static System.Math;
using static Strata.Core.Geography;

namespace Strata.Simulation;

public enum Passage { Inaccessible, Blocked, Passable }
public sealed record WalkResult(Passage State, int Reached, int? Barrier, int[] Path, int? Minutes);
public sealed record SampleCell(int Id, int Column, int Row, Position Center, int Height);
public sealed record PlanetFootprint(int Width, SampleCell[] Cells, bool SharedEdge);
public readonly record struct EdgeEvidence(int? To, int? Minutes);

public static class Crossing
{
    // The two centre rows describe the same boundary in both footprints.
    // Coarse samples never contribute edges to the walking graph.
    public static (PlanetFootprint Coarse, PlanetFootprint Fine) Samples(Survey s)
    {
        var elevation = s.SampleElevation ?? throw new InvalidOperationException("This survey has no planet sampler.");
        int x = Clamp((int)Floor((s.Center.Lon + 180) * 2), 0, 719);
        int y = Clamp(Nearest((90 - s.Center.Lat) * 2) - 1, 0, 358);
        PlanetFootprint Read(int k)
        {
            int width = 720 * k;
            var cells = new SampleCell[2 * k * k];
            for (int row = 0; row < 2 * k; row++)
                for (int col = 0; col < k; col++)
                {
                    int a = x * k + col, b = y * k + row;
                    var center = new Position(90 - 180 * ((b + .5) / (width / 2)), Wrap(360 * ((a + .5) / width) - 180));
                    cells[row * k + col] = new(b * width + a, a, b, center, elevation(center));
                }
            bool linked = Enumerable.Range(0, k).Any(i => cells[k * (k - 1) + i].Height > 0 && cells[k * k + i].Height > 0);
            return new(width, cells, linked);
        }
        return (Read(1), Read(2));
    }

    private static void CheckCell(Survey s, int i)
    {
        if ((uint)i >= s.Data.Length) throw new ArgumentOutOfRangeException(nameof(i), "Choose a cell inside this survey.");
    }
    public static Position PositionAt(Survey s, int i)
    {
        CheckCell(s, i);
        return Project(s.Center, i % s.Width, i / s.Width, s.Width, s.Rows);
    }

    public static EdgeEvidence Edge(Survey s, int from, int dx, int dy)
    {
        CheckCell(s, from);
        if (dx is < -1 or > 1 || dy is < -1 or > 1 || (dx == 0 && dy == 0)) throw new ArgumentException("Choose a neighbouring cell.");
        int x = from % s.Width + dx, y = from / s.Width + dy;
        if ((uint)x >= s.Width || (uint)y >= s.Rows) return new(null, null);
        int to = y * s.Width + x;
        return new(to, Territory.Step(s.Data, from, to));
    }

    public static WalkResult Walk(Survey s, int start, int goal, Footprint? bounds = null)
    {
        CheckCell(s, start); CheckCell(s, goal);
        if (bounds != null && bounds.SurveyId != s.Id) throw new ArgumentException("The bounds belong to different land.");
        bool Inside(int i) => bounds == null || bounds.Contains(i);
        bool Accessible(int i) => Inside(i) && s.Data.Cost[i] > 0;
        foreach (int i in new[] { start, goal })
            if (!Accessible(i)) return new(Passage.Inaccessible, 0, i, [], null);

        int[] time = new int[s.Data.Length], previous = new int[s.Data.Length];
        Array.Fill(time, int.MaxValue);
        previous[start] = -1;
        var heap = new Frontier();
        heap.Push(start, 0); time[start] = 0;
        var offsets = Ecology.Neighbors(s.Width);
        int reached = 0;
        while (heap.Count > 0)
        {
            var (i, key) = heap.Pop();
            if (key != time[i]) continue;
            reached++;
            if (i == goal)
            {
                List<int> path = [];
                for (int p = i; p >= 0; p = previous[p]) path.Add(p);
                path.Reverse();
                return new(Passage.Passable, reached, null, path.ToArray(), key);
            }
            foreach (int offset in offsets)
            {
                int j = i + offset, minutes = Territory.Step(s.Data, i, j);
                if (minutes == 0 || !Inside(j) || time[j] <= key + minutes) continue;
                // A diagonal also requires both orthogonal cells inside the playable mask.
                if (bounds != null && i % s.Width != j % s.Width && i / s.Width != j / s.Width &&
                    (!Inside(i + Sign(j % s.Width - i % s.Width)) || !Inside(i + Sign(j - i) * s.Width))) continue;
                previous[j] = i;
                time[j] = key + minutes;
                heap.Push(j, time[j]);
            }
        }
        // Only exhaustion establishes disconnection. This illustration is
        // independent of direction and can be absent even when no route exists.
        int a = Min(start, goal), b = Max(start, goal);
        int dx = b % s.Width - a % s.Width, dy = b / s.Width - a / s.Width;
        int n = Max(Abs(dx), Abs(dy));
        int? barrier = null;
        for (int k = 1; k < n; k++)
        {
            int i = Nearest(a / s.Width + dy * k / (double)n) * s.Width + Nearest(a % s.Width + dx * k / (double)n);
            if (!Accessible(i)) { barrier = i; break; }
        }
        return new(Passage.Blocked, reached, barrier, [], null);
    }
}
