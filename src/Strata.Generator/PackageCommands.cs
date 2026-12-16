using System.Text.Json;
using System.Text.Json.Serialization;
using Strata.Contracts;
using Strata.Core;
using Strata.Diagnostics;
using Strata.Simulation;
using Strata.Storage;

internal static class PackageCommands
{
    private sealed record Edit(TerrainField Field, string Operation, int? Value = null, int? Min = null, int? Max = null, uint? Seed = null, int? Order = null);
    private sealed record Recipe(bool ProtectCoast, Edit[] Edits);
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter<TerrainField>(null, false) }
    };

    private static SurveyDraft ReadRecipe(string path)
    {
        using var input = File.OpenRead(path);
        if (input.Length > 128 * 1024) throw new InvalidDataException("Recipe too large.");
        var recipe = JsonSerializer.Deserialize<Recipe>(input, Json) ?? throw new InvalidDataException("Missing recipe.");
        if (recipe.Edits.Length > 512) throw new InvalidDataException("Too many edits.");
        var draft = new SurveyDraft(recipe.ProtectCoast);
        foreach (var e in recipe.Edits)
        {
            if (e == null) throw new InvalidDataException("Missing edit.");
            switch ((e.Operation, e.Value, e.Min, e.Max, e.Seed, e.Order))
            {
                case ("World" or "Pin", int value, null, null, null, null):
                    draft.Set(e.Field, value, e.Operation == "Pin"); break;
                case ("Lock", null, null, null, null, null):
                    if (draft[e.Field].Locked) throw new InvalidOperationException("Field already locked.");
                    draft.ToggleLock(e.Field); break;
                case ("Range", null, int min, int max, uint seed, int order):
                    draft.AddRange(e.Field, min, max, seed, order); break;
                default: throw new InvalidDataException("Invalid or incomplete edit.");
            }
        }
        return draft;
    }

    private static void Inspect(SurveyPackage package)
    {
        string mode = package.Mode.ToString();
        var land = package.VisibleLand;
        if (land == null)
        {
            Console.WriteLine(JsonSerializer.Serialize(new { mode, state = "physical", version = 1, content = "strata.base", created = package.Created }, Json));
            return;
        }
        WaterBudget.Check(land.Data);
        var result = new Dictionary<string, object?>
        {
            ["mode"] = mode,
            ["state"] = "physical",
            ["version"] = 1,
            ["content"] = "strata.base",
            ["created"] = package.Created,
            ["id"] = land.Id,
            ["physicalVersion"] = land.Version,
            ["width"] = land.Width,
            ["rows"] = land.Rows,
            ["center"] = land.Center,
            ["cellKm"] = land.CellKm,
            ["bufferKm"] = land.BufferKm,
            ["sha256"] = package.PhysicalHash,
            ["sites"] = land.Sites.Length,
            ["corridors"] = land.Routes.Length,
            ["residents"] = 0,
            ["start"] = land.Start
        };
        if (package.EditableDraft() is SurveyDraft draft)
        {
            result["fields"] = draft.Capture(land.Seed, land.Center).Fields;
            result["protectCoast"] = draft.ProtectCoast;
        }
        Console.WriteLine(JsonSerializer.Serialize(result, Json));
    }

    public static int Execute(string[] args)
    {
        bool region = args[0] == "--region";
        bool export = region || args[0] == "--pack";
        if ((region ? args.Length != 7 : export ? args.Length is not (4 or 5) : args.Length != 3) ||
            !Enum.TryParse<SurveyMode>(args[1], out var mode) || !Enum.IsDefined(mode) || args[1] != mode.ToString())
            throw new ArgumentException("Use --region MODE SEED LAT LON COLUMNSxROWS NEW.strata, --pack MODE ORIGINAL.json NEW.strata [RECIPE.json] or --inspect MODE FILE.strata. Modes are Discovery, Selection and WorldBuilder.");
        try
        {
            if (!export)
            {
                Inspect(SurveyPackage.Open(args[2], mode, Territory.Preview, Territory.PreviewSized));
                return 0;
            }
            string destination = region ? args[6] : args[3];
            if (File.Exists(destination)) throw new IOException("Occupied destination.");
            if (args.Length == 5 && mode != SurveyMode.WorldBuilder)
                throw new InvalidOperationException("Only WorldBuilder can apply a recipe.");
            var draft = args.Length == 5 ? ReadRecipe(args[4]) : new SurveyDraft();
            var package = region ? GenerateRegion(args, mode) : args.Length == 4 ? SurveyPackage.FromOriginal(args[2], mode, Territory.Generate) :
                Edited(args[2], draft);
            package.Save(destination);
            Console.WriteLine("Physical survey saved.");
            if (package.VisibleLand is { Start: null }) Console.WriteLine("No connected start. The land is valid.");
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or
            InvalidOperationException or InvalidDataException or ArgumentException or NotSupportedException or FormatException or OverflowException)
        {
            string reason = ex switch
            {
                InvalidDataException => ex.Message,
                InvalidOperationException when export && mode == SurveyMode.WorldBuilder => ex.Message,
                ArgumentException or FormatException or OverflowException when region => "Check the unsigned seed, latitude and longitude.",
                ArgumentException when export => "Check edit bounds, order and preset restrictions.",
                JsonException => "Invalid or incomplete metadata.",
                _ => "Check the source file, access and available disk space."
            };
            Console.Error.WriteLine(export ? $"Save failed. {reason} Choose a new destination or retry with a verified source." :
                $"Open failed. {reason} Keep this file and open a verified copy.");
            return 1;
        }
    }

    private static SurveyPackage GenerateRegion(string[] args, SurveyMode mode)
    {
        var (columns, rows) = args[5] switch
        {
            "200x140" => (200, 140),
            "400x200" => (400, 200),
            "600x400" => (600, 400),
            _ => throw new InvalidDataException("Use an extent of 200x140, 400x200 or 600x400.")
        };
        uint seed = uint.Parse(args[2], System.Globalization.NumberStyles.None);
        var center = new Position(double.Parse(args[3], System.Globalization.NumberStyles.Float), double.Parse(args[4], System.Globalization.NumberStyles.Float));
        var plan = new SurveyDraft().Capture(seed, center);
        return SurveyPackage.Create(plan, mode, (s, c, rules) => Territory.PreviewSized(s, c, rules, columns, rows));
    }

    private static SurveyPackage Edited(string path, SurveyDraft draft)
    {
        var original = PhysicalFile.Open(path, Territory.Generate);
        return SurveyPackage.Create(draft.Capture(original.Seed, original.Center), SurveyMode.WorldBuilder, Territory.Preview);
    }
}
