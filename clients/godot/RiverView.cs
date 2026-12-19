using System;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Strata.Simulation.Millennium;

public partial class SurveyView
{
    private OptionButton riverChoice=null!;
    private static readonly string[] RiverNames=["Choose a scenario","Normal seasons","Late rain","Late rain · farms first",
        "Late rain · equal shares","Coastal families","No sea fish trade","Families without trade"];
    private static readonly WatershedRules[] RiverVariants=[new(),new(RainDelayPercent:90),
        new(RainDelayPercent:90,Council:WaterRule.FarmsFirst),new(RainDelayPercent:90,Council:WaterRule.EqualShares),
        new(CoastalFamilies:true),new(FishTrade:false),new(CoastalFamilies:true,FishTrade:false)];
    private bool riverLoading;
    private async void OpenRiver(int index,bool smoke=false)
    {
        if(riverLoading || index==0)return;
        riverLoading=true;
        bool startup=millennium==null;
        if(startup){useCustoms=useTransport=useBuildings=useWalking=true;BuildEmpire();emSeed.Value=7;}
        emClock.Stop();
        bool first=em.History?.Watershed==null;
        var loading=Add(this,new ColorRect{Color=new("0E2026"),FocusMode=FocusModeEnum.All});
        loading.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        loading.GrabFocus();
        var message=Add(loading,new Label{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
        message.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        message.AddThemeFontSizeOverride("font_size",22);
        message.AddThemeColorOverride("font_color",new("EEDDC0"));
        try
        {
            int seed=(int)emSeed.Value,progress=0,last=-1;
            var policy=(ImperialPolicy)emPolicy.Selected;
            var customs=SettingsForRun()??new Customs();
            var task=Task.Run(()=>{
                var h=new EmpireHistory(seed,policy,customs,walking:true,throughYear:0,watershed:RiverVariants[index-1]);
                h.ContinueTo(EmpireHistory.Duration,n=>Volatile.Write(ref progress,n));
                return h;
            });
            while(!task.IsCompleted)
            {
                int now=Volatile.Read(ref progress);
                if(now!=last)message.Text=$"S T R A T A     /     R I V E R   B A S I N S\n\n{RiverNames[index]}\n\nYear {now} of {EmpireHistory.Duration}";
                last=now;
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!IsInsideTree())return;
            }
            var history=await task;
            useCustoms=useTransport=useBuildings=useWalking=true;
            riverChoice.Select(index);
            DisplayEmpire(history,startup);
            if(first)SeekEmpire(118);
            if(startup){socialBar.Visible=false;ShowEmpire();PickTown(11);}
            Report(21);
            if(smoke)
            {
                if(!emText.Text.Contains("Council") || !emText.Text.Contains("Shelter") || !riverChoice.Visible || history.CompletedYears!=1000 ||
                    history.Years[117].Land[11].Harvest<=0)throw new InvalidOperationException("Missing river report");
                Report(18);
                if(!emText.Text.Contains("KITCHEN GARDENS") || !emText.Text.Contains("Spawning"))throw new InvalidOperationException("Missing gardens or fish");
                Report(19);
                if(!emText.Text.Contains("WINTER FEED") || !emText.Text.Contains("Condition"))throw new InvalidOperationException("Missing hay");
                Report(17);
                if(!emText.Text.Contains("Frost nights"))throw new InvalidOperationException("Missing seasonal climate");
                Report(21);
                GD.Print($"RIVER_READY {emTitle.Text} Y{em.Date} harvest {history.Years[117].Land[11].Harvest} population Y1000 {history.Years[999].People}");
                GetTree().Quit();
            }
        }
        catch(Exception e)
        {
            GD.PrintErr(e.ToString());
            if(smoke)GetTree().Quit(1);
            else
            {
                riverChoice.Select(Array.IndexOf(RiverVariants,em.History?.Watershed)+1);
                var error=new AcceptDialog{Title="River basins",DialogText=e.Message};
                AddChild(error);
                error.Confirmed+=error.QueueFree;
                error.PopupCentered();
            }
        }
        finally{riverLoading=false;loading.QueueFree();}
    }

    private static string RiverReport(CityLedger c)
    {
        if(c.River is not {} r)return "Choose a scenario above to generate a\nnew history with river basins.\n\nThe archive on disk stays unchanged.";
        var w=c.Climate!;var g=w.Season!;
        var e=g.Ecology;
        return $"LAND   /   {g.Rock}\nRain and snow   {w.Precipitation:N0} mm\nMoved later   {g.DeferredRain:N0} mm\nSoil capacity   {g.SoilLimit} mm\nFrost nights   {e.FrostNights}\nHot afternoons   {e.HotAfternoons}\nLongest dry spell   {e.LongestDrySpell} days\n\n"+
            $"Frozen soil   {e.FrozenGroundDays} days\nRunoff from frost   {e.FrozenRunoff:N1} mm\n\n"+
            $"GARDENS   /   PORTIONS\nPeas   {e.Peas.Output:N0}\nCabbage   {e.Cabbage.Output:N0}\nSquash   {e.Squash.Output:N0}\nSquash fruit set   {e.Squash.FruitSet:P0}\nFlight days   {e.FlightDays}\nFlowers visited   {e.Squash.VisitedDays} of {e.Squash.FlowerDays} days\n\n"+
            $"WILDLIFE\nShelter   {c.Wildlife.Refuge:P0}\nPrey taken   {r.PreyTaken:N0}\nPrey left   {c.Wildlife.PreyAfterHunt:N0}\nHunter needs met   {c.Wildlife.HunterFood:P0}\n\n"+
            $"WATER   /   DAYS 121–210\nFarm limit   {g.FarmShare:P0}\nIrrigation   {g.Diverted:N1} mm\nPassed on   {g.Passed:N1} mm\nLost mill days   {g.MillDaysLost}\n\n"+
            $"Council   {r.Council}\nGrower grievance   {r.FarmGrievance}/100\nMiller grievance   {r.MillGrievance}/100\nTrust   {r.Trust}/100\n\n"+
            $"FIELDS   /   GRAIN\nGross   {r.GrossGrain:N0}\nSeed   {r.SeedKept:N0}\nMill loss   {r.MillLoss:N0}\nNet   {r.GrossGrain-r.SeedKept-r.MillLoss:N0}\nFarm stores   {r.ClosingBuffer:N0}\nReleased   {r.Released:N0}\n\n"+
            $"HERDS   /   {c.Livestock.Heads:N0}\nPasture   {r.PastureFeed:N0}\nStraw fed   {r.StrawFed:N0}\nHay shortfall   {e.HayShort:N0}\nNext winter   {e.HayClosing:N0}\nMeat   {c.Livestock.Meat:N0}\nMilk   {c.Livestock.Milk:N0}\nCheese   {c.Livestock.Cheese:N0}\n\n"+
            $"KITCHENS\nCoastal relocation   {r.Arrivals:N0}\nRecipe familiarity   {r.Knowledge:P1}\nSea fish portions   {c.Kitchen[Ingredient.SeaFish].Used:N0}\nPrice after harvest   {r.PortionPrice}\nDays at higher price   {r.PriceDays}";
    }
}
