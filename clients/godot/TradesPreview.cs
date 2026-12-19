using System;
using System.Linq;
using System.IO;
using Godot;
using Strata.Simulation;
using Strata.Contracts;
using static SurveyChecks;

public partial class SurveyView
{
    private async void TradesPreview(string folder)
    {
        try
        {
            PickMode(SurveyMode.WorldBuilder);
            await OpenTrades();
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
            using var csv=new StreamWriter(new FileStream(Path.Combine(folder,"trades.csv"),FileMode.CreateNew));
            csv.WriteLine("priority,year,city,people,households,farmers,makers,builders,dealers,carriers,tools_farms,tools_frames,frames_sold,standing_wood,cut,regrowth,grain_cost,household_bill,private_payroll,dividends,migration,harvest_all_provinces");
            void Record()
            {
                var v=m.Valley!;
                foreach(var c in v.National)
                {
                    var e=c.Economy;
                    foreach(var role in Enum.GetValues<CityRole>())
                    {
                        var t=e.At(role);
                        int Jobs(int i)=>t.Firms[i].Staff+t.Firms[i+1].Staff;
                        csv.WriteLine($"{v.Country.Supply},{c.Year},{role},{c.At(role).People},{t.Homes.Length},{Jobs(0)},{Jobs(2)},{Jobs(4)},{Jobs(6)},{c.At(role).Carriers},{t.FarmTools},{t.FrameTools},{t.Frames},{t.Forest},{t.Cut},{t.Regrown},{t.GrainCost},{t.Bill},{t.Payroll},{t.Dividend},{c.At(role).NetMigration},{c.Provinces.Sum(p=>p.Harvest)}");
                    }
                }
                var r=v.National[304];
                GD.Print($"PRIORITY {v.Country.Supply} Y305 port {r.Port.People} capital {r.Capital.People} market {r.Market.People} tools {r.Economy.Towns.Sum(t=>t.FarmTools)}");
            }
            void Audit()
            {
                var v=m.Valley!;
                var series=register!;
                for(int t=0;t<v.National.Length;t++)
                {
                    var city=v.National[t].Economy.At(v.Country.Role);
                    var row=series.At(t+1);
                    int bill=0,income=0,pay=0;
                    var indexed=new bool[city.Homes.Length];
                    foreach(ref readonly var h in row.Families.AsSpan())
                    {
                        var job=city.Homes[h.JobSlot];
                        Require(h.Balanced && h.Id==job.Id && !indexed[h.JobSlot],"Employment identity");
                        indexed[h.JobSlot]=true;
                        bill+=h.BusinessBill;income+=h.BusinessIncome;
                        if(job.Firm>0)pay+=city.Firms[job.Firm-1].Wage;
                    }
                    Require(row.People==v.Market[t].People && indexed.All(b=>b) &&
                        bill==city.Bill && pay==city.Payroll && income==city.WoodIncome+city.Dividend,"Private city balance");
                }
            }
            Require(m.TradesVisible && tradesBar.Visible,"Trade layer");
            Record();await Capture("Trades");
            Require(shopMenu.Size.X>=155 && toolMenu.Size.X>=155,"Toolbar collapsed");
            for(int i=1;i<=8;i++)
            {
                SelectShop(i);
                Require(!findWorker.Disabled && pickedName.Text==Shops[i-1],"Employer selection");
                if(i==3)await Capture("Workshop");
                FindJob(false);
                Require(tracked>=0 && m.ChosenPlot!=null && pickedBody.Text.Contains(Shops[i-1]),"Firm to employee");
            }
            SelectShop(0);FindJob(true);
            Require(tracked>=0 && farmBooks.Visible,"No origin holding");
            int id=tracked;
            GD.Print($"ARRIVAL {pickedName.Text} {pickedPlace.Text} {pickedBody.Text.Replace('\n',' ')}");
            await Capture("Arrival");
            ToggleHolding();
            Require(pickedBody.Text.Contains("Farm harvest"),"Holding audit");
            await Capture("Holding");
            ToggleHolding();SeeBudget();
            Require(m.SocietyVisible && tracked==id && pickedBody.Text.Contains("Province"),"Lost tenant");
            ChangeHousing(9);SelectShop(0);Audit();
            if(!exitWorker.Disabled)
            {
                NextDeparture();
                Require(pickedBody.Text.Contains("leaving"),"Departure link");
                await Capture("Leaving");
            }
            SeekHistory(305);
            var original=m.Valley!.National;
            foreach(int policy in new[]{1,2})
            {
                toolMenu.Select(policy);ChangeTrade((int)MarketCase.Country);
                var branch=m.Valley!.National;
                Require(branch.Take(209).Zip(original).All(p=>p.First.Provinces.SequenceEqual(p.Second.Provinces)),"Future orders");
                Require(branch.Skip(209).Zip(original.Skip(209)).Any(p=>!p.First.Provinces.SequenceEqual(p.Second.Provinces)),"No effect from orders");
                Record();
            }
            ChangeTrade((int)MarketCase.CountrySiege);
            SeekHistory(320);SelectShop(0);NextDeparture();
            Require(pickedBody.Text.Contains("leaving"),"Missing exodus");
            await Capture("Exodus");Audit();
            ChangeTrade(0);
            Require(!m.TradesVisible && !tradesBar.Visible,"Legacy mode");
            GD.Print("TRADES_PREVIEW_OK");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
