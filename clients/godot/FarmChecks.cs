using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static SurveyChecks;

public partial class SurveyView
{
    private void FarmTests()
    {
        try
        {
            var uses=new HashSet<string>();
            var shelters=new HashSet<string>();
            int dams=0, drought=0, milled=0, delays=0, completed=0;
            int returns=0,restored=0,charters=0,abandoned=0,foodShort=0,foodDeaths=0,foodLeft=0,foodImports=0;
            int crossings=0,expanding=0,partners=0,children=0,loans=0,released=0;
            int irrigated=0, plots=0,changes=0, expansions=0,empty=0, deaths=0, births=0;
            for(int seed=1;seed<=128;seed++)
            {
                var v=new FarmValley(seed);
                Require(v.Weather.Length==160 && v.Lots.Count>4 && v.History[0].Count>10,"Missing founders "+seed);
                if(v.History[^1].Count==0)abandoned++;
                foodShort+=v.Food.Count(f=>f.Short>0);
                foodDeaths+=v.History.Sum(r=>r.HungerDeaths);
                foodLeft+=v.History.Sum(r=>r.HungerDepartures);
                foodImports+=v.Food.Sum(f=>f.Imported);
                Require(v.Stream.Length>10 && v.Bridges.Count>0 && v.Tracks.Count>=2,"Access "+seed);
                Require(v.History.Length==160,"Year count");
                Require(v.Lots.Any(l=>l.House.Kind=="Home"),"No homes");
                for(int i=0;i<v.Lots.Count;i++)
                {
                    var edge=FarmValley.Boundary(v.Lots[i]);
                    Require(v.Parcels.All(p=>!FarmValley.Touches(edge,p.Edge)),"Field overlaps yard "+seed);
                    Require(v.Lots.Take(i).All(l=>!FarmValley.Touches(edge,FarmValley.Boundary(l))),"Shared yard "+seed);
                }
                foreach(var h in v.Lots)
                {
                    var uv=v.Unwarp(h.At);
                    var soil=v.Ground(uv.X,uv.Y);
                    Require(soil.Wet<=.52f && soil.Grade<=16 && soil.Stone<=.32f,"Unsafe building site "+seed);
                    Require(v.Lots.Count(b=>b.At.DistanceTo(h.At)<13)==1,"Buildings too close");
                    Require(v.Parcels.All(f=>!f.Contains(h.At)),"Home footprint");
                }
                for(int y=0;y<160;y++)
                {
                    var a=v.History[y];
                    var food=v.Food[y];
                    var journey=v.Passage[y];
                    Require(journey.Balanced && journey.Purse==food.Purse && journey.Carried==food.Carried &&
                        journey.In==a.Arrived && journey.Out==a.Left && journey.Received==food.ClosedAccount,"Migration balance");
                    Require(food.Balanced && food.Sent==v.Exchange(y).LocalSent && food.Loaded==v.Exchange(y).ToValley &&
                        (v.Exchange(y).Link || food.Sent+food.Loaded==0),"Food balance failed in year "+(y+1));
                    var fish=v.Fish[y];
                    Require(fish.Opening==(y==0?fish.Limit:v.Fish[y-1].Remaining) && fish.Opening+fish.Growth==fish.Catch+fish.Remaining &&
                        fish.Remaining>=fish.Limit/3 && fish.Remaining<=fish.Limit && fish.Catch<=food.Need/4,"Fishing balance");
                    Require(food.Need==a.Sites.Sum(l=>l?.House.Demand??0) && food.Harvest==fish.Catch+(int)(v.Parcels.Sum(p=>p.Years[y].Yield)+v.Works[y].Flour),"Food origin");
                    Require(a.HungerDeaths<=a.Died && a.HungerDepartures<=a.Left,"Deaths or migration counted twice");
                    if(y>0)
                    {
                        var prior=v.Food[y-1];
                        var entry=v.Returns[y];
                        bool settled=v.History[y-1].Count==0 && a.Count>0;
                        Require(entry.Settled==settled && food.Carried==(settled?food.Need/3:0),"Settlement supplies");
                        if(a.Count==0)Require(food.Harvest==0 && a.Budget==0 && entry.VacantSince>0,"Labour in deserted village");
                        if(settled)
                        {
                            returns++;
                            int gap=y+1-entry.VacantSince;
                            Require(a.Arrived==a.Count && a.Homes==entry.Homes && gap>=2 &&
                                v.Exchange(y).Link && entry.VacantSince>=2 &&
                                v.History.Skip(entry.VacantSince-1).Take(gap).All(r=>r.Count==0),"Unexplained arrival");
                            if(v.Rules.Vacant==FarmValley.LandRight.Heirs && gap<25)
                                Require(entry.Restored?.Count>0,"Admitted settlers without a claim");
                            if(v.Rules.Vacant==FarmValley.LandRight.Charter)
                            {
                                var office=v.Exchange(y-1);
                                Require(a.UnderCharter && gap>=4 && office.Stock>=office.People*2 &&
                                    office.Clerks>0 && office.Shortage==0,"Unauthorized charter");
                                charters++;
                            }
                        }
                        Require(food.Opening==prior.Stock && food.CreditIn==prior.Credit && food.ClosedAccount==(a.Count==0?prior.Credit:0),"Missing carryover");
                        if(prior.Short==0)Require(a.HungerDeaths+a.HungerDepartures==0,"Hunger with adequate food");
                        if(prior.Fed<.9f)Require(a.Arrived==0,"Immigration into shortage");
                    }
                    var w=v.Works[y];
                    var before=y==0?new FarmValley.WorksYear{Mature=v.Forest}:v.Works[y-1];
                    Require(before.Mature+w.Regrown-w.Cut==w.Mature && w.Mature.Covers(default) &&
                        before.Stock+w.Cut-w.Used==w.Stock && w.Stock.Covers(default),"Wood balance");
                    Require(w.Harvested==before.Harvested+w.Cut && v.Forest.Covers(w.Mature),"Woodland capacity");
                    for(int tree=0;tree<3;tree++)
                    {
                        int harvest=y-FarmValley.Rotation[tree];
                        Require(w.Regrown[tree]==(harvest<0?0:v.Works[harvest].Cut[tree]),"Early regrowth");
                    }
                    Require(w.Housing.Oak==a.Built && w.Housing.Pine>=3*a.Built+2*a.Extensions,"Free construction");
                    bool built=w.Stage>before.Stage;
                    var city=v.Market[y];
                    Require(city.Balanced && city.Received==w.Knowledge &&
                        (!built || city.Received>=FarmValley.Plans[before.Stage].Research),"Unlearned project");
                    Require(city.Scholars==0 || city.People>=Strata.Simulation.CitySupply.LargeCity &&
                        city.Stock>=city.People*2 && city.Shortage==0 && city.SecureYears>=3,"Unsupported scholars");
                    Require((w.Stage-before.Stage is 0 or 1) &&
                        w.Construction==(built?FarmValley.Plans[before.Stage].Cost:default),"Project timber");
                    Require(w.Iron==before.Iron+w.Ore-(built?FarmValley.Plans[before.Stage].Iron:0) &&
                        (w.Ore==0 || w.Props.Pine==2),"Mine props");
                    Require(w.Stored is >=0 and <=FarmValley.Capacity && w.Released<=before.Stored+.1f &&
                        Math.Abs(before.Stored+w.Inflow-v.Withdrawn[y]-w.Stored-w.Spill)<.2f,"Reservoir balance");
                    Require((w.Watered || v.Withdrawn[y]==0) && (w.Grinding || w.Flour==0),"Idle works");
                    if(w.Stage==4 && built)dams++;
                    if(w.Stage==5 && built)completed++;
                    if(w.Released>0)drought++;
                    if(w.Flour>0)milled++;
                    delays+=w.Deferred;
                    var lots=a.Sites.OfType<FarmValley.Lot>().ToArray();
                    foreach(var lot in lots)
                    {
                        var shapes=FarmValley.Parts.Select(p=>FarmValley.Shape(lot,p)).Where(r=>r.HasArea()).ToArray();
                        for(int n=0;n<shapes.Length;n++)
                            Require(FarmValley.Court.Encloses(shapes[n]) && !shapes.Take(n).Any(r=>r.Intersects(shapes[n])),"Overlapping rooms "+seed);
                        foreach(var shelter in new[]{lot.Stock.Fold,lot.Stock.Coop,lot.Stock.Hutch})
                            if(shelter.Exists)
                            {
                                Require(shelter.Since<=y+1&&(lot.House.Occupied||shelter.Head==0),"Unattended animals");
                                if(shelter.Head>0)shelters.Add(shelter.Kind!);
                            }
                    }
                    foreach(var species in new[]{"Cattle","Sheep","Goats"})
                    {
                        int count=lots.Where(l=>l.Stock.Fold.Kind==species).Sum(l=>l.Stock.Fold.Head);
                        var paddocks=v.Parcels.Select(p=>p.Years[y]).Where(p=>p.Crop==species).ToArray();
                        Require(paddocks.All(p=>p.Sheltered<=p.Animals)&&paddocks.Sum(p=>p.Sheltered)==count,"Animal ledger");
                    }
                    Require(a.Count==a.People.Distinct().Count()&&lots.Sum(l=>l.House.Residents.Length)==a.Count,"Census "+seed);
                    Require(lots.All(l=>l.House.Built<=y+1 && (l.House.Occupied||l.House.Residents.Length==0)),"Future house");
                    Require(v.Parcels.Where(f=>f.Years[y].Crop!="Wild").Sum(f=>f.Area)<=a.Budget+.001f,"Land budget");
                    Require(fish.Work+v.Parcels.Where(f=>f.Years[y].Crop!="Wild").Sum(f=>FarmValley.Labour(f,y))<=a.Budget+.003f,"Travel and fishing budget");
                    Require(v.Parcels.Where(f=>f.Opened==y+1).Sum(f=>f.Area*(1+FarmValley.Clearing(f,f.Soil.Wood)))
                        <=a.Budget*(y==0?.29f:.105f)+.003f,"Opening budget");
                    var active=a.Members.ToDictionary(m=>m.Id);
                    var balances=new float[v.Lots.Count];
                    float share=fish.Work/Math.Max(1,a.Members.Count(m=>m.Worker));
                    foreach(var person in a.Members)if(person.Worker)balances[person.Site]+=2.35f-share;
                    foreach(var p in v.Parcels)
                    {
                        var h=p.Register[y];
                        Require((h.Worker>=0)==(p.Years[y].Crop!="Wild"),"Work mismatch");
                        var old=y>0?p.Register[y-1].Owner:null;
                        if(old!=null && active.ContainsKey(old.Id))Require(h.Owner?.Id==old.Id,"Lost land");
                        if(h.Owner==null)
                        {
                            Require(h.Worker<0,"Farmer without title");
                            if(old!=null)released++;
                            continue;
                        }
                        Require(active[h.Owner.Id]==h.Owner && h.Since<=y+1,"Missing owner");
                        if(h.Since==y+1 && h.Change==FarmValley.Transfer.Spouse)
                        {
                            Require(old?.Partner==h.Owner.Id,"Wrong spouse");partners++;
                        }
                        if(h.Since==y+1 && h.Change==FarmValley.Transfer.Child)
                        {
                            Require(old!=null && !active.ContainsKey(old.Partner) &&
                                (old.Id==h.Owner.ParentA || old.Id==h.Owner.ParentB),"Wrong heir");children++;
                            var kin=a.Members.Where(m=>m.ParentA==old!.Id || m.ParentB==old!.Id);
                            Require(v.Rules.At(y+1) switch {
                                FarmValley.Succession.Eldest=>kin.Max(m=>m.Age)==h.Owner.Age,
                                FarmValley.Succession.Youngest=>kin.Min(m=>m.Age)==h.Owner.Age,
                                FarmValley.Succession.Shares=>true,_=>false},"Inheritance custom ignored");
                        }
                        if(h.Since==y+1 && h.Change==FarmValley.Transfer.Restored)
                        {
                            var grantor=v.Returns[y].Evidence![p.Id];
                            var parents=new[]{h.Owner.ParentA,h.Owner.ParentB};
                            bool family=parents.Contains(grantor.Id) || v.History.Take(y).SelectMany(r=>r.Members)
                                .Any(m=>parents.Contains(m.Id) && (m.ParentA==grantor.Id || m.ParentB==grantor.Id));
                            Require(v.Returns[y].Settled && family && p.Register.Take(y).Any(q=>q.Owner?.Id==grantor.Id) &&
                                v.Rules.Vacant==FarmValley.LandRight.Heirs,"Restoration without descent");
                            restored++;
                        }
                        if(h.Worker<0)continue;
                        var route=p.JourneyAt(y);
                        Require(route.Path[0]==v.Lots[h.Worker].Door && route.Path[^1]==p.Centre,"Wrong door");
                        balances[h.Worker]-=FarmValley.Labour(p,y);
                        Require(balances[h.Worker]>=-.002f,"Household overworked");
                        if(h.Borrowed)loans++;
                    }
                    if(y>0)
                    {
                        var prev=v.History[y-1];
                        Require(prev.Count+a.Born+a.Arrived-a.Died-a.Left==a.Count,"Population balance "+seed+" "+y);
                        Require(a.People.Except(prev.People).Count()==a.Born+a.Arrived,"New people");
                        changes+=a.Built;expansions+=a.Extensions;empty+=a.Empty;births+=a.Born;deaths+=a.Died;
                    }
                    Require(v.Withdrawn[y]<=v.Supply[y]+.15f,"Overdraw "+seed);
                    Require(Math.Abs(v.Withdrawn[y]-v.Parcels.Sum(f=>f.Years[y].Irrigation))<.15f,"Water ledger");
                }
                var early=v.Parcels.Where(p=>p.Opened==1).ToArray();
                var later=v.Parcels.Where(p=>p.Opened>1).ToArray();
                if(early.Length>0 && later.Length>0 && early.Average(p=>p.JourneyAt(p.Opened-1).Effort)<later.Average(p=>p.JourneyAt(p.Opened-1).Effort))expanding++;
                foreach(var f in v.Parcels)
                {
                    if(f.Opened>0)
                    {
                        var trip=f.JourneyAt(f.Opened-1);
                        Require(trip.Path.Length>1 && trip.Walk+.01f>=trip.Path[0].DistanceTo(f.Centre) &&
                            trip.Effort+.01f>=trip.Walk && float.IsFinite(trip.Effort),"Bad route");
                        if(f.Y>v.River)
                        {
                            crossings++;
                            Require(trip.Path.Select(v.Unwarp).Any(q=>Math.Abs(q.X-v.Bridges[0])<.1f &&
                                Math.Abs(q.Y-v.Channel(q.X))<6.1f),"River shortcut "+seed);
                        }
                    }
                    Require(f.Area>0 && f.Contains(f.Centre) && Geometry2D.TriangulatePolygon(f.Edge).Length>0,"Polygon "+seed);
                    Require(v.Parcels.Count(q=>q.Contains(f.Centre))==1,"Shared acreage");
                    Require(v.Lots.All(h=>!f.Contains(h.At)),"Building on field");
                    plots++;
                    foreach(var a in f.Years)
                    {
                        uses.Add(a.Crop);
                        if(a.Irrigation>0){irrigated++;Require(f.Canal&&f.WaterHead>0,"Uphill diversion");}
                        Require(a.Yield>=0 && float.IsFinite(a.Yield) && (a.Crop!="Fallow" || a.Yield==0),"Harvest");
                        foreach(var c in FarmValley.Crops)
                            if(c.Name==a.Crop) Require(FarmValley.Eligible(f.Soil,c),"Unsuitable "+a.Crop);
                    }
                }
                if(seed<=12) GD.Print($"{seed} {v.Name} | works "+string.Join(" ",Enumerable.Range(0,160).Where(i=>v.Works[i].News!="").Select(i=>i+1))+$" | city peak {v.Market.Max(a=>a.People)} | study years {v.Market.Count(a=>a.Scholars>0)} | sent {v.Market.Sum(a=>a.LocalSent)}");
            }
            GD.Print($"VILLAGE_HISTORY {changes} built {expansions} extended {empty} empty house years {births} births {deaths} deaths");
            GD.Print($"RETURN_HISTORY {returns} resettlements, {restored} restored plots, {charters} charters");
            Require(returns>0,"No settlement trials");
            GD.Print($"FOOD_HISTORY {abandoned} abandoned, {foodShort} short village-years, {foodDeaths} hunger deaths, {foodLeft} departures, {foodImports} rations imported");
            Require(foodShort>0 && foodDeaths>0 && foodLeft>0 && foodImports>0,"Missing food feedback");
            GD.Print($"LAND_TITLES {partners} spousal transfers, {children} child inheritances, {loans} borrowed parcel-years, {released} releases");
            Require(partners>0&&children>0&&loans>0&&released>0,"Missing land transfers");
            GD.Print($"ACCESS_HISTORY {crossings} fields across bridge, {expanding}/128 villages expanded to harder ground");
            Require(crossings>0 && expanding>=110,"Missing pressure to farm near home");
            GD.Print($"WORKS_HISTORY {dams} dams {completed} lined canals {drought} release years {milled} milling years {delays} timber shortages");
            Require(dams>0 && completed>0 && drought>0 && milled>0 && delays>0,"Missing improvements");
            Require(changes>0&&expansions>0&&empty>0&&births>0&&deaths>0,"Missing village change");
            Require(shelters.SetEquals(["Sheep","Cattle","Goats","Chickens","Rabbits"]),"Missing species");
            var a1=new FarmValley(37);var a2=new FarmValley(37);
            Require(a1.Works.Zip(a2.Works).All(t=>t.First.Stock==t.Second.Stock &&
                t.First.Mature==t.Second.Mature && t.First.Stored==t.Second.Stored &&
                t.First.Stage==t.Second.Stage && t.First.Flour==t.Second.Flour),"Works replay");
            Require(a1.Food.SequenceEqual(a2.Food) && a1.Chronicle.SequenceEqual(a2.Chronicle) && a1.History.Zip(a2.History).All(t=>
                t.First.People.SequenceEqual(t.Second.People)),"Chronology changed");
            Require(a1.Parcels.Zip(a2.Parcels).All(t=>t.First.Edge.SequenceEqual(t.Second.Edge)&&
                t.First.Register.SequenceEqual(t.Second.Register)&&t.First.Years.SequenceEqual(t.Second.Years)),"Seed changed");
            Require(irrigated>0 && new[]{"Orchard","Cattle","Goats","Sheep","Wheat","Fallow"}.All(uses.Contains),"Land diversity");
            GD.Print($"FARM_TEST_OK {plots} parcels, {irrigated} irrigated field years, "+string.Join(", ",uses));
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
