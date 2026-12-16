using System.Diagnostics;
using Strata.Contracts;

namespace Strata.Simulation;

public sealed record TrialOutcome(string Arm, uint FounderSeed, uint WeatherSeed, int Loss, int Opening,
    int Sites, HistoryReading[] Samples, double Milliseconds, string Cause, string Failure)
{
    public string Summary => $"{Arm} · founder {FounderSeed}, weather {WeatherSeed}, storage loss {Loss}%, " +
        $"{Opening} founders in {Sites} districts, {Milliseconds:F2} ms. " +
        (Failure.Length == 0 ? Cause : $"Failed · {Failure}");

    internal static TrialOutcome Run(string arm, WorldInput world, CommunityInput community, uint founder,
        uint weather, int loss, out HistoryReading[] trajectory)
    {
        long start = Stopwatch.GetTimestamp();
        var rows = new List<HistoryReading>();
        string failure = "", cause = "";
        int sites = 0;
        try
        {
            var sim = LongHistory.Regional(world, community, founder, weather, loss);
            sites = sim.State.Districts.Length;
            for (int year = 1; year <= 300; year++)
            {
                var row = sim.Step();
                rows.Add(row);
                if (cause != "") continue;
                if (row.Population == 0 && community.Residents == 0) cause = "Empty at founding.";
                else if (row.Hunger > 0) cause = $"First shortage Y{year}, {row.Hunger} unmet after {row.Spoiled} spoiled.";
                else if (row.Stock > row.Population * 3600) cause = $"Y{year} over ten resident-years of grain. Inspect surplus.";
                else if (community.Potters > 0 && row.Methods == 0) cause = $"Y{year} last practitioner lost.";
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidDataException or OverflowException)
        {
            failure = ex.Message;
        }
        trajectory = rows.ToArray();
        return new(arm, founder, weather, loss, community.Residents, sites,
            rows.Where(r => r.Year is 25 or 100 or 300).ToArray(), Stopwatch.GetElapsedTime(start).TotalMilliseconds,
            cause == "" ? "No recorded warning." : cause, failure);
    }
}

public sealed record MatchedPair(TrialOutcome A, TrialOutcome B, string Divergence);
public sealed record MatchedTrials(WorldInput World, CommunityInput Community, MatchedPair[] Pairs)
{
    public IEnumerable<TrialOutcome> Outcomes => Pairs.SelectMany(p => new[] { p.A, p.B });
    public string Summary
    {
        get
        {
            var rows = Outcomes.ToArray();
            var finals = rows.SelectMany(t => t.Samples.Where(r => r.Year == 300)).ToArray();
            int empty = finals.Count(r => r.Population == 0);
            int surplus = finals.Count(r => r.Population > 0 && r.Stock > r.Population * 3600);
            bool converged = finals.Length == rows.Length && finals.Select(r => r.Methods).Distinct().Count() == 1;
            return $"{Pairs.Length} pairs, {rows.Length} trials including {rows.Count(r => r.Failure.Length > 0)} failed. " +
                $"Y300 empty {empty}, over ten years of grain {surplus}, method counts " +
                $"{(converged ? "identical across all runs" : "mixed or incomplete")}. " +
                $"Compute {rows.Sum(r => r.Milliseconds):F2} ms. Read the first difference for each pair.";
        }
    }

    public static MatchedTrials Run(WorldInput world, CommunityInput community, uint firstFounder, uint firstWeather,
        int lossA, int lossB)
    {
        if (lossA is < 0 or > 100 || lossB is < 0 or > 100 || lossA == lossB)
            throw new ArgumentException("Choose two different spoilage percentages from 0 to 100.");
        var pairs = new List<MatchedPair>();
        for (uint i = 0; i < 10; i++)
        {
            uint founder = unchecked(firstFounder + i), weather = unchecked(firstWeather + i);
            var a = TrialOutcome.Run("A", world, community, founder, weather, lossA, out var left);
            var b = TrialOutcome.Run("B", world, community, founder, weather, lossB, out var right);
            string why = a.Failure.Length != 0 || b.Failure.Length != 0 ?
                "Missing evidence. No valid paired comparison." : "No observed divergence in 300 annual readings.";
            if (a.Failure.Length == 0 && b.Failure.Length == 0)
            {
                for (int j = 0; j < left.Length; j++)
                {
                    if (left[j] == right[j]) continue;
                    why = $"First difference Y{j + 1}, identical weather, losses A {left[j].Spoiled} and B " +
                        $"{right[j].Spoiled} portions, shortages {left[j].Hunger} and {right[j].Hunger}.";
                    break;
                }
            }
            pairs.Add(new(a, b, why));
        }
        return new(world, community, pairs.ToArray());
    }
}
