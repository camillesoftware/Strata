using Strata.Contracts;
using static System.Math;

namespace Strata.Simulation;

public sealed record PlainQuery(double TargetKm = 5, double ToleranceKm = 1,
    bool PreferLanding = false, bool RequireWalk = true, int? FixedPlain = null);

public sealed record PlainMatch(int Cell, int Bank, int Ore, int Head, double RiverKm,
    int? WalkMinutes, bool Landing, double Fit, string Outlet);

public sealed record PlainRanking(PlainMatch[] Matches, int Total, string Explanation,
    PlainMatch? Alternative);

// Search the measured grid only. The water path runs from the ore's channel
// entry to the plain's bank. Bank access on foot uses a different graph.
public static class PlainSearch
{
    private readonly record struct Candidate(int Cell, int Bank, int Ore, int Head, double Km,
        bool Connected, bool Landing, double Fit)
    {
        public double Error(PlainQuery q) => Abs(Km - q.TargetKm);
    }

    public static PlainRanking Find(Survey survey, PlainQuery query, Footprint? bounds = null,
        CancellationToken cancellation = default)
    {
        if (survey.CellKm != 1) throw new ArgumentException("Search needs a 1 km physical grid.");
        if (bounds != null && bounds.SurveyId != survey.Id)
            throw new ArgumentException("Select bounds from the current survey.");
        if (!double.IsFinite(query.TargetKm) || !double.IsFinite(query.ToleranceKm)
            || query.TargetKm <= 0 || query.ToleranceKm < 0)
            throw new ArgumentException("Enter a positive river distance and a nonnegative tolerance in km.");

        var d = survey.Data;
        int width = d.Columns;
        bool Inside(int cell) => (uint)cell < d.Length && (bounds == null || bounds.Contains(cell));
        bool Channel(int i) => Inside(i) && d.Water[i] is 3 or 4;
        if (query.FixedPlain is int fixedCell && !Inside(fixedCell))
            throw new ArgumentException("Select a plain inside the current bounds or search all banks.");

        // Only a dry cell above the water, sharing a bank and draining to it,
        // counts as a plain here. A nearby cell on a different divide cannot qualify.
        bool Plain(int i, int bank) => Inside(i) && Abs(i % width - bank % width) <= 1 &&
            d.Water[i] == 0 && d.Cost[i] > 0 && d.Flood[i] <= 60 && d.Slope[i] <= 3 &&
            d.Height[i] > d.Surface[bank] && d.Down[i] == bank;

        int[] components = Components(d, bounds, cancellation);
        var best = new Dictionary<int, Candidate>();
        var cardinal = new[] { -width, -1, 1, width };
        Candidate? alternative = null;
        int alternativeRank = int.MaxValue;
        int oreCount = 0, sources = 0, inBand = 0, onPlain = 0;
        double nearest = double.PositiveInfinity;
        for (int ore = 0; ore < d.Length; ore++)
        {
            if ((ore & 1023) == 0) cancellation.ThrowIfCancellationRequested();
            if (!Inside(ore) || d.Mineral[ore] is < 1 or > 3 || d.Stock[ore] <= 0) continue;
            oreCount++;
            int head = Channel(ore) ? ore : d.Down[ore];
            if (!Channel(head)) continue;
            sources++;
            double km = 0;
            int previous = head;
            for (int steps = 0; steps < d.Length; steps++)
            {
                int bank = d.Down[previous];
                if (!Channel(bank)) break;
                int dx = Abs(bank % width - previous % width), dy = Abs(bank / width - previous / width);
                if (dx > 1 || dy > 1 || dx + dy == 0 || d.Surface[bank] > d.Surface[previous])
                    throw new InvalidDataException("The surveyed channel has an invalid downstream link.");
                km += dx + dy == 2 ? Sqrt(2) : 1;
                previous = bank;
                foreach (int offset in cardinal)
                {
                    int cell = bank + offset;
                    if (!Plain(cell, bank)) continue;
                    bool connected = components[ore] != 0 && components[cell] == components[ore];
                    bool landing = d.Height[cell] - d.Surface[bank] <= 8 && d.Flood[cell] <= 40 && d.Slope[cell] <= 2;
                    double error = Abs(km - query.TargetKm);
                    double fit = Max(0, 100 - 10 * error - (query.PreferLanding && !landing ? 20 : 0) - (connected ? 0 : 15));
                    Candidate candidate = new(cell, bank, ore, head, km, connected, landing, fit);
                    bool here = !query.FixedPlain.HasValue || query.FixedPlain == cell;
                    if (here) onPlain++;
                    bool within = error <= query.ToleranceKm + 1e-9;
                    if (here && within) inBand++;
                    if (query.RequireWalk && !connected) continue;
                    if (!here || !within)
                    {
                        // Offer another qualifying location for a pinned plain, or
                        // the nearest channel distance if no exact location qualifies.
                        int rank = within ? 0 : here ? 1 : 2;
                        double separation = query.FixedPlain is int origin && !here
                            ? Sqrt(Pow(origin % width - cell % width, 2) + Pow(origin / width - cell / width, 2))
                            : error;
                        if (rank < alternativeRank || rank == alternativeRank && (separation < nearest ||
                            separation == nearest && alternative is Candidate old && Better(candidate, old, query)))
                        {
                            alternativeRank = rank;
                            nearest = separation;
                            alternative = candidate;
                        }
                        continue;
                    }
                    if (!best.TryGetValue(cell, out var prior) || Better(candidate, prior, query))
                        best[cell] = candidate;
                }
                if (steps == d.Length - 1) throw new InvalidDataException("The surveyed channel contains a loop.");
            }
        }

        PlainMatch Describe(Candidate c)
        {
            cancellation.ThrowIfCancellationRequested();
            int? minutes = c.Connected ? Crossing.Walk(survey, c.Cell, c.Ore, bounds).Minutes : null;
            int outlet = c.Bank;
            for (int n = 0; n < d.Length; n++)
            {
                if (outlet < 0 || d.Water[outlet] is 1 or 2) break;
                outlet = d.Down[outlet];
            }
            string ending = outlet < 0 ? "Beyond survey · continuation unknown" :
                d.Water[outlet] == 1 ? $"Sea at {outlet}" : d.Water[outlet] == 2 ? $"Lake at {outlet}" : "Outlet unknown";
            return new(c.Cell, c.Bank, c.Ore, c.Head, c.Km, minutes, c.Landing, c.Fit, ending);
        }

        var matches = best.Values.OrderByDescending(c => c.Fit).ThenBy(c => c.Error(query))
            .ThenBy(c => c.Cell).Take(10).Select(Describe).ToArray();
        if (matches.Length > 0)
            return new(matches, best.Count, $"Showing {matches.Length} of {best.Count} qualifying plains.", null);

        string reason = oreCount == 0 ? "No remaining metal ore in these bounds." :
            sources == 0 ? "No metal ore drains directly into a surveyed channel here." :
            onPlain == 0 ? "No qualifying dry plain shares a downstream channel with this ore." :
            inBand == 0 ? "No channel meets the required river distance." :
            "A walking connection is required. Terrain or the selected bounds block all matching walks.";
        return new([], 0, reason, alternative is Candidate other ? Describe(other) : null);
    }

    private static bool Better(Candidate a, Candidate b, PlainQuery query) =>
        a.Fit > b.Fit || a.Fit == b.Fit && (a.Error(query) < b.Error(query) ||
        a.Error(query) == b.Error(query) && (a.Cell, a.Ore, a.Bank).CompareTo((b.Cell, b.Ore, b.Bank)) < 0);

    // A single component pass rejects unreachable pairs without running an
    // entire shortest-path search for every deposit. Match Crossing.Walk's
    // diagonal corner rule even for irregular playable masks.
    private static int[] Components(Grid d, Footprint? bounds, CancellationToken cancellation)
    {
        bool Inside(int i) => bounds == null || bounds.Contains(i);
        int[] labels = new int[d.Length], queue = new int[d.Length];
        int w = d.Columns;
        var offsets = Ecology.Neighbors(w);
        for (int start = 0; start < d.Length; start++)
        {
            if (labels[start] != 0 || d.Cost[start] <= 0 || !Inside(start)) continue;
            queue[0] = start;
            labels[start] = start + 1;
            int count = 1;
            for (int k = 0; k < count; k++)
            {
                if ((k & 1023) == 0) cancellation.ThrowIfCancellationRequested();
                int i = queue[k];
                foreach (int offset in offsets)
                {
                    int j = i + offset;
                    if ((uint)j >= d.Length || labels[j] != 0 || !Inside(j) || Territory.Step(d, i, j) == 0) continue;
                    if (bounds != null && i % w != j % w && i / w != j / w &&
                        (!Inside(i + Sign(j % w - i % w)) || !Inside(i + Sign(j - i) * w))) continue;
                    labels[j] = labels[start];
                    queue[count++] = j;
                }
            }
        }
        return labels;
    }
}
