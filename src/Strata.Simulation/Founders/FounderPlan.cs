using Strata.Contracts;

namespace Strata.Simulation;

public enum ArrivalSource { Coastal, Snapshot, Neighbour, External }
public enum BlockedCrossing { Wait, Return }
public enum Calling { Forage, Farm, Pottery, Care }

// A null override inherits. An empty parent identifier explicitly pins unknown parentage.
public sealed record PersonPin(int Slot, string? Id = null, int? Age = null, string? Sex = null,
    int? Health = null, string? Parent = null, int? Aptitude = null, string? Language = null,
    Calling? Skill = null, string? Belief = null);

public sealed record HomePin(int Slot, int? FoodDays = null, int? DutyHours = null,
    string? Language = null, string? Claim = null, int? Debt = null, string? Institution = null,
    PersonPin[]? People = null);

public sealed record TransitEvent(int Day, string Id, string? BornTo = null);

public sealed record Wave(string Name, ArrivalSource Source, string From, int HumanYear,
    int Homes, int FoodDays, Calling Skill, string Language,
    int Size = 3, int DutyHours = 1, int Debt = 0, string Claim = "unknown",
    string Institution = "kin council", string Belief = "stewardship",
    int SeedLots = 0, int Animals = 0, int Tools = 1, int Capacity = 20000,
    int TravelDays = 2, int ClosedDays = 0, BlockedCrossing OnClosure = BlockedCrossing.Wait,
    int SourceReserve = 0, bool Authored = false, HomePin[]? Pins = null, TransitEvent[]? Events = null)
{
    public HomePin Home(int slot) => Pins?.FirstOrDefault(h => h.Slot == slot) ?? new(slot);

    public Wave SetHome(HomePin home) => this with
    {
        Pins = [.. (Pins ?? []).Where(h => h.Slot != home.Slot), home]
    };

    public Wave SetPerson(int home, PersonPin person)
    {
        var h = Home(home);
        return SetHome(h with { People = [.. (h.People ?? []).Where(p => p.Slot != person.Slot), person] });
    }
}

public sealed record FounderScenario(Wave Port, Wave[] Waves, int Trial = 1, bool RequirePort = false,
    Calling? Priority = null, bool CouncilConsent = false, int Version = 1)
{
    public const int Opening = 21, End = 120;
    public static FounderScenario TwoBanks() => new(
        new("Quay", ArrivalSource.Coastal, "Local coast", 1, 4, 60, Calling.Forage, "Coastal", TravelDays: 0),
        [
            new("Foragers", ArrivalSource.External, "Uplands", 21, 12, 30, Calling.Forage, "Highland"),
            new("Farmers", ArrivalSource.Neighbour, "East bank", 26, 20, 90, Calling.Farm, "River",
                SeedLots: 20, Animals: 10, SourceReserve: 360)
        ]);
}

public sealed record FounderPerson(string Id, int Age, string Sex, int Health, string Parent, int Aptitude,
    string Language, Calling Skill, string Belief, string Source);
public sealed record FounderHome(string Id, FounderPerson[] People, int Food, int Seeds, int Animals,
    int Tools, int DutyHours, int Debt, string Claim, string Institution, string Source);
public sealed record FounderWork(string Person, Calling Job, int Hours, int Duties, int Expected,
    int Accessible, string Why);
public sealed record FoundingFact(string Subject, string Value, string Origin, int FirstHumanDay);
public sealed record TrialRecord(int Trial, bool Occupied, bool Failed, string Reason);
public sealed record CampPlot(string Home, int X, int Y, int Width, int Depth, int DoorX, int DoorY,
    int WorkX, int WorkY, int Visits, int? AbandonedDay)
{
    public string Path => Visits >= 3 ? "travelled lane" : "possible route";
}

public sealed record FounderState(WorldInput World, FounderScenario Scenario, int HumanDay,
    FounderHome[] Homes, Journey[] Journeys, FounderWork[] Work, CampPlot[] Plots,
    FoundingFact[] Facts, TrialRecord[] History, string[] Warnings)
{
    public int HumanYear => (HumanDay - 1) / Founders.DaysPerYear + 1;
    public int ScenarioYear => HumanYear - FounderScenario.Opening + 1;
    public int Residents => Homes.Sum(h => h.People.Length);
    public int Food => Homes.Sum(h => h.Food);
    public int Potters => Homes.Sum(h => h.People.Count(p => p.Skill == Calling.Pottery));
    public bool Accepted => !History[^1].Failed;
    public string Origin => $"{World.LandId} cell {World.Cell} · {World.NaturalYears} natural years · " +
        $"{Scenario.Port.Source} · trial {Scenario.Trial} · human {HumanYear} / scenario {ScenarioYear}";
}
