using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Strata.Core;
using Strata.Contracts;

namespace Strata.Storage;

public static class PhysicalFile
{
    private const int Limit = 32 * 1024 * 1024;
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        MaxDepth = 16,
        Converters = { new PositionConverter() }
    };

    private sealed class PositionConverter : JsonConverter<Position>
    {
        public override Position Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            using var point = JsonDocument.ParseValue(ref reader);
            var root = point.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("lat", out var lat) ||
               !root.TryGetProperty("lon", out var lon) || lat.ValueKind != JsonValueKind.Number || lon.ValueKind != JsonValueKind.Number)
                throw new JsonException("Missing or invalid survey coordinates.");
            return new(lat.GetDouble(), lon.GetDouble());
        }

        public override void Write(Utf8JsonWriter writer, Position value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WritePropertyName("lat");
            writer.WriteRawValue(Geography.Coordinate(value.Lat));
            writer.WritePropertyName("lon");
            writer.WriteRawValue(Geography.Coordinate(value.Lon));
            writer.WriteEndObject();
        }
    }

    private sealed record Header(uint Seed, Position Center);

    // Only canonical, unmodified v1 output is eligible for this migration check.
    // Regenerate from the small header. Never bind untrusted grid arrays to a view.
    public static Survey Open(string path, Func<uint, Position, Survey> generate)
    {
        using var file = File.OpenRead(path);
        if (file.Length is <= 0 or > Limit) throw new InvalidDataException("Invalid physical survey size.");
        var bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        var header = JsonSerializer.Deserialize<Header>(bytes, Options) ?? throw new InvalidDataException("Missing header.");
        var survey = generate(header.Seed, header.Center);
        if (!bytes.AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(survey, Options)))
            throw new InvalidDataException("This file differs from a canonical v1 physical survey. Keep the original and check its version.");
        return survey;
    }

    internal static byte[] Encode(Survey survey) => JsonSerializer.SerializeToUtf8Bytes(survey, Options);

    public static void Publish(string path, Survey survey)
    {
        if (survey.Format != "strata-physical" || survey.Version != 1)
            throw new InvalidDataException("Only original v1 surveys can be saved in this format.");
        PublishBytes(path, Encode(survey));
    }

    internal static void PublishBytes(string path, byte[] bytes, Action? beforeMove = null)
    {
        string destination = Path.GetFullPath(path);
        string stage = Path.Combine(Path.GetDirectoryName(destination)!, $".strata-{Guid.NewGuid():N}.tmp");
        bool created = false;
        try
        {
            using (var output = new FileStream(stage, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                created = true;
                output.Write(bytes);
                output.Flush(true);
                output.Position = 0;
                byte[] check = new byte[bytes.Length];
                output.ReadExactly(check);
                if (!bytes.AsSpan().SequenceEqual(check)) throw new IOException("Physical survey verification failed.");
            }
            beforeMove?.Invoke();
            File.Move(stage, destination, false);
            created = false;
        }
        finally
        {
            if (created) File.Delete(stage);
        }
    }
}
