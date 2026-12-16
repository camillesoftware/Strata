using Strata.Contracts;
using System.Security.Cryptography;
using System.Text.Json;

namespace Strata.Simulation;

public sealed record RationPlan(int Adults = 80, int Children = 20, int Young = 0, int Days = 30,
    int Portions = 3300, int Specialists = 1, int Reserve = 300, int Seed = 0, int Fodder = 0,
    int Wages = 0, bool Pool = true, int TaxPercent = 0, int LossPercent = 0, int WorkNeeded = 2400)
{
    public decimal Required => (Adults + Children * 0.7m + Young * 0.45m) * Days;
    public int Tax => Portions * TaxPercent / 100;
    public int Spoilage => (Portions - Tax) * LossPercent / 100;
    public int Unavailable => Tax + Spoilage + Reserve + Seed + Fodder + (Pool ? 0 : Wages);
    public decimal Spare => Portions - Unavailable - Required;
    public int ExtraAdults => (int)Math.Max(0, decimal.Floor(Spare / Days));
    public int Labour => (Adults - Specialists) * Days;
    public int Unfilled => Math.Max(0, WorkNeeded - Labour);
    public decimal CompareLegacy(decimal adultMonths) => adultMonths * Days;

    public RationPlan Validate()
    {
        if (new[] { Adults, Children, Young, Specialists, Reserve, Seed, Fodder, Wages, WorkNeeded, Portions }
                .Any(n => n is < 0 or > 20000000) || Days is < 1 or > 366 || Adults > 1000000
            || Specialists > Adults || TaxPercent is < 0 or > 100 || LossPercent is < 0 or > 100
            || Wages > Portions)
            throw new ArgumentException("Check counts, specialists, wages, days and percentages.");
        return this;
    }

    public string Report => $"Need {Required:0.##} of {Portions} portions, including {Specialists * Days} " +
        $"for specialists from household stores. Pool {(Pool ? "includes" : "excludes")} {Wages} wages. " +
        $"Unavailable {Unavailable} (reserve {Reserve}, seed {Seed}, fodder {Fodder}, tax {Tax}, spoilage {Spoilage}). " +
        $"Balance {Spare:0.##}. {ExtraAdults} more adults fit. Another needs {((ExtraAdults + 1) * Days - Spare):0.##} " +
        $"from imports or released stores. {Labour} farm days, {Unfilled} unfilled.";
}

public enum Ground { Rock, Floodplain, DryPasture }
public sealed record Plot(Ground Ground, string Tenant, int Season = 0, int Cereals = 0,
    int Fertility = 100, int OrchardYears = 0);
public sealed record PlotYield(Plot Next, int Grain, int Fruit, int Grazing, int Fish, int Gathered,
    int Game, int Timber, int SeedUsed, int FodderUsed, int Work, string Reason)
{
    public int Portions => Grain + Fruit + Grazing + Fish + Gathered + Game;
    public string Report => $"{Next.Ground} · {Next.Tenant} season {Next.Season}, {Reason}, " +
        $"fertility {Next.Fertility}, grain {Grain}, orchard year {Next.OrchardYears} fruit {Fruit}, " +
        $"grazing {Grazing}, fish {Fish}, gathering {Gathered}, hunting {Game}, timber {Timber}, " +
        $"seed {SeedUsed}, fodder {FodderUsed}, work {Work}.";
}

public static class Settlements
{
    public static MarketState Begin(CommunityInput input) => new(input);

    // Each profile uses the same six work crews. Orchard and cereal strips are separate.
    public static PlotYield Grow(Plot plot, int work, int seed, int fodder, bool tools, bool access)
    {
        var (grain, grass, fish, wild, game, trees) = plot.Ground switch
        {
            Ground.Rock => (0, 1, 0, 3, 4, 1),
            Ground.Floodplain => (80, 8, 16, 10, 4, 8),
            Ground.DryPasture => (18, 24, 0, 4, 8, 2),
            _ => throw new ArgumentOutOfRangeException(nameof(plot))
        };
        int crews = access ? Math.Clamp(work / 10, 0, 6) : 0;
        string reason = !access ? "no tenure" : crews == 0 ? "no crew" : grain == 0 ? "bare rock" :
            plot.Cereals >= 3 ? "rotation break" : !tools ? "no tools" : seed < 2 ? "no seed" : "sown";
        bool planted = reason == "sown";
        int orchard = plot.OrchardYears + (crews > 0 && grain > 0 && tools ? 1 : 0);
        var next = plot with { Season = plot.Season + 1, Cereals = planted ? plot.Cereals + 1 : 0,
            Fertility = Math.Clamp(plot.Fertility + (planted ? -10 : 30), 0, 100), OrchardYears = orchard };
        return new(next, planted ? grain * plot.Fertility / 100 : 0, orchard >= 4 && crews > 0 ? grain / 2 : 0,
            crews >= 2 && fodder > 0 ? grass : 0, crews >= 3 ? fish : 0, crews >= 4 ? wild : 0,
            crews >= 5 ? game : 0, crews >= 6 && tools ? trees : 0, planted ? 2 : 0,
            crews >= 2 && fodder > 0 ? 1 : 0, crews * 10, reason);
    }

    internal static string Pack<T>(T value)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value);
        return "settlement/1." + Convert.ToHexString(SHA256.HashData(bytes)) + "." + Convert.ToBase64String(bytes);
    }

    internal static T Read<T>(string data) where T : class
    {
        if (string.IsNullOrEmpty(data) || data.Length > 4000000)
            throw new InvalidDataException("Missing or oversized trial.");
        string[] parts = data.Split('.', 3);
        if (parts.Length != 3 || parts[0] != "settlement/1")
            throw new InvalidDataException("Unknown trial rules.");
        try
        {
            byte[] bytes = Convert.FromBase64String(parts[2]);
            if (parts[1] == Convert.ToHexString(SHA256.HashData(bytes)))
                return JsonSerializer.Deserialize<T>(bytes) ?? throw new InvalidDataException("Empty trial.");
        }
        catch (Exception e) when (e is FormatException or JsonException)
        {
            throw new InvalidDataException("Cannot read trial.", e);
        }
        throw new InvalidDataException("Trial checksum failed.");
    }

    private sealed record Snapshot(CommunityInput Input, string Freight, VillageForm Form, ShopOrder[] Orders);
    internal static string Save(MarketState market) => Pack(new Snapshot(market.Input, market.Freight.Save(),
        market.Shop.Form, market.Shop.Orders.ToArray()));

    public static MarketState Open(string data)
    {
        var saved = Read<Snapshot>(data);
        if (saved.Input is null || saved.Freight is null || saved.Orders is null || !Enum.IsDefined(saved.Form))
            throw new InvalidDataException("Incomplete market.");
        var market = new MarketState(saved.Input, Shipment.Open(saved.Freight), saved.Form);
        foreach (var order in saved.Orders)
            if (!market.Shop.Try(order)) throw new InvalidDataException("Invalid workshop history.");
        return market;
    }
}

public sealed class MarketState
{
    public CommunityInput Input { get; }
    public Shipment Freight { get; }
    public Pottery Shop { get; }
    public int Surplus => Math.Max(0, Input.Food + Harvest + Freight.Stock("Ridge", "grain") - Input.Residents * 30);
    public int Workers => Math.Max(0, Input.Residents - Farmers);
    public int Clay => Shop.Clay;
    public int Fuel => Shop.Fuel;
    public string Keeper => Shop.Keeper;
    public int Harvest { get; }
    public int Farmers { get; }

    internal MarketState(CommunityInput input, Shipment? shipment = null, VillageForm form = VillageForm.Port)
    {
        if (input is null || string.IsNullOrWhiteSpace(input.LandId) || input.LandId.Length > 512 ||
            string.IsNullOrWhiteSpace(input.Origin) || input.Origin.Length > 4096 ||
            input.Residents is < 0 or > 1000000 || input.Food is < 0 or > 1000000000 ||
            input.Potters < 0 || input.Potters > input.Residents || !Enum.IsDefined(form))
            throw new ArgumentException("Invalid community.");
        Input = input;
        Farmers = Math.Min(input.Residents - input.Potters, (input.Residents + 1) / 2);
        int yield = input.Soil <= 0 ? 0 : Math.Clamp(input.Water / 12, 0, 60) + Math.Min(30, input.Soil);
        Harvest = Farmers * yield;
        Freight = shipment ?? Shipment.Start();
        Shop = new Pottery(form, input);
    }

    public MarketState WithForm(VillageForm form) => new(Input, Shipment.Open(Freight.Save()), form);
    public MarketState WithTrade(int diversion, TradeTerms terms)
    {
        var copy = new MarketState(Input, Shipment.Start(diversion, terms), Shop.Form);
        foreach (var order in Shop.Orders) copy.Shop.Try(order);
        return copy;
    }
    public string Save() => Settlements.Save(this);
}
