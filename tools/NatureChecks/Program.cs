using Strata.Contracts;
using Strata.Simulation;
using Strata.Storage;
using System.Diagnostics;

static void Assert(bool pass,string why) { if(!pass) throw new Exception(why); }
try {
    var map=Territory.Generate(5062,5);
    var plan=NaturalRun.From(map,NaturalRun.Landing(map),new());
    Console.WriteLine(plan);
    var a=new NaturalRun(plan);
    var b=new NaturalRun(plan);
    var c=new NaturalRun(plan);
    Assert(a.Arrival.NaturalYears==0 && a.State==b.State,"Initial state");
    a.Advance(18000);
    b.Advance(18000,4);
    c.Play(180000,16); c.Pump(10); c.Pause();
    Assert(c.State.Day==160 && !c.Playing,"Pause");
    c.Advance(18000,16);
    Assert(a.HistoryHash()==b.HistoryHash() && b.HistoryHash()==c.HistoryHash(),"Speed changed history");
    c.Advance(180000,16);
    Assert(c.Months.Take(600).SequenceEqual(a.Months) && c.Arrival.NaturalYears==500,"Prefix");
    Assert(c.Months.All(m=>m.Wood.Balanced && m.Prey.Balanced && m.Predators.Balanced),"Population budget");
    Console.WriteLine($"500 years · {c.Months.Count} months · {c.HistoryHash()}");
    var fixtures=new[]{new WeatherControls(),new(Wind:200),new(Rain:50),new(Warming:8),new(Groundwater:0),
        new(Erosion:0),new(SeasonDays:100),new(Disturbance:300),new(Closed:true),new(Withdrawal:250)};
    int shortIntervals=0;
    foreach(var rules in fixtures){
        var t=new NaturalRun(plan with {Rules=rules});
        for(int day=1;day<=360;day++){
            t.Advance(day);
            Assert(t.Water.All(w=>w.Balanced),"Water budget");
            if(t.Water.Count>1)shortIntervals++;
        }
        if(rules.Closed)Assert(t.State.Outflow==0,"Closed basin exported water");
    }
    Assert(shortIntervals>0,"No flood intervals");
    var shift=new NaturalRun(plan with {Rules=new(ShiftDay:180)});
    shift.Advance(360);
    Console.WriteLine(string.Join(" | ",shift.Causes));
    Assert(shift.State.Shifted && shift.State.Outlet==plan.Alternate && map.Data.Down[plan.Cell]==plan.Next,"Lost old bank");
    var passage=shift.Passage(map,1);
    var arrivals=Founders.Begin(shift.Arrival);
    Assert(arrivals.World.NaturalDay==360 && arrivals.World.Outlet==plan.Alternate &&
        arrivals.Journeys[0].Stage==JourneyStage.Waiting,"Arrivals ignored shifted channel");
    Assert(passage.Get(1,12).DepthM==0,"Former landing remained navigable");
    var dry=new NaturalRun(plan with{Rules=new(Rain:40)});
    dry.Advance(360);
    Assert(dry.State.RainSum<a.Months.Take(12).Sum(m=>m.Rain),"Rain response");
    var trees=Array.FindIndex(map.Data.Timber,t=>t>60);
    var forest=NaturalRun.From(map,trees,new());
    var fire=new NaturalRun(forest with {Rules=new(FireDay:31)});
    var control=new NaturalRun(forest);
    fire.Advance(90);control.Advance(90);
    Assert(fire.State.Forest<control.State.Forest && fire.Causes.Any(e=>e.Kind=="Recovery"),"No fire recovery");
    Console.WriteLine(string.Join(" | ",fire.Causes));
    var absent=new NaturalRun(plan with {Rules=new(Prey:0,Predators:0,FailureDay:17)});
    absent.Advance(360);
    Assert(absent.State.Day==17 && absent.Causes is [{Applied:false}] && !absent.Playing,"Prerequisite");
    absent.Advance(360);
    Assert(absent.State.Prey==0 && absent.State.Predators==0,"Reappearing species");
    var folder=Directory.CreateTempSubdirectory("strata-nature-").FullName;
    var path=Path.Combine(folder,"steady.natural");
    var split=new NaturalRun(shift.Plan);
    split.Advance(203);
    HistoryFile.Save(path,"natural",split.Capture());
    var resume=NaturalRun.Resume(HistoryFile.Read<NaturalCheckpoint>(path,"natural"));
    resume.Advance(360);
    Assert(resume.HistoryHash()==shift.HistoryHash(),"Season continuity");
    var flora=new VegetationHistory(map,resume);
    var year=flora.AtDay(360)!;
    Assert(flora.AtDay(89)==null && flora.AtDay(179)!.Day==90 && flora.Samples.Count==4,
        "Partial season or duplicate records");
    Assert(year.YearToDateMm==resume.State.RainSum/1000d && year==new VegetationHistory(map,shift).AtDay(360)
        && resume.HistoryHash()==shift.HistoryHash(),"Plant replay, rain ledger or inspection mutation");
    var normalCover=0d;var dryCover=0d;int measured=0,changes=0;
    foreach(int cell in Enumerable.Range(0,map.Data.Length).Where(i=>map.Data.Water[i]==0 && map.Data.Timber[i]>50 && i%31==0).Take(100)){
        var runs=new[]{100,15}.Select(rain=>new NaturalRun(NaturalRun.From(map,cell,new(Rain:rain)))).ToArray();
        var histories=runs.Select(r=>new VegetationHistory(map,r)).ToArray();
        runs[0].Advance(719,4);histories[0].Update();
        foreach(var r in runs)r.Advance(3600,16);
        var baseline=histories[0].AtDay(3600)!;var drought=histories[1].AtDay(3600)!;
        Assert(baseline==new VegetationHistory(map,NaturalRun.Resume(runs[0].Capture())).AtDay(3600),
            "Staggered plant observations diverged from replay");
        Assert(baseline.YearToDateMm==runs[0].Months.TakeLast(12).Sum(m=>m.Rain)/1000d &&
            drought.YearToDateMm<baseline.YearToDateMm && drought.Cover>=0 && baseline.Cover<=.981,"Year or cover bounds");
        normalCover+=baseline.Cover;dryCover+=drought.Cover;measured++;
        if(baseline.Dominant!=drought.Dominant)changes++;
    }
    Assert(measured==100 && normalCover>dryCover && changes>0,"Wild stands did not respond to observed water");
    Console.WriteLine($"PLANT_HISTORY {measured} paired cells, year 10 · average cover normal {normalCover/measured:P2} vs 15% rain {dryCover/measured:P2} · {changes} changed leaders");
    foreach(int i in Enumerable.Range(1,3)){
        var failed=Path.Combine(folder,$"incomplete{i}.natural");
        try{HistoryFile.Save(failed,"natural",resume.Capture(),()=>throw new IOException("Interrupted"));}catch(IOException){}
        Assert(!File.Exists(failed),"Published interrupted checkpoint");
        var timer=Stopwatch.StartNew();
        var recovered=NaturalRun.Resume(HistoryFile.Read<NaturalCheckpoint>(path,"natural"));
        Assert(recovered.State.Day==203 && timer.Elapsed.TotalSeconds<60,"Last durable day");
        Console.WriteLine($"Recovery {i} · {timer.ElapsedMilliseconds} ms");
    }
    Console.WriteLine($"NATURE_OK · {shortIntervals} flood days · {trees} wooded cell");
} catch(Exception error){Console.Error.WriteLine(error);Environment.ExitCode=1;}
