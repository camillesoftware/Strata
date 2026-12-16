using System.Text.Json;
using Strata.Contracts;
using Strata.Core;

namespace Strata.Simulation;

public enum StartingLayer { Physical, Natural, Civilized, Playable, Scenario }
public enum GameKind { Resident, Settlement }
public sealed record ScenarioCard(string Name, string Base, int Columns, int Rows, int NaturalYears, int HumanYears,
    int ReferenceYears, uint Weather, int Rain, bool Magic, int DeclineYears, string[] Changes, string[] Excluded)
{
    public static readonly string[] Choices = ["Valley survey", "Two banks", "Long history", "Age of magic"];
    public static ScenarioCard Default(int index, uint seed) => index switch
    {
        0 => new(Choices[0], Choices[0], 25, 20, 1, 0, 0, seed, 100, false, 0, [], []),
        1 => new(Choices[1], Choices[1], 200, 140, 50, 120, 0, seed, 100, false, 0, [], []),
        2 => new(Choices[2], Choices[2], 600, 400, 500, 300, 100, seed, 100, false, 0, [], []),
        3 => new(Choices[3], Choices[3], 400, 200, 50, 250, 0, seed, 100, true, 250, [], []),
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };
    public ScenarioCard Edit(string name, uint weather, int rain, int years, bool magic)
    {
        var original = Default(Array.IndexOf(Choices, Base), weather);
        var edits = new List<string>();
        if (rain != original.Rain) edits.Add($"Rain {rain}%");
        if (years != original.NaturalYears) edits.Add($"Natural years {years}");
        if (magic != original.Magic) edits.Add(magic ? "Magic enabled" : "Magic disabled");
        if (weather != Weather || Changes.Any(x => x.StartsWith("Weather "))) edits.Add($"Weather {weather}");
        var copy = this with
        {
            Name = name.Trim(),
            Weather = weather,
            Rain = rain,
            NaturalYears = years,
            Magic = magic,
            DeclineYears = magic ? original.DeclineYears : 0,
            Changes = edits.ToArray(),
            Excluded = original.Magic && !magic ? ["Creature supply and decline"] : []
        };
        copy.Validate();
        return copy;
    }
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 64 || !Choices.Contains(Base) ||
            Rain is < 0 or > 300 || NaturalYears is < 0 or > 1000 || Changes == null || Excluded == null ||
            Changes.Length > 8 || Excluded.Length > 8 || Changes.Concat(Excluded).Any(x => string.IsNullOrEmpty(x) || x.Length > 128))
            throw new InvalidDataException("Use a named preset, 0–1000 years and 0–300% rain.");
        var source = Default(Array.IndexOf(Choices, Base), Weather);
        if ((Columns, Rows, HumanYears, ReferenceYears) != (source.Columns, source.Rows, source.HumanYears, source.ReferenceYears) ||
            DeclineYears != (Magic ? source.DeclineYears : 0)) throw new InvalidDataException("Inconsistent preset dates or extent. Restore the original preset.");
    }
    public string Describe() => $"{Name} · from {Base} · {Columns} × {Rows} km · {NaturalYears} natural, {HumanYears} human, {ReferenceYears} reference years\nWeather {Weather} · rain {Rain}% · magic {(Magic ? "on" : "off")} · decline {DeclineYears} years\nOverrides · {string.Join(", ", Changes.DefaultIfEmpty("none"))}\nExcluded · {string.Join(", ", Excluded.DefaultIfEmpty("none"))}";
}

public sealed record LandRecipe(SurveyPlan Setup, int Width, int Rows, ValleyPlan? Edits, string Hash);
public sealed record WorldKit(int Version, string Content, StartingLayer Layer, LandRecipe Land,
    NaturalCheckpoint? Nature, FounderScenario? Founding, int HumanDay, string? Trade, PresentPackage? Play, ScenarioCard? Preset)
{
    public const string Kind = "strata-world-kit";
    public string Dependencies => Layer switch
    {
        StartingLayer.Physical => "physical terrain only",
        StartingLayer.Natural => "terrain + natural rules v1",
        StartingLayer.Civilized => "terrain + natural rules + founders + economy v1",
        StartingLayer.Playable => "terrain + clean playable present v1",
        _ => "terrain + scenario rules v1"
    };
    public static WorldKit Pack(StartingLayer layer, LandRecipe land, NaturalCheckpoint? nature = null,
        FounderState? people = null, MarketState? trade = null, PresentPackage? present = null, ScenarioCard? preset = null)
    {
        bool civil = layer == StartingLayer.Civilized;
        var kit = new WorldKit(1, "strata.base/1", layer, land, civil || layer == StartingLayer.Natural ? nature : null,
            civil ? people?.Scenario : null, civil ? people?.HumanDay ?? 0 : 0, civil ? trade?.Save() : null,
            layer == StartingLayer.Playable && present != null ? Branches.ExportPlayer(present) : null,
            layer == StartingLayer.Scenario ? preset : null);
        kit.Validate();
        return kit;
    }

    public void Validate()
    {
        if (Version != 1 || Content != "strata.base/1" || !Enum.IsDefined(Layer) || Land?.Setup == null ||
           (Land.Width, Land.Rows) is not ((200, 140) or (400, 200) or (600, 400)) || Land.Hash?.Length != 64)
            throw new InvalidDataException("Unsupported world version, dimensions or content. Use strata.base/1.");
        bool civil = Layer == StartingLayer.Civilized;
        if ((Nature != null) != (civil || Layer == StartingLayer.Natural) || (Founding != null) != civil ||
            (Trade != null) != civil || (civil ? HumanDay is < 1 or > 43200 : HumanDay != 0) ||
            (Play != null) != (Layer == StartingLayer.Playable) || (Preset != null) != (Layer == StartingLayer.Scenario))
            throw new InvalidDataException("Wrong starting layers. Export again from a compatible trial.");
        Preset?.Validate();
        if (Play != null)
        {
            if (!Play.Manifest.PlayableOnly) throw new InvalidDataException("Use a clean playable present.");
            Branches.Verify(Play);
        }
    }

    public OpenWorld Open(GameKind game)
    {
        Validate();
        if (!Enum.IsDefined(game)) throw new InvalidDataException("Choose a supported game.");
        var plan = Land.Setup;
        var rules = SurveyDraft.Restore(plan).Snapshot();
        var parent = Territory.PreviewSized(plan.Seed, plan.Center, rules, Land.Width, Land.Rows);
        var variant = Land.Edits == null ? null : ValleyEditor.Solve(parent, rules, Land.Edits);
        var ground = variant?.Land ?? parent;
        if (Branches.Hash(ground) != Land.Hash) throw new InvalidDataException("Physical identity changed. Check rules, seed and terrain edits.");
        if (Play != null && (Play.Manifest.Land != ground.Id || Play.Manifest.Seed != ground.Seed ||
            game == GameKind.Settlement)) throw new InvalidDataException("For settlement play, choose the matching physical or civilized package.");
        NaturalRun? run = null;
        if (Nature != null)
        {
            if (NaturalRun.From(ground, Nature.Plan.Cell, Nature.Plan.Rules) != Nature.Plan)
                throw new InvalidDataException("Natural record references different ground.");
            run = NaturalRun.Resume(Nature);
        }
        FounderState? founders = null;
        MarketState? market = null;
        if (Founding != null)
        {
            founders = Founders.Preview(run!.Arrival, Founding, HumanDay);
            market = Settlements.Open(Trade!);
            if (!founders.Accepted || market.Input != Community(founders))
                throw new InvalidDataException("Founders or market belong to another starting date.");
        }
        if (Preset != null)
        {
            int cell = Array.FindIndex(ground.Data.Timber, n => n > 60);
            if (cell < 0) cell = ground.Data.Length / 2;
            run = new(NaturalRun.From(ground, cell, new(Preset.Weather, Preset.Rain)));
            run.Advance(Preset.NaturalYears * 360, 16);
            if (Preset.HumanYears > 0) founders = Founders.Begin(run.Arrival);
        }
        return new(ground, variant, run, founders, market, game, game == GameKind.Resident && (Play?.Source.Magic ?? Preset?.Magic ?? false));
    }

    public static CommunityInput Community(FounderState f) => new(f.World.LandId, f.World.Seed,
        f.Residents, f.Food, f.Potters, f.World.Water, f.World.Soil, f.Origin);
}

public sealed record OpenWorld(Survey Terrain, ValleyResult? Variant, NaturalRun? Natural, FounderState? Founders,
    MarketState? Market, GameKind Game, bool Magic);
