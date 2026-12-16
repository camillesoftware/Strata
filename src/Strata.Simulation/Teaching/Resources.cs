using System.Collections.Immutable;

namespace Strata.Simulation;

public enum SupplyMode { Off, Constant, Variable }
public enum Intervention { Source, Plant, PopulationLoss }
public enum Audience { Public, Witness, Private }
public enum PopulationScope { All, Workers }
public sealed record SupplyRule(SupplyMode Mode = SupplyMode.Off, bool Access = true, int Creatures = 0,
    int Habitat = 100, int Replenishment = 0, int Extraction = 0, int DeclineStart = 0, bool Decline = true);
public sealed record Change(int Id, Intervention Kind, string Land, int FirstYear, int Duration, int Every,
    int Severity, string Origin, Audience Visibility = Audience.Public, PopulationScope Scope = PopulationScope.All,
    bool Cancelled = false);
public sealed record Trip(bool Traveller, int Cargo, bool Destination);
public sealed record Notice(int Year, int EventId, Audience Visibility, string Detail);
public sealed record SupplyState(string Land, int Residents, int Workers, SupplyRule Rule)
{
    public int Year { get; init; }
    public int Creatures { get; init; } = Rule.Mode == SupplyMode.Off ? 0 : Math.Min(Rule.Creatures, Rule.Habitat);
    public decimal Output { get; init; } = Rule.Mode == SupplyMode.Off ? 0 : 100;
    public decimal Stock { get; init; }
    public decimal Drawn { get; init; }
    public int Plants { get; init; }
    public int Sources { get; init; }
    public Trip Journey { get; init; } = new(false, 0, true);
    public ImmutableArray<Change> Schedule { get; init; } = [];
    public ImmutableArray<Notice> Record { get; init; } = [];
    public IEnumerable<Notice> Reports(bool author, bool witnessed) => Record.Where(n => author ||
        n.Visibility == Audience.Public || witnessed && n.Visibility == Audience.Witness);
}

public static partial class Teaching
{
    public static SupplyState Configure(SupplyState current, SupplyRule rule)
    {
        if (!Enum.IsDefined(rule.Mode) || rule.Creatures is < 0 or > 10000 || rule.Habitat is < 0 or > 10000 ||
            rule.Replenishment is < 0 or > 10000 || rule.Extraction is < 0 or > 10000 || rule.DeclineStart < 0)
            throw new ArgumentOutOfRangeException(nameof(rule));
        if (current.Year != 0 && (current.Rule.Mode != rule.Mode || current.Rule.Creatures != rule.Creatures))
            throw new InvalidOperationException("Start a new comparison to change mode or initial creatures.");
        var next = current with { Rule = rule, Creatures = rule.Mode == SupplyMode.Off ? 0 :
            Math.Min(rule.Habitat, current.Year == 0 ? rule.Creatures : current.Creatures) };
        return next with { Output = Natural(next) + next.Sources };
    }

    private static decimal Natural(SupplyState state) => state.Rule.Mode switch {
        SupplyMode.Off => 0,
        SupplyMode.Variable when state.Rule.Decline =>
            100m - 96m * Math.Clamp(state.Year - state.Rule.DeclineStart, 0, 250) / 250,
        _ => 100
    };

    public static int Eligible(SupplyState state, Change change)
    {
        if (change.Land != state.Land || change.Cancelled || change.FirstYear + (long)change.Duration <= state.Year + 1L)
            return 0;
        return change.Kind switch {
            Intervention.PopulationLoss => change.Scope == PopulationScope.Workers ? state.Workers : state.Residents,
            Intervention.Plant => state.Journey is { Traveller: true, Destination: true } && state.Journey.Cargo >= change.Severity ? 1 : 0,
            _ => state.Rule.Mode == SupplyMode.Off ? 0 : 1
        };
    }

    public static SupplyState Plan(SupplyState state, Change change)
    {
        if (change.Id < 1 || state.Schedule.Any(c => c.Id == change.Id) || change.FirstYear <= state.Year ||
            change.Duration < 1 || change.Every < 1 || change.Severity is < 1 or > 10000 ||
            !Enum.IsDefined(change.Kind) || !Enum.IsDefined(change.Visibility) || !Enum.IsDefined(change.Scope) ||
            string.IsNullOrWhiteSpace(change.Land) || string.IsNullOrWhiteSpace(change.Origin))
            throw new ArgumentException("Use a unique event, future year, positive duration, recurrence and amount, and declare an origin.");
        return state with { Schedule = state.Schedule.Add(change) };
    }

    public static SupplyState Cancel(SupplyState state, int id)
    {
        var change = state.Schedule.SingleOrDefault(c => c.Id == id) ?? throw new ArgumentException("Unknown event.");
        return state with { Schedule = state.Schedule.Replace(change, change with { Cancelled = true }) };
    }

    public static SupplyState Advance(SupplyState state)
    {
        int year = checked(state.Year + 1);
        var rule = state.Rule;
        foreach (var change in state.Schedule.OrderBy(c => c.Id))
        {
            int age = year - change.FirstYear;
            if (age < 0 || age >= change.Duration || age % change.Every != 0) continue;
            int amount = change.Severity;
            string result;
            if (change.Cancelled) result = "cancelled";
            else if (change.Land != state.Land) result = "outside scope";
            else if (change.Kind == Intervention.Plant)
            {
                var trip = state.Journey;
                if (!trip.Traveller) result = "missing traveller";
                else if (!trip.Destination) result = "destination lost";
                else if (trip.Cargo < amount) result = "missing cargo";
                else
                {
                    state = state with { Plants = checked(state.Plants + amount), Journey = trip with { Cargo = trip.Cargo - amount } };
                    result = $"received {amount} plants";
                }
            }
            else if (change.Kind == Intervention.PopulationLoss)
            {
                int loss = Math.Min(amount, Eligible(state, change));
                int survivors = state.Residents - loss;
                state = state with { Residents = survivors, Workers = change.Scope == PopulationScope.Workers ?
                    state.Workers - loss : Math.Min(state.Workers, survivors) };
                result = $"lost {loss} residents · {change.Scope}";
            }
            else if (rule.Mode == SupplyMode.Off) result = "magic off";
            else
            {
                state = state with { Sources = checked(state.Sources + amount) };
                result = $"source +{amount}";
            }
            state = state with { Record = state.Record.Add(new(year, change.Id, change.Visibility,
                $"{change.Kind} from {change.Origin} · {result}")) };
        }
        state = state with { Year = year };
        decimal output = Natural(state) + state.Sources;
        decimal stock = state.Stock + output + (rule.Mode == SupplyMode.Variable ? rule.Replenishment : 0);
        decimal drawn = rule.Access ? Math.Min(stock, rule.Extraction) : 0;
        return state with { Output = output, Stock = stock - drawn, Drawn = drawn,
            Creatures = Math.Min(state.Creatures, rule.Habitat) };
    }
}
