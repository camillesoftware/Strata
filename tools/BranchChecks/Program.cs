using System.Text.Json;
using Strata.Contracts;
using Strata.Simulation;
using Strata.Storage;
using static Strata.Simulation.Branches;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
static void Reject<T>(Action attempt) where T : Exception
{
    try { attempt(); }
    catch (T) { return; }
    throw new InvalidOperationException($"Expected {typeof(T).Name}.");
}
const string hidden = "author-private-ore-730";
var nature = new NaturalRun(new("land", 5062, 10, 3, 5, "Channel", 600, 20, 30, 50, 75, 30, 730, new()));
nature.Advance(365, 16);
var founders = Founders.Begin(nature.Arrival);
var market = Settlements.Begin(new("land", 5062, founders.Residents, 5000, 1, 60, 50, hidden)).WithTrade(3, TradeTerms.Barter);
Check(market.Freight.Advance(2) && market.Freight.InTransit, "Shipment did not leave.");
var craft = Teaching.TryJar(Teaching.Begin(new("land", 5062, founders.Residents, 1, market.Surplus,
    market.Workers, 10, 10, market.Keeper)), new());
var input = new PresentInput("land", 5062, 365, founders.HumanYear, founders.Residents, craft.Maker, craft.Relic, craft.Magic,
    market.Save(), 50, hidden, JsonSerializer.Serialize(craft), JsonSerializer.Serialize(founders), JsonSerializer.Serialize(nature.Capture()));
var lease = new Tenancy("Sanctuary store", "Private tenant", "Quay guild", "Dry grain", true);
var present = Freeze(input, lease);
Verify(present);
var cargo = MarketCargo(present);
static Shipment MarketCargo(PresentPackage package) => Settlements.Open(package.Source.MarketSave).Freight;
Check(cargo.InTransit && cargo.PaidCosts > 0 && present.State.Diverted && present.State.Sequence == cargo.Revision &&
    present.State.ReservedGrain > 0 && present.State.Lease.Disputed && present.State.Residents.Length == founders.Residents &&
    present.State.Trained && present.State.Custodian == cargo.Carrier, "Incomplete present");
Reject<InvalidDataException>(() => Verify(present with { Manifest = present.Manifest with { Version = 99 } }));
Reject<InvalidDataException>(() => Verify(present with { State = present.State with { Sequence = 11 } }));
var player = ExportPlayer(present);
var dead = Teaching.LosePotter(craft);
var census = Freeze(input with { Residents=dead.Resources.Residents, CraftSave=JsonSerializer.Serialize(dead) });
Check(census.State.Residents.Length==founders.Residents-1 && census.State.TeacherCount==0, "Deceased instructor in census.");
var changedDawn=Life(Submit(Start(player,"Blocked bank"),BranchOrder.ReleaseWater,80));
Check(changedDawn.Collapsed && changedDawn.RegisterDestroyed && changedDawn.EntryGranted==false &&
    changedDawn.RelicUnavailable && changedDawn.StartDay==2,"Branch changes lost at resident handoff");
var housed=Teaching.Store(craft,"Keeper","Sanctuary");
var inVault=Freeze(input with { CraftSave=JsonSerializer.Serialize(housed) });
Check(!Life(Start(ExportPlayer(inVault),"Known custody")).RelicUnavailable,"Verified sanctuary item missing.");
Verify(player);
Check(player.Source is { FounderSave.Length: 0, NaturalSave.Length: 0, CraftSave.Length: 0 } &&
    player.Manifest.PlayableOnly && !JsonSerializer.Serialize(player).Contains(hidden) &&
    Settlements.Open(player.Source.MarketSave).Input.Origin == "settlement" && MarketCargo(player).Save() == cargo.Save(),
    "Player export leaked private author data or lost freight.");
var cleanHash = Hash(present);
var workerRuns = new HistoryRun[3];
Parallel.For(0, 3, new ParallelOptions { MaxDegreeOfParallelism = 2 }, i =>
{
    var branch = Start(present, $"Crossing {i}");
    int batch = new[] { 1, 4, 16 }[i];
    while (branch.Now.Tick < 32)
    {
        for (int zoom = 0; zoom < i; zoom++) _ = Inspect(branch, branch.Now.Tick, ArchiveRole.Resident);
        branch = Advance(branch, batch);
    }
    workerRuns[i] = branch;
});
var a = workerRuns[0];
var b = workerRuns[1];
var forecast = Forecast(present, 12);
Check(a.Identity != b.Identity && workerRuns.All(r => FirstDifference(r, a) == null) &&
    a.Now.Receipts == 1 && FirstDifference(forecast, a) == null && a.Now.Tick > forecast.Now.Tick, "Restart divergence.");
Reject<InvalidOperationException>(() => Life(forecast));
Reject<InvalidOperationException>(() => Inspect(forecast, 0, ArchiveRole.Resident));
Reject<InvalidOperationException>(() => Restore(null, forecast));
var originalHash = Hash(a);
var siblingHash = Hash(b);
var child = Fork(a, "After rain", 3, 65, b);
Verify(child);
Check(Review(a, -2).Checkpoint == null && Review(a, 3).Checkpoint == 2 && FirstDifference(a, child) == 3 &&
    Hash(a) == originalHash && Hash(b) == siblingHash && child.Parent == originalHash && child.Sibling == siblingHash &&
    Hash(present) == cleanHash && child.Now.Receipts == 1, "Fork changed a sibling or replayed a delivery.");
Reject<InvalidDataException>(() => Verify(child with { Days = child.Days.SetItem(6, child.Days[6] with { Paid = 0 }) }));
Check(PreviewDate(child, 2).Contains("Live map D32") && PreviewDate(child, 2).Contains("no census"), "Preview basis");
var early = Inspect(child, 0, ArchiveRole.Witness, "Hall");
var damaged = Inspect(child, 3, ArchiveRole.Witness, "Hall");
var unknown = Inspect(child, 0, ArchiveRole.Resident, readsRegister: false);
Check(early.Occupant == lease.Tenant && early.Claims.Any(c => c.Condition == "testimony") &&
    early.Claims.Any(c => c.Condition == "damaged") && early.Claims.Count(c => c.Origin == "courier-1") == 2 &&
    Inspect(child, 1, ArchiveRole.Author).Occupant == "Unknown" && damaged.Entrance.Contains("D3") &&
    damaged.Claims.Any(c => c.Id == "wall" && c.Cause == "water") && damaged.Claims.All(c => c.Tick <= 3) &&
    !JsonSerializer.Serialize(unknown).Contains(lease.Tenant) && unknown.Find("Private").Length == 0 &&
    Live(child, early, ArchiveRole.Witness) is { Tick: 32, Selection: "Hall" }, "Evidence, selection or leakage.");
var lost = Submit(a, BranchOrder.DestroyRegister);
Check(Inspect(lost, 32, ArchiveRole.Witness).Claims.Any(c => c.Condition == "register lost"), "Evidence loss");
var pair = Compare(a, child).Single(p => p.A.Unit == "mm");
Check(pair.Difference == 65 && new MetricPair(pair.B, pair.A).Difference == -65 &&
    new MetricPair(pair.A, pair.B with { Unit = "cm" }).Difference == null &&
    new MetricPair(pair.A, pair.B with { Population = "other" }).Difference == null &&
    Compare(child, a).OrderBy(p => p.A.Name).Where(p => p.Difference != 0).Single().A.Branch == child.Identity,
    "Basis or identity");
var challenge = Start(player, "Only chance", true);
Reject<InvalidOperationException>(() => Restore(Advance(challenge), challenge));
Check(Start(player, "Independent").Now.Tick == 0, "Challenge leaked into another experiment.");

var transit = Submit(Submit(Start(player, "Recovered"), BranchOrder.Handover, (int)FreightMode.Direct), BranchOrder.AskEntry);
var dir = Directory.CreateTempSubdirectory("strata-branch-");
try
{
    string presentPath = Path.Combine(dir.FullName, "player.present");
    string runPath = Path.Combine(dir.FullName, "first.play");
    string failedPath = Path.Combine(dir.FullName, "second.play");
    HistoryFile.Save(presentPath, PresentKind, player);
    var reopened = HistoryFile.Read<PresentPackage>(presentPath, PresentKind);
    Verify(reopened);
    Check(Hash(reopened) == Hash(player), "Player package changed.");
    HistoryFile.Save(runPath, RunKind, transit);
    Reject<IOException>(() => HistoryFile.Save(runPath, RunKind, child));
    Reject<IOException>(() => HistoryFile.Save(failedPath, RunKind, Advance(transit), () => throw new IOException("Power loss")));
    Check(!File.Exists(failedPath) && dir.GetFiles().Length == 2, "Partial publication.");
    var recovered = Restore(null, HistoryFile.Read<HistoryRun>(runPath, RunKind));
    Check(recovered.Now is { Tick: 0, EntryRequest: 1, Mode: FreightMode.Direct } &&
        recovered.Now.Paid == cargo.PaidCosts && recovered.Now.Place.Contains(cargo.Carrier), "Approval recovery");
    var approved = Submit(recovered, BranchOrder.GrantEntry, 1);
    Reject<InvalidOperationException>(() => Submit(approved, BranchOrder.GrantEntry, 1));
    var delivered = Advance(Submit(approved, BranchOrder.Resume), 45);
    Verify(delivered);
    Check(delivered.Now.Receipts == 1 && delivered.Now.Paid == cargo.PaidCosts &&
        Inspect(delivered, 0, ArchiveRole.Resident).Store.Contains("Grain"), "Duplicate or missing delivery");
    var bytes = File.ReadAllBytes(runPath);
    bytes[24] ^= 1;
    File.WriteAllBytes(failedPath, bytes);
    Reject<InvalidDataException>(() => HistoryFile.Read<HistoryRun>(failedPath, RunKind));
    Console.WriteLine($"Verified player present {new FileInfo(presentPath).Length} bytes, run {new FileInfo(runPath).Length} bytes.");
}
finally { dir.Delete(true); }

var credit = market.WithTrade(0, TradeTerms.Credit);
Check(credit.Freight.Handover(FreightMode.Assisted) && credit.Freight.Advance(1), "Create approval");
var pending = Start(Freeze(input with { MarketSave = credit.Save() }), "Credit");
var accepted = Submit(Restore(null, pending), BranchOrder.AcceptDebt, pending.Now.DebtRequest);
Reject<InvalidOperationException>(() => Submit(accepted, BranchOrder.AcceptDebt, pending.Now.DebtRequest));
Check(Advance(accepted, 30).Now.Receipts == 1, "Debt approval did not release shipment.");
Console.WriteLine($"Branches passed · {a.Now.Tick} days · first difference D{FirstDifference(a, child)} · {a.Now.Receipts} receipt");
