using Godot;
using System;
using System.IO;
using System.Linq;
using Strata.Contracts;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private async void FoodPreview(string folder)
    {
        try
        {
            PickMode(SurveyMode.WorldBuilder);
            await OpenValley(1,107,report:13);
            var m=explorerMap;
            m.MouseFilter=Control.MouseFilterEnum.Ignore;
            async System.Threading.Tasks.Task Capture(string name)
            {
                if(DisplayServer.GetName()=="headless")return;
                m.QueueRedraw();
                for(int tick=0;tick<4;tick++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var img=GetViewport().GetTexture().GetImage();
                using var file=new FileStream(Path.Combine(folder,name+".png"),FileMode.CreateNew,System.IO.FileAccess.Write);
                file.Write(img.SavePngToBuffer());
            }
            using var csv=new StreamWriter(new FileStream(Path.Combine(folder,"provisions.csv"),FileMode.CreateNew));
            csv.WriteLine("scenario,seed,year,law,people,born,arrived,left,died,hunger_deaths,hunger_departures,opening,spoilage,carried,farms,fish,river_stock,ordered,loaded,lost,imports,exports,need,eaten,short,overflow,stock,capacity,credit_in,earned,paid,credit,plots_inherited,owners,rights,abandoned_since,settling_homes,eligible_claims,restored,charter,disputed,closed_credit,source,source_open,source_close,purse,source_stock,source_credit");
            void Record(string name)
            {
                var v=m.Valley!;
                for(int y=0;y<v.History.Length;y++)
                {
                    var r=v.History[y];var f=v.Food[y];var a=v.Fish[y];
                    Require(f.Balanced && v.Exchange(y).Balanced && f.Loaded==v.Exchange(y).ToValley,"Unbalanced exchange");
                    int titles=v.Parcels.Count(p=>p.Register[y].Since==y+1 && p.Register[y].Change is FarmValley.Transfer.Child or FarmValley.Transfer.Spouse);
                    int owners=v.Parcels.Select(p=>p.Register[y].Owner?.Id).Where(id=>id!=null).Distinct().Count();
                    csv.WriteLine($"{name},{v.Seed},{y+1},{v.Rules.At(y+1)},{r.Count},{r.Born},{r.Arrived},{r.Left},{r.Died},{r.HungerDeaths},{r.HungerDepartures},{f.Opening},{f.Spoiled},{f.Carried},{f.Harvest-a.Catch},{a.Catch},{a.Remaining},{f.Ordered},{f.Loaded},{f.Lost},{f.Imported},{f.Sent},{f.Need},{f.Eaten},{f.Short},{f.Overflow},{f.Stock},{f.Capacity},{f.CreditIn},{f.Earnings},{f.Paid},{f.Credit},{titles},{owners},{v.Rules.Vacant},{v.Returns[y].VacantSince},{v.Returns[y].Homes},{v.Returns[y].Claims},{v.Returns[y].Restored?.Count??0},{(r.UnderCharter?1:0)},{v.Returns[y].Disputed},{f.ClosedAccount},{v.Passage[y].Name},{v.Passage[y].Opening},{v.Passage[y].Closing},{f.Purse},{v.Passage[y].Grain},{v.Passage[y].Coins}");
                }
                GD.Print($"PROVISIONS {name} pop {v.History[106].Count}/{v.History[^1].Count}, shortage years {v.Food.Count(f=>f.Short>0)}, hunger deaths {v.History.Sum(h=>h.HungerDeaths)}, departures {v.History.Sum(h=>h.HungerDepartures)}");
            }
            var baseline=m.Valley!;
            Require(villageBar.Visible && m.Report==13 && m.SeasonIndex==106,"Food controls");
            Record("connected");await Capture("Food");
            Require(DisplayServer.GetName()=="headless" || firstLaw.Size.X>140 && laterLaw.Size.X>140 && foodTarget.Size.X>100,"Clipped controls");
            SeekHistory(106);await Capture("Before");SeekHistory(107);
            NextShortage();
            Require(baseline.Food[m.SeasonIndex].Short>0,"Seek shortage");
            await Capture("Shortage");
            SeekHistory(107);
            foreach(var law in new[]{1,2,3})
            {
                laterLaw.Select(law);ChangeLaw();
                var changed=m.Valley!;
                Require(changed.Rules.At(59)==FarmValley.Succession.Shares && (int)changed.Rules.At(60)==law &&
                    changed.Food.Take(59).SequenceEqual(baseline.Food.Take(59)) &&
                    changed.Parcels.Zip(baseline.Parcels).All(p=>p.First.Register.Take(59).SequenceEqual(p.Second.Register.Take(59))),"Retroactive reform");
                Require(changed.Parcels.Zip(baseline.Parcels).Any(p=>!p.First.Register.SequenceEqual(p.Second.Register)),"Reform had no effect");
                Record("reform_"+law);
            }
            await Capture("Reform");
            laterLaw.Select(0);ChangeLaw();
            foodTarget.Select(0);ChangeLaw();
            Require(m.Valley!.Food.All(f=>f.Target==0),"Zero reserve rule");
            Record("sell_first");
            foodTarget.Select(3);ChangeLaw();Record("six_months");
            foodTarget.Select(2);ChangeLaw();
            Require(m.Valley!.Food.SequenceEqual(baseline.Food),"Restoring food policy");
            ChangeTrade((int)MarketCase.Blockade);SeekHistory(52);
            Require(m.Valley!.Food.Take(44).SequenceEqual(baseline.Food.Take(44)) &&
                m.Valley.Food.Skip(44).Take(8).All(f=>f.Imported+f.Sent==0),"Blockade leak");
            Record("blockade");await Capture("Blockade");
            ChangeTrade((int)MarketCase.IsolatedValley);
            Require(m.Valley!.Food.All(f=>f.Imported+f.Sent==0),"Isolated trade");
            Record("isolated");
            foreach(int seed in new[]{5,9,13})
            {
                NewValley(seed);SelectWorks(13);SeekHistory(107);
                Record("connected");await Capture("Food"+seed);
            }
            NewValley(9);SelectWorks(13);
            var harewick=m.Valley!;
            int empty=Array.FindIndex(harewick.History,h=>h.Count==0);
            Require(empty>0,"Missing abandonment");
            SeekHistory(empty+1);await Capture("Vacant");
            for(int law=0;law<3;law++)
            {
                vacantLaw.Select(law);ChangeLaw();
                var v=m.Valley!;
                Require((int)v.Rules.Vacant==law && v.Weather.SequenceEqual(harewick.Weather) &&
                    v.Food.Take(empty+1).SequenceEqual(harewick.Food.Take(empty+1)),"Rights changed prior seasons");
                if(law!=0)Record("vacant_"+law);
                SeekHistory(empty+1);NextReturn();
                int t=m.SeasonIndex;
                var entry=v.Returns[t];
                GD.Print($"RETURN {law} year {t+1} {v.History[t].Count} people {entry.Claims} claims {entry.Decision} final {v.History[^1].Count}");
                Require(entry.Settled && entry.Disputed>0 && v.Food[t].CreditIn==0 &&
                    v.History[t].UnderCharter==(law==2) && (entry.Restored?.Count>0)==(law==0),"Incorrect settlement");
                Require(focusPick.Visible && (DisplayServer.GetName()=="headless" || vacantLaw.Size.X>130),"Missing settlement controls");
                await Capture("Return"+law);
                FocusOn(m.Selection);
                Require(m.Report==0 && m.LocalField==entry.Example && pickedBody.Text.Contains(entry.Hearings![entry.Example]),"Wrong disputed field");
                if(law==0)
                {
                    Require(pickedBody.Text.Contains("family claim restored"),"Missing restored title");
                    await Capture("Dispute");
                    SeekHistory(empty+1);
                    Require(!pickedBody.Text.Contains("family claim restored"),"Future ruling revealed");
                    await Capture("Deserted");
                }
                SelectWorks(13);
            }
            vacantLaw.Select(0);ChangeLaw();
            Require(m.Valley!.Food.SequenceEqual(harewick.Food) && m.Valley.Chronicle.SequenceEqual(harewick.Chronicle),"Returns changed on replay");
            ChangeTrade((int)MarketCase.IsolatedValley);
            Require(m.Valley!.Returns.All(e=>!e.Settled),"Settlers crossed a closed route");
            NewValley(1);SelectWorks(13);
            ChangeTrade((int)MarketCase.Country);
            Require(m.Valley!.Food.Length==360 && lawDate.MaxValue==360,"Country history");
            Record("country");
            SelectWorks(0);
            Require(!villageBar.Visible && !m.CityVisible,"Village controls not restored");
            GD.Print("FOOD_PREVIEW_OK");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
