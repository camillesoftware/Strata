using Godot;
using System;
using System.Linq;
using Strata.Simulation.Millennium;
using Site=Strata.Simulation.Millennium.Building;

public partial class SurveyView
{
    private bool useBuildings;
    private VBoxContainer buildingTools=null!;
    private OptionButton buildingType=null!;
    private SpinBox villageNumber=null!;
    private Button findSite=null!;
    private static readonly string[] FacilityNames=["Cemetery","Church","Hospital","Bank","Library","Tavern","Shop","Military camp","School"];
    private void OpenBuildings()
    {
        bool start=millennium==null;
        useCustoms=useTransport=useBuildings=true;
        if(start){BuildEmpire();emSeed.Value=7;}
        bool rebuild=em.History!=null && !em.History.BuildingsEnabled;
        ShowEmpire();
        if(rebuild)GenerateEmpire(false);
        if(start)SeekEmpire(210);
        socialBar.Visible=false;
        SwitchMap(7);
    }

    private void BuildingControls(Control side)
    {
        buildingTools=Add(side,new VBoxContainer{Visible=false});
        var row=Add(buildingTools,new HBoxContainer());
        ActionButton(row,"City",()=>ShowLocal(-1));
        ActionButton(row,"Village",()=>ShowLocal((int)villageNumber.Value-1));
        villageNumber=Add(row,new SpinBox{MinValue=1,MaxValue=EmpireHistory.Villages,Value=2,
            CustomMinimumSize=new(105,37),TooltipText="Village number in this province"});
        villageNumber.ValueChanged+=n=>{if(em.Layer==7)ShowLocal((int)n-1);};
        var controls=Add(buildingTools,new HBoxContainer());
        buildingType=Add(controls,new OptionButton{FitToLongestItem=false,CustomMinimumSize=new(193,38)});
        buildingType.AddItem("All buildings");
        foreach(string name in FacilityNames)buildingType.AddItem(name);
        buildingType.ItemSelected+=n=>{
            em.ServiceFilter=(int)n-1;em.Chosen=-1;em.ResetLens();
            Report(14);
        };
        findSite=ActionButton(controls,"Next site",NextBuilding);
        em.SelectBuilding=id=>{emClock.Stop();em.Chosen=id;Report(14);};
        em.SelectVillage=v=>{villageNumber.SetValueNoSignal(v+1);ShowLocal(v);};
    }
    private void ChooseVillage()
    {
        int best=Enumerable.Range(0,EmpireHistory.Villages)
            .Where(v=>em.History.Village(em.City,v,em.Date).PartOfCity==0)
            .OrderByDescending(v=>em.History.Buildings(em.City,em.Date,v).Length).First();
        villageNumber.SetValueNoSignal(best+1);
    }
    private void ShowLocal(int village)
    {
        emClock.Stop();em.VillageId=village;em.Chosen=-1;em.ServiceFilter=-1;
        buildingType.Select(0);em.ResetLens();Report(14);
        if(village<0)em.FocusWard(EmpireHistory.Centre,1.55f);
    }
    private void NextBuilding()
    {
        var sites=em.Matching();
        if(sites.Length==0)return;
        var site=sites[(Array.FindIndex(sites,b=>b.Id==em.Chosen)+1)%sites.Length];
        emClock.Stop();em.Chosen=site.Id;em.FocusBuilding(site);Report(14);
    }
    private static string ChangeText(BuildingEvent e)=>e switch {
        BuildingEvent.Fire=>"Fire damage",BuildingEvent.War=>"War damage",
        BuildingEvent.Annexed=>"Absorbed by city",_=>e.ToString()};

    private string BuildingReport(CityLedger c)
    {
        em.LoadBuildings();
        var h=em.History;
        int village=em.VillageId;
        var local=village>=0?h.Village(em.City,village,em.Date):default;
        bool rural=village>=0 && local.PartOfCity==0;
        var sites=em.Matching();
        findSite.Disabled=sites.Length==0;
        var v=c.Services!;
        string context="";
        if(rural)
        {
            emTitle.Text=em.VillageName(village);emStat.Text=$"{local.People:N0} residents   ·   {em.Sites.Length} sites";
            emRank.Text=$"VILLAGE {village+1}    /    {h.VillageRole(em.City,village).ToUpperInvariant()}";
            context=$"\n\nVILLAGE ACCOUNTS\nWorks and care   {local.Spent:N0} rations\nBurials retained   {local.Graves:N0}\nCare cases   {local.Treated:N0}";
        }
        else if(village>=0)
            context=$"\n\n{em.VillageName(village)} joined the city in Y{local.PartOfCity}. Showing its inherited sites.";
        else context=$"\n\nCITY ACCOUNTS\nSpent   {v.Spent:N0}   ·   Upkeep   {v.Upkeep:N0}\nConstruction crews   {v.Work:N0}\nOpened   {v.Opened}   ·   Expanded   {v.Expanded}\nRestored   {v.Repaired}   ·   Closed   {v.Lost}\nAdmissions   {v.Admissions:N0} cases\nPupils   {v.Pupils:N0}   ·   Readers   {v.Readers:N0}\nVillage carriers   {v.RuralCarriers:N0}\nBurial shortfall   {v.Overflow:N0}";
        var selected=Array.FindIndex(sites,s=>s.Id==em.Chosen);
        if(selected>=0)
        {
            var b=sites[selected];string place=rural?"Village":$"Ward {b.Plot+1}";
            string state=b.State==ServiceState.Open?"Open":b.State==ServiceState.Damaged?"Damaged":"Vacant";
            string usage=b.Kind switch {
                Facility.Cemetery=>$"Burial demand   {(rural?local.Graves:v.Graves):N0}",
                Facility.Church=>Faiths[(int)h.Society!.Faith],
                Facility.Hospital=>rural?$"Treated   {local.Treated}":$"City admissions   {v.Admissions:N0}",
                Facility.Library=>rural?"Local collection":$"City readers   {v.Readers:N0}",
                Facility.Camp=>c.Events.HasFlag(Crisis.War)?"Wartime mobilization":"Local guard",
                Facility.Bank=>rural?"Local counting house":$"Bank reserves   {c.Bank:N0}",
                Facility.Shop=>rural?"Village trade":$"City stalls used   {v.Stalls:N0}",
                Facility.Tavern=>rural?"Travelers and residents":$"Guests served   {v.Guests:N0}",
                _=>rural?"Village teaching":$"City pupils   {v.Pupils:N0}"};
            var events=h.BuildingHistory(em.City,b.Id,em.Date);
            return $"{em.SiteName(b)}   /   {state}\n{place}   ·   Founded Y{b.Founded}\nSize   {b.Size} / 5   ·   {b.Available:N0} / {b.Capacity:N0} {Site.Unit(b.Kind)}\n{usage}\n"+
                (b.Village>=0 && !rural?$"From {em.VillageName(b.Village)}\n":"")+
                "\nBUILDING HISTORY\n"+string.Join("\n",events.Reverse().Select(e=>$"Y{e.Year}   {ChangeText(e.Reason)}   ·   Size {e.Size}"))+context;
        }
        string heading=em.ServiceFilter<0?"SETTLEMENT REGISTER":FacilityNames[em.ServiceFilter].ToUpperInvariant();
        string summary=$"{heading}    /    {sites.Length:N0} sites\n";
        foreach(var f in Enum.GetValues<Facility>())
        {
            if(em.ServiceFilter>=0 && em.ServiceFilter!=(int)f)continue;
            var group=sites.Where(s=>s.Kind==f).ToArray();
            summary+=$"{FacilityNames[(int)f]}   {group.Count(s=>s.State==ServiceState.Open)} / {group.Length} open\n";
            if(em.ServiceFilter>=0)summary+=$"{group.Sum(s=>s.Available):N0} {Site.Unit(f)}\n";
        }
        return summary+context;
    }
}
