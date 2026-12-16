namespace Strata.Simulation;

public enum JourneyStage { Scheduled, Travelling, Waiting, Returning, Returned, Arrived, Lost }

// Manifest is the departure receipt. Custody contains the same goods once, at their current location.
public sealed record Journey(Wave Wave, int DepartureDay, int EntryDay, JourneyStage Stage,
    FounderHome[] Manifest, FounderHome[] Custody, int Load, int Consumed, int Unfed,
    int Births, int Deaths, int Elapsed, string[] Log)
{
    public int Departed => Manifest.Sum(h => h.People.Length);
    public int Living => Custody.Sum(h => h.People.Length);
    public int PackedFood => Manifest.Sum(h => h.Food);
    public int RemainingFood => Custody.Sum(h => h.Food);
    public int SourceFood => Wave.SourceReserve + (Stage == JourneyStage.Scheduled ? PackedFood :
        Stage == JourneyStage.Returned ? RemainingFood : 0);
    public string Location => Stage switch
    {
        JourneyStage.Returned or JourneyStage.Scheduled => Wave.From,
        JourneyStage.Arrived => "Upper valley",
        JourneyStage.Lost => "Abandoned cargo",
        _ => "Crossing"
    };
}

public static partial class Founders
{
    public const int DaysPerYear = 360;
    public static int FirstDay(int humanYear) => checked((humanYear - 1) * DaysPerYear + 1);

    private static Journey Travel(Wave w, FounderHome[] homes, int today, HashSet<string> ids)
    {
        Need(w.Source is ArrivalSource.Neighbour or ArrivalSource.External &&
            w.HumanYear is >= FounderScenario.Opening and <= FounderScenario.End &&
            w.TravelDays is >= 1 and <= 365 && w.ClosedDays is >= 0 and <= 365, "Check wave source, arrival year, travel and closure days.");
        int entry = FirstDay(w.HumanYear), start = entry - w.TravelDays;
        bool turn = w.ClosedDays > 0 && w.OnClosure == BlockedCrossing.Return;
        int duration = w.TravelDays + (turn ? w.TravelDays : w.ClosedDays);
        var manifest = homes.Select(h => h with { Food = h.Food + h.People.Length * w.TravelDays }).ToArray();
        int load = manifest.Sum(h => h.Food + 3 * h.Seeds + 50 * h.Animals + 2 * h.Tools);
        Need(load <= w.Capacity, $"{w.Name} cargo {load} exceeds route capacity {w.Capacity} kg.");

        TransitEvent[] events = w.Events ?? [];
        Need(events.All(e => e != null && Label(e.Id) && e.Day >= 1 && e.Day <= duration) &&
            events.Length <= 200 && events.SequenceEqual(events.OrderBy(e => e.Day)), "Enter ordered events during this trip.");
        int elapsed = Math.Clamp(today - start, 0, duration);
        var current = manifest.ToArray();
        List<(int Day, string Event)> log = [];
        if (today >= start) log.Add((start, $"{(w.Source == ArrivalSource.External ? "boundary declaration" : "source debit")} · {w.From}"));
        if (today >= entry && w.ClosedDays > 0) log.Add((entry, $"crossing closed before entry · {w.OnClosure}"));
        int eaten = 0, unfed = 0, births = 0, deaths = 0;
        // Validate future events on a separate roster without revealing or applying them before their tick.
        var validation = current.SelectMany(h => h.People).ToDictionary(p => p.Id);
        foreach (var e in events)
        {
            if (e.BornTo != null)
            {
                Need(validation.TryGetValue(e.BornTo, out var parent) && parent.Age >= 16 && ids.Add(e.Id),
                    $"Check birth parent or duplicate ID for {e.Id}.");
                var baby = new FounderPerson(e.Id, 0, "unknown", 100, parent.Id, 0, parent.Language, Calling.Care,
                    parent.Belief, "born in transit");
                validation.Add(e.Id, baby);
            }
            else Need(validation.Remove(e.Id), $"No living traveller {e.Id} to record a death.");
        }
        for (int day = 1; day <= elapsed; day++)
        {
            foreach (var e in events.Where(e => e.Day == day))
            {
                int slot = Array.FindIndex(current, h => h.People.Any(p => p.Id == (e.BornTo ?? e.Id)));
                var h = current[slot];
                if (e.BornTo != null)
                {
                    var parent = h.People.Single(p => p.Id == e.BornTo);
                    FounderPerson child = new(e.Id, 0, "unknown", 100, parent.Id, 0, parent.Language, Calling.Care,
                        parent.Belief, "born in transit");
                    current[slot] = h with { People = [.. h.People, child] };
                    births++;
                }
                else
                {
                    current[slot] = h with { People = h.People.Where(p => p.Id != e.Id).ToArray() };
                    deaths++;
                }
                log.Add((start + day - 1, $"{(e.BornTo == null ? "death" : "birth")} · {e.Id}"));
            }
            for (int i = 0; i < current.Length; i++)
            {
                var h = current[i];
                int meal = Math.Min(h.Food, h.People.Length);
                eaten += meal;
                unfed += h.People.Length - meal;
                if (meal > 0) current[i] = h with { Food = h.Food - meal };
            }
        }
        var stage = today < start ? JourneyStage.Scheduled : elapsed < w.TravelDays ? JourneyStage.Travelling :
            elapsed < duration ? turn ? JourneyStage.Returning : JourneyStage.Waiting :
            turn ? JourneyStage.Returned : JourneyStage.Arrived;
        if (!current.Any(h => h.People.Length > 0) && today >= start) stage = JourneyStage.Lost;
        if (stage is JourneyStage.Arrived or JourneyStage.Returned) log.Add((start + duration, stage.ToString()));
        return new(w, start, start + duration, stage, manifest, current, load, eaten, unfed, births, deaths, elapsed,
            [.. log.OrderBy(line => line.Day).Select(line => $"Day {line.Day} · {line.Event}")]);
    }
}
