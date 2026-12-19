using System;
using System.IO;
using System.Linq;
using Godot;
using Strata.Contracts;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private async void EconomyPreview(string folder)
    {
        try
        {
            PickMode(SurveyMode.WorldBuilder);
            await OpenEconomy();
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
            Require(m.FreightVisible && freightBar.Visible && !findCarrier.Disabled,"Freight controls");
            var baseline=m.Valley!.National;
            using var csv=new StreamWriter(new FileStream(Path.Combine(folder,"freight.csv"),FileMode.CreateNew));
            csv.WriteLine("law,year,city,people,resident_carriers,visiting,away,changed_employer,loaded,food_gap,opening,duty,bonuses,rebates,closing,net_bill,suppliers,dividends");
            void Record()
            {
                var v=m.Valley!;
                foreach(var r in v.National)
                {
                    int balance=0;
                    foreach(var role in Enum.GetValues<CityRole>())
                    {
                        var c=r.At(role);
                        var o=r.Freight.At(role);
                        csv.WriteLine($"{v.Country.Freight},{r.Year},{role},{c.People},{o.Residents.Length},{o.Visiting},{o.Away},{o.Residents.Count(h=>h.Changed)},{c.Sent},{c.Shortage},{o.Opening},{o.Duty},{o.Premium},{o.Rebates},{o.Closing},{o.Bill},{o.Suppliers},{o.Dividends}");
                        balance+=o.Residents.Sum(h=>h.Net)+o.Dividends+o.Suppliers-o.Bill+o.Closing-o.Opening;
                    }
                    Require(balance+r.Freight.Firms.Sum(f=>f.Closing-f.Opening)==0,"Money lost between towns");
                }
                GD.Print($"LAW {v.Country.Freight} Y305 visitors {v.National[304].Freight.Offices[0].Visiting} port {v.National[304].Port.People} market {v.National[304].Market.People}");
            }
            void Audit()
            {
                var v=m.Valley!;
                var book=register!;
                for(int y=0;y<v.National.Length;y++)
                {
                    var o=v.National[y].Freight.At(v.Country.Role);
                    var families=book.At(y+1).Families;
                    var seen=new bool[o.Residents.Length];
                    int receipts=0,paid=0;
                    foreach(ref readonly var f in families.AsSpan())
                    {
                        Require(f.Balanced,"Family account");
                        receipts+=f.Distribution;paid+=f.FreightCharge;
                        if(f.Carrier<=0)continue;
                        Require(!seen[f.Carrier-1] && f.Income>=o.Residents[f.Carrier-1].Net,"Duplicate wage");
                        seen[f.Carrier-1]=true;
                    }
                    Require(seen.All(x=>x) && receipts==o.Suppliers+o.Dividends && paid==o.Bill,"Freight settlement");
                }
            }
            Record();
            await Capture("Guilds");
            Require(freightLaw.Size.X>=180 && firmMenu.Size.X>=155,"Collapsed freight menus");
            SelectFleet(1);
            Require(firmMenu.Selected==1 && !findCarrier.Disabled,"Fleet selection");
            await Capture("Employer");
            FindCarrier(0);
            Require(tracked>=0 && m.ChosenPlot!=null && tenantList.Visible,"Find carrier");
            int id=tracked;
            await Capture("Contract");
            SeekHistory(306);SeekHistory(305);
            Require(tracked==id && m.ChosenPlot!=null,"Lost family on rewind");
            SeeBudget();
            Require(m.SocietyVisible && tracked==id && pickedBody.Text.Contains(Firms[0]),"Household income");
            ChangeHousing(8);SelectFleet(0);
            Audit();
            foreach(int option in new[]{1,2})
            {
                freightLaw.Select(option);ChangeTrade((int)MarketCase.Country);
                Record();
                var run=m.Valley!.National;
                Require(run.Take(209).Zip(baseline).All(pair=>pair.First.Port==pair.Second.Port &&
                    pair.First.Freight.Firms.SequenceEqual(pair.Second.Freight.Firms)),"Retroactive hiring");
                if(option==1)Require(run.Skip(209).All(r=>r.Freight.Offices.All(o=>o.Away==0)),"Closed guild");
                else
                {
                    Require(run.Skip(209).Any(r=>r.Freight.Offices[0].Visiting>0),"Unfilled port");
                    await Capture("Bounty");
                    ChangeRealm(2,1);
                    int most=Enumerable.Range(209,151).MaxBy(t=>run[t].Freight.Offices[1].Away);
                    SeekHistory(most+1);
                    Require(!otherCity.Disabled,"No seasonal workers");
                    FindCarrier(1);
                    Require(pickedBody.Text.Contains("Working away"),"Travel costs");
                    GD.Print($"AWAY {most+1} {pickedName.Text} {pickedBody.Text.Replace('\n',' ')}");
                    await Capture("Seasonal");
                    Audit();
                    ChangeRealm(2,2);
                    Audit();
                }
            }
            ChangeTrade((int)MarketCase.Connected);
            Require(!freightBar.Visible && m.HousingLayer==2,"Invalid mode");
            GD.Print("ECONOMY_PREVIEW_OK");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
