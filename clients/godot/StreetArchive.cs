using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using FileAccess=System.IO.FileAccess;
using Godot;
using Strata.Simulation.Millennium;
using IOPath=System.IO.Path;

internal partial class StreetWorld
{
    private readonly Dictionary<Entrance,Property> properties=[];
    private readonly Dictionary<Entrance,HousePlan> layouts=[];
    private PropertyRegister register=null!;
    private sealed record Shell(float Width,float Depth,float Left,float Right,int Levels,int Salt,float Floor,
        float Rise,bool Hip,bool Stall,float Centre,float WingWidth,float Length,bool Direct,float Garden,float ClaimX,float ClaimZ);
    private sealed record Parcel(int Ward,int First,int Last,int Site,float X,float Z,float FacingX,float FacingZ,
        Shell Shape,Property? Title,HousePlan? Plan);
    private sealed record SurveyFile(int Seed,int City,int Year,MaterialAccount Timber,MaterialAccount Stone,Parcel[] Parcels);
    private readonly Dictionary<Entrance,Vector2> claimPoints=[];
    private bool restored;
    private string? addressFolder;
    private int cachedWard=-1;
    private Property[] wardTitles=[];
    internal static string Titles(string folder,int city,int year,int ward)=>
        IOPath.Combine(folder,$"addresses-{city:D2}-y{year:D4}",$"ward-{ward:D4}.json.gz");
    private Property Lookup(int ward,int number)
    {
        if(addressFolder==null)return register.At(ward,number);
        if(cachedWard!=ward)
        {
            string path=Titles(addressFolder,plan.City,plan.Year,ward);
            if(!File.Exists(path))return register.At(ward,number);
            using var input=File.OpenRead(path);
            using var zip=new GZipStream(input,CompressionMode.Decompress);
            wardTitles=JsonSerializer.Deserialize<Property[]>(zip,Json)??throw new InvalidDataException("Empty register");
            cachedWard=ward;
        }
        var title=wardTitles[number-1];
        if(title.Plot!=ward || title.Number!=number)throw new InvalidDataException("Incorrect title");
        return title;
    }
    internal static void WriteWard(PropertyRegister book,int ward,int count,string path)
    {
        Directory.CreateDirectory(IOPath.GetDirectoryName(path)!);
        string temp=path+"."+Guid.NewGuid().ToString("N")+".part";
        try
        {
            using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                using(var zip=new GZipStream(output,CompressionLevel.Fastest,true))
                    JsonSerializer.Serialize(zip,Enumerable.Range(1,count).Select(n=>book.At(ward,n)),Json);
                output.Flush(true);
            }
            File.Move(temp,path);
        }
        finally {if(File.Exists(temp))File.Delete(temp);}
    }
    private static readonly JsonSerializerOptions Json=new(){Converters={new JsonStringEnumConverter()}};
    private static string Page(string folder,WalkingPlan map)=>IOPath.Combine(folder,$"city-{map.City:D2}-y{map.Year:D4}.json.gz");
    private static void ReadPage(string path,Action<SurveyFile> accept)
    {
        using var stream=File.OpenRead(path);
        using var zip=new GZipStream(stream,CompressionMode.Decompress);
        var data=JsonSerializer.Deserialize<SurveyFile>(zip,Json)??throw new InvalidDataException("Missing survey");
        if(zip.ReadByte()!=-1)throw new InvalidDataException("Trailing data");
        accept(data);
    }
    private void Prepare(string? folder)
    {
        addressFolder=folder;
        register=plan.History.Properties(plan.City,plan.Year);
        if(folder!=null && File.Exists(Page(folder,plan)))
        {
            ReadPage(Page(folder,plan),page=>
            {
                if(page.Seed!=plan.History.Seed || page.City!=plan.City || page.Year!=plan.Year ||
                    page.Parcels.Length!=plan.Doors.Count)throw new InvalidDataException("Wrong survey");
                var catalogue=plan.Sites.ToDictionary(s=>s.Id);
                for(int i=0;i<page.Parcels.Length;i++)
                {
                    var p=page.Parcels[i];var d=plan.Doors[i];
                    if((p.Ward,p.First,p.Last,p.Site)!=(d.Plot,d.First,d.Last,d.Site) ||
                        d.Home && (p.Title==null || p.Plan==null))throw new InvalidDataException("Survey address mismatch");
                    if(p.Title!=null)properties.Add(d,p.Title);
                    if(p.Plan!=null)layouts.Add(d,p.Plan);
                    var s=p.Shape;
                    Building? site=d.Home?null:catalogue[d.Site];
                    var claim=new Claim(d,site,new(s.ClaimX,s.ClaimZ),d.Radius*ScaleMetres,s.Salt);
                    var lot=new Lot(d,new(p.X,p.Z),new(p.FacingX,p.FacingZ),s.Width,s.Depth,site,s.Levels,
                        s.Salt,s.Left,s.Right,s.Floor,s.Rise,s.Hip,s.Stall,new(s.Centre,s.WingWidth,s.Length),s.Direct,s.Garden)
                        {Style=d.Home?Workshop(claim,properties[d]):default};
                    RegisterLot(lot);
                }
                restored=true;
                GD.Print($"LOADED_SURVEY {plan.City} {plan.Year} {page.Parcels.Length}");
            });
        }
        else foreach(var d in plan.Doors)if(d.Home)properties.Add(d,Lookup(d.Plot,d.First));
        plan.IndexAddresses(properties);
        Survey();
    }
    internal static void BakeCity(EmpireHistory history,string folder,int city,int year)
    {
        var scene=new StreetWorld();
        try {WriteCity(scene,history,folder,city,year);}
        finally {scene.Free();}
    }
    private static void WriteCity(StreetWorld scene,EmpireHistory history,string folder,int city,int year)
    {
        scene.plan=history.Walks(city,year);scene.valley=history.Valley(city);scene.Prepare(null);
        var ledger=history.Years[year-1].Cities[city];
        var result=new SurveyFile(history.Seed,city,year,ledger.Timber,ledger.Stone,scene.lots.Select(l=>new Parcel(l.Door.Plot,
            l.Door.First,l.Door.Last,l.Door.Site,l.At.X,l.At.Y,l.Front.X,l.Front.Y,
            new(l.Width,l.Depth,l.BackLeft,l.BackRight,l.Floors,l.Salt,l.Floor,l.Rise,l.Hip,l.Stall,l.Rear.Centre,
                l.Rear.HalfWidth,l.Rear.Length,l.Direct,l.Garden,scene.claimPoints[l.Door].X,scene.claimPoints[l.Door].Y),
            scene.properties.GetValueOrDefault(l.Door),scene.layouts.GetValueOrDefault(l.Door))).ToArray());
        string path=Page(folder,scene.plan),temp=path+"."+Guid.NewGuid().ToString("N")+".part";
        try
        {
            using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                using(var zip=new GZipStream(output,CompressionLevel.Fastest,true))JsonSerializer.Serialize(zip,result,Json);
                output.Flush(true);
            }
            ReadPage(temp,page=>
            {
                if(page.Parcels.Length!=result.Parcels.Length || page.Parcels.Any(p=>p.First>0 &&
                    (p.Plan==null || p.Title==null || p.Title.Residents.Length==0)))throw new InvalidDataException("Incomplete survey");
            });
            File.Move(temp,path);
        }
        finally {if(File.Exists(temp))File.Delete(temp);}
    }
}

// One writer advances the coupled economy. After that step, independent workers
// claim city/year surveys on a shared filesystem. A crashed worker releases its
// file handle automatically. A result only becomes visible after verification.
internal static class WorldJobs
{
    private static string Stamp=>typeof(EmpireHistory).Module.ModuleVersionId.ToString("N")+"-"+typeof(WorldJobs).Module.ModuleVersionId.ToString("N");
    internal static string DefaultFolder=>IOPath.Combine(ProjectSettings.GlobalizePath("user://"),"worlds","Highscar-"+Stamp);
    private static string Country(string folder)=>IOPath.Combine(folder,"country.bin");
    private static FileStream? Lock(string path)
    {
        try{return new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
        catch(IOException ex) when((ex.HResult&65535) is 32 or 33 or 11){return null;}
    }
    internal static EmpireHistory Open(string folder,int seed,Customs? customs,int through,int interval=0,bool climate=false)
    {
        Directory.CreateDirectory(folder);
        string path=Country(folder);
        var world=File.Exists(path)?WorldArchive.Load(path):null;
        void Check()
        {
            if(world!=null && (world.Seed!=seed || world.Society!=customs || !world.WalkingEnabled || world.ClimateEnabled!=climate))
                throw new InvalidDataException("Different country or settings already in folder");
        }
        Check();
        if(world!=null && world.CompletedYears>=through)return world;
        using var writer=Lock(path)??throw new IOException("Another worker is advancing this country");
        world=File.Exists(path)?WorldArchive.Load(path):new EmpireHistory(seed,society:customs,walking:true,throughYear:0,climate:climate);
        Check();
        if(world.CompletedYears>=through)return world;
        world.ContinueTo(through,y=>
        {
            if(y!=through && (interval==0 || y%interval!=0))return;
            WorldArchive.Save(world,path);
            GD.Print($"CHECKPOINT Y{y} {path}");
        },weatherFolder:climate?folder:null);
        return world;
    }
    internal static string Surveys(string folder)=>IOPath.Combine(folder,"surveys-"+Stamp);
    internal static EmpireHistory Read(string folder)
    {
        var data=WorldArchive.Load(Country(folder));
        if(!data.WalkingEnabled || data.CompletedYears!=EmpireHistory.Duration)
            throw new InvalidDataException("Finish the 1,000-year country before opening its map");
        return data;
    }
    internal static int Run(string[] args)
    {
        try
        {
            string folder=IOPath.GetFullPath(args[1]);
            if(args is ["--climate-basin",_,var worldSeed,var band])
            {
                EmpireHistory.WriteClimateBasin(folder,int.Parse(worldSeed),int.Parse(band));
                GD.Print($"CLIMATE_BASIN_OK {band}");return 0;
            }
            if(args is ["--world-init" or "--climate-init",_,var seed,var finalYear,var stride])
            {
                int interval=int.Parse(stride),until=int.Parse(finalYear);
                if(interval<1 || until<1 || until>1000)throw new ArgumentOutOfRangeException(nameof(args));
                var built=Open(folder,int.Parse(seed),new Customs(),until,interval,climate:args[0]=="--climate-init");
                GD.Print($"COUNTRY_OK {built.Seed} Y{built.CompletedYears} seat {built.Seat}");return 0;
            }
            if(args is not ["--world-worker" or "--world-households",_,var start,var end,var step,var target])
                throw new ArgumentException("Invalid worker arguments");
            var data=Read(folder);
            int first=int.Parse(start),last=int.Parse(end),every=int.Parse(step);
            int only=target=="all"?-1:target=="seat"?data.Seat:int.Parse(target);
            if(first<1 || first>last || last>1000 || every<1 || every>1000 || only< -1 || only>=EmpireHistory.Count)
                throw new ArgumentOutOfRangeException(nameof(args));
            var directory=Surveys(folder);Directory.CreateDirectory(directory);
            int done=0,busy=0,existing=0;
            for(int year=first;year<=last;year+=every)
            for(int city=0;city<EmpireHistory.Count;city++)
            {
                if(only>=0 && city!=only)continue;
                if(args[0]=="--world-households")
                {
                    var census=data.View(city,year);
                    var book=data.Properties(city,year);
                    int addresses=0;
                    for(int ward=0;ward<census.People.Length;ward++)
                    {
                        int n=(census.People[ward]+3)/4;
                        if(n==0)continue;
                        var output=StreetWorld.Titles(directory,city,year,ward);
                        if(File.Exists(output)){existing++;continue;}
                        Directory.CreateDirectory(IOPath.GetDirectoryName(output)!);
                        using var lease=Lock(output);
                        if(lease==null){busy++;continue;}
                        if(File.Exists(output)){existing++;continue;}
                        StreetWorld.WriteWard(book,ward,n,output);
                        done++;addresses+=n;
                    }
                    GD.Print($"TITLES_OK {city} Y{year} wrote {addresses} addresses");
                    continue;
                }
                var path=IOPath.Combine(directory,$"city-{city:D2}-y{year:D4}.json.gz");
                if(File.Exists(path)){existing++;continue;}
                using var claim=Lock(path);
                if(claim==null){busy++;continue;}
                if(File.Exists(path)){existing++;continue;}
                StreetWorld.BakeCity(data,directory,city,year);done++;
                GD.Print($"SURVEY_OK {city} Y{year}");
            }
            GD.Print($"WORKER_OK wrote {done} existing {existing} busy {busy}");return 0;
        }
        catch(Exception ex){GD.PrintErr(ex);return 1;}
    }
}
