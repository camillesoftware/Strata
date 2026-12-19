using Strata.Contracts;
using static System.Math;
using static Strata.Core.Geography;

namespace Strata.Simulation;

// V1 resolves equal keys by retaining the current parent and preferring the
// left child. Tie order affects both flat basins and walking corridors.
internal sealed class Frontier
{
    private readonly List<(int Cell, int Key)> nodes = [];
    public int Count => nodes.Count;
    public void Push(int cell, int key)
    {
        int j = Count;
        nodes.Add(default);
        while (j > 0)
        {
            int p = (j - 1) / 2;
            if (nodes[p].Key <= key) break;
            nodes[j] = nodes[p];
            j = p;
        }
        nodes[j] = (cell, key);
    }
    public (int Cell, int Key) Pop()
    {
        var root = nodes[0];
        var end = nodes[^1];
        nodes.RemoveAt(Count - 1);
        int j = 0;
        while (2 * j + 1 < Count)
        {
            int child = 2 * j + 1;
            if (child + 1 < Count && nodes[child + 1].Key < nodes[child].Key) child++;
            if (nodes[child].Key >= end.Key) break;
            nodes[j] = nodes[child];
            j = child;
        }
        if (Count > 0) nodes[j] = end;
        return root;
    }
}

internal sealed partial class Watershed
{
    public const int Pad = 64;
    private readonly Planet world;
    private readonly Geology? history;
    private readonly Position center;
    private readonly int columns, rows, W, H, N;
    private readonly int[] Offsets;
    private static readonly double[] Retention = [.29, .14, .13, .34, .42, .1, .18, .27];
    private static readonly double[] Softness = [.54, .38, .39, .83, .72, 1, .48, .51];
    private readonly int[] height, rock, cover, rain, temp, range, runoff, cut, silt,
        setting, basement, fracture, intrusion, prospect;

    public Watershed(Planet world, Position center, int columns, int rows)
    {
        this.world = world;
        this.center = center;
        this.columns = columns;
        this.rows = rows;
        W = columns + 2 * Pad;
        H = rows + 2 * Pad;
        N = W * H;
        if (world.Rules.Evolved) history = new Geology(N);
        Offsets = [-W, -1, 1, W, -W - 1, -W + 1, W - 1, W + 1];
        height = new int[N]; rock = new int[N]; cover = new int[N]; rain = new int[N];
        temp = new int[N]; range = new int[N]; runoff = new int[N]; cut = new int[N]; silt = new int[N];
        setting = new int[N]; basement = new int[N]; fracture = new int[N]; intrusion = new int[N]; prospect = new int[N];
    }

    private static int Runoff(double mm, double heat, int material) =>
        Nearest(mm * Clamp(.88 - Retention[material] - .017 * Max(0, heat) - 130 / mm, .04, .85));

    // Each sweep is independent. Start 1,200 km upwind to establish the rain shadow.
    private void Sweep(int y)
    {
        bool east = Abs(center.Lat) is > 27 and < 65;
        double humidity = .48, barrier = 0, previous = 0;
        for (int n = -1200; n < W; n += n < 0 ? 20 : 1)
        {
            int x = east ? n : W - 1 - n, i = y * W + x;
            var pos = Project(center, x - Pad, y - Pad, columns, rows);
            var pt = world.Sample(pos);
            int elev = pt.Height, step = n < 0 ? 20 : 1, z = Max(elev, 0);
            humidity += ((elev <= 0 ? 1 : .24) - humidity) * (1 - Exp(-step / (elev <= 0 ? 60d : 540d)));
            barrier = Max(z, barrier * Exp(-step / 240d));
            double rise = Max(0, z - previous);
            humidity *= Exp(-rise / 7800);
            previous = z;
            if (n < 0) continue;
            height[i] = elev; rock[i] = pt.Rock; cover[i] = pt.Cover; setting[i] = pt.Setting;
            if (history != null) history.RangeAgeMa[i] = pt.RangeAgeMa;
            basement[i] = pt.Basement; fracture[i] = pt.Fracture;
            intrusion[i] = pt.Intrusion; prospect[i] = pt.Prospect;
            double a = Abs(pos.Lat), s = Sin(a * PI / 180);
            double heat = 28 - 57 * (s * s) * .88 - .0058 * z, season = 2 + s * (22 - 10 * humidity);
            double belt = 1 + .65 * Exp(-a * a / 200) - .53 * Exp(-((a - 27) * (a - 27)) / 86);
            double mm = (280 + humidity * 1430) * belt * Clamp(1.22 - a / 114, .32, 1) * Exp((z - barrier) / 1350) * (1 + Min(1.5, rise / 80));
            temp[i] = Nearest(heat * 10);
            range[i] = Nearest(season * 10);
            rain[i] = Nearest(mm);
            runoff[i] = elev <= 0 ? 0 : Runoff(mm, heat, rock[i]);
        }
    }

    private (int[] Down, int[] Flow, int[] Surface, int[] Order) Drain()
    {
        var heap = new Frontier();
        int[] order = new int[N], down = new int[N], surface = new int[N], flow = (int[])runoff.Clone();
        Array.Fill(down, -1);
        bool[] seen = new bool[N];
        for (int i = 0; i < N; i++)
        {
            if (height[i] > 0 && i >= W && i < N - W && i % W != 0 && i % W != W - 1) continue;
            seen[i] = true;
            heap.Push(i, surface[i] = Max(0, height[i]));
        }
        int count = 0;
        while (heap.Count > 0)
        {
            var (i, key) = heap.Pop();
            order[count++] = i;
            foreach (int delta in Offsets)
            {
                int j = i + delta;
                if ((uint)j >= N || seen[j] || Abs(j % W - i % W) > 1) continue;
                seen[j] = true;
                down[j] = i;
                heap.Push(j, surface[j] = Max(key, height[j]));
            }
        }
        for (int k = N - 1; k >= 0; k--)
        {
            int i = order[k];
            if (down[i] < 0) continue;
            double grade = 0;
            for (int m = 0; m < 8; m++)
            {
                int j = i + Offsets[m];
                double slope = (surface[i] - surface[j]) * (m < 4 ? 1 : .7071);
                if (slope > grade) { grade = slope; down[i] = j; }
            }
            flow[down[i]] += flow[i];
        }
        return (down, flow, surface, order);
    }

    private void Breach()
    {
        var (down, _, _, order) = Drain();
        int[] floor = (int[])height.Clone();
        for (int k = N - 1; k >= 0; k--)
        {
            int i = order[k], j = down[i];
            if (j < 0 || height[j] <= floor[i]) continue;
            int budget = (int)Floor(24 + height[j] * .042);
            floor[j] = Min(floor[j], Max(floor[i], height[j] - budget));
        }
        for (int i = 0; i < N; i++)
        {
            cut[i] = height[i] - floor[i];
            height[i] = floor[i];
        }
    }

    private void Erode()
    {
        var (down, flow, surface, order) = Drain();
        double[] load = new double[N];
        int[]? banks = history == null ? null : new int[N];
        for (int k = N - 1; k >= 0; k--)
        {
            int i = order[k], j = down[i];
            if (j < 0) continue;
            int fall = surface[i] - surface[j];
            int loss = Min(height[i] - 1, (int)Floor(Softness[rock[i]] * Min(56, fall * .6) * Log(1 + flow[i] / 1400d) * .42));
            if (history != null && flow[i] >= 15000 && fall > 0)
            {
                double duration = 1.25 + history.RangeAgeMa[i] / 700d;
                loss = Min(height[i] - 1, Nearest(loss * duration));
                // River incision destabilises soft banks. Use a separate pass so two
                // channels sharing a bank cannot cut it twice in traversal order.
                foreach (int delta in Offsets)
                {
                    int b = i + delta;
                    if (height[b] <= height[i] || flow[b] >= 15000) continue;
                    banks![b] = Max(banks[b], Min(height[b] - height[i], Nearest(loss * .38 * Softness[rock[b]])));
                }
            }
            int deposit = (int)Floor(Min(16, Min(load[i] * (fall < 3 ? .46 : .025), Max(0, surface[i] - height[i]) + 2)));
            cut[i] += loss;
            height[i] -= loss;
            silt[i] = deposit;
            load[j] += load[i] + loss - deposit;
        }
        for (int i = 0; i < N; i++)
        {
            int retreat = Min(banks?[i] ?? 0, Max(0, height[i] - 1));
            cut[i] += retreat;
            height[i] += silt[i] - retreat;
        }
    }

    private bool Inside(int i) => i >= Pad * W && i < (H - Pad) * W && i % W >= Pad && i % W < Pad + columns;
    private int Index(int i) => (i / W - Pad) * columns + i % W - Pad;

    public Grid Run()
    {
        Parallel.For(0, H, new ParallelOptions { MaxDegreeOfParallelism = 8 }, Sweep);
        if (history != null) Glaciate(history);
        Breach();
        Erode();
        var (down, flow, surface, _) = Drain();
        var d = new Grid(columns, rows) { Geology = history == null ? null : new Geology(columns * rows) };
        int[] localIntrusion = new int[d.Length], localProspect = new int[d.Length];
        (int[] Source, int[] Target)[] fields = [(height,d.Height),(rain,d.Rain),(temp,d.Temp),(range,d.Range),
            (runoff,d.Runoff),(cover,d.Cover),(cut,d.Cut),(rock,d.Rock),(setting,d.Setting),(basement,d.Basement),
            (fracture,d.Fracture),(silt,d.Silt),(surface,d.Surface),(flow,d.Flow),
            (intrusion,localIntrusion),(prospect,localProspect)];
        foreach (var (source, target) in fields)
            for (int y = 0; y < rows; y++)
                Array.Copy(source, (y + Pad) * W + Pad, target, y * columns, columns);
        for (int i = 0; i < N; i++)
        {
            int j = down[i];
            if (Inside(i)) d.Down[Index(i)] = j < 0 ? -1 : Inside(j) ? Index(j) : -2;
            else if (Inside(j)) d.Inflow[Index(j)] += flow[i];
        }
        if (history != null && d.Geology is { } geo)
        {
            for (int i = 0; i < d.Length; i++)
            {
                int j = (i / columns + Pad) * W + i % columns + Pad;
                geo.RangeAgeMa[i] = history.RangeAgeMa[j];
                geo.IceCut[i] = history.IceCut[j];
                geo.Till[i] = history.Till[j];
                d.Cut[i] += geo.IceCut[i];
            }
        }
        Ecology.Develop(d, localIntrusion, localProspect, world.Rules);
        return d;
    }
}
