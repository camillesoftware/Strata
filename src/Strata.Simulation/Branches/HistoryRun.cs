using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Strata.Contracts;

namespace Strata.Simulation;

public enum BranchOrder { Handover, AcceptDebt, Redirect, AskEntry, GrantEntry, DestroyRegister, ReleaseWater, Resume }
public sealed record RecordedOrder(int Tick, BranchOrder Kind, int Value);
public sealed record DayFrame(int Tick, string Freight, int RidgeGrain, int QuayGrain, int Paid,
    int Receipts, string Place, FreightMode Mode, int DebtRequest, int EntryRequest,
    int LastEntry, bool Granted, int WaterRelease, int? Collapse, int? Destroyed);
public sealed record HistoryRun(PresentPackage Present, string Label, string Identity, bool Challenge,
    bool Reference, string Parent, string Sibling, ImmutableArray<RecordedOrder> Orders, ImmutableArray<DayFrame> Days)
{
    [JsonIgnore] public DayFrame Now => Days[^1];
}

public sealed record EditReview(int FirstTick, int? Checkpoint, string Explanation);

public static partial class Branches
{
    public static HistoryRun Start(PresentPackage package, string label, bool challenge = false) =>
        Initialize(package, label, challenge, false, "", "");

    private static HistoryRun Initialize(PresentPackage package, string label, bool challenge,
        bool reference, string parent, string sibling)
    {
        Verify(package);
        if (string.IsNullOrWhiteSpace(label) || label.Length > 72)
            throw new ArgumentException("Choose a branch name of 1–72 characters.");
        var freight = Market(package.Source).Freight;
        var first = new DayFrame(0, "", 0, 0, 0, 0, "", freight.Mode, 0, 0, 0, false, 0, null, null);
        string id = Hash(new { package.Manifest.Digest, label, challenge, reference, parent, sibling });
        return new(package, label, id, challenge, reference, parent, sibling, [], [Capture(first, freight)]);
    }

    public static HistoryRun Forecast(PresentPackage package, int ticks) =>
        Advance(Initialize(package, "Reference", false, true, "", ""), ticks);

    private static DayFrame Capture(DayFrame day, Shipment freight) => day with
    {
        Freight = freight.Save(),
        RidgeGrain = freight.Stock("Ridge", "grain"),
        QuayGrain = freight.Stock("Quay", "grain"),
        Paid = freight.PaidCosts,
        Receipts = freight.Receipts,
        Place = freight.InTransit ? $"{freight.Carrier} en route to {freight.Destination}" : freight.Custodian,
        Mode = freight.Mode,
        DebtRequest = freight.Pending?.Id ?? 0
    };

    public static HistoryRun Advance(HistoryRun run, int ticks = 1)
    {
        if (ticks < 0 || ticks > 360 - run.Present.Manifest.MarketDay - run.Now.Tick)
            throw new ArgumentException("The market trial ends on day 360. Choose an earlier date.");
        var days = run.Days.ToBuilder();
        var freight = Shipment.Open(run.Now.Freight);
        for (int i = 0; i < ticks; i++)
        {
            if (!freight.Advance(1)) throw new InvalidOperationException(freight.Error);
            var previous = days[^1];
            days.Add(Capture(previous with { Tick = previous.Tick + 1 }, freight));
            if (freight.Pending?.Held == true) break;
        }
        return run with { Days = days.ToImmutable() };
    }

    public static HistoryRun Submit(HistoryRun run, BranchOrder kind, int value = 0)
    {
        if (run.Reference) throw new InvalidOperationException("The reference is read-only.");
        if (run.Orders.Length >= 512) throw new InvalidOperationException("This experiment has 512 orders.");
        var day = run.Now;
        var freight = Shipment.Open(day.Freight);
        bool accepted;
        switch (kind)
        {
            case BranchOrder.Handover:
                accepted = freight.Handover((FreightMode)value);
                break;
            case BranchOrder.AcceptDebt:
                accepted = freight.Approve(value);
                break;
            case BranchOrder.Redirect:
                accepted = freight.Redirect();
                break;
            case BranchOrder.Resume:
                accepted = freight.Resume();
                break;
            case BranchOrder.AskEntry:
                accepted = day.EntryRequest == 0 && !day.Granted && day.Collapse == null;
                day = day with { EntryRequest = day.LastEntry + 1 };
                break;
            case BranchOrder.GrantEntry:
                accepted = value > 0 && value == day.EntryRequest && day.Collapse == null;
                day = day with { LastEntry = value, EntryRequest = 0, Granted = true };
                break;
            case BranchOrder.DestroyRegister:
                accepted = day.Destroyed == null;
                day = day with { Destroyed = day.Tick };
                break;
            case BranchOrder.ReleaseWater:
                accepted = value is >= 0 and <= 100 && day.Collapse == null;
                // Local spillway fixture. At 60 mm the sanctuary wall fails,
                // destroying the register and closing the only store door.
                day = day with { WaterRelease = value };
                if (value >= 60)
                    day = day with
                    {
                        Collapse = day.Tick,
                        Destroyed = day.Destroyed ?? day.Tick,
                        Granted = false,
                        EntryRequest = 0
                    };
                break;
            default: throw new ArgumentException("Unknown branch order.");
        }
        if (!accepted) throw new InvalidOperationException(string.IsNullOrEmpty(freight.Error)
            ? "No current authority or request. Review the verified day." : freight.Error);
        return run with
        {
            Orders = run.Orders.Add(new(day.Tick, kind, value)),
            Days = run.Days.SetItem(day.Tick, Capture(day, freight))
        };
    }

    private static HistoryRun Replay(HistoryRun run, int until, IEnumerable<RecordedOrder> accepted)
    {
        foreach (var order in accepted)
        {
            if (order.Tick < run.Now.Tick || order.Tick > until) throw new InvalidDataException("Orders out of sequence.");
            if (order.Tick != run.Now.Tick) run = Advance(run, order.Tick - run.Now.Tick);
            if (run.Now.Tick != order.Tick) throw new InvalidDataException("Pending approval blocks replay.");
            run = Submit(run, order.Kind, order.Value);
        }
        return run.Now.Tick == until ? run : Advance(run, until - run.Now.Tick);
    }

    public static void Verify(HistoryRun run)
    {
        if (run.Days.IsDefaultOrEmpty || run.Days.Length > 361 || run.Orders.IsDefault || run.Orders.Length > 512 ||
            run.Now.Tick != run.Days.Length - 1 || run.Orders.Any(o => o == null))
            throw new InvalidDataException("Invalid history bounds.");
        var clean = Initialize(run.Present, run.Label, run.Challenge, run.Reference, run.Parent, run.Sibling);
        var rebuilt = Replay(clean, run.Now.Tick, run.Orders);
        if (Hash(rebuilt) != Hash(run))
            throw new InvalidDataException("History replay differs. Keep both copies and open the last verified day.");
    }

    public static HistoryRun Restore(HistoryRun? active, HistoryRun recorded)
    {
        if (recorded.Reference) throw new InvalidOperationException("A forecast cannot be restored as a playthrough.");
        Verify(recorded);
        if (active?.Challenge == true &&
            (recorded.Identity != active.Identity || recorded.Now.Tick < active.Now.Tick ||
                !recorded.Orders.Take(active.Orders.Length).SequenceEqual(active.Orders)))
            throw new InvalidOperationException("This challenge cannot rewind. Start a separate clean experiment.");
        return recorded;
    }

    public static EditReview Review(HistoryRun parent, int firstTick)
    {
        if (firstTick < 0)
            return new(firstTick, null, "Predates the clean present. Regenerate the originating history.");
        if (firstTick > parent.Now.Tick) throw new ArgumentException("Select a day in the recorded history.");
        return new(firstTick, firstTick == 0 ? null : firstTick - 1,
            firstTick == 0 ? "Replay from the clean present." : $"Use verified day {firstTick - 1}. Replay accepted orders only.");
    }

    public static HistoryRun Fork(HistoryRun parent, string label, int firstTick, int water, HistoryRun? sibling = null)
    {
        Verify(parent);
        var review = Review(parent, firstTick);
        if (firstTick < 0 || label == parent.Label || label == sibling?.Label || parent.Reference)
            throw new InvalidOperationException(firstTick < 0 ? review.Explanation : "Select a private parent and a new child name.");
        var child = Initialize(parent.Present, label, false, false, Hash(parent), sibling == null ? "" : Hash(sibling));
        if (review.Checkpoint is int day)
            child = child with { Days = parent.Days[..(day + 1)], Orders = [.. parent.Orders.Where(o => o.Tick <= day)] };
        var tail = parent.Orders.Where(o => o.Tick >= firstTick && !(o.Tick == firstTick && o.Kind == BranchOrder.ReleaseWater))
            .Prepend(new RecordedOrder(firstTick, BranchOrder.ReleaseWater, water));
        return Replay(child, parent.Now.Tick, tail);
    }

    public static int? FirstDifference(HistoryRun a, HistoryRun b)
    {
        if (a.Present.Manifest.Digest != b.Present.Manifest.Digest) return 0;
        for (int i = 0; i < Math.Min(a.Days.Length, b.Days.Length); i++)
            if (a.Days[i] != b.Days[i]) return i;
        return null;
    }

    public static LifeInput Life(HistoryRun run)
    {
        if (run.Reference) throw new InvalidOperationException("A forecast cannot supply a resident.");
        Verify(run);
        var source = run.Present.Source;
        var day = run.Now;
        bool? permission = day.Collapse != null ? false : day.Granted ? true : day.EntryRequest > 0 ? false : null;
        return new(source.LandId, source.Seed, source.Maker, source.Relic, source.Magic, run.Identity,
            day.Collapse != null, day.Destroyed != null, permission, run.Present.State.RelicUnavailable,
            run.Present.Manifest.MarketDay + day.Tick);
    }
}
