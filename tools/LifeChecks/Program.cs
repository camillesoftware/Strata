using System.Text.Json;
using Strata.Contracts;
using Strata.Simulation;
using static Strata.Simulation.DistrictAction;

int checks = 0;
void Check(bool value, string why)
{
    if (!value) throw new InvalidOperationException(why);
    checks++;
}
void Act(DistrictRun run, params DistrictAction[] steps)
{
    foreach (var step in steps)
    {
        var q = run.Quote(new(step));
        if (!run.Commit(q)) throw new InvalidOperationException($"{step} · {q.Effect} at {run.View.Position}");
    }
}
void Walk(DistrictRun run, Street target)
{
    void Axis(Street point)
    {
        while (point.Y != run.View.Position.Y) Act(run, point.Y < run.View.Position.Y ? North : South);
        while (point.X != run.View.Position.X) Act(run, point.X < run.View.Position.X ? West : East);
    }
    if ((run.View.Position.X < 6) != (target.X < 6))
    {
        Axis(run.Plan.Landing with { X = run.View.Position.X });
        Axis(new(target.X, run.Plan.Landing.Y));
    }
    Axis(target);
}
var input = new LifeInput("Rift", 5062, "Aro", "Sun eye", true, "Opening");
var actor = new LifeActor(50, 55, 50, 40, 50, 0, 40, 0, 0, true, 0, 0);
Check(actor.Capacity == 20 && actor.Score(2, true) == 60 && (actor with { Fatigue = 20 }).Score(10, true) == 45, "Attributes");
Check(DistrictRules.TravelMinutes(5000, 16, 50) == 75 && DistrictRules.TravelMinutes(5000, 17, 50) == 100 &&
    DistrictRules.TravelMinutes(5000, 21, 50) == -1, "Carrying boundaries");
try { _ = new DistrictRun(input, new(Layout: 5)); throw new Exception(); } catch (InvalidDataException) { checks++; }
foreach (var magic in new[] { true, false })
foreach (var season in Enum.GetValues<LifeSeason>())
foreach (var ochre in new[] { true, false })
for (int layout = 0; layout < 3; layout++)
{
    var settings = new LifeSettings(Layout: layout, Ochre: ochre, Season: season);
    var present = input with { Magic = magic };
    var runs = new[] { new DistrictRun(present, settings), new DistrictRun(present, settings) };
    foreach (var r in runs)
    {
        bool intercept = r == runs[1];
        Check(r.View is { Minute: 0, Lead: LeadState.Unknown, Journal.Length: 0, HasItem: false, KnowsSite: false } &&
            !JsonSerializer.Serialize(r.View).Contains("Sun eye"), "Clean dawn");
        Walk(r, r.Plan.Shop); Act(r, Ask, Ask);
        Check(r.View is { Lead: LeadState.Heard, Journal.Length: 1 }, "Rumour deduplication");
        Act(r, Read); Walk(r, r.Plan.Landing); Act(r, Examine);
        Check(r.View.KnowsSite && r.View.Caption.Contains("quiet"), "Foundation and quiet caption");
        Walk(r, r.Plan.Chamber); Act(r, Enter, Examine);
        Check(r.View.SeesRuins && r.View.LocalStock == (magic ? "Sun eye" : "Signed trade seal") + " · 100%", "Interior stock");
        Act(r, intercept ? Recover : Examine, Leave);
        Walk(r, r.Plan.Home); Act(r, WaitDay, WaitDay, WaitDay);
        Check(!r.View.Journal.Any(c => c.Source == "delivery"), "Missed sale stays private");
        Walk(r, r.Plan.Shop); Act(r, Read, Explain, Finish);
        Check(r.View.Lead == LeadState.Resolved && (r.View.Ending == LifeEnding.Explained) == intercept, "Explained ending");
        var trace = r.Audit(true);
        Check(trace.Count(t => t.Event == "Recovery") == 1 && trace.Count(t => t.Event == "Shop receipt") == (intercept ? 0 : 1)
            && trace.Count(t => t.Event == "Journey") == (intercept ? 0 : 1) &&
            trace.Any(t => t.Event == (intercept ? "Empty chamber" : "Finder sale")), "Unique chain");
        var resumed = DistrictRun.Resume(JsonSerializer.Deserialize<LifeReplay>(JsonSerializer.Serialize(r.Replay()))!);
        Check(JsonSerializer.Serialize(resumed.View) == JsonSerializer.Serialize(r.View) && resumed.Audit(true).SequenceEqual(trace), "Replay");
    }
    Check(DistrictRules.Compare(runs[0], runs[1], true).Length > 2 &&
        runs[0].Audit(true).Single(t => t.Event == "Distant rain").Cause == runs[1].Audit(true).Single(t => t.Event == "Distant rain").Cause,
        "Controlled weather");
}
var free = new DistrictRun(input, new());
var circuit = free.Quote(new(Travel, 17, 23));
Check(free.Commit(circuit) && !free.Commit(circuit) && free.View.Minute == 23, "Interrupt exactly once");
free.SetReady(false);
Check(!free.Quote(new(East)).Allowed && free.View.Minute == 23, "Missing state freezes");
free.SetReady(true);
Walk(free, free.Plan.Shop);
Check(!free.Quote(new(DelegateShipment)).Allowed, "Unauthorized");
Act(free, Contract, DelegateShipment, ChangeWork, Work);
Check(free.View.Inventory.Contains("delegated") && free.View.Trade == LifeTrade.Scribe, "Authority and obligations");
try { free.Audit(false); throw new Exception(); } catch (InvalidOperationException) { checks++; }
var rival = new DistrictRun(input, new());
Act(rival, WaitDay, WaitDay, WaitDay);
Walk(rival, rival.Plan.Chamber); Act(rival, Enter, Examine);
Check(rival.View.Lead == LeadState.Contradicted, "Empty first");
Act(rival, Leave); Walk(rival, rival.Plan.Landing); Act(rival, Examine);
Check(rival.View.Lead == LeadState.Investigated, "Independent reopening");
Walk(rival, rival.Plan.Shop);
foreach (var response in new[] { Pay, Negotiate, Refuse, Flee, Contest })
{
    var r = DistrictRun.Resume(rival.Replay());
    Act(r, Take, response);
    Check(r.View.Minute - rival.View.Minute == 35 && !r.View.Notice.Contains("score"), "Claim privacy and cost");
    if (response == Contest)
    {
        Act(r, Take, Contest);
        Check(r.View.Ending == LifeEnding.Dead && !r.Quote(new(North)).Allowed, "Death closes branch");
    }
}
var recovery = new DistrictRun(input, new());
Walk(recovery, recovery.Plan.Chamber); Act(recovery, Enter, Recover, Wear, Leave);
Walk(recovery, recovery.Plan.Shop); Act(recovery, Repair);
foreach (var end in new[] { Destroy, Salvage, Sell, Give })
{
    var r = DistrictRun.Resume(recovery.Replay());
    Act(r, end, WaitDay, WaitDay, WaitDay);
    Check(!r.View.HasItem && !r.Quote(new(Sell)).Allowed && !r.Audit(true).Any(t => t.Event == "Finder sale") &&
        (end != Sell || r.Audit(true).Count(t => t.Event == "Player sale") == 1), "Original custody");
}
var deadline = new DistrictRun(input, new(Deadline: true));
Act(deadline, WaitDay, WaitDay, WaitDay, WaitDay);
Check(deadline.View.Ending == LifeEnding.Missed, "Deadline");
var collapsed = new DistrictRun(input with { Collapsed = true, RegisterDestroyed = true, EntryGranted = false, StartDay = 7 }, new());
Check(!collapsed.View.Description.Contains("collapsed") && collapsed.StartDay == 7, "Unseen collapse stays private");
Walk(collapsed, collapsed.Plan.Shop);
Check(!collapsed.Quote(new(Read)).Allowed, "Destroyed register");
Walk(collapsed, collapsed.Plan.Chamber); Act(collapsed, Examine);
Check(!collapsed.Quote(new(Enter)).Allowed && collapsed.View.Journal.Any(c => c.Source == "door"), "Blocked door evidence");
Act(collapsed, WaitDay, WaitDay, WaitDay);
Check(collapsed.Audit(true).Any(e => e.Event == "Blocked journey") && !collapsed.Audit(true).Any(e => e.Event == "Recovery"), "Finder blocked");
var closed = new DistrictRun(input with { EntryGranted = false }, new());
Walk(closed, closed.Plan.Shop);
Check(!closed.Quote(new(Read)).Allowed, "Access required for intact register");
Walk(closed, closed.Plan.Chamber);
Check(!closed.Quote(new(Enter)).Allowed, "Permit required at store");
var absent = new DistrictRun(input with { EntryGranted = true, RelicUnavailable = true }, new());
Walk(absent, absent.Plan.Chamber); Act(absent, Enter, Examine);
Check(absent.View.LocalStock == "" && !absent.Quote(new(Recover)).Allowed && absent.View.Lead == LeadState.Contradicted, "Unavailable jar");
Act(absent, Leave, WaitDay, WaitDay, WaitDay); Walk(absent, absent.Plan.Shop); Act(absent, Read);
Check(!absent.Quote(new(Sell)).Allowed && absent.View.Journal.Any(c => c.Source == "gap") &&
    !absent.Audit(true).Any(e => e.Event is "Recovery" or "Finder sale" or "Shop receipt"), "No repeated sale");
var noJar = new DistrictRun(input with { Relic = "", Maker = "" }, new());
Walk(noJar, noJar.Plan.Chamber); Act(noJar, Enter, Recover);
Check(noJar.View.Inventory.Contains("Signed trade seal") && noJar.View.Notice.Contains("Bank Office") &&
    noJar.Audit(true).First().Cause.Contains("Authored seal"), "Attributed fixture when no prior item");
for (int layout = 0; layout < 3; layout++)
{
    var run = new DistrictRun(input, new(Layout: layout));
    var p = run.Plan;
    Check(run.Scene.Places.Length == 7 && !run.View.KnowsSite && !run.Quote(new(AskBell)).Allowed, "Outside the house");
    Act(run, Enter, AskLocal, AskBell);
    Check(run.View.Inside && run.Scene.Speaker == "Mira" && !run.Quote(new(East)).Allowed && !run.Quote(new(ReturnBell)).Allowed, "Inside the house");
    Act(run, Leave);
    Walk(run, p.Garden); Act(run, Examine);
    Check(run.Scene.Bell == BellStage.Ribbon && !run.Quote(new(TakeBell)).Allowed, "Garden clue");
    Walk(run, p.Landing); Act(run, AskBell);
    Check(run.Scene.Bell == BellStage.Crossing && !run.View.KnowsSite, "Sen's lead");
    Walk(run, p.Lookout); Act(run, Examine);
    Check(run.View.KnowsSite && run.Scene.Places.Length == 8, "Watch platform discovery");
    Walk(run, p.Orchard); Act(run, AskBell);
    Check(run.Scene.Bell == BellStage.Found && run.Scene.Speaker == "Ivo", "Orchard fork");
    foreach (var outcome in new[] { BellStage.Replaced, BellStage.Told, BellStage.Returned })
    {
        var branch = DistrictRun.Resume(run.Replay());
        if (outcome == BellStage.Replaced)
        {
            Walk(branch, p.Shop); Act(branch, Enter, AskBell, OrderBell);
            Check(branch.View.Inside && branch.Scene.Speaker == "Tavi" && !branch.Quote(new(OrderBell)).Allowed, "One purchase");
            Act(branch, Leave); Walk(branch, p.Orchard);
            Check(!branch.Quote(new(KeepBell)).Allowed, "No double award");
        }
        Act(branch, outcome == BellStage.Told ? KeepBell : TakeBell);
        Walk(branch, p.Home); Act(branch, Enter, outcome == BellStage.Told ? AskBell : ReturnBell);
        Check(branch.Scene.Bell == outcome && !branch.Quote(new(ReturnBell)).Allowed &&
            branch.View.Coins == (outcome == BellStage.Told ? 8 : outcome == BellStage.Replaced ? 9 : 11), "Ending and wallet");
        var restored = DistrictRun.Resume(JsonSerializer.Deserialize<LifeReplay>(JsonSerializer.Serialize(branch.Replay()))!);
        Check(JsonSerializer.Serialize(restored.Scene) == JsonSerializer.Serialize(branch.Scene) &&
            restored.View.Inside && restored.View.Coins == branch.View.Coins && restored.View.Journal.Length == 0, "Bell replay and separate evidence");
    }
}
Act(closed, West);
Walk(closed, closed.Plan.Home); Act(closed, Enter, Leave);
Walk(closed, closed.Plan.Shop); Act(closed, Enter, Leave);
Check(!closed.View.Inside && !closed.Quote(new(Read)).Allowed, "Permit affects only protected content");
var fleeing = new DistrictRun(input, new());
Act(fleeing, WaitDay, WaitDay, WaitDay);
Walk(fleeing, fleeing.Plan.Shop); Act(fleeing, Enter, Take, Flee);
Check(!fleeing.View.Inside && fleeing.View.Position == fleeing.Plan.Home, "Leave store on flight");
Console.WriteLine($"Life checks passed · {checks} assertions · 48 paired scenarios · gameplay logic only");
