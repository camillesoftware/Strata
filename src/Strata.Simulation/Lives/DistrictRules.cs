using Strata.Contracts;

namespace Strata.Simulation;

public enum HouseholdRole { Kin, Lodger }
public enum LifeAge { Adult, Elder }
public enum LifeTrade { Porter, Scribe }
public enum LifeSeason { Spring, Summer, Autumn, Winter }
public enum LeadState { Unknown, Heard, Investigated, Contradicted, Lost, Resolved }
public enum DistrictAction
{
    North, East, South, West, Examine, Ask, Read, Enter, Leave, Recover, WaitDay, WaitHour,
    Work, ChangeWork, Contract, DelegateShipment, Travel, Wear, Repair, Sell, Give, Take, Salvage, Destroy,
    Pay, Negotiate, Refuse, Flee, Contest, Explain, Finish, Rest,
    AskLocal, AskBell, TakeBell, KeepBell, ReturnBell, OrderBell
}
public enum LifeEnding { Playing, Explained, Missed, Dead }
public sealed record LifeSettings(HouseholdRole Role = HouseholdRole.Kin, LifeAge Age = LifeAge.Adult,
    LifeTrade Trade = LifeTrade.Porter, bool Difficult = false, int Layout = 0, bool Ochre = false,
    LifeSeason Season = LifeSeason.Spring, bool Deadline = false);

public readonly record struct Street(int X, int Y)
{
    public Street Step(DistrictAction a) => a switch
    {
        DistrictAction.North => this with { Y = Y - 1 }, DistrictAction.East => this with { X = X + 1 },
        DistrictAction.South => this with { Y = Y + 1 }, DistrictAction.West => this with { X = X - 1 }, _ => this
    };
}

public sealed record DistrictPlan(int Layout)
{
    public const int Width = 13, Height = 7;
    public Street Home => new(1, Layout switch { 0 => 3, 1 => 1, _ => 5 });
    public Street Shop => new(4, Layout switch { 0 => 3, 1 => 4, _ => 1 });
    public Street Landing => new(5, Layout switch { 0 => 3, 1 => 5, _ => 2 });
    public Street Chamber => new(11, Layout switch { 0 => 3, 1 => 2, _ => 4 });
    public Street Garden => new(1, Home.Y <= 3 ? 5 : 2);
    public Street Orchard => new(10, 1);
    public Street Lookout => new(9, 5);
    public bool Open(Street p) => p.X is >= 0 and < Width && p.Y is >= 0 and < Height &&
        (p.X != 6 || p.Y == Landing.Y);
}

public sealed record LifeActor(int Strength, int Dexterity, int Endurance, int Reasoning, int Social, int Affinity,
    int Skill, int Trust, int Standing, bool Kin, int Duty, int Fatigue)
{
    public int Capacity => 10 + Strength / 5;
    public bool CanContract => Skill + Trust + Standing + Social / 2 + (Kin ? 10 : 0) - Duty >= 75;
    public LifeActor Practice(LifeTrade trade) => this with
    {
        Skill = Math.Min(100, Skill + 1 + ((trade == LifeTrade.Porter ? Strength + Endurance : Reasoning + Dexterity) + Affinity) / 70),
        Trust = Math.Clamp(Trust + 4, -100, 100), Duty = Math.Max(0, Duty - 1),
        Standing = Math.Min(100, Standing + 3), Fatigue = Math.Min(20, Fatigue + 3)
    };
    public int Score(int witnesses, bool claim) => Math.Clamp(Skill, 0, 100) + 5 * Math.Clamp(witnesses, 0, 3) +
        (claim ? 10 : 0) - Math.Clamp(Fatigue, 0, 20);
}

public sealed record LifeClue(string Source, string Text, int Learned, string EvidenceDate);
public sealed record LifeIntent(DistrictAction Action, int Kilograms = 0, int? StopAfter = null);
public sealed record LifeQuote(LifeIntent Intent, int Revision, int Minutes, int Coins, string Effect, bool Allowed);
public sealed record LifeReceipt(int Minute, string Event, string Cause, string Item, string Custody, int Condition);
public sealed record LifeReplay(LifeInput Input, LifeSettings Settings, LifeIntent[] Actions);
public sealed record ResidentFrame(Street Position, bool Inside, string Place, string Description, string Caption,
    string Inventory, string LocalStock, int Minute, int Coins, LifeActor Actor, LifeTrade Trade, LeadState Lead,
    LifeClue[] Journal, LifeEnding Ending, bool KnowsSite, bool SeesRuins, bool HasItem,
    string Notice, DistrictAction[] Actions, bool Ready, int Steps, int Crossings);

public static class DistrictRules
{
    public static int TravelMinutes(int metres, int kg, int strength, bool difficult = false)
    {
        if (strength is < 0 or > 100 || kg < 0 || metres < 0) throw new ArgumentOutOfRangeException();
        double capacity = 10 + 0.2 * strength;
        if (kg > capacity) return -1;
        int speed = kg > capacity * .8 ? 3000 : 4000;
        return checked((int)Math.Ceiling(metres * (difficult ? 72d : 60d) / speed));
    }

    public static string Date(int minute) => $"Day {minute / 1440 + 1} · +{minute % 1440 / 60} h {minute % 60} m from dawn";
    public static string[] Compare(DistrictRun a, DistrictRun b, bool creator)
    {
        if (!creator) throw new InvalidOperationException("Creator access required.");
        var x = a.Replay(); var y = b.Replay();
        if (x.Input != y.Input || x.Settings != y.Settings || a.View.Minute != b.View.Minute)
            throw new InvalidOperationException("Match the starting present, rules and current minute before comparison.");
        return [.. a.Audit(true).Select(row => Format("A", row)), .. b.Audit(true).Select(row => Format("B", row))];
        static string Format(string side, LifeReceipt r) => $"{side} · {Date(r.Minute)} · {r.Event} · {r.Cause} · {r.Item} · {r.Custody} · {r.Condition}%";
    }
}
