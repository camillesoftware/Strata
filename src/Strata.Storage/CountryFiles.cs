using System.Text.Json;

namespace Strata.Storage;

// Checkpoints use the same bounded history envelope as other chapters.
// Only final .country files participate. A crash can leave an unpublished .tmp.
public static class CountryFiles
{
    public static string Publish<T>(string folder, string id, int sequence, string kind, T copy,
        Action? beforePublication = null) where T : class
    {
        if (!Guid.TryParseExact(id, "N", out _) || sequence < 1)
            throw new ArgumentException("Invalid country checkpoint name.");
        var name = Path.Combine(Path.GetFullPath(folder), $"{id}-{sequence:D5}.country");
        if (!File.Exists(name)) HistoryFile.Save(name, kind, copy, beforePublication);
        // A retry after a lost acknowledgement may find the completed write.
        if (!EqualityComparer<T>.Default.Equals(HistoryFile.Read<T>(name, kind), copy))
            throw new InvalidDataException("Checkpoint differs. Keep the damaged copy and recover a verified file.");
        return name;
    }

    public static (string Path, T Value, int Rejected) Latest<T>(string folder, Func<string, T?> verify)
        where T : class
    {
        int rejected = 0;
        var candidates = new DirectoryInfo(folder).EnumerateFiles("*.country", new EnumerationOptions
            { AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = false })
            .OrderByDescending(f => f.LastWriteTimeUtc).ThenByDescending(f => f.Name, StringComparer.Ordinal);
        foreach (var file in candidates)
        {
            try
            {
                var value = verify(file.FullName);
                if (value != null) return (file.FullName, value, rejected);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or
                ArgumentException or JsonException or OverflowException or NotSupportedException)
            {
                rejected++;
            }
        }
        throw new InvalidDataException($"No verified checkpoint for this land. {rejected} unreadable or invalid files retained. Check the folder or open the matching country.");
    }
}
