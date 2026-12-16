using Strata.Contracts;

namespace Strata.Simulation;

public enum VillageForm { Farmstead, Street, Port }
public enum ShopOrder { Carry, Fire, Block, BreakKiln, Repair, Extend, Close }
public readonly record struct Door(int X, int Y)
{
    public override string ToString() => $"({2 * X},{2 * Y}) m";
}

public sealed class Pottery
{
    private readonly List<ShopOrder> orders = [];
    private readonly List<string> remains = [];
    private readonly Dictionary<Door, int> traffic = [];
    private readonly int potters;
    public IReadOnlyList<ShopOrder> Orders => orders.AsReadOnly();
    public IReadOnlyList<string> Remains => remains.AsReadOnly();
    public VillageForm Form { get; }
    public int Labour { get; private set; }
    public int Timber { get; private set; }
    public int Clay { get; private set; }
    public int Fuel { get; private set; }
    public int Pots { get; private set; }
    public bool Blocked { get; private set; }
    public bool Kiln { get; private set; } = true;
    public bool Closed { get; private set; }
    public int Bays { get; private set; } = 1;
    public string Keeper { get; }
    public string Reason { get; private set; } = "";
    public Door House => Form switch { VillageForm.Farmstead => new(0, 2), VillageForm.Street => new(2, 1), _ => new(0, 6) };
    public Door Workshop => new(4 + Bays, 1);
    public Door Landing => new(Form == VillageForm.Port ? 14 : 9, 0);
    public int LaneCells => traffic.Count(kv => kv.Value >= 3);
    public string Report => $"{Form} · {Keeper} keeps shared clay for potters, 2 timber committed to store. " +
        $"Home {House} → shop {Workshop} → landing {Landing}. " +
        $"{Route().Count} loaded squares, {LaneCells} lane squares. " +
        $"Kiln {(Kiln ? "ready" : "out")}, {Bays} bays, {Clay} clay, {Fuel} fuel, {Timber} timber, " +
        $"{Labour} work days, {Pots} pots. {Reason}";

    internal Pottery(VillageForm form, CommunityInput input)
    {
        Form = form;
        Keeper = input.Residents == 0 ? "Vacant" : $"Storekeeper {input.Seed % (uint)input.Residents + 1}";
        potters = input.Potters;
        Labour = Math.Min(input.Residents * 8, 120);
        Timber = input.Residents == 0 ? 0 : 10;
        Clay = input.Residents == 0 ? 0 : Math.Clamp(input.Soil, 0, 100);
        Fuel = input.Residents == 0 ? 0 : Math.Clamp(input.Water / 10, 0, 100);
        remains.Add($"D0 foundation 4 × 4 m, floor 0.2 m, door {Workshop}, 4 embedded timber. Free timber {Timber}.");
    }

    // Clear frontage is the row south of each entrance. A loaded worker cannot enter a blocked bay.
    public IReadOnlyList<Door> Route()
    {
        if (Closed || Blocked || Labour == 0) return [];
        var path = new List<Door> { House };
        void Walk(Door end)
        {
            Door here = path[^1];
            while (here.X != end.X || here.Y != end.Y)
            {
                here = here.X != end.X ? here with { X = here.X + Math.Sign(end.X - here.X) } :
                    here with { Y = here.Y + Math.Sign(end.Y - here.Y) };
                path.Add(here);
            }
        }
        Walk(new(Workshop.X, 2));
        Walk(Workshop);
        Walk(new(Workshop.X, 2));
        Walk(new(Landing.X, 2));
        Walk(Landing);
        return path;
    }

    public bool Try(ShopOrder order)
    {
        bool Deny(string reason) { Reason = reason; return false; }
        if (orders.Count >= 360 || Closed) return Deny("Shop closed or trial ended.");
        int work = 0, wood = 0;
        switch (order)
        {
            case ShopOrder.Fire:
            case ShopOrder.Carry:
                if (Route().Count == 0) return Deny("No accessible route or labour.");
                if (order == ShopOrder.Fire && (potters == 0 || !Kiln || Bays == 0 || Clay < 2 || Fuel < 1))
                    return Deny("Need a potter, bay, kiln, two clay and one fuel.");
                work = 1;
                break;
            case ShopOrder.Block when !Blocked: break;
            case ShopOrder.BreakKiln when Kiln: break;
            case ShopOrder.Repair when Blocked || !Kiln: work = 2; wood = 1; break;
            case ShopOrder.Extend when Bays < 3 && !Blocked: work = 4; wood = 3; break;
            case ShopOrder.Close: work = 2; wood = -(2 + (Bays - 1) * 2); break;
            default: return Deny("Order incompatible with current workshop.");
        }
        if (Labour < work || Timber < wood) return Deny("Insufficient timber or labour.");
        var oldDoor = Workshop;
        if (order is ShopOrder.Fire or ShopOrder.Carry)
            foreach (var step in Route().Distinct()) traffic[step] = traffic.GetValueOrDefault(step) + 1;
        switch (order)
        {
            case ShopOrder.Fire: Clay -= 2; Fuel--; Pots++; break;
            case ShopOrder.Block: Blocked = true; break;
            case ShopOrder.BreakKiln: Kiln = false; break;
            case ShopOrder.Repair: Blocked = false; Kiln = true; break;
            case ShopOrder.Extend: Bays++; break;
            case ShopOrder.Close: Closed = Blocked = true; Kiln = false; break;
        }
        Labour -= work;
        Timber -= wood;
        orders.Add(order);
        Reason = $"D{orders.Count} {order}, door {oldDoor} → {(Closed ? "ruin" : Workshop.ToString())}, " +
            $"floor 0.2 m, {work} days, {wood} timber used (negative means salvage), stock {Timber}.";
        remains.Add(Reason);
        return true;
    }
}
