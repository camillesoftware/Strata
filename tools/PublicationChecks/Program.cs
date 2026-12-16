using System.Reflection;
using System.Security.Cryptography;
using Strata.Storage;

// Keep the injection point internal. Exercise the compiled storage assembly.
var method = typeof(PhysicalFile).GetMethod("PublishBytes", BindingFlags.NonPublic | BindingFlags.Static,
    [typeof(string), typeof(byte[]), typeof(Action)]) ?? throw new MissingMethodException("PhysicalFile.PublishBytes");
var publish = method.CreateDelegate<Action<string, byte[], Action?>>();
var root = Directory.CreateTempSubdirectory("strata-publication-");
var original = Path.Combine(root.FullName, "original.strata");
var previous = Path.Combine(root.FullName, "previous.strata");
var target = Path.Combine(root.FullName, "next.strata");
byte[] payload = new byte[131073];
new Random(5062).NextBytes(payload);
byte[] winner = "other writer"u8.ToArray();

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static byte[] Digest(string path) => SHA256.HashData(File.ReadAllBytes(path));

void CheckStage()
{
    Require(!File.Exists(target), "Destination exposed before publication.");
    var stage = root.GetFiles(".strata-*.tmp").Single();
    Require(File.ReadAllBytes(stage.FullName).AsSpan().SequenceEqual(payload), "Incomplete staged bytes.");
}

try
{
    publish(original, payload, null);
    publish(previous, "previous version"u8.ToArray(), null);
    Require(File.ReadAllBytes(original).AsSpan().SequenceEqual(payload), "Successful publication changed bytes.");
    var firstHash = Digest(original);
    var secondHash = Digest(previous);

    void CheckPreserved(int fileCount)
    {
        Require(Digest(original).AsSpan().SequenceEqual(firstHash), "Original changed.");
        Require(Digest(previous).AsSpan().SequenceEqual(secondHash), "Previous save changed.");
        Require(root.GetFileSystemInfos().Length == fileCount, "Unexpected files after publication.");
    }

    CheckPreserved(2);
    var interruption = new OperationCanceledException("Injected interruption after flush.");
    try
    {
        publish(target, payload, () => { CheckStage(); throw interruption; });
        throw new InvalidOperationException("Interruption ignored.");
    }
    catch (OperationCanceledException error) when (ReferenceEquals(error, interruption)) { }
    Require(!File.Exists(target), "Interrupted file became visible.");
    CheckPreserved(2);

    try
    {
        publish(previous, payload, null);
        throw new InvalidOperationException("Occupied destination was overwritten.");
    }
    catch (IOException) { }
    CheckPreserved(2);

    // Deterministic race: commit a different save between the first writer's
    // verified flush and exclusive move, without relying on thread timing.
    bool competitorCommitted = false;
    try
    {
        publish(target, payload, () =>
        {
            CheckStage();
            publish(target, winner, null);
            competitorCommitted = true;
        });
        throw new InvalidOperationException("First writer replaced the winner.");
    }
    catch (IOException) when (competitorCommitted) { }
    Require(File.ReadAllBytes(target).AsSpan().SequenceEqual(winner), "Race winner changed.");
    CheckPreserved(3);
}
catch
{
    Console.Error.WriteLine($"Publication check failed. Evidence retained in {root.FullName}");
    throw;
}

File.Delete(original);
File.Delete(previous);
File.Delete(target);
root.Delete();
Console.WriteLine("PASS: complete bytes, interruption, occupied path, competing writer, preserved hashes and staging cleanup.");
