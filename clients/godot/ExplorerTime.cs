using Godot;
using System;
using System.Linq;

public partial class SurveyView
{
    // Retain the identity of the chosen site, even while viewing a year before construction.
    private VillageTown? observedTown;
    private MapPick observed;
    private void StepHistory(int offset)
    {
        if(chronicle==null) return;
        PlayHistory(0);
        SeekHistory((explorerMap.Valley==null?CurrentPage.Year:explorerMap.SeasonIndex+1)+offset);
    }
    private void PlayHistory(int direction,bool focus=true)
    {
        if(chronicle==null) return;
        timeDirection=direction;
        accumulated=0;
        RefreshClock();
        if(focus) explorerMap.GrabFocus();
    }
    private void TickHistory(double dt)
    {
        if(timeDirection==0 || chronicle==null) return;
        accumulated+=Math.Min(dt,.5)*new[]{1,2,5}[speedMenu.Selected];
        if(accumulated<1) return;
        accumulated-=1;
        SeekHistory((explorerMap.Valley==null?CurrentPage.Year:explorerMap.SeasonIndex+1)+timeDirection);
    }
    private void RefreshClock()
    {
        if(chronicle==null) return;
        bool generated=explorerMap.Valley!=null;
        int year=generated?explorerMap.SeasonIndex+1:CurrentPage.Year;
        bool first=year==(generated?1:chronicle.First),last=year==(explorerMap.Valley?.Market.Length??chronicle.Last);
        if(first && timeDirection<0 || last && timeDirection>0) timeDirection=0;
        yearsBar.SetValueNoSignal(year);
        clockYear.Text=$"Year {year}   ";
        backYear.Disabled=first; aheadYear.Disabled=last;
        reverseTime.Disabled=first || timeDirection<0;
        advanceTime.Disabled=last || timeDirection>0;
        pauseTime.Disabled=timeDirection==0;
        string state=timeDirection switch { -1=>"Reversing",1=>"Playing",_=>"Paused" };
        if(explorerMap.Valley is {} valley)
        {
            var roll=valley.History[year-1];
            if(explorerMap.PlanVisible)
            {
                explorerStatus.Text=$"{state}   /   Seed {valley.Seed}   ·   {valley.Market[year-1].People:N0} residents   ·   Click a district or roof   ·   Wheel to zoom   ·   Right-click to reset";
                return;
            }
            if(explorerMap.CityVisible)
            {
                if(valley.Country.Shared && explorerMap.Report!=13)
                {
                    explorerStatus.Text=$"{state}   /   Seed {valley.Seed}   ·   Choose a role to follow a city   ·   Plans opens its streets   ·   One ration feeds one person for a month";
                    return;
                }
                explorerStatus.Text=$"{state}   /   {valley.Name}  ·  Seed {valley.Seed}  ·  {roll.Count} villagers  ·  Grain in monthly rations  ·  Choose Village to return";
                return;
            }
            explorerStatus.Text=$"{state}   /   {valley.Name}  ·  Seed {valley.Seed}  ·  {roll.Count} people  ·  {roll.Homes} occupied homes  ·  {roll.Empty} vacant  ·  {roll.Built} built  ·  {valley.Weather[year-1]:N0} mm rain";
            return;
        }
        explorerStatus.Text=$"{state}    /    Recorded history    ·    {CurrentPage.Towns.Sum(t=>t.Population):N0} people    ·    {CurrentPage.Towns.Count(t=>t.Population>0)} inhabited settlements    ·    Seed 5062";
    }
    private MapPick LocateAgain(out bool absent)
    {
        absent=false;
        var old=observedTown;
        if (old==null) return observed;
        int t=Array.FindIndex(CurrentPage.Towns,v=>v.Cell==old.Cell);
        if(t<0) { absent=true; return new(Cell:old.Cell); }
        var town=CurrentPage.Towns[t];
        if(observed.Plot>=0)
        {
            int cell=old.Farm.Plots[observed.Plot].Cell;
            int plot=Array.FindIndex(town.Farm.Plots,p=>p.Cell==cell && cell>=0);
            absent=plot<0;
            return new(t,Plot:plot);
        }
        if(observed.District<0) return new(t);
        var ward=old.Districts[observed.District];
        if(observed.Building>=0)
        {
            var home=ward.Buildings[observed.Building];
            for(int d=0;d<town.Districts.Length;d++)
            {
                var district=town.Districts[d];
                int h=Array.FindIndex(district.Buildings,b=>b.Id==home.Id);
                if(h<0) continue;
                var after=district.Buildings[h];
                // A larger family can replace a shelf with a bed. Never follow the list index blindly.
                int item=-1;
                if(observed.Fixture>=0 && explorerMap.RoofsOff)
                {
                    string note=VillagePlan.InteriorItems(home)[observed.Fixture];
                    item=Array.IndexOf(VillagePlan.InteriorItems(after),note);
                }
                return new(t,d,h,Fixture:item);
            }
            absent=true;
            return new(t);
        }
        int w=Array.FindIndex(town.Districts,d=>d.Name==ward.Name);
        if(w<0) { absent=true; return new(t); }
        int garden=-1;
        if(observed.Garden>=0)
        {
            garden=Array.FindIndex(town.Districts[w].Gardens,g=>g.SequenceEqual(ward.Gardens[observed.Garden]));
            absent=garden<0;
        }
        return new(t,w,Garden:garden);
    }
    private void SeekHistory(int year)
    {
        if(chronicle==null) return;
        if(explorerMap.Valley!=null)
        {
            if(year!=explorerMap.SeasonIndex+1)explorerMap.LocalFixture=-1;
            explorerMap.SeasonIndex=Math.Clamp(year-1,0,explorerMap.Valley.Market.Length-1);
            DescribeLocal(); RefreshClock(); return;
        }
        int target=Math.Clamp(year,chronicle.First,chronicle.Last);
        if(CurrentPage.Year==target) { RefreshClock(); return; }
        try
        {
            int cell=ActiveTown.Cell;
            explorerMap.LoadYear(chronicle.Read(target));
            explorerMap.HighlightTown=Math.Max(0,Array.FindIndex(CurrentPage.Towns,t=>t.Cell==cell));
            var pick=LocateAgain(out bool absent);
            Describe(pick,false);
            if(absent) pickedBody.Text="The selected feature is absent in this year.\n\n"+pickedBody.Text;
            RefreshClock();
        }
        catch(Exception e)
        {
            PlayHistory(0,false);
            explorerStatus.Text="Replay stopped. "+e.Message;
        }
    }
}
