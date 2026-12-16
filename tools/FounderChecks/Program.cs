using Strata.Contracts;
using Strata.Simulation;

int checks = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new InvalidOperationException(label);
    checks++;
}
void Reject(Action action, string reason)
{
    try { action(); }
    catch (InvalidDataException e) when (e.Message.Contains(reason)) { checks++; return; }
    throw new InvalidOperationException("Expected rejection · " + reason);
}
var world = new WorldInput("Two banks", 5062, 50, 200, 500, 700, 140, 80, 30);
var start = Founders.Begin(world);
var plan = start.Scenario;
var first = plan.Waves[0];
var next = plan.Waves[1];
FounderState Run(Wave wave) => Founders.Preview(world, plan with { Waves = [wave] });
Check(start is { HumanYear: 21, ScenarioYear: 1, Accepted: true } &&
    start.Journeys[0] is { Stage: JourneyStage.Arrived, Living: 36, RemainingFood: 1080 } &&
    start.Journeys[1].Stage == JourneyStage.Scheduled, "Two banks opening");
var y26 = Founders.AtYear(start, 26);
Check(y26.ScenarioYear == 6 && y26.Journeys[1] is { Living: 60, RemainingFood: 5400 } &&
    y26.Residents == start.Residents + 60 && y26.Food == start.Food + 5400, "Farming wave");
Check(Founders.AtYear(y26, 26).Food == y26.Food && Founders.AtYear(start, 120).ScenarioYear == 100, "Replay and end");
Reject(() => Founders.AtDay(start, 900), "date");
Reject(() => Founders.AtYear(start, 121), "date");
Reject(() => Founders.Preview(world, plan with { Trial = -1 }), "trial");
Reject(() => Founders.Preview(world, plan with { Waves = [next, first] }), "order");
var text = Founders.Describe(plan);
Check(Founders.Describe(Founders.Parse(text)) == text, "Rules round trip");
Check(Founders.Begin(world).Work.SequenceEqual(start.Work), "Deterministic work");
var pinned = first.SetHome(new(1, 2, 3, "Bay", "field", 7, "guild"))
    .SetPerson(1, new(1, Skill: Calling.Pottery, Language: "Reed"));
var sample = Run(pinned);
var changed = Run(pinned.SetHome(pinned.Home(1) with { FoodDays = null }));
Check(sample.Potters == 1 && sample.Warnings.Any(w => w.Contains("under seven")) &&
    changed.Potters == 1 && changed.Food == sample.Food + 84, "Reset one pin");
Check(changed.Homes.Single(h => h.Id == "Foragers/1") is { Debt: 7, Claim: "field", Institution: "guild" } h &&
    h.People[0].Language == "Reed" && h.People[1].Language == "Bay" && h.People[0].Skill == Calling.Pottery, "Scope inheritance");
var exact = first with { Homes = 1, Authored = true, Pins = [new(1, People: [
    new(1, "Ren", 34, "F", 80, "", 90, Skill: Calling.Pottery),
    new(2, "Tor", 6, "M", 90, "Ren", 30, Skill: Calling.Care)])] };
Check(Run(exact).Journeys[0].Custody[0].People[0] is { Id: "Ren", Parent: "" }, "Known and unknown kin");
Reject(() => Run(exact.SetPerson(1, exact.Home(1).People![0] with { Age = 19 })), "parent");
Reject(() => Run(first.SetPerson(1, new(1, "Quay/1/1"))), "Duplicate residence");
Reject(() => Run(first with { Capacity = 10 }), "capacity");
Check(Run(first with { SeedLots = 1 }).Warnings.Any(w => w.Contains("trained farmer")), "Seed risk only");
Reject(() => Founders.Preview(world, plan with { Priority = Calling.Farm }), "authorize");
var priority = Founders.Preview(world, plan with { Waves = [exact], Priority = Calling.Pottery, CouncilConsent = true });
Check(priority.Work.Single(w => w.Person == "Ren") is { Expected: > 0, Accessible: 0, Job: Calling.Pottery } &&
    priority.Work.All(w => w.Hours + w.Duties <= 8) && priority.Homes.Last().Claim == "unknown", "Bounded authority and care");
var dry = world with { Water = 0 };
var failure = Founders.Preview(dry, plan with { RequirePort = true });
var retry = Founders.Retry(failure);
Check(!failure.Accepted && retry.History is [{ Trial: 1, Failed: true }, { Trial: 2, Failed: true }] &&
    Founders.Begin(dry).Accepted && failure.Plots.Any(p => p.AbandonedDay != null), "Recorded failure, retry and empty port");
var snapshot = Founders.Preview(world, plan with { Port = plan.Port with { Source = ArrivalSource.Snapshot, HumanYear = 21 }, Waves = [] });
Check(snapshot.Journeys.Length == 0 && snapshot.Facts.All(f => f.FirstHumanDay == snapshot.HumanDay &&
    f.Origin.Contains("earlier owners unknown")) && snapshot.Plots.All(p => p.Path == "possible route"), "No invented history");
Check(start.Plots.First().Path == "travelled lane" && start.Plots.All(p => p.DoorY == p.Y + p.Depth && p.WorkX == p.X + p.Width) &&
    start.Plots.DistinctBy(p => (p.X, p.Y)).Count() == start.Plots.Length, "Door, yard and lane");
Check(start.Homes.All(h => start.Facts.Any(f => f.Subject == h.Id && f.Value.Contains("title")) &&
    h.People.All(p => start.Facts.Any(f => f.Subject == p.Id && f.Origin.Contains("cell 200")))), "Traceability");
var convoy = next with { ClosedDays = 2, Events = [new(1, "Child", "Farmers/1/1"), new(2, "Farmers/2/2")] };
var scheduled = Run(convoy);
var receipt = scheduled.Journeys.Single();
var transit = Founders.AtDay(scheduled, receipt.DepartureDay + 1);
var closed = Founders.AtYear(scheduled, 26);
var arrival = Founders.AtDay(scheduled, receipt.EntryDay);
var arrived = arrival.Journeys.Single();
Check(receipt.SourceFood == transit.Journeys[0].SourceFood + receipt.PackedFood &&
    transit.Journeys[0] is { Births: 1, Living: 61, Consumed: 61, Stage: JourneyStage.Travelling }, "Source debit");
Check(closed.Journeys[0].Stage == JourneyStage.Waiting && closed.Residents == scheduled.Residents &&
    !closed.Work.Any(w => w.Person.StartsWith("Farmers")), "Closure before entry and no work in transit");
Check(arrived is { Living: 60, Births: 1, Deaths: 1, Consumed: 241, Stage: JourneyStage.Arrived } &&
    arrived.RemainingFood + arrived.Consumed == arrived.PackedFood && arrival.Food - closed.Food == arrived.RemainingFood,
    "Arrival and meals reconcile");
var back = Founders.AtDay(Run(convoy with { OnClosure = BlockedCrossing.Return }), receipt.EntryDay);
Check(back.Journeys[0].Stage == JourneyStage.Returned && back.Journeys[0].SourceFood == receipt.SourceFood - arrived.Consumed &&
    back.Residents == scheduled.Residents, "Return to source");
Console.WriteLine($"Founder checks passed · {checks} assertions · {start.Residents} opening residents · {y26.Residents} at human year 26");
