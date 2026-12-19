using System;
using System.IO;
using System.Linq;
using Godot;
using Strata.Contracts;
using static SurveyChecks;

public partial class SurveyView
{
    private async void FarmPreview(string folder,bool terrainOnly=false)
    {
        try
        {
            PickMode(SurveyMode.WorldBuilder);
            await OpenExplorer();
            var m=explorerMap;
            m.MouseFilter=Control.MouseFilterEnum.Ignore;
            Require(m.Page!=null && Directory.Exists(folder),"Missing map or output folder");
            bool render=DisplayServer.GetName()!="headless";
            async System.Threading.Tasks.Task Capture(string name)
            {
                if(!render)return;
                for(int i=0;i<4;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var img=GetViewport().GetTexture().GetImage();
                using var file=new FileStream(Path.Combine(folder,name+".png"),FileMode.CreateNew,System.IO.FileAccess.Write);
                file.Write(img.SavePngToBuffer());
            }
            SwitchVillage();
            bool checkedByre=false;
            foreach(int seed in new[]{1,5,9,13})
            {
                NewValley(seed);
                var v=m.Valley!;
                if(terrainOnly)
                {
                    using var csv=new StreamWriter(new FileStream(Path.Combine(folder,$"Village{seed}.csv"),FileMode.CreateNew));
                    csv.WriteLine("year,people,rations_retained,need,worked,borrowed,inherited,average_walk_m,opening,harvest,spoiled,imported,sold,eaten,shortage,stock,overflow,hunger_deaths,hunger_departures");
                    for(int t=0;t<v.History.Length;t++)
                    {
                        var r=v.History[t];
                        var plots=v.Parcels.Where(q=>q.Register[t].Worker>=0).ToArray();
                        var ledger=v.Food[t];
                        int food=ledger.Harvest+ledger.Imported-ledger.Sent;
                        int need=r.Sites.Sum(l=>l?.House.Demand??0);
                        int transfers=v.Parcels.Count(q=>q.Register[t].Since==t+1 && q.Register[t].Change is FarmValley.Transfer.Child or FarmValley.Transfer.Spouse);
                        float walk=plots.Select(q=>q.JourneyAt(t).Walk).DefaultIfEmpty().Average();
                        csv.WriteLine(FormattableString.Invariant($"{t+1},{r.Count},{food},{need},{plots.Length},{plots.Count(q=>q.Register[t].Borrowed)},{transfers},{walk:F1},{ledger.Opening},{ledger.Harvest},{ledger.Spoiled},{ledger.Imported},{ledger.Sent},{ledger.Eaten},{ledger.Short},{ledger.Stock},{ledger.Overflow},{r.HungerDeaths},{r.HungerDepartures}"));
                    }
                    LocalFrame(3);await Capture($"Village{seed}");
                    LocalFrame(2);
                    foreach(int date in new[]{1,26,80})
                    {
                        SeekHistory(date);
                        var active=v.Parcels.Where(p=>p.Years[date-1].Crop!="Wild").ToArray();
                        var register=v.History[date-1];
                        var homes=register.Sites.OfType<FarmValley.Lot>().Where(h=>h.House.Occupied && h.House.Kind=="Home").ToArray();
                        float neighbours=homes.Length<2?0:homes.Average(a=>homes.Where(b=>a.At!=b.At).Min(b=>b.At.DistanceTo(a.At)));
                        GD.Print($"LAND {seed} Y{date} homes {homes.Length} nearest {neighbours:F0}m fields {active.Length} {active.Sum(p=>p.Area):F1}ha across {active.Count(p=>p.Y>v.River)}");
                        await Capture($"Fields{seed}-{date}");
                    }
                    var field=v.Parcels.Where(p=>p.Years[79].Crop!="Wild").MaxBy(p=>p.Y>v.River?1000-p.Centre.Length():-p.Centre.Length());
                    if(field!=null){VisitLocal(field.Centre,false);await Capture($"Route{seed}");}
                    if(seed==1)
                    {
                        ShowInheritance(v);
                        Require(m.LocalField>=0 && pickedBody.Text.Contains("inherited from parent"),"Missing inheritance");
                        int date=m.SeasonIndex+1;
                        var p=v.Parcels[m.LocalField];
                        string inherited=pickedBody.Text;
                        GD.Print($"INHERIT {p.Id+1} year {date} {inherited.Split('\n')[0]} from {p.Register[date-2].Owner?.Name} {p.JourneyAt(date-2).Walk:N0}m to {p.JourneyAt(date-1).Walk:N0}m");
                        await Capture("Heir");
                        SeekHistory(date-1);
                        Require(pickedBody.Text!=inherited,"Future owner leaked");
                        await Capture("Parent");
                        SeekHistory(date);
                        Require(pickedBody.Text==inherited,"Inheritance changed on replay");
                        LocalFrame(2);
                        var h=p.Register[date-1];
                        VisitLocal(v.Lots[h.Worker].At,false);
                        Require(pickedBody.Text.Contains("Household land"),"Missing land list");
                        await Capture("Holding");
                        SelectFamily(Array.IndexOf(rollNames,h.Owner!.Family)+1);
                        await Capture("Kin");
                        var loan=v.Parcels.Where(q=>q.Register[date-1].Borrowed).OrderByDescending(q=>
                            v.Lots[q.Register[date-1].Worker].At.DistanceTo(v.Lots[q.Register[date-1].Owner!.Site].At)).First();
                        LocalFrame(2);VisitLocal(loan.Centre,true);
                        var box=FarmValley.Extent(loan.Edge.Concat(loan.JourneyAt(date-1).Path).Append(v.Lots[loan.Register[date-1].Owner!.Site].Door).ToArray()).Grow(80);
                        m.Frame(box.GetCenter(),box.Size,.9f);
                        Require(pickedBody.Text.Contains("Worked by home"),"Missing borrower");
                        await Capture("Loan");
                    }
                    continue;
                }
                CompareCustoms(v);
                // A small paddock can feed goats without supporting even one cow.
                // Check the cattle control in a year with an actual herd.
                int cattleYear=Array.FindIndex(v.History,r=>r.Sites.Any(l=>l is {Stock.Fold.Kind:"Cattle",Stock.Fold.Head:>0}));
                if(!checkedByre && cattleYear>=0)
                {
                    SeekHistory(cattleYear+1);FindStock(1);
                    Require(pickedName.Text=="Cattle byre","Missing byre");
                    checkedByre=true;
                    SeekHistory(26);LocalFrame(2);
                }
                var f=v.Parcels.Where(p=>p.Years[25].Crop!="Wild").OrderBy(p=>
                    (p.Years[25].Irrigation>0?0:300)+p.Centre.Length()).First();
                VisitLocal(f.Centre,false);
                Require(m.LocalField==f.Id && pickedName.Text==f.Years[25].Crop,"Field inspection");
                await Capture("Vale"+seed);
                SeekHistory(1);Require(m.SeasonIndex==0,"Rewind to foundation");
                StepHistory(1);Require(m.SeasonIndex==1,"Advance");
                SeekHistory(160);Require(aheadYear.Disabled,"End of local history");
                if(seed==1)
                {
                    NewValley(6);
                    var regional=m.Valley!;
                    SelectWorks(12);
                    for(int terrain=0;terrain<3;terrain++)
                    {
                        groundMenu.Select(terrain);ChangePlan();
                        var layout=m.Plan!;
                        SeekHistory(1);
                        int first=layout.Occupied;
                        Require(layout.People<500 && !layout.Plots.Any(p=>!p.Home && p.Built) && layout.OpenWards==0 &&
                            layout.RoadGrade==1 && layout.Plots.All(p=>p.Value.Air==0 && p.Value.Green==0),"Premature development");
                        await Capture("Early"+terrain);
                        ChangeHousing(4);
                        foreach(int date in new[]{1,10,18,28,50})
                        {
                            SeekHistory(date);
                            var c=layout.SupplyYear;
                            GD.Print($"GROW {layout.Name} Y{date} {layout.People} people {layout.Occupied} courts {layout.OpenWards} districts {c.Fields} fields {layout.MainWidth} wide");
                            var built=layout.Plots.Where(p=>p.Home && p.Built).ToArray();
                            var history=layout.Works.Where(w=>w.Year<=date).ToArray();
                            Require(history.All(w=>w.Places>0 && w.Year>=1) &&
                                history.Sum(w=>w.Places)==built.Sum(p=>p.Seats) &&
                                built.All(p=>p.Residents<=p.Seats && p.Floors<=p.MaxFloors) &&
                                built.Sum(p=>p.Residents)==c.People,"Construction ledger");
                            GD.Print($"LAYER {layout.Name} Y{date} {layout.Rebuilt} rebuilt {layout.AddedBeds} extra beds {layout.LostFields} lost {string.Join(" / ",built.GroupBy(p=>p.Quarter).OrderBy(g=>g.Key).Select(g=>$"{g.Key}={g.Count()} plots {g.Sum(p=>p.Residents)} people"))}");
                            Require(c.Fields==16+c.Cleared-c.FarmlandLost && c.Road>=c.LocalHarvest &&
                                c.Fields==layout.FoundingFields+layout.Reclaimed-layout.LostFields &&
                                layout.Land.Count(t=>t.FarmYear>0 && t.FarmYear<=date && t.UrbanYear>date)==c.Fields,"Farm belt imbalance");
                            if(terrain==0 || date==18 || date==50)
                            {
                                await Capture($"Growth{terrain}-{date}");
                                ChangeHousing(5);
                                await Capture($"Quarters{terrain}-{date}");
                                ChangeHousing(4);
                            }
                        }
                        Require(layout.MainWidth>3 && layout.Wards.Any(w=>w.Stage==2) &&
                            layout.Wards.Any(w=>w.Role==CityPlan.Function.EastGreen && w.Stage>0) &&
                            layout.Land.Any(t=>t.FarmYear>0 && t.UrbanYear<=50),"No city expansion");
                        var homes=layout.Plots.Where(p=>p.Home && p.Built).ToArray();
                        Require(layout.AddedBeds>layout.People/3 && homes.Select(p=>p.Quarter).Distinct().Count()==3 &&
                            homes.Where(p=>p.Quarter==0).Average(p=>p.Seats)>homes.Where(p=>p.Quarter==2).Average(p=>p.Seats),
                            "No denser old town");
                        var rebuilt=layout.Works.First(w=>w.Stage==1 && w.Site.MaxFloors>1 && w.Year<=50);
                        var house=rebuilt.Site;
                        SeekHistory(rebuilt.Year-1);
                        int initial=house.Seats;
                        Require(house.Floors==1 && initial>0,"Premature upper floor");
                        SeekHistory(rebuilt.Year);
                        Require(house.Floors==2 && house.Seats==initial+rebuilt.Places,"Missing upper floor");
                        SeekHistory(50);
                        if(terrain==0)
                        {
                            InspectPlan(house);
                            Require(pickedBody.Text.Contains("Upper floor"),"Lost building history");
                            await Capture("UpperRoom");
                            InspectPlan(null);
                        }
                        var field=layout.Land.First(f=>f.FarmYear>1 && f.UrbanYear<=50);
                        m.ChosenLand=field;
                        SeekHistory(field.FarmYear-1);Require(pickedName.Text=="Woodland","Future clearing");
                        SeekHistory(field.FarmYear);Require(pickedName.Text=="Farmland","No field");
                        SeekHistory(field.UrbanYear);Require(pickedName.Text=="Built-up land","No redevelopment");
                        m.ChosenLand=null;
                        SeekHistory(1);
                        Require(layout.Occupied==first && layout.OpenWards==0 && layout.Wards.All(w=>
                            m.WardAt(m.Size/2+w.Bounds.GetCenter()*Math.Min(m.Size.X/960,m.Size.Y/620))==null),"Future works survived rewind");
                        ChangeHousing(0);
                        SeekHistory(50);
                        Require(layout.People==regional.Market[49].People && layout.Occupied>first &&
                            layout.Housed==layout.People,"Population not housed "+layout.Name);
                        Require(layout.Plots.All(p=>p.Soil!="Wet silt" ||
                            p is {Floors:1,Fabric:"Timber frame"}),"Overloaded silt");
                        var landmark=layout.Plots[0];
                        Require(layout.Wards.Count==(terrain==0?8:5) && layout.Wards.All(w=>layout.Plots.All(p=>
                            !w.Bounds.HasPoint(p.At))),"House inside a public district");
                        var market=layout.Wards[0];
                        Require(m.WardAt(m.Size/2+market.Bounds.GetCenter()*Math.Min(m.Size.X/960,m.Size.Y/620))==market,"Market selection");
                        if(terrain==0)
                        {
                            Require(layout.Crossings.Count==2 && layout.Plots.Where(p=>p.Home).All(p=>
                                Math.Abs(p.At.Y)>Math.Abs(layout.Shore(p.At.X,Math.Sign(p.At.Y)).Y)),"Unconnected river plan");
                            Require(layout.SupplyYear.River>0 && layout.SupplyYear.Road>0,"Missing supply routes");
                            GD.Print($"REEDHAVEN {layout.SupplyYear.Villages} villages {layout.SupplyYear.River} river {layout.SupplyYear.Road} road");
                        }
                        Require(landmark.Floors==new[]{2,5,3}[terrain] && layout.Plots[2].Built,"Missing landmark");
                        Require(m.PlanAt(m.Size/2+landmark.At*Math.Min(m.Size.X/960,m.Size.Y/620))==landmark,"Wrong plan hit");
                        GD.Print($"CITY_PLAN {layout.Name} {first} to {layout.Occupied} courts, {layout.People} residents");
                        await Capture("Plan"+terrain);
                        var before=layout.Plots.Select(p=>(p.Value,p.Residents,p.Built)).ToArray();
                        Require(layout.Rich>0 && layout.Low>0 && layout.Middle>0,"No housing mix");
                        CityPlan.Plot? sample=null;
                        foreach(int direction in new[]{1,2,3,0})
                        {
                            ChangeWind(direction);
                            Require(layout.SupplyYear==regional.Market[49] && layout.Rich+layout.Middle+layout.Low==layout.People &&
                                layout.Plots.All(p=>p.Residents<=p.Seats),"Wind changed accounts");
                            if(terrain==0 && direction==0)
                            {
                                Require(m.ChosenPlot==sample && sample!.Value.Air==0,"Address comparison");
                                GD.Print($"SHELTERED plot {sample!.Id+1} eastward value {sample.Value.Score} seats {sample.Seats}");
                                await Capture("Sheltered");
                                InspectPlan(null);
                                housingMenu.Select(1);ChangeHousing(1);
                            }
                            if(direction!=1)continue;
                            Require(layout.Plots.Where((p,i)=>p.Value.Air!=before[i].Value.Air).Any(),"Static air exposure");
                            if(terrain==0)
                            {
                                await Capture("HousingWest");
                                housingMenu.Select(1);ChangeHousing(1);await Capture("AirWest");
                                housingMenu.Select(0);ChangeHousing(0);
                                sample=layout.Plots.Where((p,i)=>p.Residents>0 && before[i].Residents>0 &&
                                    before[i].Value.Air==0 && before[i].Value.Tier!=CityPlan.Housing.Low &&
                                    p.Value.Tier==CityPlan.Housing.Low).OrderByDescending(p=>p.Value.Air).First();
                                InspectPlan(sample);
                                Require(pickedBody.Text.Contains("Land value"),"No housing breakdown");
                                GD.Print($"EXPOSED plot {sample.Id+1} westward air penalty {sample.Value.Air} value {sample.Value.Score} seats {sample.Seats}");
                                await Capture("Exposed");
                            }
                        }
                        Require(before.SequenceEqual(layout.Plots.Select(p=>(p.Value,p.Residents,p.Built))),"Wind replay");
                        if(terrain==0)
                        {
                            await Capture("AirEast");
                            housingMenu.Select(0);ChangeHousing(0);
                            m.ChosenWard=layout.Wards[1];InspectPlan(null);
                            Require(pickedName.Text=="Grain quay" && pickedBody.Text.Contains(layout.SupplyYear.Stock.ToString("N0")),"Quay inspector");
                            await Capture("Quay");
                            m.ChosenWard=null;InspectPlan(null);
                            ChangeHousing(3);
                            Require(cultureBar.Visible && m.Urban!.People==layout.People,"Missing society");
                            await Capture("Society");
                            FollowMover();
                            int followed=tracked;
                            Require(followed>=0 && tenantList.Visible && pickedBody.Text.Contains("Rent paid"),"No household to follow");
                            await Capture("Tenant");
                            SeekHistory(49);SeekHistory(50);
                            Require(tracked==followed && m.Urban!.Find(followed)>=0,"Follow lost on replay");
                            CityTotals();
                            laterCustom.Select(0);ChangeCustom();
                            Require(m.Urban!.Custom==Strata.Simulation.CityCustom.Hereditary,"Rule control");
                            await Capture("Closed");
                            laterCustom.Select(2);ChangeCustom();SeekHistory(80);
                            ShowMobility();
                            Require(pickedName.Text=="Social mobility" && !tenantList.Visible,"Mobility panel");
                            await Capture("Mobility");
                            laterCustom.Select(1);ChangeCustom();await Capture("Guild");
                            laterCustom.Select(0);ChangeCustom();await Capture("Hereditary");
                            changeDate.Value=81;
                            Require(register!.Mobility(81,80).Start==1,"Future change applied");
                            changeDate.Value=40;laterCustom.Select(2);ChangeCustom();ChangeHousing(0);SeekHistory(50);
                            CheckUrbanHistory(regional,layout);
                        }
                        supplyMenu.Select(1);ChangePlan();
                        Require(m.Plan!.Plots.All(p=>p.Fabric=="Timber frame" && p.Floors<=2),"Unsupported masonry");
                        supplyMenu.Select(2);ChangePlan();
                        Require(m.Plan!.Plots[0].Floors>=4==(terrain==1),"Tower terrain");
                        supplyMenu.Select(0);ChangePlan();
                        ChangeTrade(1);
                        Require(m.Plan!.Peak>m.Plan.People && m.Plan.Wards.Where(w=>w.Opened>0 && w.Opened<=44).All(w=>w.Stage>0),
                            "Decline removed existing districts");
                        Require(m.Plan!.SupplyYear.River==0 && m.Plan.SupplyYear.Blocked,"Blockade left river open");
                        if(terrain==0)await Capture("ReedhavenBlockade");
                        Require(m.Plan!.Vacant>0 && m.Plan.People==m.Valley!.Market[49].People,"Missing abandoned homes");
                        if(terrain==1)await Capture("PlanDecline");
                        ChangeTrade(0);
                        Require(m.Plan.Occupied==layout.Occupied,"Trade replay");
                    }
                    groundMenu.Select(0);ChangePlan();
                    ChangeHousing(5);
                    SeekHistory(110);
                    ChangeTrade((int)Strata.Simulation.MarketCase.TradeHub);
                    foreach(var (size,role) in new[]{(0,0),(1,0),(2,2),(2,1),(2,0)})
                    {
                        ChangeRealm(size,role);
                        var town=m.Plan!;
                        var valley=m.Valley!;
                        var annual=town.SupplyYear;
                        GD.Print($"REALM {valley.Country} Y110 {annual.People} people {town.Housed} housed {annual.Served} served {annual.DistantFood} grain {annual.OfficeIncome} income {annual.ServiceJobs} posts {town.Occupied} courts");
                        Require(annual.Served<=valley.Country.Provinces && annual.Balanced && town.Housed==annual.People &&
                            town.Boroughs.Count(b=>b.Centre.Stage>0)==annual.Exchanges,"Realm capacity or district failure");
                        await Capture($"Realm{size}-{role}");
                        for(int t=0;t<160;t++)
                        {
                            town.Populate(valley,t);
                            Require(town.Housed==town.People && town.Plots.All(p=>!p.Built || p.Borough==0 ||
                                town.Boroughs[p.Borough-1].Centre.Stage>0),"Missing homes or premature borough");
                        }
                        SeekHistory(1);
                        Require(town.OpenWards==0 && town.FrameFactor==1 && town.Boroughs.All(b=>b.Residents==0),"Premature exchange");
                        SeekHistory(110);
                        Require(m.Plan!.SupplyYear==annual,"Changed role on rewind");
                    }
                    SeekHistory(99);
                    var oldPort=m.Plan!.SupplyYear;
                    ChangeTrade((int)Strata.Simulation.MarketCase.TradeSiege);
                    Require(m.Plan.SupplyYear==oldPort,"Early blockade");
                    SeekHistory(107);
                    Require(m.Plan.SupplyYear is {Blocked:true,River:0,OfficeIncome:0} &&
                        m.Plan.Vacant>0 && m.Plan.People<oldPort.People,"Blockade did not affect port");
                    GD.Print($"REALM embargo Y99 {oldPort.People} Y107 {m.Plan.People} vacant {m.Plan.Vacant}");
                    await Capture("RealmBlockade");
                    ChangeTrade((int)Strata.Simulation.MarketCase.TradeHub);
                    ChangeRealm(3,1);
                    foreach(int date in new[]{49,79,124,145})
                    {
                        SeekHistory(date);
                        var a=m.Plan!.SupplyYear;
                        GD.Print($"BORDERS Y{date} {a.Served} provinces {a.People} people {a.OfficeIncome} taxes {a.ServiceJobs} jobs {m.Plan.Vacant} vacant");
                        Require(m.Plan.Housed==a.People && a.Served<=m.Valley!.Country.SizeAt(date) &&
                            a.Balanced && (date!=145 || m.Plan.Vacant>0 && a.Served==2),"Partition history");
                        await Capture($"Borders{date}");
                    }
                    foreach(int site in new[]{1,2})
                    {
                        groundMenu.Select(site);ChangePlan();SeekHistory(124);
                        Require(m.Plan!.Housed==m.Plan.People,"Capital terrain housing");
                        await Capture($"RealmGround{site}");
                    }
                    groundMenu.Select(0);ChangeRealm(2,0);
                    SeekHistory(110);
                    ChangeHousing(3);
                    Require(m.Urban!.People==m.Plan!.People && m.Urban.Families.All(h=>h.Balanced),"Realm households");
                    ChangeHousing(2);
                    await Capture("Port");
                    ChangeTrade(0);ChangeHousing(0);
                    SeekHistory(50);
                    SelectWorks(9);
                    Require(tradeMenu.Visible && !mapControls.Visible && regional.Market[49].Scholars>0,"No city view");
                    await Capture("City");
                    ChangeTrade(1);
                    var siege=m.Valley!;
                    Require(siege.Market.Take(44).SequenceEqual(regional.Market.Take(44)) && siege.Market[49].Scholars==0 &&
                        siege.Market[51].Blocked && siege.Market[51].Scholars==0 &&
                        siege.Market[51].People<regional.Market[51].People,"Blockade comparison");
                    foreach(var trial in new[]{regional,siege})
                    {
                        var city=trial.Market[49];
                        GD.Print($"CITY_COMPARISON Y50 {trial.Trade}: {city.People} people, {city.Scholars} scholars, {city.Research} research, {city.Received} taught");
                    }
                    await Capture("Blockade");
                    ChangeTrade(2);
                    Require(m.Valley!.Works.All(w=>w.Stage==0 && w.Knowledge==0),"Isolated village invented technology");
                    ChangeTrade(3);
                    Require(m.Valley!.Market.All(c=>c.Research==0),"Study without storage");
                    ChangeTrade(0);
                    Require(m.Valley!.Market.SequenceEqual(regional.Market),"Changed city on replay");
                    SelectWorks(10);await Capture("Grain");
                    SeekHistory(160);
                    SelectWorks(11);await Capture("Designs");
                    int damYear=Array.FindIndex(regional.Works,w=>w.Stage==4)+1;
                    Require(damYear>1,"Dam never built");
                    SeekHistory(damYear);
                    SelectWorks(1);
                    Require(m.Report==1 && pickedBody.Text.Contains($"Year {damYear}   ·   River dam"),"Missing construction history");
                    await Capture("Improvements");
                    SelectWorks(2);
                    string ledger=pickedBody.Text;
                    Require(worksChart.Visible && ledger.Contains("Mine supports"),"No timber ledger");
                    SeekHistory(1);
                    Require(ledger!=pickedBody.Text,"Stale timber ledger");
                    SeekHistory(damYear);
                    Require(ledger==pickedBody.Text,"Timber changed on replay");
                    await Capture("Timber");
                    foreach(int choice in new[]{3,4,5,6,7,8})
                    {
                        SelectWorks(choice);
                        var point=choice<=5?regional.Woods[choice-3].Centre:choice==6?regional.MineSite.Centre:choice==7?regional.MillSite.Centre:regional.Intake;
                        VisitLocal(point,false);
                        Require(m.Report==choice,"Works map selection "+choice);
                        await Capture("Works"+choice);
                    }
                    SeekHistory(1);Require(pickedPlace.Text.Contains("Planned"),"Dam visible before construction");
                    NewValley(1);
                    v=m.Valley!;
                    SeekHistory(160);
                    LocalFrame(3);
                    foreach(int year in new[]{1,26,80,160})
                    {
                        SeekHistory(year);
                        await Capture("Aldermead-"+year);
                    }
                    var later=v.History[159];
                    int i=Array.FindIndex(later.Sites,s=>s is {House.Kind:"Home",House.Occupied:true} &&
                        v.History[0].Sites[m.LocalHouseAt(s.Value.At)]==null);
                    Require(i>=0,"Missing new construction");
                    VisitLocal(v.Lots[i].At,false);
                    string body=pickedBody.Text;
                    Require(body.Contains("resident")&&body.Contains("address"),"Missing residents");
                    SeekHistory(1);
                    Require(m.LocalHouseAt(v.Lots[i].At)<0 && !pickedBody.Text.Contains("residents")&&
                        pickedName.Text=="Open ground","Future house leaked");
                    SeekHistory(160);
                    Require(pickedBody.Text==body,"Roster changed after rewind");
                    await Capture("Address");
                    int largest=later.Members.GroupBy(a=>a.Family).OrderByDescending(g=>g.Count())
                        .Select(g=>Array.IndexOf(rollNames,g.Key)+1).First();
                    SelectFamily(largest);Require(m.Following!=""&&pickedBody.Text.Contains("Turquoise"),"Family tracking");
                    await Capture("Family");
                    LocalFrame(3);
                    // A family may arrive after the founding and disappear before the final census.
                    int early=Array.FindIndex(v.History,r=>r.Members.Any(a=>later.Members.All(b=>a.Family!=b.Family)));
                    Require(early>=0,"No family turnover");
                    SeekHistory(early+1);
                    int gone=Array.FindIndex(rollNames,n=>!later.Members.Any(a=>a.Family==n));
                    Require(gone>=0,"Departed family missing from menu");
                    SelectFamily(gone+1);
                    string selected=m.Following;
                    SeekHistory(160);
                    Require(m.Following==selected && pickedBody.Text.Contains("No members remain"),"Lost surname history");
                    SeekHistory(early+1);
                    Require(pickedBody.Text.Contains("Turquoise"),"Missing historical family");
                    var example=Enumerable.Range(0,160).SelectMany(y=>v.History[y].Sites.Select((l,i)=>(l,i,y)))
                        .Where(e=>e.l is {Rooms:>0,Stock.Fold.Head:>0,House.Occupied:true})
                        .OrderByDescending(e=>(e.l!.Value.Stock.Fold.Kind=="Cattle"?10:0)+e.l.Value.Stock.Buildings*3+e.l.Value.Rooms).First();
                    var yard=example.l!.Value;
                    SeekHistory(example.y+1);VisitLocal(yard.At,true);
                    GD.Print($"YARD_EXAMPLE {example.i+1} year {example.y+1} {yard.Stock} rooms {yard.Rooms}");
                    m.RoofMode=1;m.QueueRedraw();await Capture("Farmstead");
                    m.RoofMode=0;m.QueueRedraw();await Capture("OpenHall");
                    foreach(var part in FarmValley.Parts)
                    {
                        var r=FarmValley.Shape(yard,part);
                        if(!r.HasArea())continue;
                        VisitLocal(yard.World(r.GetCenter()),false);
                        Require(m.LocalLot==example.i && m.SelectedPart==part,"Wrong yard selection "+part);
                    }
                    VisitLocal(yard.World(FarmValley.Shape(yard,FarmValley.Part.Fold).GetCenter()),true);
                    await Capture("Livestock");
                    FindStock(5);
                    Require(m.SelectedPart==FarmValley.Part.Hutch && pickedName.Text=="Rabbit hutch","Missing hutch");
                    await Capture("Rabbits");
                    FindStock(4);Require(m.SelectedPart==FarmValley.Part.Coop,"Missing coop");
                    VisitLocal(yard.At,true);
                    SeekHistory(1);
                    Require(m.LocalHouseAt(yard.World(FarmValley.Shape(yard,FarmValley.Part.Chamber).GetCenter()))<0,
                        "Chamber visible before construction");
                    await Capture("OriginalHall");
                    SeekHistory(example.y+1);
                    Require(m.LocalHouseAt(yard.World(FarmValley.Shape(yard,FarmValley.Part.Chamber).GetCenter()))==example.i,
                        "Chamber lost on replay");
                    LocalFrame(3);
                }
                SeekHistory(26);
            }
            if(terrainOnly){GD.Print("TERRAIN_PREVIEW_OK");GetTree().Quit();return;}
            Require(checkedByre,"No cattle example in the preview valleys");
            VisitLocal(Vector2.Zero,false);LocalFrame(3);await Capture("Hamlet");
            LocalFrame(4);
            Require(m.LocalLot>=0 && m.LocalHouseAt(m.Valley!.Lots[m.LocalLot].At)==m.LocalLot,"House selection");
            await Capture("House");
            SwitchVillage();Require(m.Valley==null && CurrentPage.Year==26 && ActiveTown.Name=="Heatherwood","Edrin restore");
            Navigate(2);await Capture("Recorded");
            GD.Print("FARM_PREVIEW_OK");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e); GetTree().Quit(1);}
    }
}
