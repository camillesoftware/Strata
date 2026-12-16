namespace Strata.Simulation;

public sealed partial class Shipment
{
    private int due, quoteSerial, price;
    private readonly List<string> events = [];
    public IReadOnlyList<string> Events => events.AsReadOnly();
    public int Day { get; private set; }
    public int ArrivalDay { get; private set; }
    public int Debt { get; private set; }
    public int CreditorLoss { get; private set; }
    public string Destination { get; private set; } = "Ridge";
    public string Carrier => "Reed";
    public string Title { get; private set; } = "Mill";
    public string Custodian { get; private set; } = "Mill";
    public bool Stranded { get; private set; }
    public bool Delivered => ArrivalDay > 0;
    public bool InTransit => Cargo > 0;
    public bool Closed { get; private set; }
    public string Report => $"Day {Day} · {Mode} · {terms} · Grain 01, {Carrier} to {Destination}. " +
        $"Title {Title}, custody {Custodian}, cargo {Cargo}, costs {PaidCosts} coin, debt {Debt}, " +
        $"creditor loss {CreditorLoss}, payments {PaymentCount}, receipts {Receipts}. " +
        $"Ridge {Stock("Ridge","grain")}, Quay {Stock("Quay","grain")}. " +
        (Pending is { } p ? $"Debt #{p.Id} for {p.Cost} coin, {p.Fallback} day {p.Expires}" +
            (p.Held ? " (held)." : ".") : events.LastOrDefault() ?? "Ready.");

    public static Shipment Start(int diversion = 0, TradeTerms terms = TradeTerms.Barter)
    {
        if (diversion is < 0 or > 20 || !Enum.IsDefined(terms))
            throw new ArgumentException("Choose 0–20 diverted units and known terms.");
        return new Shipment(diversion, terms);
    }

    private Shipment(int diversion, TradeTerms terms)
    {
        this.diversion = initialDiversion = diversion;
        this.terms = terms;
        inventory = new(opening);
    }

    private void Note(string reason) => events.Add($"D{Day} {reason}");
    public bool Advance(int days) => days == 0 || Apply(new(OrderKind.Advance, days));

    private FreightOffer? Best()
    {
        var offers = Offers().Where(o => o.Load <= Usable);
        if (ordered is { } route) return offers.FirstOrDefault(o => o.Route == route);
        return offers.Where(o => o.Load > 0).MaxBy(o => o.Net);
    }

    private void RefreshQuote()
    {
        if (Pending is null) return;
        Pending = null;
        if (Best() is { } offer) Ask(offer);
        else Note($"Quote withdrawn. {Sale}");
    }

    private void Ask(FreightOffer offer)
    {
        Pending = new(++quoteSerial, Day + 2, offer.Purchase, fallback, false);
        Note($"Debt #{quoteSerial} requested by Ridge from Mill for {offer.Purchase}.");
    }

    private void Tick()
    {
        Day++;
        if (Day % 30 == 1)
        {
            Post("Production", "Mill", "grain", Harvest, "harvest");
            if (Day == 1) Note(Water);
        }
        if (!Closed && !InTransit)
        {
            if (Pending is { } quote)
            {
                if (Day >= quote.Expires)
                {
                    switch (quote.Fallback)
                    {
                        case ApprovalExpiry.Wait:
                            Pending = quote with { Held = true };
                            Speed = 0;
                            Note("Waiting for debtor approval.");
                            break;
                        case ApprovalExpiry.Decline:
                            Pending = null;
                            Closed = true;
                            Note("Debt declined. Grain remains at Mill.");
                            break;
                        case ApprovalExpiry.Delegate:
                            Pending = null;
                            Note("One approval delegated.");
                            Dispatch();
                            break;
                    }
                }
            }
            else if (Mode != FreightMode.Direct || ordered.HasValue)
            {
                if (terms == TradeTerms.Credit && Mode == FreightMode.Assisted && Best() is { } offer)
                    Ask(offer);
                else Dispatch();
            }
        }
        if (InTransit && !Stranded && Day >= due)
        {
            Post("Cargo", Destination, "grain", Cargo, "delivery");
            Custodian = Destination;
            ArrivalDay = Day;
            Closed = true;
            if (Debt > 0)
            {
                Post("Ridge", "Mill", "coin", Debt, "purchase");
                Debt = 0;
            }
            Note($"External receipt by {Custodian} for {Title}. Ridge owes Mill {Debt}.");
        }
        if (Day % 30 == 0)
        {
            int need = 300, eaten = Math.Min(need, Stock("Mill", "grain"));
            Post("Mill", "Use", "grain", eaten, "household");
            Note($"Mill monthly shortage {need - eaten}. In cargo {Cargo} under {Custodian}.");
        }
    }

    private void Dispatch()
    {
        var offer = Best();
        if (offer is null)
        {
            if (Day == 1 || Day % 30 == 1 || ordered.HasValue) Note($"No sale. {Sale}");
            ordered = null;
            return;
        }
        if (offer.Route == FreightRoute.Cancel)
        {
            Closed = true;
            Note("Dispatch cancelled. Mill keeps grain.");
            return;
        }
        ordered = null;
        price = offer.Purchase;
        if (terms == TradeTerms.Credit) Debt = price;
        else Post("Ridge", "Mill", terms == TradeTerms.Barter ? "ore" : "coin", price, "purchase");
        Post("Carrier", "Crew", "coin", offer.Wages, "wages");
        Post("Carrier", "Gate", "coin", offer.Tolls, "toll");
        Post("Carrier", "Use", "rations", offer.Food, "journey");
        Post("Mill", "Cargo", "grain", offer.Load, "external dispatch");
        Title = "Ridge";
        Custodian = Carrier;
        due = Day + offer.Days;
        Note($"{offer.Route} · Mill transferred {Cargo} to {Title}, custody {Carrier}. Ridge owes Mill {Debt}. " +
            $"Crossing boundary to {Destination}, due day {due}.");
    }

    private void Lose()
    {
        Post("Cargo", "Loss", "grain", Cargo, "failed delivery");
        CreditorLoss = Debt;
        Note(Debt > 0 ? $"Mill writes off {Debt} coin owed by Ridge." :
            $"Ridge bears prepaid loss of {price} {(terms == TradeTerms.Barter ? "ore" : "coin")}.");
        Debt = 0;
        Stranded = false;
        Custodian = "Lost";
        Closed = true;
    }
}
