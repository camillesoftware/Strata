namespace Strata.Contracts;

// Immutable handoffs between the pre-arrival, settlement and craft editors.
// Food is in portions, water in mm, soil in cm and standing wood in local units.
public sealed record WorldInput(string LandId, uint Seed, int NaturalYears, int Cell, int Water, int Forest, int Prey, int Soil, int Mineral,
    int NaturalDay = 0, int Outlet = -1, bool Shifted = false, int Predators = 0, int Sediment = 0, int FormerOutlet = -1);
public sealed record CommunityInput(string LandId, uint Seed, int Residents, int Food, int Potters, int Water, int Soil, string Origin);
public sealed record CraftInput(string LandId, uint Seed, int Residents, int Potters, int Surplus, int Workers, int Clay, int Fuel, string Keeper);
public sealed record PresentInput(string LandId, uint Seed, int NaturalDays, int HumanYear, int Residents,
    string Maker, string Relic, bool Magic, string MarketSave, int Water, string Origin,
    string CraftSave = "", string FounderSave = "", string NaturalSave = "");
public sealed record LifeInput(string LandId, uint Seed, string Maker, string Relic, bool Magic, string Branch,
    bool Collapsed = false, bool RegisterDestroyed = false, bool? EntryGranted = null, bool RelicUnavailable = false, int StartDay = 0);
