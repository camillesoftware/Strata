using System.Security.Cryptography;
using System.Text.Json;
using Strata.Contracts;
using Strata.Simulation;

static void Require(bool ok, string reason)
{
    if (!ok) throw new InvalidOperationException(reason);
}

static string Digest(Survey survey) =>
    Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(survey)));

// A 1 km stream with two qualifying banks. Surface channel length stays
// unchanged when an impassable column divides the walking graph.
static Survey Valley(bool ridge = false)
{
    var d = new Grid(12, 7);
    Array.Fill(d.Cost, 10);
    Array.Fill(d.Down, -2);
    Array.Fill(d.Height, 20);
    Array.Fill(d.Surface, 20);
    for (int x = 1; x <= 9; x++)
    {
        int i = 36 + x;
        d.Water[i] = 3;
        d.Down[i] = i + 1;
        d.Height[i] = d.Surface[i] = 10;
    }
    d.Water[46] = 1;
    d.Down[46] = -1;
    d.Height[46] = d.Surface[46] = d.Cost[46] = 0;
    d.Mineral[37] = 1;
    d.Stock[37] = 80;
    d.Down[30] = 42;
    d.Down[31] = 43;
    d.Height[31] = d.Surface[31] = 16;
    if (ridge)
        for (int y = 0; y < d.RowCount; y++) d.Cost[y * d.Columns + 4] = 0;
    return new("test", 1, 1, 1, "plain", new(0, 0), 12, 7, 1, 0, "test", new(), d, [], [], null);
}

var s = Valley();
string before = Digest(s);
var direct = PlainSearch.Find(s, new());
Require(direct.Total == 2 && direct.Matches[0] is
{ Cell: 30, Ore: 37, Bank: 42, Head: 37, RiverKm: 5, WalkMinutes: 54, Landing: false, Fit: 100, Outlet: "Sea at 46" },
    "Distance, legal diagonal walking time or deterministic ranking failed.");
var prefer = PlainSearch.Find(s, new(PreferLanding: true));
Require(prefer.Matches[0] is { Cell: 31, Landing: true, Fit: 90 } && prefer.Matches[1].Fit == 80,
    "Soft landing preference should re-rank both banks without excluding one.");
var near = PlainSearch.Find(s, new(TargetKm: 3, ToleranceKm: 0));
Require(near.Total == 0 && near.Alternative?.RiverKm == 5 && near.Explanation.Contains("distance"),
    "The nearest out-of-band option must be labelled separately.");
var pinned = PlainSearch.Find(s, new(FixedPlain: 32));
Require(pinned.Total == 0 && pinned.Alternative?.Cell == 31, "Missing nearest feasible bank.");
var limited = PlainSearch.Find(s, new(), Footprint.Rectangle(s, 4, 0, 8, 7));
Require(limited.Total == 0 && limited.Explanation.Contains("ore"), "Ore outside the mask leaked.");
Require(Digest(s) == before, "A search changed the source.");

var ridge = Valley(true);
string unchanged = Digest(ridge);
var hard = PlainSearch.Find(ridge, new());
Require(hard.Total == 0 && hard.Explanation.Contains("walking connection"), "Missing hard walking failure.");
var soft = PlainSearch.Find(ridge, new(RequireWalk: false));
Require(soft.Total == 2 && soft.Matches[0] is { WalkMinutes: null, Fit: 85 }, "Blocked walks need separate soft scores.");
Require(Digest(ridge) == unchanged, "A failed search changed terrain.");
// A second reach on the same side of the ridge offers a valid different
// site. It must not be reported as a successful match for the pinned cell.
var other = Valley(true);
for (int i = 65; i <= 70; i++)
{
    other.Data.Water[i] = 3;
    other.Data.Down[i] = i + 1;
    other.Data.Height[i] = other.Data.Surface[i] = 10;
}
other.Data.Water[71] = 1;
other.Data.Height[71] = other.Data.Surface[71] = other.Data.Cost[71] = 0;
other.Data.Down[71] = -1;
other.Data.Mineral[65] = 2;
other.Data.Stock[65] = 100;
other.Data.Down[58] = 70;
var fallback = PlainSearch.Find(other, new(FixedPlain: 30));
Require(fallback.Total == 0 && fallback.Explanation.Contains("walking connection") &&
    fallback.Alternative is { Cell: 58, Ore: 65, RiverKm: 5, WalkMinutes: > 0 },
    "Missing connected alternative beyond a blocked pinned site.");
var divide = Valley();
divide.Data.Down[40] = -2;
Require(PlainSearch.Find(divide, new()).Total == 0, "A break in the channel must reject a nearby bank.");
var depleted = Valley();
depleted.Data.Stock[37] = 0;
Require(PlainSearch.Find(depleted, new()).Total == 0, "A depleted source was replenished.");
var diagonal = Valley();
diagonal.Data.Down[37] = 26;
diagonal.Data.Water[26] = 3;
diagonal.Data.Height[26] = diagonal.Data.Surface[26] = 10;
diagonal.Data.Down[26] = 39;
double expected = 3 + 2 * Math.Sqrt(2);
var curved = PlainSearch.Find(diagonal, new(expected, 0));
Require(curved.Total == 1 && Math.Abs(curved.Matches[0].RiverKm - expected) < 1e-9, "A bend used straight-line distance.");

var rift = Territory.Generate(5062, 5);
var hash = Digest(rift);
var ranking = PlainSearch.Find(rift, new());
var withLanding = PlainSearch.Find(rift, new(PreferLanding: true));
Require(ranking.Total >= 10 && ranking.Matches.Length == 10 && withLanding.Total == ranking.Total,
    "Missing rift candidates.");
Require(withLanding.Matches.Any(m => m.Landing), "Landing toggle has no positive example.");
foreach (var m in ranking.Matches)
{
    Require(m.RiverKm is >= 4 and <= 6 && m.WalkMinutes is > 0 &&
        Crossing.Walk(rift, m.Cell, m.Ore).Minutes == m.WalkMinutes, "Invalid route evidence.");
    Require(rift.Data.Mineral[m.Ore] is >= 1 and <= 3 && rift.Data.Stock[m.Ore] > 0 &&
        rift.Data.Down[m.Cell] == m.Bank && rift.Data.Slope[m.Cell] <= 3, "Invalid bank or ore.");
}
Require(hash == Digest(rift), "Ranking changed the survey or created a site.");
Console.WriteLine($"Rift {rift.Id}: {ranking.Total} plains, first {ranking.Matches[0]}, preferred {withLanding.Matches[0]}");
Console.WriteLine("PLAIN_CHECKS_OK");
