using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Strata.Contracts;
using Strata.Core;

namespace Strata.Storage;

// The container has two fixed components and no member paths. There is
// nothing to extract, resolve from the author's machine, or execute.
public sealed class SurveyPackage
{
    private const int Prefix = 12, Digest = 32, MaxHeader = 128 * 1024, MaxLand = 32 * 1024 * 1024;
    private static ReadOnlySpan<byte> Magic => "STRATA01"u8;
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
        MaxDepth = 12,
        Converters = { new JsonStringEnumConverter<SurveyMode>(null, false), new JsonStringEnumConverter<TerrainField>(null, false) }
    };

    private readonly PhysicalManifest manifest;
    private readonly byte[] physical;
    private readonly Survey land;
    public SurveyMode Mode { get; }
    public Survey? VisibleLand => Mode == SurveyMode.Discovery ? null : land;
    public DateTimeOffset Created => manifest.CreatedUtc;
    public string? PhysicalHash => Mode == SurveyMode.Discovery ? null : manifest.Sha256;
    public SurveyDraft? EditableDraft() => Mode == SurveyMode.WorldBuilder ? SurveyDraft.Restore(manifest.Setup) : null;
    public bool ProtectCoast => manifest.Setup.ProtectCoast;
    public static string SuggestName() => $"survey-{Guid.NewGuid():N}.strata";

    private SurveyPackage(PhysicalManifest header, Survey terrain, byte[] payload, SurveyMode viewer)
    {
        if (!Enum.IsDefined(viewer) || !Enum.IsDefined(header.Mode)) throw new InvalidDataException("Unsupported visibility.");
        manifest = header;
        land = terrain;
        physical = payload;
        Mode = (SurveyMode)Math.Min((int)viewer, (int)header.Mode);
    }

    private static PhysicalManifest Describe(Survey terrain, SurveyPlan setup, SurveyMode ceiling,
        DateTimeOffset created, byte[] bytes) =>
        new("strata-survey", 1, "physical", "strata.base", 1, 1, terrain.PlanetVersion, terrain.Version, ceiling,
            created, terrain.Id, terrain.Width, terrain.Rows, terrain.CellKm, terrain.BufferKm, terrain.Projection,
            "m", "1000 m3/year", bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes)), setup);

    public static SurveyPackage Create(SurveyPlan setup, SurveyMode mode, Func<uint, Position, TerrainRules, Survey> generate)
    {
        var draft = SurveyDraft.Restore(setup);
        var copy = draft.Capture(setup.Seed, setup.Center);
        var terrain = generate(copy.Seed, copy.Center, draft.Snapshot());
        var data = PhysicalFile.Encode(terrain);
        return new(Describe(terrain, copy, mode, DateTimeOffset.UtcNow, data), terrain, data, mode);
    }

    public static SurveyPackage FromOriginal(string path, SurveyMode viewer, Func<uint, Position, Survey> generate)
    {
        var terrain = PhysicalFile.Open(path, generate);
        var setup = new SurveyDraft().Capture(terrain.Seed, terrain.Center);
        var data = PhysicalFile.Encode(terrain);
        return new(Describe(terrain, setup, viewer, DateTimeOffset.UtcNow, data), terrain, data, viewer);
    }

    public void Save(string path) => PhysicalFile.PublishBytes(path, Encode());

    internal byte[] Encode()
    {
        // A less privileged view can never re-export a more privileged ceiling.
        var header = JsonSerializer.SerializeToUtf8Bytes(manifest with { Mode = Mode }, Options);
        if (header.Length > MaxHeader || physical.Length > MaxLand) throw new InvalidDataException("Package exceeds the supported size.");
        byte[] buffer = new byte[Prefix + header.Length + physical.Length + Digest];
        Magic.CopyTo(buffer);
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(8), header.Length);
        header.CopyTo(buffer, Prefix);
        physical.CopyTo(buffer, Prefix + header.Length);
        SHA256.HashData(buffer.AsSpan(0, buffer.Length - Digest), buffer.AsSpan(buffer.Length - Digest));
        return buffer;
    }

    public static SurveyPackage Open(string path, SurveyMode viewer, Func<uint, Position, TerrainRules, Survey> generate,
        Func<uint, Position, TerrainRules, int, int, Survey>? generateSized = null)
    {
        using var file = File.OpenRead(path);
        if (file.Length < Prefix + Digest + 2 || file.Length > Prefix + Digest + MaxHeader + MaxLand)
            throw new InvalidDataException("Invalid package length.");
        byte[] buffer = new byte[file.Length];
        file.ReadExactly(buffer);
        return Decode(buffer, viewer, generate, generateSized);
    }

    internal static SurveyPackage Decode(byte[] buffer, SurveyMode viewer, Func<uint, Position, TerrainRules, Survey> generate,
        Func<uint, Position, TerrainRules, int, int, Survey>? generateSized)
    {
        if (buffer.Length < Prefix + Digest + 2 || buffer.Length > Prefix + Digest + MaxHeader + MaxLand)
            throw new InvalidDataException("Invalid package length.");
        var content = buffer.AsSpan(0, buffer.Length - Digest);
        if (!content[..8].SequenceEqual(Magic) || !buffer.AsSpan(content.Length).SequenceEqual(SHA256.HashData(content)))
            throw new InvalidDataException("Unknown package or damaged checksum.");
        int size = BinaryPrimitives.ReadInt32LittleEndian(content[8..]);
        if (size is < 1 or > MaxHeader || size >= content.Length - Prefix)
            throw new InvalidDataException("Invalid manifest length.");
        var header = content.Slice(Prefix, size);
        var payload = content[(Prefix + size)..];
        var meta = JsonSerializer.Deserialize<PhysicalManifest>(header, Options) ?? throw new InvalidDataException("Missing manifest.");
        if (meta.Format != "strata-survey" || meta.State != "physical" || meta.Version != 1 || meta.RulesVersion != 1 ||
           meta.Content != "strata.base" || meta.ContentVersion != 1 || meta.PlanetVersion != (meta.Setup.Evolved ? 2 : 1))
            throw new InvalidDataException("Requires the supported physical rules and base content.");
        if (meta.Bytes != payload.Length || meta.Bytes > MaxLand || meta.Sha256 != Convert.ToHexStringLower(SHA256.HashData(payload)))
            throw new InvalidDataException("Damaged physical component.");
        var draft = SurveyDraft.Restore(meta.Setup);
        // Restrict allocations to verified physical layouts. V1 retains its wire format.
        var rules = draft.Snapshot();
        var terrain = (meta.PhysicalVersion, meta.Width, meta.Rows) switch
        {
            (1, 400, 200) => generate(meta.Setup.Seed, meta.Setup.Center, rules),
            (2, 400, 200) when rules.Evolved => generate(meta.Setup.Seed, meta.Setup.Center, rules),
            (2, 200, 140) or (2, 600, 400) when generateSized != null =>
                generateSized(meta.Setup.Seed, meta.Setup.Center, rules, meta.Width, meta.Rows),
            _ => throw new InvalidDataException("Unsupported physical version or dimensions.")
        };
        var expected = PhysicalFile.Encode(terrain);
        var verified = Describe(terrain, meta.Setup, meta.Mode, meta.CreatedUtc, expected);
        if (!payload.SequenceEqual(expected) || !header.SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(verified, Options)))
            throw new InvalidDataException("Manifest, terrain or region identity differs from verified data.");
        return new(verified, terrain, expected, viewer);
    }
}
