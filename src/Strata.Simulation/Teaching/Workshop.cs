using System.Collections.Immutable;
using Strata.Contracts;
using Strata.Core;

namespace Strata.Simulation;

public enum JarRoute { Potter, Apprentice, Unreadable, Translation, Mistranslation, Imitation, Discovery, Import }
public sealed record JarTrial(JarRoute Route = JarRoute.Potter, bool Kiln = true, bool Access = true,
    bool Witness = true, bool Language = true, bool Secret = false, bool Substitute = false, string Origin = "");
public sealed record Custody(int Month, string Owner, string Custodian, string Place, string Evidence);
public sealed record Jar(string Id, string Maker, string Effect, string Cost, ImmutableArray<Custody> Trail, bool Lost = false);
public sealed record WorkshopFact(int Month, string Actor, string Detail);
public enum Succession { United, Disputed, Split, Merged }
public sealed record Patron(string Name, int Funds, int Obligation = 0, int Allies = 1, int Legitimacy = 1,
    bool Authority = true, bool Site = true, bool Language = true, bool Rights = true,
    bool Shipment = true, Succession Group = Succession.United)
{
    public int Support => Allies + Legitimacy + (Group == Succession.Merged ? 1 : 0) - Obligation;
    public int Required => Group switch { Succession.Split => 4, Succession.Disputed => 3, _ => 1 };
}

public sealed record CraftState(CraftInput Input, SkillBook Pupil, Patron Sponsor, SupplyState Resources)
{
    public int Potters { get; init; } = Input.Potters;
    public int Clay { get; init; } = Input.Clay;
    public int Fuel { get; init; } = Input.Fuel;
    public int Food { get; init; } = Math.Max(0, Input.Surplus);
    public int Shards { get; init; }
    public int Month { get; init; }
    public int Trials { get; init; }
    public bool Trained { get; init; }
    public int Missed { get; init; }
    public ImmutableArray<WorkshopFact> Ledger { get; init; } = [];
    public ImmutableArray<Jar> Sales { get; init; } = [];
    public string Maker => Sales.IsEmpty ? "" : Sales[^1].Maker;
    public string Relic => Sales.IsEmpty ? "" : Sales[^1].Id;
    public int Masters => Pupil.Master && Resources.Residents > 0 ? 1 : 0;
    public bool Magic => Resources.Rule.Mode != SupplyMode.Off;
    public int Staff => Math.Min(Resources.Workers, Resources.Residents);
}

public static partial class Teaching
{
    public static CraftState Begin(CraftInput input)
    {
        if (string.IsNullOrWhiteSpace(input.LandId) || input.Residents < 0 || input.Potters < 0 ||
            input.Potters > input.Residents || input.Workers < 0 || input.Clay < 0 || input.Fuel < 0)
            throw new ArgumentException("Check workshop population, land and opening stock.");
        return new(input, new("Apprentice", input.LandId), new(input.Keeper, 0),
            new(input.LandId, input.Residents, Math.Min(input.Workers, input.Residents), new()));
    }

    private static CraftState Record(CraftState state, string actor, string detail) =>
        state with { Ledger = state.Ledger.Add(new(state.Month, actor, detail)) };

    public static CraftState LosePotter(CraftState state)
    {
        if (state.Potters < 1 || state.Resources.Residents == 0) return Record(state, "Household", "No potter left.");
        int survivors = state.Resources.Residents - 1;
        return Record(state with { Potters = state.Potters - 1, Resources = state.Resources with {
            Residents = survivors, Workers = Math.Max(0, state.Resources.Workers - 1) } },
            $"Potter {state.Potters}", "Died. Only trained witnesses retain the method.");
    }

    public static CraftState TryJar(CraftState state, JarTrial trial)
    {
        bool imported = trial.Route == JarRoute.Import;
        bool teacher = trial.Route == JarRoute.Potter;
        bool apprentice = trial.Route == JarRoute.Apprentice;
        string actor = imported ? $"Import from {trial.Origin}" : teacher ? $"Potter {state.Potters}" : state.Pupil.Person;
        string? blocked = trial.Route switch {
            _ when !Enum.IsDefined(trial.Route) => "Unknown method",
            _ when !trial.Access => "Access denied",
            _ when state.Staff < 1 => "No worker available",
            JarRoute.Import when string.IsNullOrWhiteSpace(trial.Origin) => "Declare an external seller",
            JarRoute.Import => null,
            _ when !trial.Kiln => "No kiln",
            JarRoute.Potter when state.Potters == 0 => "No living potter",
            JarRoute.Apprentice when !state.Trained => "No demonstrated method",
            JarRoute.Unreadable => "Translate this recipe first",
            JarRoute.Translation or JarRoute.Mistranslation when !trial.Language => "No shared language",
            JarRoute.Imitation when state.Sales.IsEmpty => "No jar to observe",
            _ when trial.Secret && !teacher => "Guild secret",
            _ when trial.Substitute && state.Shards < 2 => "Need two reclaimed shards",
            _ when !trial.Substitute && state.Clay == 0 => "No clay",
            _ when state.Fuel == 0 => "No fuel",
            _ => null
        };
        if (blocked != null) return Record(state, actor, $"{trial.Route} · {blocked}. Nothing spent.");
        string cost = imported ? "one external jar, one carrier-month" :
            $"{(trial.Substitute ? "two shards" : "one clay")}, one fuel, one kiln-month";
        state = state with { Month = state.Month + 1 };
        if (!imported)
        {
            state = state with { Trials = state.Trials + 1, Fuel = state.Fuel - 1,
                Clay = state.Clay - (trial.Substitute ? 0 : 1), Shards = state.Shards - (trial.Substitute ? 2 : 0) };
            double chance = trial.Route switch {
                JarRoute.Translation => .75, JarRoute.Mistranslation => 0, JarRoute.Imitation => .5,
                JarRoute.Discovery => .25, _ => 1
            };
            double roll = new WorldRandom(unchecked(state.Input.Seed ^ 0x735e9033u ^ (uint)state.Trials)).Next();
            if (roll >= chance)
                return Record(state with { Shards = state.Shards + 1 }, actor,
                    $"{trial.Route} · glaze cracked. Spent {cost}. One shard recovered. Only {actor} observed the failure.");
            bool taught = teacher && trial.Witness && trial.Language && !trial.Secret && state.Staff >= 2;
            state = state with { Trained = state.Trained || !teacher || taught };
            if (!teacher)
                state = state with { Pupil = Practice(state.Pupil, new(StudyRoute.Workshop, Demonstrated: true)).Book };
        }
        string id = $"{state.Input.LandId}/glaze-{state.Sales.Length + 1}";
        var sale = new Custody(state.Month, state.Input.Keeper, state.Input.Keeper, state.Input.LandId, $"Sale · {trial.Route}");
        var jar = new Jar(id, actor, "Waterproof storage", cost, [sale]);
        return Record(state with { Sales = state.Sales.Add(jar) }, actor,
            $"{trial.Route} · sold glazed jar. Spent {cost}. Apprentice method {(state.Trained ? "known" : "unknown")}.");
    }

    public static CraftState Store(CraftState state, string custodian, string place, bool abandon = false)
    {
        if (state.Sales.IsEmpty) return Record(state, "Steward", "No jar yet.");
        var jar = state.Sales[^1];
        var last = jar.Trail[^1];
        if (jar.Lost) return Record(state, "Steward", "Evidence ends at abandonment. Later owner unknown.");
        if (!abandon && (string.IsNullOrWhiteSpace(custodian) || string.IsNullOrWhiteSpace(place)))
            throw new ArgumentException("Name the custodian and place.");
        var step = abandon ? last with { Month = state.Month, Evidence = "Abandoned · last sighting" } :
            new Custody(state.Month, last.Owner, custodian, place, "Stored");
        jar = jar with { Trail = jar.Trail.Add(step), Lost = abandon };
        return Record(state with { Sales = state.Sales.SetItem(state.Sales.Length - 1, jar) },
            step.Custodian, $"{step.Evidence} · {step.Place}");
    }

    public static CraftState Charter(CraftState state, Patron patron)
    {
        if (string.IsNullOrWhiteSpace(patron.Name) || patron.Funds < 0 || patron.Obligation is < 0 or > 10000 ||
            patron.Allies is < 0 or > 10000 || patron.Legitimacy is < 0 or > 10000 || !Enum.IsDefined(patron.Group))
            throw new ArgumentException("Check patron, funds and support.");
        return Record(state with { Sponsor = patron }, patron.Name,
            $"{patron.Group} · allies {patron.Allies}, legitimacy {patron.Legitimacy}, obligations {patron.Obligation}, " +
            $"support {patron.Support}/{patron.Required}. Funds {patron.Funds}. {School(state with { Sponsor = patron })}");
    }

    public static string School(CraftState state) => state.Sponsor switch {
        { Authority: false } => "No authority",
        { Shipment: false } => "Lost shipment · staffing review",
        { Rights: false } => "Teaching rights denied",
        var p when p.Support < p.Required => "Insufficient support",
        { Site: false } => "No site",
        { Language: false } => "No shared language",
        { Funds: < 2 } => "Unfunded upkeep",
        _ when state.Food < 1 => "No food",
        _ when state.Staff < 2 || state.Potters == 0 => "Need teacher and pupil",
        _ => "One funded place"
    };

    public static CraftState Study(CraftState state, SkillMonth task)
    {
        var entry = Practice(state.Pupil, task);
        bool lesson = task.Route == StudyRoute.Instruction;
        string review = School(state);
        if (lesson && review != "One funded place")
            return Record(state with { Month = state.Month + 1, Missed = state.Missed + 1 },
                state.Sponsor.Name, $"{review} · missed lesson.");
        if (entry.Cost > 0 && (state.Staff < 1 || state.Food < 1 || state.Sponsor.Funds < entry.Cost ||
            !state.Sponsor.Authority || !state.Sponsor.Rights || !state.Sponsor.Site))
            return Record(state, state.Pupil.Person, "Needs a worker, food, funds, authority, site and rights.");
        if (task.Route == StudyRoute.VerifiedExperiment && (state.Clay == 0 || state.Fuel == 0))
            return Record(state, state.Pupil.Person, "Needs clay and fuel for the trial.");
        bool experiment = task.Route == StudyRoute.VerifiedExperiment;
        var result = state with {
            Month = state.Month + (task.Route == StudyRoute.Certificate ? 0 : 1),
            Sponsor = state.Sponsor with { Funds = state.Sponsor.Funds - entry.Cost },
            Food = state.Food - (entry.Cost > 0 ? 1 : 0),
            Clay = state.Clay - (experiment ? 1 : 0), Fuel = state.Fuel - (experiment ? 1 : 0),
            Trained = state.Trained || ((lesson || experiment) && task.Success), Pupil = entry.Book
        };
        return Record(result, state.Pupil.Person, FormattableString.Invariant(
            $"{task.Route} · {entry.Reason} · {entry.Book.Specialty} {entry.Change:+0.####;-0.####;0} · aptitude {task.Aptitude}, quality {task.Quality}, paid {entry.Cost}."));
    }
}
