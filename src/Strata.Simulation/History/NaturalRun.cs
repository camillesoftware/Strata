using Strata.Contracts;
using static System.Math;

namespace Strata.Simulation;

public sealed class NaturalRun
{
    public const int Year = 360, Horizon = 1000 * Year;
    public NaturalPlan Plan { get; }
    public NaturalState State { get; private set; }
    public List<NaturalCause> Causes { get; } = [];
    public List<MonthlyLife> Months { get; } = [];
    // Replay regenerates these observations without changing the v1 checkpoint or its hash.
    internal List<(long StorageSum, int DryDays, int Burned)> PlantMonths { get; } = [];
    private long monthStorage;
    private int dryDays;
    public List<WaterSlice> Water { get; } = [];
    public string Stop { get; private set; } = "";
    public int Speed { get; private set; } = 1;
    public bool Playing { get; private set; }
    private int target, monthWood, monthPrey, monthHunters, burned, monthDepth, peakCurrent;
    private long monthRain;
    private int fireDay = -1;
    private bool blocked;

    public static NaturalPlan From(Survey s, int cell, WeatherControls rules)
    {
        var d = s.Data;
        if ((uint)cell >= d.Length) throw new ArgumentException("Select a surveyed cell first.");
        int next = d.Down[cell];
        string kind = d.Water[cell] switch
        {
            1 => "Sea outlet",
            2 => "Lake",
            _ when next == -2 => "Unresolved edge",
            _ when d.Flood[cell] > 70 && d.Water[cell] == 0 => "Wetland",
            _ when next >= 0 && d.Water[next] == 1 => "Sea outlet",
            _ when d.Water[cell] is 3 or 4 => "Channel",
            _ => "Dry channel"
        };
        int alternate = Ecology.Neighbors(d.Columns).Select(x => cell + x)
            .Where(i => (uint)i < d.Length && i != next && Abs(i % d.Columns - cell % d.Columns) <= 1 &&
                d.Surface[i] < d.Surface[cell] && d.Water[i] != 1)
            .OrderBy(i => d.Surface[i]).ThenBy(i => i).FirstOrDefault(-1);
        return new(s.Id, s.Seed, cell, next, alternate, kind, d.Rain[cell], d.Temp[cell],
            d.Flow[cell], d.SoilDepth[cell], d.Timber[cell] * 10, d.Game[cell], d.Stock[cell], rules);
    }

    public static int Landing(Survey s)
    {
        var d = s.Data;
        for (int i = 0; i < d.Length; i++)
        {
            if (d.SoilDepth[i] < 1 || d.Water[i] != 4 || d.Down[i] < 0 || d.Water[d.Down[i]] is not (3 or 4)) continue;
            if (From(s, i, new()).Alternate >= 0) return i;
        }
        throw new InvalidOperationException("No branching river here. Choose another survey or use the selected cell without the shift.");
    }

    public NaturalRun(NaturalPlan plan)
    {
        var c = plan.Rules;
        if (c == null || plan.Cell < 0 || string.IsNullOrWhiteSpace(plan.LandId) || plan.Flow < 0 ||
            plan.Rain < 0 || plan.Rain > 100000 || plan.Forest is < 0 or > 1000 || plan.Game is < 0 or > 100 ||
            plan.Soil is < 0 or > 10000 || plan.Temperature is < -2000 or > 2000 ||
            new[] { c.Wind, c.Rain, c.Groundwater, c.Erosion, c.Competition, c.Habitat, c.Predation, c.Disturbance }.Any(i => i is < 0 or > 300)
            || c.SeasonDays is < 30 or > 360 || c.Warming is < -30 or > 30 ||
            c.FireDay is < 0 or > Horizon || c.ShiftDay is < 0 or > Horizon || c.FailureDay is < 0 or > Horizon ||
            c.Prey is < 0 or > 100000 || c.Predators is < 0 or > 100000 || c.Withdrawal is < 0 or > 50000 ||
            c.Immigrants is < 0 or > 100 || c.Harvest is < 0 or > 1000)
            throw new ArgumentException("Review the cell, dates and control ranges. The previous run remains available.");
        Plan = plan;
        int prey = c.Prey ?? plan.Game * 3;
        int predators = c.Predators ?? prey / 12;
        int wood = plan.Forest;
        State = new(0, 60000, 0, plan.Soil * 10, wood, wood / 8, prey, predators, plan.Next, false, 0, 0, 0, 0);
        OpenMonth();
    }

    private void OpenMonth()
    {
        monthWood = State.Forest; monthPrey = State.Prey; monthHunters = State.Predators;
        burned = peakCurrent = 0; monthDepth = int.MaxValue; monthRain = 0; blocked = false;
        monthStorage = 0; dryDays = 0;
    }

    public WorldInput Arrival => new(Plan.LandId, Plan.Seed, State.Day / Year, Plan.Cell,
        State.Stored / 1000, State.Forest, State.Prey, State.SoilMm / 10, Plan.Stock,
        State.Day, State.Outlet, State.Shifted, State.Predators, State.Sediment, Plan.Next);

    public void Play(int day, int speed)
    {
        if (day <= State.Day || day > Horizon || speed is not (1 or 4 or 16))
            throw new ArgumentException("Choose a later day up to 360000 and 1×, 4× or 16×.");
        target = day; Speed = speed; Playing = true; Stop = "";
    }
    public void Pause() { Playing = false; Stop = "Manual pause"; }
    public void Pump(int daysPerFrame = 1, int boundary = Horizon)
    {
        if (!Playing) return;
        int end = Min(boundary, Min(target, State.Day + Clamp(daysPerFrame, 1, 360) * Speed));
        while (State.Day < end && Playing) Step();
        if (State.Day == target)
        {
            Playing = false; Stop = Stop.Length == 0 ? "Target date reached" : Stop + " · Target date reached";
        }
    }
    public void Advance(int day, int speed = 1)
    {
        if (day == State.Day) return;
        Play(day, speed);
        while (Playing) Pump(360);
    }

    // Counter-based draws. Calendar position is independent of playback,
    // inspection order, branches and the requested end of the trial.
    private int Draw(int day, uint process)
    {
        uint x = unchecked(Plan.Rules.WeatherSeed ^ (uint)day * 0x9e3779b9u ^ (uint)Plan.Cell * 0x85ebca6bu ^ process);
        x = unchecked((x ^ (x >> 16)) * 0x7feb352du);
        x = unchecked((x ^ (x >> 15)) * 0x846ca68bu);
        return (int)((x ^ (x >> 16)) % 10000);
    }

    private void Step()
    {
        var s = State;
        var c = Plan.Rules;
        int day = s.Day + 1, phase = (day - 1) % Year;
        bool wet = phase < c.SeasonDays;
        int weather = Draw(day, 13);
        int rain = weather < (wet ? 4400 : 1200)
            ? (int)((long)Plan.Rain * c.Rain * (50 + Draw(day, 23) % 101) / 1000) : 0;
        int warm = Clamp(Plan.Temperature / 10 + c.Warming + (wet ? 5 : -5), -80, 80);
        int inflow = (int)Min(150000L, (long)Plan.Flow * c.Groundwater / 3600);
        int n = rain + inflow > 18000 ? 4 : 1;
        int volume = s.Stored, runoff = 0;
        Water.Clear();
        for (int j = 0; j < n; j++)
        {
            int Share(int amount) => amount / n + (j < amount % n ? 1 : 0);
            int r = Share(rain), incoming = Share(inflow), available = volume + r + incoming;
            int evaporation = Min(available, Share(Max(0, 550 + warm * 63 + c.Wind * 4)));
            int drawn = Min(available - evaporation, Share(c.Withdrawal));
            int remaining = available - evaporation - drawn;
            int capacity = 60000 + Min(140000, s.SoilMm * 55) + s.Forest * 5;
            int outflow = c.Closed ? 0 : Max(0, remaining - capacity) + Min(remaining, capacity) / (90 * n);
            int close = remaining - outflow;
            int overflow = c.Closed ? Max(0, close - 1000000) : 0;
            // A closed basin retains surface water up to the fixture's rim.
            // Additional water is stored in the deep reservoir, never exported.
            close -= overflow;
            var slice = new WaterSlice(day, j + 1, volume, r, incoming, evaporation, drawn, outflow, close, overflow);
            if (!slice.Balanced) throw new InvalidDataException($"Unbalanced water at day {day}, interval {j + 1}.");
            Water.Add(slice);
            volume = close; runoff += outflow;
            s = s with { DeepStorage = s.DeepStorage + overflow };
        }

        // Retain fractional work across days so low sustained flows can erode.
        long work = (long)runoff * c.Erosion + s.ErosionRemainder;
        int cut = Min(s.SoilMm, (int)(work / 40000000));
        s = s with { ErosionRemainder = (int)(work % 40000000) };
        int loose = s.Sediment + cut;
        int settled = Min(loose, runoff < 12000 ? 2 : 1);
        int exported = Min(loose - settled, runoff / 30000);
        s = s with
        {
            Day = day,
            Stored = volume,
            SoilMm = s.SoilMm - cut,
            Sediment = loose - settled - exported,
            BankMm = s.BankMm + settled,
            Exported = s.Exported + exported,
            RainSum = s.RainSum + rain,
            Outflow = s.Outflow + runoff
        };
        if (s.SoilMm + s.BankMm + s.Sediment + s.Exported != Plan.Soil * 10)
            throw new InvalidDataException($"Sediment budget failed on day {day}.");
        monthRain += rain;
        monthStorage += volume;
        if (volume < 5000) dryDays++;
        if (day == c.ShiftDay)
        {
            if (Plan.Alternate < 0 || Plan.Next < 0 || c.Closed || s.BankMm < 1 || runoff == 0)
                Failed(day, "Diversion needs deposited sediment, flow and a lower alternate channel. Choose a river or allow more time.");
            else
            {
                Causes.Add(new(day, Plan.Cell, "Erosion", $"{Plan.Soil * 10 - s.SoilMm} mm removed · {s.BankMm} mm deposited at the former bank. Outlet {Plan.Next} → {Plan.Alternate}.", true));
                s = s with { Outlet = Plan.Alternate, Shifted = true };
            }
        }
        if (day == c.FailureDay) Failed(day, "Plant introduction refused. No declared traveller or seed source.");
        if (day == c.FireDay || (c.Disturbance > 0 && !wet && rain == 0 && Draw(day, 39) < c.Disturbance / 25 && s.Forest > 50))
        {
            if (s.Forest == 0) Failed(day, "Fire requires existing woodland. Select a wooded cell.");
            else
            {
                int loss = Max(1, s.Forest * 4 / 5);
                burned += loss; fireDay = day;
                Causes.Add(new(day, Plan.Cell, "Fire", $"{loss} standing wood units lost. Survivors can regenerate.", true));
                s = s with { Forest = s.Forest - loss, AgeMonths = 0 };
                blocked = true;
            }
        }
        int depth = s.Shifted || c.Closed ? 0 : Min(3000, runoff / 7);
        monthDepth = Min(monthDepth, depth);
        peakCurrent = Max(peakCurrent, s.Shifted ? 0 : Min(400, runoff / 180));
        State = s;
        if (day % 30 == 0) CloseMonth();
    }

    private void Failed(int day, string reason)
    {
        Causes.Add(new(day, Plan.Cell, "Failed prerequisite", reason, false));
        Playing = false; Stop = Stop.Length == 0 ? reason : Stop + " · " + reason;
    }

    private void CloseMonth()
    {
        var s = State;
        var c = Plan.Rules;
        int growth = s.Forest == 0 ? 0 : Min(1000 - s.Forest, (int)(Min(400000L, monthRain + s.Stored) * c.Habitat / 1800000));
        int woodDeaths = Min(s.Forest, Max(0, s.Forest - c.Habitat * 9) / 12 + (s.Stored < 5000 ? 10 : 0));
        int timber = s.Forest + growth - woodDeaths;
        int capacity = Min(100000, (10 + timber / 3 + s.SoilMm / 10) * c.Habitat / 100);
        int births = s.Prey < 2 || capacity == 0 ? 0 : Max(1, s.Prey / 14);
        int hunted = Min(s.Prey, c.Harvest);
        int killed = Min(s.Prey - hunted, (int)((long)s.Predators * c.Predation / 250));
        int excess = Max(0, s.Prey - capacity);
        int deaths = killed + Min(s.Prey - hunted - killed, s.Prey / 36 + excess * c.Competition / 500);
        int leave = Min(s.Prey - hunted - deaths, excess / 3);
        int prey = s.Prey + births + c.Immigrants - hunted - deaths - leave;
        int born = s.Predators < 2 || killed < 2 ? 0 : Max(1, killed / 8);
        int lost = Min(s.Predators, s.Predators / 20 + (killed == 0 ? 1 : 0));
        int disperse = Min(s.Predators - lost, Max(0, s.Predators - prey / 6) / 4);
        int hunters = s.Predators + born - lost - disperse;
        var wood = new LifeAccount(monthWood, growth, 0, burned + woodDeaths, 0, 0, 0, timber);
        var herd = new LifeAccount(monthPrey, 0, births, deaths, hunted, c.Immigrants, leave, prey);
        var pack = new LifeAccount(monthHunters, 0, born, lost, 0, 0, disperse, hunters);
        if (!wood.Balanced || !herd.Balanced || !pack.Balanced)
            throw new InvalidDataException($"Population budget failed on day {s.Day}.");
        State = s with { Forest = timber, Prey = prey, Predators = hunters, AgeMonths = timber > 0 ? s.AgeMonths + 1 : 0 };
        Months.Add(new(s.Day, wood, herd, pack, State.AgeMonths, s.SoilMm, s.BankMm, monthDepth, peakCurrent, blocked, monthRain));
        PlantMonths.Add((monthStorage, dryDays, burned));
        if (fireDay > 0 && growth > 0)
        {
            Causes.Add(new(s.Day, Plan.Cell, "Recovery", $"Survivors of day {fireDay} grew {growth} units with {monthRain} µm rain.", true));
            fireDay = -1;
        }
        OpenMonth();
    }

    public string Channel => Plan.Rules.Closed ? "Closed basin" : State.Shifted ? "Dry former landing" :
        Plan.Kind is "Sea outlet" or "Lake" or "Unresolved edge" ? Plan.Kind :
        Water.Count > 0 && Water.Sum(w => w.Runoff) == 0 ? "Dry channel" :
        State.Stored > 95000 && Plan.Flow < 15000 ? "Wetland" : Plan.Kind;

    public BoatRoute Passage(Survey source, int year)
    {
        if (source.Id != Plan.LandId || year < 1 || year > 1000) throw new ArgumentException("Use a year on the matching surveyed river.");
        var route = BoatRoute.Trace(source, Plan.Cell, 1);
        foreach (var m in Months.Where(m => (m.Day - 1) / Year + 1 == year))
            route.Set(1, (m.Day - 1) % Year / 30 + 1, new(m.MinimumDepthMm / 1000m, m.CurrentCm / 100m, m.Obstruction));
        return route;
    }

    public string HistoryHash()
    {
        var bytes = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new { Plan, State, Months, Causes, Water });
        return Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes));
    }
    public NaturalCheckpoint Capture() => new(Plan, State, HistoryHash());

    public static NaturalRun Resume(NaturalCheckpoint copy)
    {
        if (copy.Plan == null || copy.State.Day is < 0 or > Horizon) throw new InvalidDataException("Invalid natural checkpoint.");
        var run = new NaturalRun(copy.Plan);
        // Acknowledged prerequisite stops are facts of the recorded past.
        // Replay commands, never feed a derived fact back into the model.
        while (run.State.Day < copy.State.Day) run.Advance(copy.State.Day, 16);
        if (run.State != copy.State || run.HistoryHash() != copy.HistoryHash)
            throw new InvalidDataException("Natural replay differs. Keep this file and select another checkpoint.");
        return run;
    }
}
