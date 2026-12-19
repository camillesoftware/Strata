using Godot;
using System;
using System.Linq;
using Strata.Simulation.Millennium;

public partial class SurveyView
{
    private bool useWalking;
    private VBoxContainer walkTools=null!;
    private OptionButton walkKind=null!,walkMode=null!;
    private Button walkNext=null!,walkWorks=null!,walkAddress=null!,walkStart=null!;
    private void OpenWalks()
    {
        bool start=millennium==null;
        useCustoms=useTransport=useBuildings=useWalking=true;
        if(start){BuildEmpire();emSeed.Value=7;}
        bool rebuild=em.History!=null && !em.History.WalkingEnabled;
        ShowEmpire();
        if(rebuild)GenerateEmpire(false);
        if(start)SeekEmpire(210);
        socialBar.Visible=false;
        SwitchMap(8);
    }
    private void WalkControls(Control side)
    {
        walkTools=Add(side,new VBoxContainer{Visible=false});
        var layers=Add(walkTools,new HBoxContainer());
        walkMode=Add(layers,new OptionButton{FitToLongestItem=false,CustomMinimumSize=new(180,39)});
        foreach(var label in new[]{"Daily traffic","Event traffic","Street access"})walkMode.AddItem(label);
        walkMode.Select(1);
        walkMode.ItemSelected+=i=>{em.TrafficMode=(int)i;em.Recalculate();Report(15);};
        ActionButton(layers,"Across town",AcrossTown);
        var row=Add(walkTools,new HBoxContainer());
        walkKind=Add(row,new OptionButton{FitToLongestItem=false,CustomMinimumSize=new(180,39)});
        foreach(var label in FacilityNames)walkKind.AddItem(label);
        walkKind.Select((int)Facility.Church);
        walkKind.ItemSelected+=i=>GoToVenue(true);
        walkNext=ActionButton(row,"Next site",()=>GoToVenue(false));
        var actions=Add(walkTools,new HBoxContainer());
        ActionButton(actions,"Clear",()=>{em.ClearWalk();Report(15);});
        ActionButton(actions,"Fit route",em.FrameWalk);
        ActionButton(actions,"Trace",em.TraceWalk);
        walkStart=ActionButton(actions,"Start at A",()=>EnterStreet(true,routeStart:true));
        walkWorks=ActionButton(walkTools,"Show event road works",EventWork);
        walkAddress=ActionButton(side,"Walk from this home",AddressWalk);
        walkAddress.Visible=false;
        em.OnWalk=()=>{emClock.Stop();Report(15);};
    }
    private void AddressWalk()
    {
        var door=em.SurveyWalk().Home(em.Plot,(int)emDoor.Value);
        emClock.Stop();em.ClearWalk();em.Start=door;
        em.Layer=8;emLayer.Select(8);em.FocusWard(door.Plot,12);Report(15);
    }
    private void EventWork()
    {
        emClock.Stop();
        var entries=em.History.Years.Take(em.Date).Reverse().SelectMany(y=>y.Cities[em.City].Transport!.EventRoads)
            .OrderByDescending(r=>r.Site==em.End?.Site).ToArray();
        if(entries.Length==0)return;
        int index=Array.FindIndex(entries,e=>e==em.Project);
        var project=entries[(index+1)%entries.Length];
        em.InspectProject(project);Report(15);
    }
    private void AcrossTown()
    {
        emClock.Stop();
        var map=em.SurveyWalk();
        em.Project=null;
        var banks=em.History.Valley(em.City).Wards;
        var homes=map.Doors.Where(d=>d.Home).ToArray();
        var a=homes.MinBy(d=>Math.Abs(d.Point.X-410)+Math.Abs(d.Point.Y-240));
        var other=homes.Where(d=>banks[d.Plot].South!=banks[a.Plot].South).ToArray();
        var b=(other.Length>0?other:homes).MaxBy(d=>(d.Point-a.Point).LengthSquared());
        em.Start=a;em.End=b;em.Recalculate();em.FrameWalk();Report(15);
    }
    private void GoToVenue(bool first)
    {
        emClock.Stop();
        var map=em.SurveyWalk();
        em.Project=null;
        var sites=map.Sites.Where(b=>(int)b.Kind==walkKind.Selected && b.State==ServiceState.Open)
            .OrderByDescending(b=>map.Gathering(b.Id).Expected).ToArray();
        if(sites.Length==0){em.End=null;em.Recalculate();Report(15);return;}
        int index=first?-1:Array.FindIndex(sites,s=>s.Id==em.End?.Site);
        var venue=map.Venue(sites[(index+1)%sites.Length].Id);
        if(em.Start==null || em.Start==venue)
            em.Start=map.Doors.Where(g=>g.Home).MinBy(g=>MathF.Abs((g.Point-venue.Point).Length()-145));
        em.End=venue;em.Recalculate();em.FrameWalk();Report(15);
    }
    private void FirstWalk()
    {
        em.ClearWalk();em.ResetLens();
        var map=em.SurveyWalk();
        if(!map.Sites.Any(s=>(int)s.Kind==walkKind.Selected && s.State==ServiceState.Open))
        {
            var candidates=map.Sites.Where(s=>s.State==ServiceState.Open).ToArray();
            if(candidates.Length==0){AcrossTown();return;}
            walkKind.Select((int)candidates.MaxBy(s=>map.Gathering(s.Id).Expected).Kind);
        }
        GoToVenue(true);
    }
    private string WalkReport()
    {
        var map=em.SurveyWalk();var traffic=map.Traffic;
        walkStart.Disabled=em.Start==null;
        walkNext.Disabled=!map.Sites.Any(s=>(int)s.Kind==walkKind.Selected && s.State==ServiceState.Open);
        walkWorks.Disabled=!em.History.Years.Take(em.Date).Any(y=>y.Cities[em.City].Transport!.EventWidenings>0);
        walkWorks.Text=em.Project==null?"Show event road works":"Next event road";
        if(em.Project is {} work)
        {
            var old=em.History.Years[work.Year-1].Cities[em.City].Transport!;
            var street=old.Roads[work.Road];
            var building=map.Sites.First(b=>b.Id==work.Site);
            return $"ROAD WIDENED   /   Y{work.Year}\nWards {street.A+1} and {street.B+1}\n{Strata.Simulation.Millennium.Assembly.Occasion(building.Kind)}   ·   site {work.Site}\n\nDaily trips   {work.Ordinary:N0}\nExtra arrivals   {work.Surge:N0}\nExpected total   {work.Surge+work.Ordinary:N0}\nOld capacity   {work.PreviousCapacity:N0}\nNew capacity   {street.Capacity:N0}\n\nGold marks the widened road.";
        }
        string place=walkNext.Disabled?$"No open {FacilityNames[walkKind.Selected].ToLowerInvariant()} here.\n":"";
        if(em.Start is {} a)place+="From   "+em.DoorName(a)+"\n";
        else place+="Select a home or a public entrance.\n";
        if(em.End is {} b)place+="To   "+em.DoorName(b)+"\n";
        else if(em.Start!=null)place+="Choose a destination.\n";
        if(em.Trip is {} walk)
        {
            int bridges=walk.Steps.Count(e=>e.Kind==AccessKind.Bridge);
            place+=$"Length   {walk.Distance:N0} map units   ·   {bridges} bridges\n";
            int busiest=walk.Steps.Where(e=>e.Road>=0).Select(e=>e.Road)
                .OrderByDescending(i=>traffic.Crowds[i].Surge).FirstOrDefault(-1);
            if(busiest>=0 && em.End is {Home:true})
            {
                var road=traffic.Roads[busiest];var demand=traffic.Crowds[busiest];
                place+=$"\nBUSIEST EVENT APPROACH\n{road.Grade}   ·   last changed Y{road.Improved}\nDaily trips   {road.Trips:N0}\nWith gathering   {road.Trips+demand.Surge:N0}   /   {road.Capacity:N0}\n";
            }
        }
        var gate=em.End is {Home:false}?em.End:em.Start;
        if(gate is {Home:false} site)
        {
            var s=map.Sites.First(b=>b.Id==site.Site);
            var e=map.Gathering(site.Site);
            place+=$"\n{Strata.Simulation.Millennium.Assembly.Occasion(s.Kind).ToUpperInvariant()}\n{em.SiteName(s)}   ·   {s.State}\nDaily visitors   {e.Visits:N0}\nExpected crowd   {e.Expected:N0}\nForecourt   {e.Court:N0} places"+(e.Since>0?$"   ·   Y{e.Since}":"")+$"\nBeyond court   {e.Waiting:N0}\n";
        }
        return place+$"\nCITY NETWORK\n{map.Doors.Count:N0} entrances   ·   {traffic.LaneCount:N0} alleys\n{traffic.EventWidenings:N0} event widenings this year\n{traffic.CourtWork:N0} crews on forecourts";
    }
}
