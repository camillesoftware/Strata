namespace Strata.Contracts;

public sealed record WeatherControls(uint WeatherSeed = 5062, int Rain = 100, int Wind = 100, int Warming = 0,
    int Groundwater = 100, int Erosion = 100, int SeasonDays = 210, int Disturbance = 0,
    int Competition = 100, int Habitat = 100, int Predation = 100, int? Prey = null, int? Predators = null,
    int FireDay = 0, int ShiftDay = 0, int FailureDay = 0, int Withdrawal = 0, int Harvest = 0,
    int Immigrants = 0, bool Closed = false);
public sealed record NaturalPlan(string LandId, uint Seed, int Cell, int Next, int Alternate, string Kind,
    int Rain, int Temperature, int Flow, int Soil, int Forest, int Game, int Stock, WeatherControls Rules);
public readonly record struct NaturalState(int Day, int Stored, int Sediment, int SoilMm, int Forest, int AgeMonths,
    int Prey, int Predators, int Outlet, bool Shifted, int BankMm, int Exported, long RainSum, long Outflow, long DeepStorage = 0,
    int ErosionRemainder = 0);
public sealed record NaturalCause(int Day, int Cell, string Kind, string Detail, bool Applied);
public readonly record struct WaterSlice(int Day, int Interval, int Open, int Rain, int Inflow, int Evaporation,
    int Extraction, int Runoff, int Close, int Deep)
{
    public bool Balanced => Open + Rain + Inflow == Evaporation + Extraction + Runoff + Close + Deep;
}
public readonly record struct LifeAccount(int Open, int Growth, int Births, int Deaths, int Harvest, int Arrivals, int Departures, int Close)
{
    public bool Balanced => Open + Growth + Births + Arrivals == Deaths + Harvest + Departures + Close && Close >= 0;
}
public sealed record MonthlyLife(int Day, LifeAccount Wood, LifeAccount Prey, LifeAccount Predators,
    int AgeMonths, int SoilMm, int DepositMm, int MinimumDepthMm, int CurrentCm, bool Obstruction, long Rain);
public sealed record NaturalCheckpoint(NaturalPlan Plan, NaturalState State, string HistoryHash);
