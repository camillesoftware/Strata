using Strata.Contracts;
using Strata.Core;
using Strata.Simulation;
using Strata.Storage;
using System.Diagnostics;
using System.Security.Cryptography;

static void Check(bool ok,string text){if(!ok)throw new Exception(text);}
static void Reject(Action test){try{test();throw new Exception("Incompatible kit activated");}catch(InvalidDataException){}}
try{
    bool reading=args is ["--verify", _];
    if(!reading && args is not ([] or ["--export", _]))
        throw new ArgumentException("Use --export with a new folder, or --verify with an existing one.");
    var temp=args.Length==0?Directory.CreateTempSubdirectory("strata-world-").FullName:Path.GetFullPath(args[1]);
    if(!reading && args.Length!=0){
        if(Directory.Exists(temp)) throw new IOException("Choose a new export folder.");
        Directory.CreateDirectory(temp);
    }
    Console.WriteLine($"World transfer · {(reading?"verify":"export")} · {Environment.OSVersion} · .NET {Environment.Version} · {Environment.ProcessorCount} logical processors");
    var s=Territory.Generate(5062,5);
    var setup=new SurveyDraft().Capture(s.Seed,s.Center);
    var land=new LandRecipe(setup,s.Width,s.Rows,null,Branches.Hash(s));
    var nature=new NaturalRun(NaturalRun.From(s,422,new(ShiftDay:180)));
    nature.Advance(18000,16);
    var founders=Founders.Begin(nature.Arrival);
    var market=Settlements.Begin(WorldKit.Community(founders));
    market.Freight.Advance(2);
    var present=Branches.Freeze(new(s.Id,s.Seed,18000,21,founders.Residents,"potter","jar-1",false,market.Save(),50,"author-only"));
    foreach(var layer in Enum.GetValues<StartingLayer>()){
        var card=ScenarioCard.Default(3,42).Edit("Low rain",19,45,10,false);
        var kit=WorldKit.Pack(layer,land,nature.Capture(),founders,market,present,card);
        string path=Path.Combine(temp,layer+".world");
        if(!reading) HistoryFile.Save(path,WorldKit.Kind,kit);
        byte[] Fingerprint()=>SHA256.HashData(File.ReadAllBytes(path));
        var before=Fingerprint();
        var elapsed=Stopwatch.StartNew();
        var copy=HistoryFile.Read<WorldKit>(path,WorldKit.Kind);
        Check(copy.Layer==layer && Branches.Hash(kit)==Branches.Hash(copy),"Contents differ from the advertised "+layer+" fixture.");
        var role=copy.Open(GameKind.Resident);
        elapsed.Stop();
        Check(Branches.Hash(role.Terrain)==land.Hash,"Land changed");
        if(layer==StartingLayer.Physical){
            var other=copy.Open(GameKind.Settlement);
            Check(other.Terrain!=role.Terrain && !other.Magic && other.Market==null && copy.Play==null && copy.Founding==null && copy.Nature==null,"Private state in land");
            var changed=ValleyEditor.Solve(role.Terrain,new(),new(38531,[new(Earthwork.Regenerate,38531,42)]));
            var hand=ValleyEditor.Solve(other.Terrain,new(),new(38531,[new(Earthwork.Brush,37339,-40,500)]));
            Check(changed.Land.Id!=hand.Land.Id && Branches.Hash(role.Terrain)==Branches.Hash(other.Terrain),"Authority mixed");
        }
        if(layer==StartingLayer.Natural)Check(role.Natural!.State==nature.State && role.Founders==null,"Mismatched natural record");
        if(layer==StartingLayer.Civilized)Check(role.Founders!.Residents==founders.Residents && role.Market!.Save()==market.Save(),"Civilized state lost");
        if(layer==StartingLayer.Playable)Check(copy.Play!.Manifest.PlayableOnly && !File.ReadAllText(path).Contains("author-only"),"Private origin leaked");
        if(layer==StartingLayer.Scenario)Check(Branches.Hash(card)==Branches.Hash(copy.Preset) && role.Natural!.State.Day==3600 && !role.Magic,"Overrides changed");
        Reject(()=>(copy with {Version=2}).Validate());
        Reject(()=>(copy with {Content="missing"}).Validate());
        Check(before.SequenceEqual(Fingerprint()),"Source was changed by inspection");
        Console.WriteLine($"{layer} · {copy.Content} · v{copy.Version} · {new FileInfo(path).Length} bytes · {copy.Dependencies} · open {elapsed.ElapsedMilliseconds} ms · {Convert.ToHexStringLower(before)}");
    }
    foreach(int i in Enumerable.Range(0,4)){
        var original=ScenarioCard.Default(i,42);
        var edited=original.Edit("Second",12,50,13,false);
        Check(original.Name!=edited.Name && edited.Weather==12 && original.Rain==100,"Preset mutated");
        var restored=ScenarioCard.Default(i,42);
        Check(Branches.Hash(original)==Branches.Hash(restored),"Original unavailable");
    }
    Console.WriteLine("REUSE_OK");
}catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
