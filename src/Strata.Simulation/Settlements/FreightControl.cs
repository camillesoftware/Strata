namespace Strata.Simulation;

public enum FreightMode { Automatic, Policy, Assisted, Direct }
public enum FreightScope { Task, Person, Household, Institution, Region }
public enum ApprovalExpiry { Wait, Decline, Delegate }
public sealed record TransferPreview(int Revision, int Boundary, FreightScope Scope, FreightMode Owner,
    bool IncludeExceptions, bool CancelWork, bool Authorized, string Selection, int Speed, string Review)
{
    internal bool Cancelled { get; set; }
}
public sealed record CreditQuote(int Id, int Expires, int Cost, ApprovalExpiry Fallback, bool Held);

public sealed partial class Shipment
{
    private enum OrderKind
    {
        Advance, Assign, Reserve, Diversion, Approval, Redirect, Strand, Loss,
        ChooseRoute, Resume, SetFallback, Stop, Release
    }
    private sealed record Order(OrderKind Kind, int Value = 0, TransferPreview? Transfer = null);
    private sealed record History(int Diversion, TradeTerms Terms, Order[] Orders);
    private readonly List<Order> history = [];
    private readonly Dictionary<FreightScope, FreightMode> overrides = [];
    private readonly int initialDiversion;
    private readonly TradeTerms terms;
    private int diversion, reserve = 30, resumeSpeed = 1;
    private bool otherStop;
    private ApprovalExpiry fallback;
    private FreightRoute? ordered;
    public int Revision { get; private set; }
    public int Speed { get; private set; } = 1;
    public string Selection { get; private set; } = "Mill lot";
    public string Receipt { get; private set; } = "Mill lot · Automatic";
    public string Error { get; private set; } = "";
    public CreditQuote? Pending { get; private set; }
    public FreightMode Mode => Effective(FreightScope.Task);
    public TradeTerms Terms => terms;
    public int ReserveSetting => reserve;
    public int Diversion => diversion;
    public ApprovalExpiry Fallback => fallback;

    public FreightMode Effective(FreightScope scope) => Source(scope) is { } s ? overrides[s] : FreightMode.Automatic;
    private FreightScope? Source(FreightScope scope)
    {
        for (var key = scope; key <= FreightScope.Region; key++)
            if (overrides.ContainsKey(key)) return key;
        return null;
    }

    public TransferPreview Preview(FreightScope scope, FreightMode owner, bool includeExceptions = false,
        bool cancelWork = false, bool authorized = true, string selection = "Mill lot", int speed = 1)
    {
        string inherited = Source(scope)?.ToString() ?? "default";
        var narrower = overrides.Keys.Where(k => k < scope).Order().Select(k => $"{k} {overrides[k]}").ToArray();
        string changes = narrower.Length == 0 ? "No narrower exceptions." :
            $"{(includeExceptions ? "Replace" : "Exclude")} {string.Join(", ", narrower)}.";
        bool controlsLot = narrower.Length == 0 || includeExceptions;
        string work = !controlsLot ? $"Task remains {Mode}." :
            $"{(ordered is null ? "No queued order" : $"Displace {ordered}")}. " +
            (cancelWork && InTransit ? "Cancel current leg for 3 coin, hold cargo." :
                "Finish current leg, keep cargo and obligations.");
        string review = $"{selection} · {scope} {Effective(scope)} via {inherited} → {owner} at day {Day}. " +
            $"{changes} Exclude Ridge buyer (outside authority). {work}";
        return new(Revision, Day, scope, owner, includeExceptions, cancelWork, authorized, selection, speed, review);
    }

    public void CancelPreview(TransferPreview preview)
    {
        preview.Cancelled = true;
        Error = "Preview cancelled. Current work continues.";
    }
    public bool Commit(TransferPreview preview) => Apply(new(OrderKind.Assign, Transfer: preview));
    public bool Handover(FreightMode owner) => Commit(Preview(FreightScope.Task, owner));
    public bool SetReserve(int days) => Apply(new(OrderKind.Reserve, days));
    public bool SetDiversion(int amount) => Apply(new(OrderKind.Diversion, amount));
    public bool SetFallback(ApprovalExpiry expiry) => Apply(new(OrderKind.SetFallback, (int)expiry));
    public bool Approve(int quote) => Apply(new(OrderKind.Approval, quote));
    public bool ChooseRoute(FreightRoute route) => Apply(new(OrderKind.ChooseRoute, (int)route));
    public bool Redirect(int? revision = null) => Apply(new(OrderKind.Redirect, revision ?? Revision));
    public bool Strand() => Apply(new(OrderKind.Strand));
    public bool FailDelivery() => Apply(new(OrderKind.Loss));
    public bool Resume() => Apply(new(OrderKind.Resume));
    public bool SetStop(bool stop) => Apply(new(stop ? OrderKind.Stop : OrderKind.Release));

    private bool Reject(string message)
    {
        Error = message;
        return false;
    }

    private bool Transfer(TransferPreview? p)
    {
        if (p is null || !p.Authorized) return Reject("Dispatcher lacks authority.");
        if (p.Cancelled) return Reject("Preview cancelled. Review current work.");
        if (p.Revision != Revision || p.Boundary != Day) return Reject("Order expired. Preview current work.");
        if (!Enum.IsDefined(p.Owner) || !Enum.IsDefined(p.Scope) || p.Speed is < 1 or > 100 ||
            string.IsNullOrEmpty(p.Selection) || p.Selection.Length > 120 ||
            p != Preview(p.Scope, p.Owner, p.IncludeExceptions, p.CancelWork, true, p.Selection, p.Speed))
            return Reject("Invalid scope or changed quotation.");
        if (p.CancelWork && (!InTransit || Stranded || Stock("Carrier", "coin") < 3))
            return Reject("No cancellable leg or insufficient funds.");
        var narrower = overrides.Keys.Where(k => k < p.Scope).ToArray();
        if (p.IncludeExceptions)
            foreach (var key in narrower) overrides.Remove(key);
        overrides[p.Scope] = p.Owner;
        if (p.IncludeExceptions || narrower.Length == 0)
        {
            ordered = null;
            if (p.CancelWork)
            {
                Post("Carrier", "Crew", "coin", 3, "leg cancellation");
                Stranded = true;
                Note("Leg cancelled. Cargo held by carrier.");
            }
            if (Pending != null && Mode != FreightMode.Assisted) Pending = null;
        }
        Selection = p.Selection;
        resumeSpeed = p.Speed;
        Speed = 0;
        Receipt = p.Review + $" Responsible now: {Mode}. Resume {resumeSpeed}× explicitly.";
        Note(Receipt);
        return true;
    }

    private bool Apply(Order order)
    {
        Error = "";
        if (history.Count >= 1024) return Reject("Trial order limit reached.");
        int value = order.Value;
        switch (order.Kind)
        {
            case OrderKind.Advance:
                if (value is < 1 or > 360 || Day + value > 360 || otherStop || Pending?.Held == true)
                    return Reject("Stopped, awaiting approval, or beyond the 360-day trial.");
                int before = Day;
                for (int i = 0; i < value && Pending?.Held != true; i++) Tick();
                order = order with { Value = Day - before };
                if (history.LastOrDefault()?.Kind == OrderKind.Advance)
                {
                    order = order with { Value = order.Value + history[^1].Value };
                    history.RemoveAt(history.Count - 1);
                }
                Revision += Day - before;
                break;
            case OrderKind.Assign:
                if (!Transfer(order.Transfer)) return false;
                break;
            case OrderKind.Reserve:
                if (Effective(FreightScope.Household) != FreightMode.Policy || value is < 0 or > 90)
                    return Reject("Set Mill household to Policy first. Choose 0–90 days.");
                reserve = value;
                RefreshQuote();
                break;
            case OrderKind.Diversion:
                if (value is < 0 or > 20 || InTransit || Closed)
                    return Reject("Set 0–20 water units before dispatch.");
                diversion = value;
                RefreshQuote();
                break;
            case OrderKind.SetFallback:
                if (!Enum.IsDefined((ApprovalExpiry)value)) return Reject("Invalid expiry choice.");
                fallback = (ApprovalExpiry)value;
                RefreshQuote();
                break;
            case OrderKind.Approval:
                if (Pending is null || Pending.Id != value || Mode != FreightMode.Assisted)
                    return Reject("Approval closed or superseded.");
                Pending = null;
                Dispatch();
                break;
            case OrderKind.ChooseRoute:
                if (Mode != FreightMode.Direct || InTransit || Closed || !Enum.IsDefined((FreightRoute)value))
                    return Reject("A direct route needs control of an undispatched lot.");
                ordered = (FreightRoute)value;
                break;
            case OrderKind.Redirect:
                if (value != Revision || Mode != FreightMode.Direct || !InTransit || Stranded ||
                    Destination == "Quay" || Stock("Carrier", "coin") < 4)
                    return Reject("No current direct order for a moving Ridge lot.");
                Post("Carrier", "Gate", "coin", 4, "redirect");
                Destination = "Quay";
                due = Day + 5;
                Note("Ridge order revoked. Same lot due at Quay on day " + due);
                break;
            case OrderKind.Strand:
                if (!InTransit || Stranded) return Reject("No moving cargo.");
                Stranded = true;
                Note("Passage lost. Carrier holds the lot.");
                break;
            case OrderKind.Loss:
                if (!InTransit) return Reject("No cargo at risk.");
                Lose();
                break;
            case OrderKind.Resume:
                if (otherStop || Pending?.Held == true) return Reject("Another stop remains.");
                Speed = resumeSpeed;
                break;
            case OrderKind.Stop:
                otherStop = true;
                Speed = 0;
                break;
            case OrderKind.Release:
                otherStop = false;
                break;
            default: return Reject("Unknown order.");
        }
        if (order.Kind != OrderKind.Advance) Revision++;
        history.Add(order);
        return true;
    }

    public string Save() => Settlements.Pack(new History(initialDiversion, terms, history.ToArray()));

    public static Shipment Open(string data)
    {
        var saved = Settlements.Read<History>(data);
        if (saved.Orders is null || saved.Orders.Length > 1024) throw new InvalidDataException("Missing orders.");
        var shipment = Start(saved.Diversion, saved.Terms);
        foreach (var order in saved.Orders)
            if (order is null || !shipment.Apply(order))
                throw new InvalidDataException("Invalid shipment order.");
        if (shipment.Save() != data) throw new InvalidDataException("Replay did not match.");
        return shipment;
    }
}
