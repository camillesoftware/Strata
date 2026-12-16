using System.Security.Cryptography;
using System.Text.Json;
using Strata.Contracts;
using Strata.Simulation;

static void Check(bool ok, string reason)
{
    if (!ok) throw new InvalidOperationException(reason);
}

static void Reject(Action invalid)
{
    try { invalid(); }
    catch (ArgumentException) { return; }
    throw new InvalidOperationException("Invalid route input accepted.");
}

static byte[] Hash(Survey s) => SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(s));

var survey = Territory.Generate(5062, 5);
var originalHash = Hash(survey);
var route = BoatRoute.Example(survey);
Check(route.SurveyId == survey.Id &&
    route.Reaches.SequenceEqual([new BoatReach(70, 471), new(471, 472), new(472, 473)]), "Downstream route changed.");
var boat = new BoatInputs(.50m, .20m, 1.20m, true, true);
int[] winter = [1, 2, 3];
int[] year = Enumerable.Range(1, 12).ToArray();
var trial = route.Assess(boat, winter);
Check(route.Get(1, 1).DepthM == .70m && trial.Checked == 9 && trial.CanTravel, "Exact depth must pass.");
var annual = route.Assess(boat, year);
Check(annual.Checked == 36 && annual.FirstBlock is { Month: 4, Reach: 2, Problem: BoatProblem.Depth } &&
    annual.FirstBlock.Reading.DepthM == .69m && !annual.CanTravel, "April shoal was overlooked.");
Check(route.Assess(boat with { ClearanceM = .19m }, year).CanTravel, "Revised clearance ignored.");

foreach (var inputs in new[] { boat with { HasVessel = false }, boat with { HasCrew = false },
                               boat with { HasVessel = false, HasCrew = false } })
{
    var result = route.Assess(inputs, winter);
    Check(result.Physical == BoatPassage.Suitable && !result.CanTravel, "Supplies changed physical suitability.");
}

route.Set(3, 3, new(2, 1.21m, false));
Check(route.Assess(boat, winter).FirstBlock is { Reach: 3, Month: 3, Problem: BoatProblem.Current }, "Current ignored.");
route.Set(3, 3, new(2, 1.20m, true));
Check(route.Assess(boat, winter).FirstBlock?.Problem == BoatProblem.Obstruction, "Obstruction ignored.");
route.Set(3, 3, new(2, 1.20m, false));
Check(route.Assess(boat, winter).CanTravel, "Exact speed limit must pass.");
foreach (var reading in new BoatReading[] { new(null, 1, false), new(1, null, false), new(1, 1, null) })
{
    route.Set(3, 3, reading);
    var incomplete = route.Assess(boat, winter);
    Check(incomplete.Physical == BoatPassage.Uncertain && !incomplete.CanTravel &&
        incomplete.FirstGap is { Month: 3, Reach: 3 }, "Missing evidence became clearance.");
    var blocked = route.Assess(boat, year);
    Check(blocked.FirstBlock?.Month == 4 && blocked.FirstGap?.Month == 3, "Gap concealed an independent block.");
}

var custom = BoatRoute.Trace(survey, 70, 2);
Check(custom.Assess(boat, [12, 1]).Physical == BoatPassage.Uncertain, "Annual runoff invented a reading.");
custom.Set(2, 12, new(1, 1, true));
custom.Set(1, 1, new(.68m, 1, false));
Check(custom.Assess(boat, [12, 1]).FirstBlock is { Reach: 2, Month: 12 }, "Month order changed.");
custom.Set(1, 12, new(.68m, 1, false));
Check(custom.Assess(boat, [12, 1]).FirstBlock is { Reach: 1, Month: 12 }, "Reach order changed.");
custom.Clear();
Check(custom.Get(1, 12) == default, "Reading survived reset.");

Reject(() => route.Assess(boat, []));
Reject(() => route.Assess(boat, [1, 1]));
Reject(() => route.Assess(boat, [13]));
Reject(() => route.Assess(boat with { DraftM = 0 }, winter));
Reject(() => route.Assess(boat with { MaxCurrentMps = -1 }, winter));
Reject(() => route.Set(1, 1, new(-1, 1, false)));
Reject(() => route.Set(1, 1, new(1, -1, false)));
Reject(() => route.Get(0, 1));
Reject(() => route.Get(1, 13));
Reject(() => BoatRoute.Trace(survey, -1, 1));
Reject(() => BoatRoute.Trace(survey, 70, 0));
Reject(() => BoatRoute.Example(Territory.Generate(5062, 0)));
int exit = Enumerable.Range(0, survey.Data.Length).First(i =>
    survey.Data.Down[i] == -2 && survey.Data.Water[i] is 3 or 4);
try
{
    _ = BoatRoute.Trace(survey, exit, 1);
    throw new InvalidOperationException("Off-survey channel was treated as a known reach.");
}
catch (ArgumentException error) when (error.Message.Contains("continuation is unknown")) { }
Check(Hash(survey).AsSpan().SequenceEqual(originalHash), "Observations changed the source survey.");
Console.WriteLine("PASS: seasonal depth, current, obstacles, missing readings, supplies, route order and survey integrity.");
