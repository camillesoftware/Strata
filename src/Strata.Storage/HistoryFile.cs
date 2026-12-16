using System.Security.Cryptography;
using System.Text.Json;

namespace Strata.Storage;

// Strict bounded data envelope. Only a caller-selected contract may be read.
// PhysicalFile stages, flushes, verifies bytes and publishes exclusively.
public static class HistoryFile
{
    private const int Limit = 32 * 1024 * 1024;
    private sealed record Header<T>(string Format, int Version, string Kind, T Body);
    private static readonly JsonSerializerOptions Options = new()
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 32
    };
    public static void Save<T>(string path, string kind, T body, Action? beforePublication = null)
    {
        var content = JsonSerializer.SerializeToUtf8Bytes(new Header<T>("strata.history", 1, kind, body), Options);
        if (content.Length + 32 > Limit) throw new InvalidDataException("History exceeds the local checkpoint limit.");
        byte[] bytes = new byte[content.Length + 32];
        content.CopyTo(bytes, 0);
        SHA256.HashData(content, bytes.AsSpan(content.Length));
        PhysicalFile.PublishBytes(path, bytes, beforePublication);
    }

    public static T Read<T>(string path, string kind)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length is <= 32 or > Limit) throw new InvalidDataException("Invalid history size.");
        byte[] bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        var content = bytes.AsSpan(0, bytes.Length - 32);
        if (!bytes.AsSpan(content.Length).SequenceEqual(SHA256.HashData(content)))
            throw new InvalidDataException("Damaged history checksum.");
        var data = JsonSerializer.Deserialize<Header<T>>(content, Options);
        if (data == null || data.Body == null || data.Format != "strata.history" || data.Version != 1 || data.Kind != kind ||
            !content.SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(data, Options)))
            throw new InvalidDataException("Incompatible history. Check the type, version and required content.");
        return data.Body;
    }
}
