using System.Collections.Immutable;

namespace Strata.Simulation;

public enum ArchiveRole { Author, Witness, Resident }
public sealed record DatedClaim(string Id, int Tick, string Origin, string Actor, string Place,
    string Detail, string Cause, string Condition);
public sealed record DateView(int Tick, string MapBasis, string CensusBasis, string Selection,
    string Occupant, string Entrance, string Store, ImmutableArray<DatedClaim> Claims)
{
    public string Find(string term) => string.Join("\n", Claims.Where(c =>
        c.Detail.Contains(term, StringComparison.OrdinalIgnoreCase) ||
        c.Actor.Contains(term, StringComparison.OrdinalIgnoreCase)).Select(c => $"{c.Actor} · {c.Detail}"));
}
public sealed record HistoryMetric(string Branch, int Tick, string Name, string Unit, string Population, int Value);
public sealed record MetricPair(HistoryMetric A, HistoryMetric B)
{
    public long? Difference => A.Tick == B.Tick && A.Unit == B.Unit && A.Population == B.Population && A.Name == B.Name
        ? (long)B.Value - A.Value : null;
}

public static partial class Branches
{
    public static string PreviewDate(HistoryRun run, int tick)
    {
        if ((uint)tick >= run.Days.Length) throw new ArgumentException("Select a recorded day.");
        return $"Live map D{run.Now.Tick} · selected D{tick} · " +
            (tick % 7 == 0 ? $"weekly census D{tick}" : "no census that day");
    }

    public static DateView Inspect(HistoryRun run, int tick, ArchiveRole role, string selection = "Sanctuary",
        bool readsRegister = true, bool trustsCourier = true)
    {
        if (!Enum.IsDefined(role) || run.Reference && role != ArchiveRole.Author)
            throw new InvalidOperationException("Reference history requires author access.");
        _ = PreviewDate(run, tick);
        var day = run.Days[tick];
        var lease = run.Present.State.Lease;
        bool author = role == ArchiveRole.Author;
        bool witness = role == ArchiveRole.Witness;
        bool collapsed = day.Collapse != null;
        bool ledger = day.Destroyed == null && (author || readsRegister && (witness || day.Granted));
        bool census = tick % 7 == 0;
        string occupant = collapsed ? "Vacant after collapse" :
            census && ledger ? lease.Tenant : "Unknown";
        string entrance = day.Collapse is int lost ? (author || witness ?
            $"Hall → store blocked by wall failure D{lost}" : "Hall → store blocked · date unknown") :
            day.Granted ? "Hall → store open by permit" : "Hall → store requires permit";
        var facts = ImmutableArray.CreateBuilder<DatedClaim>();
        if (ledger)
        {
            facts.Add(new("register", 0, "lease-1", "Clerk", lease.Room,
                $"{lease.Tenant} · {lease.Obligation}", "tenancy", "signed"));
            if (lease.Disputed)
                facts.Add(new("counterclaim", 0, "petition-1", lease.Claimant, lease.Room,
                    "Disputes the lease", "register", "testimony"));
        }
        else facts.Add(new("gap", tick, "inspection", "Observer", "Hall",
            "Lease holder unknown", "unknown", day.Destroyed == null ? "unread" : "register lost"));
        if (author || witness)
        {
            facts.Add(new("fragment", 0, "shelf-1", "Unknown", "Hall", "Store contents …", "unknown", "damaged"));
            if (day.WaterRelease > 0)
            {
                int release = run.Orders.Last(o => o.Tick <= tick && o.Kind == BranchOrder.ReleaseWater).Tick;
                facts.Add(new("water", release, "spillway", "Warden", "Stream", $"{day.WaterRelease} mm released", "gate", "observed"));
            }
            if (day.Collapse is int ruin)
                facts.Add(new("wall", ruin, "inspection", "Warden", "Hall", "Door blocked", "water", "observed"));
        }
        if (trustsCourier || author)
        {
            facts.Add(new("report", tick, "courier-1", "Courier", "Quay", "Store said to be empty", "unknown", "hearsay"));
            facts.Add(new("copy", tick, "courier-1", "Scribe", "Quay", "Store said to be empty", "report", "copy"));
        }
        if (day.Receipts > 0)
        {
            int arrival = run.Days.First(d => d.Receipts > 0).Tick;
            facts.Add(new("receipt", arrival, "grain-01", day.Place, "Landing", "Grain received", "dispatch", "signed"));
        }
        if (author) facts.Add(new("dispatch", 0, "grain-01", "Mill", "Mill", "Grain contract", "market", "contract"));
        string store = collapsed ? "Ruined store · contents unknown" :
            author || day.Granted ? "Grain store behind hall" : "Closed store · contents unknown";
        return new(tick, $"Map D{tick}", census ? $"Census D{tick}" : "Census gap", selection, occupant,
            entrance, store, facts.ToImmutable());
    }

    public static DateView Live(HistoryRun run, DateView previous, ArchiveRole role) =>
        Inspect(run, run.Now.Tick, role, previous.Selection);

    public static IEnumerable<MetricPair> Compare(HistoryRun a, HistoryRun b)
    {
        int tick = Math.Min(a.Now.Tick, b.Now.Tick);
        HistoryMetric Measure(HistoryRun run, string name, string unit, Func<DayFrame, int> read) =>
            new(run.Identity, tick, name, unit, $"{run.Present.Manifest.Land}/{run.Present.Source.Residents}", read(run.Days[tick]));
        MetricPair Pair(string name, string unit, Func<DayFrame, int> read) =>
            new(Measure(a, name, unit, read), Measure(b, name, unit, read));
        yield return Pair("Ridge grain", "portions", d => d.RidgeGrain);
        yield return Pair("Quay grain", "portions", d => d.QuayGrain);
        yield return Pair("Carrier costs", "coin", d => d.Paid);
        yield return Pair("Spillway release", "mm", d => d.WaterRelease);
        yield return Pair("Receipts", "entries", d => d.Receipts);
    }
}
