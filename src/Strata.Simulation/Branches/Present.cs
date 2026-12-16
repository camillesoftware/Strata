using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using Strata.Contracts;

namespace Strata.Simulation;

public sealed record PresentManifest(int Version, string Rules, string Land, uint Seed, int NaturalDays,
    int HumanYear, int MarketDay, string Digest, bool PlayableOnly);
public sealed record Tenancy(string Room, string Tenant, string Claimant, string Obligation, bool Disputed);
public sealed record ResidentMemory(string Person, string Home, string Job, string Language, string Belief);
public sealed record OpenTrip(string Group, int Day, string Stage, int People, int Food);
public sealed record PlayState(ImmutableArray<ResidentMemory> Residents, ImmutableArray<OpenTrip> Arrivals,
    Tenancy Lease, int Outlet, bool Diverted, int TeacherCount, bool Trained, int ReservedGrain,
    string Controller, string Custodian, int Sequence, bool RelicUnavailable = false);
public sealed record PresentPackage(PresentManifest Manifest, PresentInput Source, PlayState State);

public static partial class Branches
{
    public const string PresentKind = "branch-present", RunKind = "branch-run";
    private const string Rules = "two-banks/1";
    public static string Hash<T>(T value) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    private static MarketState Market(PresentInput input)
    {
        if (string.IsNullOrWhiteSpace(input.LandId) || input.NaturalDays < 0 || input.HumanYear < 0 ||
            input.Residents < 0 || input.Water < 0) throw new InvalidDataException("Check the present date and territory.");
        var market = Settlements.Open(input.MarketSave);
        if (market.Input.LandId != input.LandId || market.Input.Seed != input.Seed || market.Save() != input.MarketSave)
            throw new InvalidDataException("A different settlement owns this market.");
        return market;
    }

    private static T? Optional<T>(string data) where T : class => string.IsNullOrEmpty(data) ? null :
        JsonSerializer.Deserialize<T>(data) ?? throw new InvalidDataException("Missing checkpoint.");

    public static PresentPackage Freeze(PresentInput input, Tenancy? lease = null)
    {
        var market = Market(input);
        var shipment = market.Freight;
        var natural = Optional<NaturalCheckpoint>(input.NaturalSave);
        var founders = Optional<FounderState>(input.FounderSave);
        var craft = Optional<CraftState>(input.CraftSave);
        if (natural != null && (natural.Plan.LandId != input.LandId || natural.State.Day != input.NaturalDays) ||
            founders != null && founders.World.LandId != input.LandId ||
            craft != null && (craft.Input.LandId != input.LandId || craft.Maker != input.Maker ||
                craft.Relic != input.Relic || craft.Magic != input.Magic))
            throw new InvalidDataException("Mixed land, dates or craft history. Freeze matching inputs.");
        var people = ImmutableArray.CreateBuilder<ResidentMemory>();
        var trips = ImmutableArray.CreateBuilder<OpenTrip>();
        if (founders != null)
        {
            var duties = founders.Work.ToLookup(w => w.Person);
            // Founder records describe the arrival date. Resolve later
            // workshop deaths against that roster before projecting memory.
            var roster = founders.Homes.SelectMany(h => h.People).ToArray();
            int losses = roster.Length - input.Residents;
            if (losses < 0 || craft != null && craft.Resources.Residents != input.Residents)
                throw new InvalidDataException("The workshop population and census disagree. Adopt a matching workshop.");
            int lostPotters = Math.Min(losses, craft == null ? 0 : Math.Max(0, craft.Input.Potters - craft.Potters));
            var removed = roster.Where(p => p.Skill == Calling.Pottery).Reverse().Take(lostPotters)
                .Select(p => p.Id).ToHashSet();
            foreach (var person in roster.Reverse())
            {
                if (removed.Count == losses) break;
                removed.Add(person.Id);
            }
            foreach (var home in founders.Homes)
                foreach (var person in home.People)
                {
                    if (removed.Contains(person.Id)) continue;
                    people.Add(new(person.Id, home.Id, string.Join(", ", duties[person.Id].Select(w =>
                        $"{w.Job} {w.Hours}h + {w.Duties}h")), person.Language, person.Belief));
                }
            foreach (var trip in founders.Journeys.Where(t => t.Stage is JourneyStage.Travelling or
                JourneyStage.Returning or JourneyStage.Waiting))
                trips.Add(new(trip.Wave.Name, trip.EntryDay, trip.Stage.ToString(), trip.Living, trip.RemainingFood));
        }
        string homeName = people.Count > 0 ? people[0].Home : market.Keeper;
        var lastJar = craft?.Sales.LastOrDefault();
        bool elsewhere = lastJar != null && (lastJar.Lost || lastJar.Trail.IsDefaultOrEmpty ||
            !new[] { "Sanctuary", "Sanctuary store", "Vault" }.Contains(lastJar.Trail[^1].Place.Trim(), StringComparer.OrdinalIgnoreCase));
        lease ??= new("Sanctuary store", homeName, founders?.Homes.FirstOrDefault()?.Claim ?? shipment.Title,
            "Keep the grain dry", input.Residents > 0 && shipment.Title != homeName);
        var state = new PlayState(people.ToImmutable(), trips.ToImmutable(), lease, natural?.State.Outlet ?? -1,
            natural?.State.Shifted == true || shipment.Diversion > 0, craft?.Potters ?? market.Input.Potters,
            craft?.Trained ?? false, shipment.ReserveDays * 10, shipment.Mode.ToString(),
            shipment.Custodian, shipment.Revision, elsewhere);
        return Seal(input, state, shipment.Day, false);
    }

    private static PresentPackage Seal(PresentInput source, PlayState state, int day, bool playableOnly) => new(
        new(1, Rules, source.LandId, source.Seed, source.NaturalDays, source.HumanYear, day,
            Hash(new { source, state, day, playableOnly }), playableOnly), source, state);

    // Only the necessary settlement commands, current household, water and skill
    // projections cross the player boundary. Author histories never cross it.
    public static PresentPackage ExportPlayer(PresentPackage present)
    {
        Verify(present);
        var market = Market(present.Source);
        var clean = new MarketState(market.Input with { Origin = "settlement" }, market.Freight, market.Shop.Form);
        foreach (var order in market.Shop.Orders)
            if (!clean.Shop.Try(order)) throw new InvalidDataException("Workshop could not be exported.");
        var source = present.Source with
        {
            Origin = "present",
            CraftSave = "",
            FounderSave = "",
            NaturalSave = "",
            MarketSave = clean.Save()
        };
        return Seal(source, present.State, market.Freight.Day, true);
    }

    public static void Verify(PresentPackage package)
    {
        if (package is not { Manifest: { Version: 1, Rules: Rules }, Source: { }, State: { Lease: { } } } ||
            package.State.Residents.IsDefault || package.State.Arrivals.IsDefault ||
            string.IsNullOrWhiteSpace(package.State.Lease.Room))
            throw new InvalidDataException("Incomplete present or incompatible rules.");
        var source = package.Source;
        var market = Market(source);
        if (package.Manifest.PlayableOnly && (source.FounderSave != "" || source.CraftSave != "" ||
            source.NaturalSave != "" || source.Origin != "present" || market.Input.Origin != "settlement"))
            throw new InvalidDataException("Author history in a player package.");
        if (package.State.Sequence != market.Freight.Revision || package.State.Custodian != market.Freight.Custodian ||
            package.State.Controller != market.Freight.Mode.ToString() ||
            package.Manifest != Seal(source, package.State, market.Freight.Day, package.Manifest.PlayableOnly).Manifest)
            throw new InvalidDataException("Present checksum or freight position differs.");
    }
}
