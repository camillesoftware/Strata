using System;
using System.IO;
using System.Linq;
using Godot;
using Strata.Contracts;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private async System.Threading.Tasks.Task OpenCityLife()
    {
        await OpenValley(6,305,report:9,country:true);
        ChangeRealm(2,0);
        SelectWorks(12);
    }
    private async void CountryPreview(string folder)
    {
        try
        {
            PickMode(SurveyMode.WorldBuilder);
            await OpenValley(6,305,report:9,country:true);
            var m=explorerMap;
            m.MouseFilter=Control.MouseFilterEnum.Ignore;
            async System.Threading.Tasks.Task Capture(string name)
            {
                if(DisplayServer.GetName()=="headless")return;
                m.QueueRedraw();
                for(int i=0;i<4;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=GetViewport().GetTexture().GetImage();
                using var file=new FileStream(Path.Combine(folder,name+".png"),FileMode.CreateNew,System.IO.FileAccess.Write);
                file.Write(image.SavePngToBuffer());
            }
            using var csv=new StreamWriter(new FileStream(Path.Combine(folder,"country.csv"),FileMode.CreateNew));
            csv.WriteLine("scenario,year,provinces,rural,role,people,next_people,loaded,delivered_from_provinces,road,water,eaten,shortage,closing_stock,scholars,refused_migrants,harvest,local_needs,unshipped,migrants,births,deaths,outbreak_deaths,burned,repaired,damaged,clean,drains,watch,civic_income,civic_spent,treasury,wood,wood_in,wood_used,forest,regrown,bridges,relief");
            void Record(string key)
            {
                foreach(var r in m.Valley!.National)
                {
                    Require(r.Balanced,"Harvest balance");
                    foreach(var role in Enum.GetValues<CityRole>())
                    {
                        var c=r.At(role);
                        csv.WriteLine($"{key},{r.Year},{r.Provinces.Length},{r.Rural},{role},{c.People},{c.NextPeople},{c.ProvincialLoad},{c.DistantFood},{c.Road},{c.River},{c.Eaten},{c.Shortage},{c.Stock},{c.Scholars},{c.MigrantsTurnedAway},{r.Provinces.Sum(p=>p.Harvest)},{r.Provinces.Sum(p=>p.Reserved)},{r.Provinces.Sum(p=>p.Remaining)},{c.NetMigration},{c.Civic.Births},{c.Civic.Deaths},{c.Civic.Illness},{c.Civic.Burned},{c.Civic.Repaired},{c.Civic.Damaged},{c.Civic.Clean},{c.Civic.Drains},{c.Civic.Watch},{c.Civic.Income},{c.Civic.Spent},{c.Civic.Closing},{c.Civic.Lumber},{c.Civic.Sawn},{c.Civic.Used},{c.Civic.Forest},{c.Civic.Regrown},{c.Civic.Bridges},{c.Civic.Relief}");
                    }
                }
            }
            var baseline=m.Valley!.National;
            Require(baseline.Length==360 && m.SeasonIndex==304 && yearsBar.MaxValue==360,"Country clock");
            Record("empire");
            await Capture("Country");
            SelectWorks(10);await Capture("CountryGrain");SelectWorks(9);
            foreach(int size in new[]{0,1,3,2})
            {
                ChangeRealm(size,1);
                if(size!=2)Record(new[]{"county","kingdom","empire","partition"}[size]);
                var r=m.Valley!.National[304];
                if(size==1)
                {
                    var kingdom=m.Valley!;
                    var plan=new CityPlan(kingdom.Seed,CityPlan.Ground.Ridge,CityPlan.Supply.Local,kingdom.Country);
                    int gap=0;
                    for(int t=0;t<kingdom.Market.Length;t++)
                    {
                        plan.Populate(kingdom,t);
                        gap=Math.Max(gap,plan.People-plan.Housed);
                    }
                    GD.Print($"KINGDOM maximum housing gap {gap}");
                    Require(gap==0,"Kingdom housing");
                }
                GD.Print($"NATION {size} Y305 {r.Port.People} port {r.Capital.People} court {r.Market.People} market");
            }
            SeekHistory(360);
            Require(aheadYear.Disabled,"Country end");
            SelectWorks(12);
            foreach(var role in new[]{1,0,2})
            {
                ChangeRealm(2,role);
                var v=m.Valley!;
                var plan=m.Plan!;
                Require(v.Market.SequenceEqual(baseline.Select(r=>r.At((CityRole)role))),"Changing focus affected residents");
                int shortfall=0;
                for(int i=0;i<v.Market.Length;i++)
                {
                    plan.Populate(v,i);
                    shortfall=Math.Max(shortfall,plan.People-plan.Housed);
                    var civic=v.Market[i].Civic;
                    Require(plan.Watered==civic.Clean && plan.Drained==Math.Min(civic.Drains,plan.People),"Service allocation");
                    Require(plan.Plots.Sum(p=>p.Damage)==civic.Damaged,"Repair register");
                    if(i%16==0)
                        Require(plan.Plots.Where(p=>p.Home && p.Built).All(p=>float.IsFinite(p.MarketWalk) &&
                            plan.Route(p).All(l=>l.Opened<=i+1)),"Unreachable home");
                }
                GD.Print($"PLAN {role} peak {plan.Peak} capacity gap {shortfall} courts {plan.Occupied} plots {plan.Plots.Count}");
                SeekHistory(305);
                await Capture($"CountryPlan{role}");
                Require(shortfall==0,"Unhoused population in "+plan.Name);
                if(role==0)
                {
                    GD.Print($"STREETS {plan.Lanes.Count(l=>l.Opened<=305)} roads, {plan.Lanes.Count(l=>l.Bridge && l.Opened<=305)} extra bridges, {plan.WellCount} wells");
                    ChangeHousing(7);await Capture("Routes");
                    ChangeHousing(2);
                    var home=plan.Plots.Where(p=>p.Home && p.Residents>0).MaxBy(p=>p.MarketWalk)!;
                    InspectPlan(home);await Capture("Walk");
                    InspectPlan(null);SeekHistory(1);FocusOn(m.Selection);
                    Require(m.HousingLayer==6 && plan.SupplyYear.Civic.Burned+plan.SupplyYear.Civic.Illness>0,"Missed crisis");
                    SeekHistory(Array.FindLastIndex(v.Market,c=>c.Civic.Burned>0)+1);
                    await Capture("Fire");ChangeHousing(2);
                    foreach(int date in new[]{1,100,200,260,305})
                    {
                        SeekHistory(date);await Capture("Port"+date);
                    }
                }
                if(role==1)
                {
                    foreach(int date in new[]{1,100,200,260})
                    {
                        SeekHistory(date);await Capture("Capital"+date);
                    }
                    SeekHistory(305);
                    ChangeHousing(3);
                    Require(m.Urban!.People==plan.People && m.Urban.Families.All(f=>f.Balanced),"Household replay");
                    ChangeHousing(2);
                }
            }
            SelectWorks(9);ChangeRealm(2,1);
            foreach(int policy in new[]{1,2,0})
            {
                policyMenu.Select(policy);ChangeTrade((int)MarketCase.Country);
                var sample=m.Valley!.National;
                Require(sample.Take(209).Zip(baseline).All(x=>x.First.Capital==x.Second.Capital &&
                    x.First.Port==x.Second.Port && x.First.Market==x.Second.Market),"Retroactive spending");
                if(policy==0)
                {
                    Require(sample.Zip(baseline).All(x=>x.First.Capital==x.Second.Capital && x.First.Port==x.Second.Port),"Policy replay");
                    break;
                }
                Require(sample.Skip(209).Zip(baseline.Skip(209)).Any(x=>x.First.Port.People!=x.Second.Port.People),"No response to policy");
                if(policy==1)Require(sample.Skip(209).Take(40).All(r=>r.Port.Civic.Spent==0),"Work during freeze");
                else Require(sample.Any(r=>r.Port.Civic.Relief>0),"No prevention");
                Record(policy==1?"deferred":"prevention");
                GD.Print($"POLICY {policy} port Y249 {sample[248].Port.People} Y305 {sample[304].Port.People}");
            }
            ChangeTrade((int)MarketCase.CountrySiege);
            SeekHistory(327);
            Record("blockade");
            var years=m.Valley!.National;
            Require(years[318].Capital==baseline[318].Capital && years[326].Port.River==0 &&
                years[326].Port.People<baseline[326].Port.People,"Blockade comparison");
            await Capture("CountryBlockade");
            ChangeTrade(0);
            Require(m.SeasonIndex==159 && yearsBar.MaxValue==160,"Return to short history");
            GD.Print("COUNTRY_PREVIEW_OK");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
