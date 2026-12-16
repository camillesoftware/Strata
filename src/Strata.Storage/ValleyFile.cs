using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using Strata.Contracts;

namespace Strata.Storage;

public sealed record ValleyCopy(SurveyPackage Parent, ValleyPlan Plan, ValleyResult Result);

public static class ValleyFile
{
    // Fixed layout: versioned magic, manifest size, canonical JSON,
    // self-contained verified parent, SHA-256 over all preceding bytes.
    private const int Prefix = 12, Digest = 32, MaxHeader = 32768, MaxLength = 34 * 1024 * 1024;
    private static ReadOnlySpan<byte> Magic => "SVALLEY1"u8;
    public const string FirstEffect = "Creation · before the first day";
    private sealed record Header(string ParentId, string ParentHash, string Effective, ValleyPlan Plan, string ResultHash, string WaterHash);
    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    private static byte[] Describe(SurveyPackage parent, ValleyPlan plan, ValleyResult result) =>
        JsonSerializer.SerializeToUtf8Bytes(new Header(parent.VisibleLand!.Id, parent.PhysicalHash!, FirstEffect,
            plan, Hash(PhysicalFile.Encode(result.Land)), Hash(JsonSerializer.SerializeToUtf8Bytes(result.Balances))));

    private static ValleyResult Replay(SurveyPackage parent, ValleyPlan plan, Func<Survey, TerrainRules, ValleyPlan, ValleyResult> solve)
    {
        var rules = parent.EditableDraft()?.Snapshot() ?? throw new InvalidDataException("Choose a World builder survey for valley edits.");
        return solve(parent.VisibleLand!, rules, plan);
    }

    public static void Save(string path, SurveyPackage parent, ValleyPlan plan, Func<Survey, TerrainRules, ValleyPlan, ValleyResult> solve)
    {
        var result = Replay(parent, plan, solve);
        var header = Describe(parent, plan, result);
        if (header.Length > MaxHeader) throw new InvalidDataException("Too many edits. Save a shorter draft.");
        var source = parent.Encode();
        byte[] data = new byte[Prefix + header.Length + source.Length + Digest];
        Magic.CopyTo(data);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(8), header.Length);
        header.CopyTo(data, Prefix);
        source.CopyTo(data, Prefix + header.Length);
        SHA256.HashData(data.AsSpan(0, data.Length - Digest), data.AsSpan(data.Length - Digest));
        PhysicalFile.PublishBytes(path, data);
    }

    public static ValleyCopy Open(string path, SurveyMode viewer, Func<uint, Position, TerrainRules, Survey> generate,
        Func<uint, Position, TerrainRules, int, int, Survey> sized, Func<Survey, TerrainRules, ValleyPlan, ValleyResult> solve)
    {
        if (viewer != SurveyMode.WorldBuilder) throw new InvalidDataException("Switch to World builder to open a valley variant.");
        using var file = File.OpenRead(path);
        if (file.Length <= Prefix + Digest || file.Length > MaxLength)
            throw new InvalidDataException("Invalid variant size. Choose a verified copy.");
        byte[] bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        var content = bytes.AsSpan(0, bytes.Length - Digest);
        if (!content[..8].SequenceEqual(Magic) || !bytes.AsSpan(content.Length).SequenceEqual(SHA256.HashData(content)))
            throw new InvalidDataException("Variant version or checksum differs. Choose a verified copy.");
        int size = BinaryPrimitives.ReadInt32LittleEndian(content[8..]);
        if (size is < 1 or > MaxHeader || size >= content.Length - Prefix)
            throw new InvalidDataException("Invalid variant manifest. Choose another copy.");
        var manifest = content.Slice(Prefix, size);
        var header = JsonSerializer.Deserialize<Header>(manifest, new JsonSerializerOptions
        {
            RespectRequiredConstructorParameters = true,
            RespectNullableAnnotations = true,
            AllowDuplicateProperties = false,
            MaxDepth = 8
        });
        if (header?.Plan == null) throw new InvalidDataException("Missing valley plan. Choose another copy.");
        var parent = SurveyPackage.Decode(content[(Prefix + size)..].ToArray(), viewer, generate, sized);
        var result = Replay(parent, header.Plan, solve);
        if (!manifest.SequenceEqual(Describe(parent, header.Plan, result)))
            throw new InvalidDataException("Parent, edits or water budget differ. Keep the current draft and choose another copy.");
        return new(parent, header.Plan, result);
    }
}
