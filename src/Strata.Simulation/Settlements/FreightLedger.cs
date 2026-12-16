namespace Strata.Simulation;

public sealed record FreightEntry(int Day, string From, string To, string Good, int Units, string Reason);
public sealed record MonthlyBalance(int Month, string Account, string Good, int Opening, int Production,
    int Receipts, int Recoveries, int Consumption, int Losses, int Departures, int Closing)
{
    public bool Balanced => Opening + Production + Receipts + Recoveries ==
        Consumption + Losses + Departures + Closing && Closing >= 0;
    public override string ToString() => $"M{Month} {Account} · {Good} {Opening} + {Production} made + " +
        $"{Receipts} in + {Recoveries} recovered − {Consumption} used − {Losses} lost − {Departures} out = {Closing}";
}

public enum TradeTerms { Barter, Credit, ControlledPrice }
public enum FreightRoute { Wait, Lighter, Store, Reroute, Cancel }
public sealed record FreightOffer(FreightRoute Route, int Load, int Days, int Offer, int Purchase,
    int Wages, int Food, int Tolls, int Losses)
{
    public int Net => Offer - Purchase - Wages - Food - Tolls - Losses;
    public override string ToString() => $"{Route} · {Load} in {Days} d, offer {Offer} − buy {Purchase} " +
        $"− wage {Wages} − food {Food} − toll {Tolls} − loss {Losses} = {Net}";
}

public sealed partial class Shipment
{
    // Accounts are physical locations except for named sources and sinks.
    private readonly Dictionary<(string Place, string Good), int> opening = new()
    {
        [("Mill", "grain")] = 215, [("Ridge", "ore")] = 48, [("Ridge", "coin")] = 500,
        [("Carrier", "coin")] = 250, [("Carrier", "rations")] = 90,
        [("Cargo", "grain")] = 0, [("Ridge", "grain")] = 0, [("Quay", "grain")] = 0
    };
    private readonly Dictionary<(string Place, string Good), int> inventory;
    private readonly List<FreightEntry> journal = [];
    public IReadOnlyList<FreightEntry> Journal => journal.AsReadOnly();
    public int Stock(string place, string good) => inventory.GetValueOrDefault((place, good));
    public int Cargo => Stock("Cargo", "grain");
    public int Receipts => journal.Count(e => e.Reason == "delivery");
    public int PaymentCount => journal.Count(e => e.Reason == "purchase");
    public int PaidCosts => journal.Where(e => e.From == "Carrier" && e.Good == "coin").Sum(e => e.Units);
    public int FarmWater => 40 + diversion;
    public int DownstreamWater => 60 - diversion;
    public int Harvest => FarmWater * 2 - 10;
    public int PassageDaysLost => diversion * 2;
    public int ReserveDays => Effective(FreightScope.Household) == FreightMode.Policy ? reserve : 10;
    public int Usable => Math.Max(0, Stock("Mill", "grain") - ReserveDays * 10);
    public string Sale => $"Mill {Stock("Mill", "grain")} grain, protect {ReserveDays} d × 10, " +
        $"usable {Usable}. {(Usable >= 40 ? "Can sell" : "Refuse below 40")}. Review day {(Day + 29) / 30 * 30 + 1}. " +
        $"Ridge reserve unchanged at 10 d.";
    public string Water => $"Farm {FarmWater}, downstream {DownstreamWater}, harvest {Harvest}, " +
        $"post-harvest stock {215 + Harvest}, {PassageDaysLost} passage days lost.";

    private void Post(string from, string to, string good, int units, string reason)
    {
        if (units == 0) return;
        if (units < 0 || (from != "Production" && from != "Recovery" && Stock(from, good) < units))
            throw new InvalidOperationException("Insufficient stock.");
        if (from is not ("Production" or "Recovery")) inventory[(from, good)] -= units;
        if (to is not ("Loss" or "Use")) inventory[(to, good)] = Stock(to, good) + units;
        journal.Add(new(Day, from, to, good, units, reason));
    }

    public IEnumerable<MonthlyBalance> Balances()
    {
        foreach (var (place, good) in inventory.Keys.OrderBy(k => k.Place, StringComparer.Ordinal)
                     .ThenBy(k => k.Good, StringComparer.Ordinal))
        {
            int start = opening.GetValueOrDefault((place, good));
            for (int month = 1; month <= (Day + 29) / 30; month++)
            {
                int made = 0, received = 0, recovered = 0, used = 0, lost = 0, sent = 0;
                foreach (var e in journal)
                {
                    if (e.Good != good || (Math.Max(1, e.Day) - 1) / 30 + 1 != month) continue;
                    if (e.To == place)
                    {
                        if (e.From == "Production") made += e.Units;
                        else if (e.From == "Recovery") recovered += e.Units;
                        else received += e.Units;
                    }
                    if (e.From == place)
                    {
                        if (e.To == "Loss") lost += e.Units;
                        else if (e.To == "Use") used += e.Units;
                        else sent += e.Units;
                    }
                }
                int end = start + made + received + recovered - used - lost - sent;
                yield return new(month, place, good, start, made, received, recovered, used, lost, sent, end);
                start = end;
            }
            if (start != Stock(place, good)) throw new InvalidDataException("Ledger does not reconcile.");
        }
    }

    public IReadOnlyList<FreightOffer> Offers()
    {
        FreightOffer Quote(FreightRoute route, int load, int days, int toll, int losses)
        {
            int purchase = terms switch { TradeTerms.Barter => load / 4, TradeTerms.ControlledPrice => load,
                _ => load * 2 };
            int resale = load * (Stock("Ridge", "grain") == 0 ? 4 : 3);
            return new(route, load, days, resale, purchase, days, days, toll, losses);
        }
        int delay = PassageDaysLost;
        return [Quote(FreightRoute.Wait, 80, 6 + delay, 2, delay / 6),
            Quote(FreightRoute.Lighter, 40, 8, 4, 0),
            Quote(FreightRoute.Store, 80, 8 + delay, 6, 0),
            Quote(FreightRoute.Reroute, 80, 16, 18, 1),
            Quote(FreightRoute.Cancel, 0, 0, 0, 0)];
    }
}
