using Strata.Contracts;
using Strata.Simulation;

int count = 0;
void Assert(bool condition, string reason)
{
    if (!condition) throw new InvalidOperationException(reason);
    count++;
}

var input = new CommunityInput("rift", 5062, 100, 3300, 2, 500, 42, "founding trial");
var market = Settlements.Begin(input);
Assert(market.Surplus > 0 && market.Workers > 0 && market.Clay > 0 && market.Fuel > 0 &&
    !string.IsNullOrEmpty(market.Keeper), "Market handoff");
var r = new RationPlan().Validate();
Assert(r.Required == 2820 && r.Spare == 180 && r.ExtraAdults == 6, "Worked rations");
Assert((r with { Specialists = 2 }).Unfilled == r.Unfilled + 30 &&
    (r with { Specialists = 2 }).Required == r.Required, "Independent work");
Assert((r with { Young = 1 }).Required == 2833.5m && r.CompareLegacy(4) == 120, "Young and legacy");
Assert((r with { Wages = 50, Pool = false }).Spare == 130 &&
    (r with { Wages = 50, Pool = true }).Spare == 180, "Wages");
foreach (var ground in Enum.GetValues<Ground>())
{
    var plot = new Plot(ground, "Mill");
    for (int i = 1; i <= 4; i++)
    {
        var result = Settlements.Grow(plot, 60, 2, 1, true, true);
        Assert((result.Grain > 0) == (ground != Ground.Rock && i < 4), "Rotation");
        Assert((result.Fruit > 0) == (ground != Ground.Rock && i == 4), "Orchard");
        plot = result.Next;
    }
    Assert(plot.Fertility == 100 && Settlements.Grow(plot, 60, 2, 1, true, false).Portions == 0, "Recovery");
}

var automatic = Shipment.Start();
Assert(!automatic.SetReserve(10) && !automatic.Strand() && !automatic.Redirect(), "Illegal dispatch orders");
Assert(automatic.Advance(360) && automatic.Delivered && automatic.Pending == null, "Unattended");
var restored = Shipment.Start();
restored.Advance(2);
Assert(restored.InTransit && !restored.SetDiversion(10), "Moving lot");
restored = Shipment.Open(restored.Save());
restored.Advance(358);
Assert(restored.Save() == automatic.Save() && restored.Report == automatic.Report &&
    restored.Journal.SequenceEqual(automatic.Journal), "Reload differs from uninterrupted");
try { Shipment.Open(restored.Save() + "A"); throw new Exception("Corrupt import"); }
catch (InvalidDataException) { }
var policy = Shipment.Start();
Assert(policy.Commit(policy.Preview(FreightScope.Household, FreightMode.Policy)) &&
    policy.SetReserve(30) && policy.Advance(1) && policy.Usable == 0 && policy.PaymentCount == 0, "Reserve");
var water = Shipment.Start(18);
water.Advance(1);
Assert(water.Harvest > automatic.Harvest && water.DownstreamWater < automatic.DownstreamWater &&
    water.Offers().Count == 5 && water.InTransit, "Water impact");
water.Advance(50);
Assert(water.ArrivalDay > automatic.ArrivalDay, "Delay");
foreach (var e in Enum.GetValues<ApprovalExpiry>())
{
    var s = Shipment.Start(0, TradeTerms.Credit);
    Assert(s.Handover(FreightMode.Assisted) && s.SetFallback(e) && s.Advance(1), "Assisted");
    var old = s.Pending!.Id;
    Assert(s.SetDiversion(4) && !s.Approve(old), "Quote refresh");
    s = Shipment.Open(s.Save());
    int id = s.Pending!.Id;
    s.Advance(2);
    if (e == ApprovalExpiry.Wait)
    {
        var before = s.Save();
        Assert(!s.Advance(1) && s.Save() == before && s.Approve(id), "Wait costs");
    }
    Assert(!s.Approve(id), "Duplicate approval");
    s.Advance(60);
    Assert(s.Closed && s.Delivered == (e != ApprovalExpiry.Decline), "Expiry disposition");
}
foreach (var scope in Enum.GetValues<FreightScope>())
foreach (var a in Enum.GetValues<FreightMode>())
foreach (var b in Enum.GetValues<FreightMode>().Where(b => b != a))
{
    var s = Shipment.Start();
    Assert(s.Commit(s.Preview(scope, a)), "Initial owner");
    var preview = s.Preview(scope, b, selection: "A, B", speed: 4);
    var before = s.Save();
    s.CancelPreview(preview);
    Assert(s.Save() == before && s.Mode == a && !s.Commit(preview), "Preview cancellation");
    Assert(s.Commit(s.Preview(scope, b, selection: "A, B", speed: 4)) &&
        s.Mode == b && !s.Commit(preview), "Directed transfer");
    Assert(s.SetStop(true) && !s.Resume() && s.SetStop(false) && s.Resume() &&
        s.Selection == "A, B" && s.Speed == 4, "Restore view");
}
var mixed = Shipment.Start();
mixed.Commit(mixed.Preview(FreightScope.Household, FreightMode.Policy));
mixed.Commit(mixed.Preview(FreightScope.Region, FreightMode.Direct));
Assert(mixed.Mode == FreightMode.Policy && mixed.Effective(FreightScope.Institution) == FreightMode.Direct &&
    !mixed.Commit(mixed.Preview(FreightScope.Task, FreightMode.Direct, authorized: false)), "Exception");
Assert(mixed.Commit(mixed.Preview(FreightScope.Region, FreightMode.Automatic, true)) &&
    mixed.Mode == FreightMode.Automatic, "Expand selection");
foreach (var terms in Enum.GetValues<TradeTerms>())
{
    var s = Shipment.Start(18, terms);
    Assert(s.Handover(FreightMode.Direct) && s.ChooseRoute(FreightRoute.Wait) && s.Advance(30), "Force delay");
    Assert(s.Cargo == 80 && s.Stock("Quay", "grain") + s.Stock("Ridge", "grain") == 0, "Monthly custody");
    var failed = Shipment.Open(s.Save());
    int paid = failed.PaidCosts;
    var cancel = failed.Preview(FreightScope.Task, FreightMode.Automatic, cancelWork: true);
    Assert(failed.Commit(cancel) && !failed.Commit(cancel) && failed.PaidCosts == paid + 3 &&
        failed.Stranded && !failed.Redirect(), "Cancel once");
    Assert(failed.FailDelivery() && !failed.FailDelivery() &&
        (failed.CreditorLoss > 0) == (terms == TradeTerms.Credit) && failed.Cargo == 0, "Loss");
    Assert(!s.Redirect(s.Revision - 1) && s.Redirect(), "Redirect");
    s = Shipment.Open(s.Save());
    Assert(s.Handover(FreightMode.Automatic) && s.Advance(330) &&
        s.Stock("Ridge", "grain") == 0 && s.Stock("Quay", "grain") == 80 &&
        s.Receipts == 1 && s.PaymentCount == 1 && !s.Redirect(), "One disposition");
    var balances = s.Balances().ToArray();
    Assert(balances.All(b => b.Balanced) && balances.Select(b => b.Month).Distinct().Count() == 12,
        "Monthly balances");
    Assert(balances.Where(b => b.Account == "Mill" && b.Good == "grain").All(b => b.Production == s.Harvest),
        "Exactly one harvest per month");
    Assert(s.Journal.Where(x => x.Good == "coin").All(x => x.From != x.To && x.Units > 0), "Payments");
}

foreach (var form in Enum.GetValues<VillageForm>())
{
    var m = market.WithForm(form);
    var shop = m.Shop;
    for (int i = 0; i < 3; i++) Assert(shop.Try(ShopOrder.Carry), "Loaded route");
    Assert(shop.LaneCells > 0 && shop.Try(ShopOrder.Block) && !shop.Try(ShopOrder.Fire), "No entry");
    var door = shop.Workshop;
    Assert(shop.Try(ShopOrder.Repair) && shop.Try(ShopOrder.Extend) && door != shop.Workshop &&
        shop.Try(ShopOrder.Fire) && shop.Try(ShopOrder.BreakKiln) && !shop.Try(ShopOrder.Fire), "Construction");
    Assert(shop.Try(ShopOrder.Close) && !shop.Try(ShopOrder.Fire) && shop.Timber == 10, "Salvage");
    m.Freight.Advance(2);
    var copy = Settlements.Open(m.Save());
    Assert(copy.Save() == m.Save() && copy.Shop.Closed && copy.Freight.InTransit, "Market reload");
}
foreach (bool hunt in new[] { true, false })
foreach (bool clear in new[] { true, false })
{
    int previous = 60;
    foreach (var year in HabitatTrial.Run(5062, hunt, clear).Years)
    {
        Assert(year.Population == previous + year.Births + year.Movement - year.Deaths, "Habitat flow");
        previous = year.Population;
    }
}
var stream = new StreamTrial(5062);
var counterpart = new StreamTrial(5063);
string marketBefore = market.Save();
void RefuseAnswer(int reach, string reason, int point)
{
    int before = stream.Answers.Count;
    try
    {
        stream.Record(reach, false, reason, point);
        Assert(false, "Incomplete observation accepted.");
    }
    catch (ArgumentException) { Assert(stream.Answers.Count == before, "Rejected prediction modified journal."); }
}
for (int i = 0; i < 3; i++)
{
    for (int n = 1; n <= 3; n++)
    {
        var a = stream.Sketch(i);
        var b = counterpart.Sketch(i);
        Assert(a.Points.Length == n && a.Points.SequenceEqual(b.Points) && a.MapLabel == b.MapLabel &&
            a.FollowsWater == b.FollowsWater && a.Route == stream.Inspect(i), "Answer leaked into training map.");
        Assert(!a.MapLabel.Contains("Old field") && !a.MapLabel.Contains("Y3") &&
            !a.MapLabel.Contains("occupants") && !a.MapLabel.Contains("unoccupied"), "Concealed history exposed.");
        if (n == 3) break;
        RefuseAnswer(i, "Only saw the first observations", 0);
        stream.Follow(i);
        counterpart.Follow(i);
    }
    RefuseAnswer(i, " ", 0);
    RefuseAnswer(i, new string('x', 401), 0);
    RefuseAnswer(i, "Invalid citation", 3);
    RefuseAnswer(i, "Invalid citation", -1);
    Assert(!stream.Inspect(i).Contains("Y8"), "Spoiler");
    string reason = i == 2 ? "The ridges might be natural folds." : "A terrace could support a household.";
    var answer = stream.Record(i, i == 1, reason, 2);
    Assert(answer.Prediction != answer.Actual, "Preserve incorrect answers");
    Assert(answer.Citation == stream.Sketch(i).Citation(2) && answer.Evidence == reason &&
        answer.ToString().Contains("Missed") && answer.ToString().Contains(reason), "Lost cited evidence");
    var other = counterpart.Record(i, false, reason);
    Assert((other.Actual == answer.Actual) == (i == 2), "Matched maps should cover opposite reach histories.");
    Assert(answer.History.Contains(i switch { 0 => "Y8 six occupants, fish and garden", 1 => "Y8 unoccupied", _ => "fallow by Y8" }),
        "Missing dated field or habitation outcome.");
}
var retry = stream.Record(2, true, "The striping matches tillage.", 1);
Assert(stream.Answers.Count == 4 && !stream.Answers[2].Prediction && retry.Prediction &&
    stream.Answers[2].Citation != retry.Citation, "Earlier field error was overwritten.");
Assert(marketBefore == market.Save(), "Inspection changed market.");
Console.WriteLine($"Settlement trials · {count} assertions · seed 5062 · 60 handovers · 12 monthly closes passed.");
