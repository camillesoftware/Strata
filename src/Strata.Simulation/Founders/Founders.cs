using Strata.Contracts;

namespace Strata.Simulation;

public static partial class Founders
{
    public static FounderState Begin(WorldInput input) => Preview(input, FounderScenario.TwoBanks());

    public static FounderState AtYear(FounderState state, int humanYear) => AtDay(state, FirstDay(humanYear));

    public static FounderState AtDay(FounderState state, int humanDay) =>
        Preview(state.World, state.Scenario, humanDay, state.History[..^1]);

    public static FounderState Retry(FounderState state) =>
        Preview(state.World, state.Scenario with { Trial = checked(state.Scenario.Trial + 1) }, state.HumanDay, state.History);

    public static FounderState Preview(WorldInput input, FounderScenario plan, int? humanDay = null, TrialRecord[]? prior = null)
    {
        int opening = FirstDay(FounderScenario.Opening);
        int today = humanDay ?? opening;
        Need(today >= opening && today < FirstDay(FounderScenario.End + 1), "Choose a date from human year 21 through 120.");
        Need(plan.Version == 1 && plan.Trial > 0 && plan.Waves.Length <= 12 &&
            plan.Waves.All(w => w != null) && plan.Waves.SequenceEqual(plan.Waves.OrderBy(w => w.HumanYear)),
            "Use scenario version 1, a positive trial and up to twelve waves in arrival order.");
        Need(plan.Waves.Append(plan.Port).DistinctBy(w => w.Name).Count() == plan.Waves.Length + 1, "Choose distinct group names.");
        Need(plan.Priority == null || plan.CouncilConsent && Enum.IsDefined(plan.Priority.Value), "The council must authorize a communal priority.");
        Wave port = plan.Port;
        bool declared = port.Source == ArrivalSource.Snapshot;
        Need((declared && port.HumanYear == FounderScenario.Opening || port.Source == ArrivalSource.Coastal && port.HumanYear == 1)
            && port.TravelDays == 0 && port.ClosedDays == 0 && (port.Events?.Length ?? 0) == 0,
            "Use a local start at human year 1 or a dated snapshot at 21, with no port journey.");
        HashSet<string> ids = new(StringComparer.Ordinal);
        var coast = Roster(port, 0, input.Seed, plan.Trial, ids);
        List<FoundingFact> facts = [];
        List<string> warnings = [];
        List<FounderHome> homes = [];
        List<CampPlot> plots = [];
        List<FounderWork> work = [];
        string geography = $"{input.LandId} · cell {input.Cell} · {input.NaturalYears} natural years";
        string portOrigin = declared ? "declared snapshot · earlier owners unknown" : $"generated coast · trial {plan.Trial}";
        for (int i = 0; i < coast.Length; i++)
        {
            var h = coast[i];
            int? abandoned = null;
            int visits = 0;
            if (!declared)
            {
                for (int y = 1; y < FounderScenario.Opening; y++)
                {
                    int weather = (int)(Draw(input.Seed, plan.Trial, 0, i, y, 4) % 61) - 30;
                    int adults = h.People.Count(p => p.Age >= 15 && p.Health >= 30);
                    int yield = input.Water <= 0 ? 0 : 420 + Math.Min(input.Water, 400) / 4 +
                        Math.Min(input.Prey, 120) + Math.Min(input.Forest, 1000) / 10 + weather;
                    int rations = h.Food + adults * yield - DaysPerYear * h.People.Length;
                    facts.Add(new(h.Id, $"Year {y} · {adults * yield} gathered · balance {rations}", portOrigin, FirstDay(y + 1) - 1));
                    if (rations < 0)
                    {
                        abandoned = FirstDay(y + 1) - 1;
                        h = h with { Food = 0 };
                        facts.Add(new(h.Id, "abandoned after shortage · survivors unknown", portOrigin, abandoned.Value));
                        break;
                    }
                    visits += adults * DaysPerYear;
                    h = h with { People = h.People.Select(p => p with { Age = p.Age + 1 }).ToArray(),
                        Food = Math.Min(rations, 90 * h.People.Length) };
                }
            }
            Place(h, portOrigin, FirstDay(port.HumanYear), abandoned, visits);
        }
        bool occupied = homes.Count > 0;
        bool failed = plan.RequirePort && !occupied;
        string reason = occupied ? "Port inhabited" : failed ? "Occupied port required. Retry or release the requirement." : "Empty port permitted";
        if (!occupied) warnings.Add(reason);
        if (input.Shifted)
        {
            string changed = $"Natural day {input.NaturalDay} · former landing {input.FormerOutlet} dry. New outlet {input.Outlet}. Allow one day to find the new crossing.";
            warnings.Add(changed);
            facts.Add(new("Upper valley", changed, geography, 1));
        }
        List<Journey> journeys = [];
        for (int index = 0; index < plan.Waves.Length; index++)
        {
            var wave = plan.Waves[index];
            var group = Roster(wave, index + 1, input.Seed, plan.Trial, ids);
            // Independent closures overlap. A planned crossing on the old
            // channel must now wait or turn back under its own contingency.
            var actual = input.Shifted && wave.ClosedDays == 0 ? wave with { ClosedDays = 1 } : wave;
            var journey = Travel(actual, group, today, ids);
            journeys.Add(journey);
            if (journey.Unfed > 0) warnings.Add($"{wave.Name} missed {journey.Unfed} meals.");
            if (journey.Stage != JourneyStage.Arrived)
            {
                foreach (var h in group) Risks(h);
                continue;
            }
            string source = $"{(wave.Source == ArrivalSource.External ? "declared boundary" : "neighbour debit")} · {wave.From}";
            foreach (var h in journey.Custody)
                Place(h, source, journey.EntryDay, h.People.Length == 0 ? journey.EntryDay : null, 0);
        }
        return new(input, plan, today, [.. homes], [.. journeys], [.. work], [.. plots], [.. facts],
            [.. prior ?? [], new(plan.Trial, occupied, failed, reason)], [.. warnings.Distinct()]);

        void Risks(FounderHome h)
        {
            if (h.Food < 7 * h.People.Length) warnings.Add($"{h.Id} has under seven days of food.");
            if (h.Seeds > 0 && !h.People.Any(p => p.Skill == Calling.Farm && p.Age >= 15))
                warnings.Add($"{h.Id} carries seed without a trained farmer.");
            if (input.Water <= 0) warnings.Add("No local water supply.");
        }

        void Place(FounderHome h, string origin, int day, int? abandoned, int visits)
        {
            // Each 5 × 5 lot faces an unobstructed east-west lane. The yard is beside the door.
            int x = plots.Count % 20 * 5, y = plots.Count / 20 * 5;
            var plot = new CampPlot(h.Id, x, y, 2, 2, x + 1, y + 2, x + 2, y + 2, visits, abandoned);
            plots.Add(plot);
            origin += " · " + geography;
            facts.Add(new(h.Id, $"Shelter {x},{y} · door {plot.DoorX},{plot.DoorY} · yard {plot.WorkX},{plot.WorkY}", origin, day));
            facts.Add(new(h.Id, $"Debt {h.Debt} · title {h.Claim} · {h.Institution}", origin, day));
            facts.Add(new(h.Id, $"Food {h.Food} · seed {h.Seeds} · animals {h.Animals} · tools {h.Tools}", origin,
                Math.Max(day, abandoned ?? opening)));
            foreach (var p in h.People)
                facts.Add(new(p.Id, $"Resident of {h.Id} · {p.Source}", origin, day));
            if (abandoned != null) return;
            homes.Add(h);
            Risks(h);
            int care = h.People.Count(p => p.Age < 6) * 2;
            foreach (var p in h.People)
            {
                int hours = p.Age < 15 ? 0 : (8 * p.Health + 99) / 100;
                int duty = Math.Min(hours, h.DutyHours + care);
                care -= Math.Min(care, Math.Max(0, duty - h.DutyHours));
                work.Add(ChooseWork(input, plan, h, p, hours - duty, duty));
            }
            if (care > 0) warnings.Add($"{h.Id} lacks {care} hours of care.");
        }
    }

    private static FounderWork ChooseWork(WorldInput world, FounderScenario plan, FounderHome h,
        FounderPerson p, int hours, int duty)
    {
        bool hungry = h.Food < h.People.Length * 14;
        bool stewardship = p.Belief == "stewardship";
        int Score(Calling c) => (p.Skill == c ? 10 + p.Aptitude / 5 : 0)
            + (plan.Priority == c ? 14 : 0) + (hungry && c == Calling.Forage ? 32 : 0)
            + (stewardship && c == Calling.Farm ? 6 : 0) + (h.Debt > 0 && c == Calling.Pottery ? 8 : 0);
        Calling job = Enum.GetValues<Calling>().MaxBy(Score);
        int expected = hours * (1 + Score(job) / 10);
        bool access = job switch
        {
            Calling.Farm => h.Claim == "field" && h.Seeds > 0 && world.Soil > 0 && world.Water > 0,
            Calling.Pottery => h.Claim == "kiln" && world.Mineral > 0 && world.Forest > 0,
            Calling.Forage => world.Prey > 0 || world.Forest > 0,
            _ => true
        };
        return new(p.Id, job, hours, duty, expected, access ? expected : 0,
            $"{(hungry ? "low food" : "fed")} · {p.Belief} · {p.Skill} {p.Aptitude} · debt {h.Debt} · " +
            $"priority {plan.Priority?.ToString() ?? "none"} · claim {h.Claim} · {(access ? "access" : "blocked")}");
    }
}
