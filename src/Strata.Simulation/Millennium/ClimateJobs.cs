using System.IO.Compression;
using System.Text.Json;

namespace Strata.Simulation.Millennium;

public sealed partial class EmpireHistory
{
    private static readonly JsonSerializerOptions ClimateJson=new(){IncludeFields=true};
    private static string BasinFile(string folder,int seed,int band)=>Path.Combine(folder,$"climate-{seed}-{band}.json.gz");
    private sealed record BasinFileData(Guid Version,int Seed,int Band,ClimateYear[][] Years);

    public static void WriteClimateBasin(string folder,int seed,int band,int years=Duration)
    {
        if(band is <0 or >=4 || years is <1 or >Duration)throw new ArgumentOutOfRangeException();
        var h=new EmpireHistory(seed,throughYear:0,climate:true);
        var rows=new ClimateYear[years][];
        var previous=new WaterMemory[Count];
        for(int y=0;y<years;y++)
        {
            var one=new ClimateYear[Count];
            h.RunBasin(band,y+1,one,i=>previous[i]);
            rows[y]=one[(band*6)..(band*6+6)];
            foreach(var c in rows[y])previous[c.City]=c.Closing;
        }
        Directory.CreateDirectory(folder);
        string file=BasinFile(folder,seed,band),part=file+"."+Guid.NewGuid().ToString("N")+".part";
        using(var stream=File.Create(part))
        using(var zip=new GZipStream(stream,CompressionLevel.Fastest))
            JsonSerializer.Serialize(zip,new BasinFileData(typeof(EmpireHistory).Module.ModuleVersionId,seed,band,rows),ClimateJson);
        File.Move(part,file,true);
    }

    private ClimateYear[][] PrepareClimate(int through,string? folder,CancellationToken cancel)
    {
        var years=new ClimateYear[through][];
        for(int y=CompletedYears;y<through;y++)years[y]=new ClimateYear[Count];
        Parallel.For(0,4,new ParallelOptions{CancellationToken=cancel},band=>
        {
            string? file=folder==null?null:BasinFile(folder,Seed,band);
            BasinFileData? saved=null;
            if(File.Exists(file))
            {
                using var stream=File.OpenRead(file);
                using var zip=new GZipStream(stream,CompressionMode.Decompress);
                saved=JsonSerializer.Deserialize<BasinFileData>(zip,ClimateJson);
                if(saved==null || saved.Seed!=Seed || saved.Band!=band ||
                    saved.Version!=typeof(EmpireHistory).Module.ModuleVersionId || saved.Years==null)
                    throw new InvalidDataException("Wrong climate basin or simulation version");
            }
            for(int y=CompletedYears;y<through;y++)
            {
                cancel.ThrowIfCancellationRequested();
                WaterMemory Start(int i)=>y==0?default:y==CompletedYears?Years[y-1].Cities[i].Climate!.Closing:years[y-1][i].Closing;
                if(saved!=null && y<saved.Years.Length)
                {
                    if(saved.Years[y].Length!=6)throw new InvalidDataException("Incomplete climate year");
                    for(int k=0;k<6;k++)
                    {
                        int i=band*6+k;var c=saved.Years[y][k];
                        if(c.City!=i || c.Year!=y+1 || c.Months.Length!=12 || c.FirstDay.Length!=14 ||
                            c.CropIndex is <40 or >119 || y>0 && c.Opening!=Start(i))
                            throw new InvalidDataException("Inconsistent climate history");
                        years[y][i]=c;
                    }
                }
                else RunBasin(band,y+1,years[y],Start);
            }
        });
        return years;
    }
}
