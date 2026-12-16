using System.Text.Json;
using Strata.Simulation;
using static Strata.Simulation.Teaching;

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
static void Rejected(Action action)
{
    try { action(); }
    catch (ArgumentException) { return; }
    throw new InvalidOperationException("Accepted invalid input.");
}

var start = Begin(new("delta", 5062, 2, 1, 400, 2, 4, 4, "Rill"));
var jar = TryJar(start, new());
Check(jar is { Month: 1, Clay: 3, Fuel: 3, Trained: true, Magic: false } && jar.Maker == "Potter 1", "Living maker");
foreach (JarTrial denied in new JarTrial[] {
    new(JarRoute.Unreadable), new(JarRoute.Apprentice), new(JarRoute.Import), new(JarRoute.Imitation),
    new(Access: false), new(Kiln: false), new(Substitute: true), new(JarRoute.Translation, Language: false) })
{
    var rejected = TryJar(start, denied);
    Check(rejected.Month == 0 && rejected.Clay == 4 && rejected.Fuel == 4 && rejected.Sales.IsEmpty &&
        rejected.Ledger.Single().Detail.Contains("Nothing spent"), $"Preflight {denied}");
}
var failed = TryJar(start, new(JarRoute.Mistranslation));
Check(failed is { Month: 1, Clay: 3, Fuel: 3, Trained: false, Shards: 1 }, "Mistranslated recipe losses");
var recovered = TryJar(TryJar(failed, new(JarRoute.Mistranslation)), new(Substitute: true));
Check(recovered is { Shards: 0, Clay: 2, Fuel: 1 }, "Reclaimed material balance");
Check(TryJar(LosePotter(jar), new(JarRoute.Apprentice)).Maker == "Apprentice", "Apprentice retains knowledge");
foreach (var noTransfer in new[] { start, failed, TryJar(start, new(Secret: true)), TryJar(start, new(Language: false)),
    TryJar(start, new(Witness: false)), Study(start, new(StudyRoute.Certificate)) })
    Check(TryJar(LosePotter(noTransfer), new(JarRoute.Apprentice)).Month == noTransfer.Month, "Knowledge leaked");
foreach (var route in new[] { JarRoute.Translation, JarRoute.Discovery, JarRoute.Imitation })
{
    var results = Enumerable.Range(1, 32).Select(i => TryJar(route == JarRoute.Imitation ?
        TryJar(Begin(start.Input with { Seed = (uint)i }), new(Witness: false)) :
        Begin(start.Input with { Seed = (uint)i, Potters = 0 }), new(route))).ToList();
    Check(results.Any(s => s.Trained) && results.Any(s => !s.Trained) &&
        results.All(s => s.Ledger[^1].Detail.Contains(route.ToString())), $"Distinct evidence {route}");
}
var imported = TryJar(LosePotter(start), new(JarRoute.Import, Origin: "Cliff"));
Check(imported.Maker.Contains("Cliff") && imported.Clay == 4 && !imported.Trained, "Import origin");
var lost = Store(Store(jar, "Sage", "Vault"), "", "", true);
var trail = Store(lost, "Pretender", "Court").Sales.Single().Trail;
Check(trail.Length == 3 && trail[^1] is { Owner: "Rill", Custodian: "Sage", Place: "Vault" }, "Custody gap");

var book = start.Pupil;
var work = new SkillMonth(StudyRoute.Workshop);
Check(Practice(book with { Score = 39 }, work).Book.Score == 40, "39");
Check(Practice(book with { Score = 40 }, work).Change == 0 &&
    Practice(book with { Score = 40 }, work with { Feedback = true }).Change == .5m, "40");
var expert = book with { Score = 70 };
Check(Practice(expert, work).Book.HardMonths == 0, "Routine work");
for (int m = 1; m <= 4; m++)
{
    expert = Practice(expert, work with { Harder = true }).Book;
    Check(expert.Score == (m < 4 ? 70 : 71), "Hard months");
}
var master = book with { Score = 90, Months = 120, Lessons = 36, Result = true };
Check(master.Master && (master with { Home = "Cliff", Lessons = 0, Experiments = 36 }).Master &&
    !(master with { Result = false }).Master && !(master with { Lessons = 35 }).Master &&
    !(master with { Months = 119 }).Master && !(master with { Score = 89 }).Master, "Eligibility or migration");
var proof = work with { Achievement = Achievement.Teaching, Evidence = "lesson 1" };
Check(Practice(master, work).Change == 0 && Practice(master, proof).Change == 1 &&
    Practice(Practice(master, proof).Book, proof).Change == 0, "Documented achievement");
Check(Practice(master, new(StudyRoute.Certificate)).Book == master &&
    Practice(book, work with { Aptitude = .75m, Quality = .5m }).Change == .375m &&
    Practice(book, work with { Aptitude = 1.25m }).Change == 1.25m &&
    Practice(master, new(StudyRoute.Idle, Decay: 100)).Book.Score == 0, "Aptitude, quality, credential, decay");
var sponsor = new Patron("Rill", 500);
var lesson = new SkillMonth(StudyRoute.Instruction, Harder: true);
var supported = Charter(start, sponsor);
foreach (var absent in new[] { sponsor with { Shipment = false }, sponsor with { Funds = 1 },
    sponsor with { Authority = false }, sponsor with { Site = false }, sponsor with { Language = false },
    sponsor with { Rights = false }, sponsor with { Group = Succession.Disputed }, sponsor with { Group = Succession.Split } })
{
    var missed = Study(Charter(start, absent), lesson);
    Check(missed.Missed == 1 && missed.Pupil == book && missed.Food == 400 && missed.Sponsor == absent, "Unsupported lesson");
}
Check(Study(LosePotter(supported), lesson).Missed == 1 &&
    Study(supported with { Food = 0 }, lesson).Missed == 1 &&
    Study(Charter(start, sponsor with { Group = Succession.Merged }), lesson).Trained, "Staff, food, merger");
for (int m = 0; m < 180; m++) supported = Study(supported, lesson);
Check(supported.Masters == 0 && supported.Sponsor.Funds == 140 && supported.Food == 220 &&
    TryJar(supported, new(JarRoute.Apprentice)).Masters == 1, "Earned mastery");

var rule = new SupplyRule(SupplyMode.Variable, Creatures: 4, Replenishment: 3, Extraction: 2);
var scenario = Configure(start.Resources, rule);
Rejected(() => Configure(scenario, rule with { Habitat = -1 }));
var constant = Configure(scenario, rule with { Mode = SupplyMode.Constant });
Check(Advance(constant) is { Output: 100, Drawn: 2 } &&
    Advance(Configure(constant, constant.Rule with { Access = false })) is { Output: 100, Drawn: 0 }, "Access");
var decline = scenario;
for (int y = 1; y <= 251; y++)
{
    decline = Advance(decline);
    if (y == 125) Check(decline.Output == 52 && decline.Creatures == 4, "Linear midpoint");
}
Check(decline.Output == 4 && Advance(Configure(scenario, rule with { Decline = false, Habitat = 1 }))
    is { Output: 100, Creatures: 1, Stock: 101 }, "Floor, habitat and stock");
var source = new Change(1, Intervention.Source, "delta", 1, 3, 2, 2, "Spring");
Rejected(() => Plan(scenario, source with { Origin = "" }));
Rejected(() => Cancel(scenario, 1));
Check(Advance(Plan(start.Resources, source)).Output == 0 && Advance(Cancel(Plan(scenario, source), 1)).Sources == 0 &&
    Advance(Advance(Advance(Plan(scenario, source)))).Sources == 4, "Off, cancellation and recurrence");
var plant = source with { Kind = Intervention.Plant, Visibility = Audience.Witness };
var trip = Plan(scenario with { Journey = new(true, 2, true) }, plant);
Check(Eligible(trip, plant) == 1, "Preview");
foreach (Trip failedTrip in new Trip[] { new(false, 2, true), new(true, 0, true), new(true, 2, false) })
    Check(Advance(trip with { Journey = failedTrip }).Plants == 0, "Trip revalidation");
var delivered = Advance(trip);
Check(delivered.Plants == 2 && delivered.Journey.Cargo == 0 && !delivered.Reports(false, false).Any() &&
    delivered.Reports(false, true).Count() == 1 && Advance(Advance(delivered)).Plants == 2, "Delivery or evidence");
var shock = source with { Kind = Intervention.PopulationLoss, Scope = PopulationScope.Workers };
Check(Advance(Plan(scenario, shock)).Workers == 0, "Scoped shock");
var original = jar with { Resources = trip };
var restored = JsonSerializer.Deserialize<CraftState>(JsonSerializer.Serialize(original))!;
Check(JsonSerializer.Serialize(Advance(restored.Resources)) == JsonSerializer.Serialize(delivered) &&
    original.Resources.Plants == 0 && original.Sales[0].Trail.Length == 1, "Checkpoint and sibling isolation");

static Count[] Sweep(int firstSeed, int[] sizes, Intake policy)
{
    var rows = (from seed in Enumerable.Range(firstSeed, 10) from ore in new[] { 45, 90 }
        from agriculture in new[] { 35, 80 } from residents in sizes
        from row in Census(seed, residents, ore, agriculture, policy) select row).ToArray();
    Check(rows.Length == sizes.Length * 1200 && rows.All(c => c.Masters <= c.Residents &&
        c.PortionsUsed <= c.Surplus && c.ProjectMonths <= c.Residents * c.Ore / 3000 * 12 &&
        c.StudentMonths - c.ProjectMonths <= c.Places * 12 && c.Admissions >= 0 &&
        (c.Year >= 10 || c.Masters == 0)), "Census coverage, time or food budget");
    Console.WriteLine($"{policy} · seeds {firstSeed}–{firstSeed + 9}");
    foreach (var band in Enum.GetValues<Band>()) Console.WriteLine(Report(rows, band));
    foreach (var cohort in rows.GroupBy(c => (c.Ore, c.Agriculture)))
        Console.WriteLine($"{cohort.Key} · places {cohort.Sum(c => c.Places)}, food {cohort.Sum(c => c.Surplus)}, " +
            $"student months {cohort.Sum(c => c.StudentMonths)}, independent {cohort.Sum(c => c.ProjectMonths)}, " +
            $"admissions {cohort.Sum(c => c.Admissions)}, method {cohort.Count(c => c.Method)}/{cohort.Count()}");
    return rows;
}
int[] sizes = [42, 850, 2400];
var baseline = Sweep(1, sizes, Intake.SingleCohort);
Check(baseline.Where(r => r.Residents == 2400).Sum(c => c.Masters) == 20261, "Original city replay");
var sample = Sweep(1, sizes, Intake.Annual);
Check(sample.Select(c => c.Surplus).SequenceEqual(baseline.Select(c => c.Surplus)), "Weather changed");
Check(sample.Any(c => c.ProjectMonths > 0) && sample.Any(c => c.Admissions > 0 && c.Year > 1) &&
    sample.Any(c => c.Masters > c.Places), "No advanced work, later intake or independent graduates");
Check(Report([], Band.City).Contains("insufficient") &&
    Census(1, 2400, 0, 90).All(c => c.StudentMonths == 0 && c.Masters == 0) &&
    Census(1, 2400, 90, 0).All(c => c.StudentMonths == 0 && c.Masters == 0) &&
    Census(1, 2400, 90, 80).SequenceEqual(Census(1, 2400, 90, 80)), "Empty or repeated census");
var holdout = Sweep(101, [42, 120, 200, 240, 275, 299, 300, 850, 1999, 2000, 2400, 5000], Intake.Annual);
foreach (var size in holdout.GroupBy(c => c.Residents))
    Console.WriteLine($"Residents {size.Key} · master-years {size.Sum(c => c.Masters)}/{size.Sum(c => c.Residents)}");
foreach (var dataset in new[] { sample, holdout })
{
    var villages = dataset.Where(c => c.Residents < 300).ToArray();
    var cities = dataset.Where(c => c.Residents >= 2000).ToArray();
    decimal cityShare = 100m * cities.Sum(c => c.Masters) / cities.Sum(c => c.Residents);
    Check(villages.Sum(c => c.Masters) * 300 < villages.Sum(c => c.Residents) &&
        cityShare is >= 0.8m and <= 1.2m, "Outside the 30-year pooled mastery targets");
}
Check(holdout.Any(c => c.Residents < 300 && c.Masters > 0), "No village trained a master");
var unattended = Census(88, 200, 90, 80).ToArray();
Check(unattended[0] is { Method: true, Places: 1, StudentMonths: 12 } &&
    unattended.Skip(1).All(c => c is { Method: false, Places: 0, StudentMonths: 0, Masters: 0 }),
    "The only teacher died before the pupil could demonstrate the method");
Check(Census(1, 200, 90, 0).First() is { Method: true, StudentMonths: 0, Masters: 0 },
    "One lean year cannot erase a living instructor");
Rejected(() => Census(1, 200, 90, 80, (Intake)99).ToArray());
Console.WriteLine("Teaching checks passed.");
