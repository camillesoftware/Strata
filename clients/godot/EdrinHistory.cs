using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;

// Each member is an independent year of one run. Seeking never replays or edits the workshop.
internal sealed class EdrinHistory : IDisposable
{
    private readonly Stream source;
    private readonly int[] offsets;
    internal int First { get; }
    internal int Last => First + offsets.Length - 2;
    private readonly Dictionary<int,VillageYear> recent = new();
    private readonly Queue<int> order = new();

    internal EdrinHistory()
    {
        source = typeof(EdrinHistory).Assembly.GetManifestResourceStream("Strata.Timeline")
            ?? throw new InvalidDataException("Missing Edrin history.");
        try
        {
            using var reader = new BinaryReader(source, System.Text.Encoding.UTF8, true);
            if (!reader.ReadBytes(8).AsSpan().SequenceEqual("EDRIN001"u8) || reader.ReadInt32()!=5062)
                throw new InvalidDataException("Wrong history or seed.");
            First = reader.ReadInt32();
            int count = reader.ReadInt32();
            if (count is < 2 or > 1000) throw new InvalidDataException("Invalid year count.");
            offsets = new int[count+1];
            for (int i=0;i<=count;i++)
            {
                offsets[i] = reader.ReadInt32();
                if (i>0 && offsets[i]<=offsets[i-1]) throw new InvalidDataException("Invalid history order.");
            }
            if (offsets[0]!=source.Position || offsets[^1]!=source.Length)
                throw new InvalidDataException("Incomplete history.");
        }
        catch { source.Dispose(); throw; }
    }

    internal VillageYear Read(int year)
    {
        if (recent.TryGetValue(year, out var known)) return known;
        int n = year-First;
        if ((uint)n >= offsets.Length-1) throw new ArgumentOutOfRangeException(nameof(year));
        source.Position = offsets[n];
        var bytes = new byte[offsets[n+1]-offsets[n]];
        source.ReadExactly(bytes);
        using var gzip = new GZipStream(new MemoryStream(bytes,false),CompressionMode.Decompress);
        var page = JsonSerializer.Deserialize<VillageYear>(gzip);
        if (page == null || page.Year != year || page.Towns.Length == 0)
            throw new InvalidDataException("Unexpected annual record.");
        if (order.Count == 5) recent.Remove(order.Dequeue());
        recent.Add(year,page); order.Enqueue(year);
        return page;
    }
    public void Dispose() => source.Dispose();
}
