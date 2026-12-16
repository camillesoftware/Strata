using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Strata.Contracts;
using Strata.Diagnostics;
using Strata.Simulation;
using Strata.Storage;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
try
{
    if (args is ["--pack" or "--inspect" or "--region", ..]) return PackageCommands.Execute(args);
    bool verify = args is ["--verify", _];
    if (!verify && args.Length is not (3 or 4))
        throw new ArgumentException("Usage: SEED SETTING DEST | SEED LAT LON DEST | --verify FILE");
    var timer = Stopwatch.StartNew();
    Survey survey;
    if (verify) survey = PhysicalFile.Open(args[1], Territory.Generate);
    else
    {
        if (File.Exists(args[^1])) throw new IOException("Choose a new destination. The existing file is unchanged.");
        uint seed = uint.Parse(args[0], NumberStyles.None);
        survey = args.Length == 3 ? Territory.Generate(seed, int.Parse(args[1])) :
            Territory.Generate(seed, new Position(double.Parse(args[1], NumberStyles.Float), double.Parse(args[2], NumberStyles.Float)));
    }
    long input = WaterBudget.Check(survey.Data);
    long prepare = timer.ElapsedMilliseconds;
    timer.Restart();
    if (!verify) PhysicalFile.Publish(args[^1], survey);
    Console.WriteLine($"{survey.Id} | {survey.Start ?? "No connected start"} | {survey.Sites.Length} sites | {survey.Routes.Length} corridors | {input} thousand m3/year");
    Console.WriteLine($"{(verify ? "Read and regenerate" : "Generate")} {prepare} ms | Publish {timer.ElapsedMilliseconds} ms");
    return 0;
}
catch (Exception ex) when (ex is ArgumentException or IOException or InvalidDataException or JsonException or
                          UnauthorizedAccessException or FormatException or OverflowException or NotSupportedException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}
