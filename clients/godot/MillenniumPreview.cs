using System;
using System.Linq;
using System.IO;
using Godot;
using Strata.Contracts;
using Strata.Simulation;
using Strata.Simulation.Millennium;
using static SurveyChecks;

public partial class SurveyView
{
    private async void MillenniumPreview(string folder,bool cultures=false,bool transport=false,bool buildings=false,bool walking=false)
    {
        try
        {
            PickMode(SurveyMode.WorldBuilder);
            if(walking)OpenWalks();else if(buildings)OpenBuildings();else if(transport)OpenTransport();else if(cultures)OpenCustoms();else ShowEmpire();
            Require(millennium!.Visible && em.History.Seat==em.City,"Open capital");
            async System.Threading.Tasks.Task Capture(string name)
            {
                if(DisplayServer.GetName()=="headless")return;
                em.QueueRedraw();
                for(int i=0;i<4;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=GetViewport().GetTexture().GetImage();
                using var file=new FileStream(Path.Combine(folder,name+".png"),FileMode.CreateNew,System.IO.FileAccess.Write);
                file.Write(image.SavePngToBuffer());
            }
            if(walking)
            {
                Require(em.Layer==8 && em.Trip!=null,"Walking view");
                var map=em.SurveyWalk();
                if(DisplayServer.GetName()!="headless")await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                em.FrameWalk();await Capture("Festival");
                em.TrafficMode=0;walkMode.Select(0);em.Recalculate();Report(15);
                await Capture("Daily");
                em.TrafficMode=1;walkMode.Select(1);
                foreach(var kind in new[]{Facility.Cemetery,Facility.Library,Facility.Shop})
                {
                    walkKind.Select((int)kind);GoToVenue(true);
                    Require(em.Trip!=null && em.End is {Home:false},"Missing venue");
                    await Capture(kind.ToString());
                }
                EventWork();Require(em.Project!=null,"No event project");
                await Capture("Widened");
                AcrossTown();
                Require(em.Trip!.Steps.Any(e=>e.Kind==AccessKind.Bridge),"No bridge");
                await Capture("Across");
                em.TrafficMode=2;walkMode.Select(2);em.Recalculate();Report(15);
                em.FocusWard(em.Start!.Value.Plot,12);await Capture("Door");
                var house=em.Start.Value;
                SwitchMap(1);em.Plot=house.Plot;Report(3);emDoor.Value=house.First;AddressWalk();
                Require(em.Start?.Point==house.Point && em.End==null,"Address selection failed");
                SeekEmpire(1);FirstWalk();await Capture("First");
                SeekEmpire(360);FirstWalk();await Capture("Mature");
                SeekEmpire(210);Require(em.SurveyWalk().Doors.SequenceEqual(map.Doors),"Rewind drift");
                GD.Print($"WALKS_PREVIEW_OK seed {em.History.Seed} doors {map.Doors.Count}");
                GetTree().Quit();return;
            }
            if(buildings)
            {
                Require(em.Layer==7 && em.History.BuildingsEnabled && em.Date==210,"Civic start");
                Require(em.Sites.Select(b=>b.Kind).Distinct().Count()==9,"Missing city types");
                await Capture("Register");
                int rural=(int)villageNumber.Value-1;
                ShowLocal(rural);
                Require(em.Sites.Length>=4 && em.History.Village(em.City,rural,em.Date).PartOfCity==0,"Independent village");
                await Capture("Village");
                NextBuilding();Require(emText.Text.Contains("BUILDING HISTORY"),"Inspection");
                await Capture("Churchyard");
                ShowLocal(-1);
                foreach(var kind in new[]{Facility.Hospital,Facility.Library,Facility.Camp})
                {
                    em.ServiceFilter=(int)kind;buildingType.Select((int)kind+1);em.Chosen=-1;
                    NextBuilding();
                    Require(em.Chosen>=0 && emText.Text.Contains("Founded"),"Missing site");
                    await Capture(kind.ToString());
                }
                ShowLocal(-1);SeekEmpire(100);
                await Capture("Early");
                SeekEmpire(360);await Capture("Capital");
                int site=em.Sites.First(b=>b.Village>=0).Village;
                ShowLocal(site);
                int joined=em.History.Village(em.City,site,360).PartOfCity;
                Require(em.Sites.Any(s=>s.Village==site) && joined>0,"No annexation");
                await Capture("Annexed");
                SeekEmpire(joined-1);Require(em.Sites.All(b=>b.Plot<0),"Rewind annexation");
                await Capture("Independent");
                GD.Print($"BUILDINGS_PREVIEW_OK seed {em.History.Seed} village {rural+1} joined {joined}");
                GetTree().Quit();return;
            }
            if(transport)
            {
                Require(em.Layer==6 && emText.Text.Contains("WORKING ANIMALS"),"Transport overview");
                await Capture("Transport");
                var pens=em.History.Years[em.Date-1].Cities[em.City].Transport!.Yards
                    .Where(y=>y.Kind==YardKind.Pasture).MaxBy(y=>y.Animals);
                em.Plot=pens.Plot;em.FocusWard(pens.Plot,8);Report(13);
                Require(emText.Text.Contains("Grazing"),"Missing pasture");
                await Capture("Pasture");
                SeekEmpire(360);
                var teams=em.History.Years[359].Cities[em.City].Transport!;
                var court=teams.Yards.First(y=>y.Kind==YardKind.House && y.Animals>0);
                em.Plot=court.Plot;em.FocusWard(court.Plot,6);Report(13);
                await Capture("Courts");
                Require(visitCourt.Visible,"Missing stable visit");
                VisitCourt();
                Require(emText.Text.Contains("REAR COURT"),"Home selection");
                await Capture("Alleys");
                SwitchMap(6);SeekEmpire(153);await Capture("Early");
                SeekEmpire(360);await Capture("Freight");
                Require(em.History.Years[359].Cities[em.City].Transport==teams,"Unexpected rerun");
                int early=teams.LaneCount;
                SeekEmpire(1);
                Require(em.History.Years[0].Cities[em.City].Transport!.LaneCount==0 && early>0,"Alley rewind");
                GD.Print($"TRANSPORT_PREVIEW_OK seed {em.History.Seed} horses {teams.Horses} oxen {teams.Oxen}");
                GetTree().Quit();return;
            }
            if(cultures)
            {
                Require(em.History.Society==new Customs(),"Customs defaults");
                var h=em.History;
                int city=h.Seat;
                Require(h.First(city,1000000)>0 && socialBar.Visible,"Missing culture controls");
                SeekEmpire(h.First(city,1000000));
                Report(7);await Capture("Succession");
                SwitchMap(4);await Capture("Patrons");
                SwitchMap(1);Report(8);await Capture("Assembly");
                int plot=h.Sanctuaries(city).First().Plot;
                em.PickDistrict!(plot);
                Require(emText.Text.Contains("House ") && emText.Text.Contains("Free assemblies"),"Missing district story");
                await Capture("Founder");
                SeekEmpire(1000);Report(9);await Capture("Scholars");
                Require(h.Years[^1].Cities[city].Imported>0,"No imported techniques");
                int oldDate=em.Date;
                religionBox.Select(0);GenerateEmpire(false);Report(11);
                Require(em.Date==oldDate && oldDate==1000 && em.City==city && emText.Text.Contains("High See") &&
                    emText.Text.Contains("Free assemblies"),"Comparison lost");
                await Capture("Compare");
                SeekEmpire(504);Report(8);
                if(DisplayServer.GetName()!="headless")em.FocusWard(EmpireHistory.Centre,2.1f);
                await Capture("HighSee");
                SwitchMap(5);
                int localYear=em.History.First(city,70000);
                SeekEmpire(localYear);
                var meeting=em.Community();
                Require(meeting.Venues>0 && meeting.Serving<=meeting.StaffLimit &&
                    meeting.Serving==meeting.Staffed.Sum(),"Missing local congregations");
                if(DisplayServer.GetName()!="headless")em.FocusWard(EmpireHistory.Centre,2.2f);
                await Capture("Parishes");
                SwitchMap(1);SeekEmpire(504);
                if(DisplayServer.GetName()!="headless")em.FocusWard(EmpireHistory.Centre,2.1f);
                religionBox.Select(2);GenerateEmpire(false);Report(8);
                Require(em.History.Years[^1].Cities[city].Interventions==0,"Monastic mandate");
                await Capture("Retreats");
                em.ResetLens();
                successionBox.Select(0);authorityBox.Select(0);driftBox.Select(0);
                GenerateEmpire(false);Report(7);
                Require(em.History.Years[^1].Cities[city].Divisions==0,"Undivided estate");
                await Capture("Eldest");
                studyBox.Select(1);customBox.Select(0);GenerateEmpire(false);
                SeekEmpire(em.History.Peak(city));Report(9);
                Require(em.History.Years.Any(y=>y.Cities[city].AcademyCost>0),"No academy funding");
                await Capture("Academies");
                int adoptions=em.History.Years[^1].Cities[city].Applied;
                studyBox.Select(2);GenerateEmpire(false);SeekEmpire(1000);Report(9);
                Require(em.History.Years[^1].Cities[city].Applied>adoptions,"Unchanged reviews");
                await Capture("Practical");
                GD.Print($"CULTURES_PREVIEW_OK Y{h.First(city,1000000)} peak {h.Years[h.Peak(city)-1].Cities[city].Next} Y{h.Peak(city)}");
                GetTree().Quit();
                return;
            }
            using var csv=new StreamWriter(new FileStream(Path.Combine(folder,"millennium.csv"),FileMode.CreateNew));
            csv.WriteLine("policy,year,national,urban,capital,opening,residents,births,deaths,migration,annexed,rations_delivered,local_delivered,rations_short,stored,housing,water,drainage,districts,rebuilt,bank,loans,defaults,rent,unrest,scholars,closed_routes,crisis_flags");
            void Record()
            {
                var h=em.History;
                int i=h.Seat;
                foreach(var a in h.Years)
                {
                    var c=a.Cities[i];
                    int urban=a.Cities.Sum(t=>t.Next);
                    csv.WriteLine($"{h.Policy},{a.Year},{urban+a.Land.Sum(v=>v.Next)},{urban},{h.Sites[i].Name},{c.People},{c.Next},{c.Births},{c.Deaths},{c.Migration},{c.Absorbed},{c.Food},{c.Origins[i]},{c.Shortage},{c.Store},{c.Seats},{c.Water},{c.Sanitation},{c.Districts},{c.Rebuilt},{c.Bank},{c.Loans},{c.Defaults},{c.Rent},{c.Unrest},{c.Scholars},{a.Edges.Count(e=>e.Closed)},{(int)c.Events}");
                    Require(a.Balanced,"Census imbalance");
                }
                GD.Print($"{h.Policy} {h.Sites[i].Name} million Y{h.First(i,1000000)}, peak {h.Years[h.Peak(i)-1].Cities[i].Next} Y{h.Peak(i)}, decline Y{h.Decline(i)}");
            }
            Record();
            var start=em.Date;
            Require(start>1 && em.History.Years[start-1].Cities[em.City].Next>=1000000 && em.History.Years[start-2].Cities[em.City].Next<1000000,"First million");
            await Capture("Million");
            Report(18);
            Require(emText.Text.Contains("Town suppers"),"Missing regional meals");
            await Capture("Kitchens");
            Report(19);
            Require(emText.Text.Contains("CATTLE"),"Missing cattle");
            await Capture("Herds");
            Report(20);
            Require(emText.Text.Contains("Limestone"),"Missing foundry resources");
            await Capture("Foundries");
            Report(0);
            if(DisplayServer.GetName()!="headless")
            {
                em.FocusWard(EmpireHistory.Centre,3.4f);
                await Capture("OldTown");
                em.ResetLens();
            }
            SwitchMap(0);await Capture("Country");
            Report(6);await Capture("Suppliers");
            em.PickCity!(em.History.Seat);
            SeekEmpire(1);
            Require(em.Layer==1 && em.View.People.Sum()<3000,"Founding");
            await Capture("Founding");
            JumpEmpire(1);await Capture("HundredThousand");
            JumpEmpire(4);Require(start==em.Date,"Rewind");
            JumpEmpire(5);
            Require(em.Date==em.History.Peak(em.City),"Peak");
            await Capture("Peak");
            em.PickDistrict!(EmpireHistory.Centre);
            Require(em.Plot==EmpireHistory.Centre && emReport.Selected==3 && emDoor.Visible,"District selection");
            emDoor.Value=2;
            await Capture("Household");
            Report(2);await Capture("Dynasty");
            Report(1);await Capture("Bank");
            SwitchMap(2);await Capture("Districts");
            SwitchMap(3);await Capture("Growth");
            JumpEmpire(6);await Capture("Decline");
            int seat=em.City;
            PickTown(11);SwitchMap(1);JumpEmpire(5);
            await Capture("Reedhaven");
            PickTown(seat);
            for(int i=1;i<=3;i++)
            {
                emPolicy.Select(i);GenerateEmpire(false);Record();
                SeekEmpire(i==3?705:525);SwitchMap(0);Report(5);
                await Capture(((ImperialPolicy)i).ToString());
            }
            csv.Flush();
            GD.Print("MILLENNIUM_PREVIEW_OK");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
