using System;
using System.Linq;
using Godot;

public partial class SurveyView
{
    private CheckButton marketDay=null!;
    private OptionButton groundMenu=null!,supplyMenu=null!;
    private OptionButton windMenu=null!,housingMenu=null!;
    private void ChangeHousing(int item)
    {
        housingMenu.Select(item);
        showHolding=false;
        mobilityReport=false;
        tracked=-1;
        explorerMap.HousingLayer=item;
        if(explorerMap.PlanVisible)
        {
            PlayHistory(0);
            explorerMap.ResetPlanCamera();
            scrollInfo.ScrollVertical=0;
            DescribeLocal();
        }
        explorerMap.QueueRedraw();
    }
    private void ChangeWind(int item)
    {
        if(!explorerMap.PlanVisible)return;
        PlayHistory(0);
        windMenu.Select(item);
        DescribeLocal();
        explorerMap.QueueRedraw();
    }
    private void ChangePlan()
    {
        if(!explorerMap.PlanVisible)return;
        explorerMap.ResetPlanCamera();
        InspectPlan(null);
    }
    private void InspectPlan(CityPlan.Plot? plot)
    {
        var m=explorerMap;
        if(!m.PlanVisible)return;
        PlayHistory(0);
        tracked=-1;
        mobilityReport=false;
        showHolding=false;
        m.ChosenPlot=plot;
        if(plot!=null)m.ChosenWard=null;
        scrollInfo.ScrollVertical=0;
        if(!information.Visible)ToggleDetails();
        DescribeLocal();m.GrabFocus();
    }
    private void DescribePlan(FarmValley v,int y)
    {
        var m=explorerMap;
        var ground=(CityPlan.Ground)groundMenu.Selected;
        var supply=(CityPlan.Supply)supplyMenu.Selected;
        Strata.Simulation.Realm? realm=v.InRealm?v.Country:null;
        if(m.Plan==null || m.Plan.Site!=ground || m.Plan.Materials!=supply || m.Plan.Seed!=v.Seed || m.Plan.Country!=realm)
        {
            m.Plan=new CityPlan(v.Seed,ground,supply,realm);
            m.ResetPlanCamera();
        }
        var plan=m.Plan;
        housingMenu.SetItemDisabled(6,!plan.Network);
        housingMenu.SetItemDisabled(7,!plan.Network);
        housingMenu.SetItemDisabled(8,!plan.Network);
        housingMenu.SetItemDisabled(9,!plan.Network);
        if(!plan.Network && m.HousingLayer>=6){m.HousingLayer=2;housingMenu.Select(2);}
        if(plan.Wind!=(CityPlan.Breeze)windMenu.Selected)plan.SetWind((CityPlan.Breeze)windMenu.Selected);
        plan.Populate(v,y);
        var c=v.Market[y];
        pickedKind.Text=$"{plan.Settlement.ToUpperInvariant()}   /   YEAR {y+1}";
        pickedName.Text=plan.Name;
        pickedPlace.Text=$"{plan.People:N0} residents · peak {plan.Peak:N0}";
        string numbers=$"{plan.Occupied:N0} occupied courts\n{plan.Vacant:N0} vacant courts\n{plan.People-plan.Housed:N0} residents outside the plan";
        if(m.ChosenWard is {} ward)
        {
            pickedName.Text=ward.Name;
            pickedPlace.Text=$"{plan.Name} · {c.People:N0} residents";
            pickedBody.Text=plan.WardDetails(ward);
        }
        else if(m.ChosenPlot is {} p)
        {
            string status=!p.Built?"No building here yet":p.Home?p.Residents==0?"Vacant":$"{p.Residents} of {p.Seats} places occupied":
                p.Id==2?$"{c.Scholars} scholars funded":"Civic building";
            if(p.Home)
            {
                pickedName.Text=p.Built?m.HousingLayer>=4?p.Form:p.Value.Title:"Open ground";
                pickedPlace.Text=$"{plan.Neighbourhood(p)} · plot {p.Id+1}";
            }
            pickedBody.Text=(p.Home?p.Built?$"{status}\n{plan.Construction(p)}\n\n{p.Value.Breakdown}\n\n":status+"\n\n":
                $"{p.Use} · plot {p.Id+1}\n{status}\n\n")+"Ground   "+p.Soil+"\n"+
                (p.Built?$"Footing   {p.Base}\nWalls   {p.Fabric}\nFloors   {p.Floors}\n\n":"\n")+numbers;
        }
        else
        {
            var hall=plan.Plots[0];
            string state=c.Blocked?"River closed":c.Shortage>0?"Shortage":"Food needs met";
            pickedBody.Text=$"{plan.RoadName} · {plan.OpenWards} districts\n{plan.Latest}\n"+
                $"\n{c.Fields} fields · {plan.LostFields} built over\n{plan.Reclaimed} clearings since founding\nNearby grain   {c.LocalHarvest:N0} by cart\n\n"+
                $"{c.Villages} supplying villages · {state}\n"+
                $"Cart deliveries     {c.Road:N0} rations\nRiver deliveries   {c.River:N0} rations\n"+
                $"Grain in store       {(float)c.Stock/Math.Max(c.People,1):0.0} months\n"+
                (c.Shortage>0?$"Shortfall   {c.Shortage:N0} rations\n":"")+
                "\n"+plan.Reason+"\n\n"+numbers+"\n\n"+$"Wealthy   {plan.Rich:N0}   ·   Mixed   {plan.Middle:N0}\nLow rent   {plan.Low:N0}\n\n"+
                (hall.Built?$"{hall.Use} · {hall.Floors} floors\n{hall.Fabric} · {hall.Soil}\n\n":"")+
                "Pale crossed roofs are vacant. A gold flag marks the scholars’ hall.";
        }
        yearSummary.Text="Wind compares long-term settlement patterns. Housing reflects land value. One ration feeds one person for a month.";
        if(m.HousingLayer==4 && m.ChosenPlot==null && m.ChosenWard==null)
        {
            pickedBody.Text=$"{plan.RoadName} · {plan.OpenWards} public districts\n{plan.Latest}\n\n"+
                $"{plan.Occupied} occupied courts · {plan.Vacant} vacant\nLast 3 years   ·   {plan.NewCourts} new   ·   {plan.RecentWorks} additions\n{plan.Rebuilt} courts enlarged since founding\n{plan.AddedBeds:N0} places added to existing homes\n\n"+
                $"Farmland since founding\n{plan.FoundingFields} original + {plan.Reclaimed} cleared − {plan.LostFields} built over\n{c.Fields} fields now in use\n{c.LocalHarvest:N0} local rations delivered\n\n"+
                string.Join("\n",plan.Wards.Where(w=>w.Stage>0).OrderBy(w=>w.Opened).Select(w=>$"Year {w.Opened}   {w.Name}"+(w.Stage==2?$"   ↑ {w.Expanded}":"")));
            yearSummary.Text="Click a field or forest to follow that parcel through time. An arrow marks the year a district expanded.";
            if(m.ChosenLand is {} land)
            {
                pickedName.Text=land.State(plan.Year);
                pickedPlace.Text=$"{plan.Name} · parcel {plan.Land.IndexOf(land)+1}";
                pickedBody.Text=(land.FarmYear==1?"Part of the village's original farmland.\n":
                    land.FarmYear>0 && land.FarmYear<=plan.Year?$"Cleared for farming in year {land.FarmYear}.\n":"Woodland at founding.\n")+
                    (land.UrbanYear<=plan.Year?$"Taken into the settlement in year {land.UrbanYear}.\n":"")+
                    $"\n{c.Fields} fields currently supply {plan.Name}.\n{plan.LostFields} former fields have been built over.";
                yearSummary.Text="Move the year slider to follow this land. Right-click for the settlement overview.";
            }
        }
        if(m.HousingLayer==5 && m.ChosenPlot==null && m.ChosenWard==null)
        {
            pickedBody.Text=plan.QuarterSummary()+$"\n\n{plan.Rebuilt} courts enlarged since founding\n{plan.AddedBeds:N0} places added to existing homes";
            yearSummary.Text="Colours show the growth of each neighbourhood. Click a roof to see when it gained floors or rooms.";
        }
        if(m.ChosenPlot is {Home:true} && m.HousingLayer>=4)
            yearSummary.Text="Each entry shows new living places at this address. Drag the timeline to follow its history.";
        if(v.InRealm && m.ChosenPlot==null && m.ChosenWard==null && m.ChosenLand==null)
        {
            pickedKind.Text=$"{v.Country.Office.ToUpperInvariant()}   /   YEAR {y+1}";
            pickedBody.Text=plan.Overview()+"\n\n"+pickedBody.Text;
            if(v.Country.Shared)
            {
                var row=v.National[y];
                pickedBody.Text=$"Three cities   ·   {row.Urban:N0} residents\nReedhaven   {row.Port.People:N0}\nHighscar   {row.Capital.People:N0}\nKilnwick   {row.Market.People:N0}\n\n"+pickedBody.Text;
            }
            yearSummary.Text="Change the role or territory to replay the same weather. Each exchange serves up to three provinces. Select a district to inspect it.";
        }
        if(plan.Network && m.ChosenPlot is {Home:true,Built:true} visit)
            pickedBody.Text=$"{visit.Destination}   ·   {visit.MarketWalk:N0} m of effort\nStreet traffic   {visit.Frontage!.Load:N0} residents served\n"+
                $"Clean water   {visit.Watered} / {visit.Residents}\nDrainage   {visit.Drained} / {visit.Residents}\n"+
                (visit.Damage>0?$"Fire damage   {visit.Damage} places under repair\n":"")+"\n"+pickedBody.Text;
        if(plan.Network && m.ChosenPlot==null && m.ChosenWard==null && m.ChosenLand==null &&
            m.HousingLayer is 2 or 6 or 7)
        {
            var life=c.Civic;
            focusPick.Visible=true;
            focusPick.Text=focusPick.AccessibilityName="Next fire or outbreak";
            string eventText=(life.Burned>0?$"Fire · {life.Burned:N0} places damaged\n":"")+
                (life.Illness>0?$"Outbreak · {life.Illness:N0} deaths\n":"");
            string service=$"Water   {life.Clean:N0} / {c.People:N0} residents\n"+
                $"Drains   {plan.Drained:N0} served\nWatch   {Math.Min(life.Watch,c.People):N0} protected\n"+
                $"{plan.WellCount} public wells · {life.Damaged:N0} damaged places\n"+
                $"{life.Repaired:N0} places repaired this year\nWorks   {life.Spent:N0} coins · {life.Used:N0} timber\n"+
                $"Prevention   {life.Relief:N0} coins · Reserve   {life.Closing:N0}\n"+
                $"Pine   {life.Forest:N0} standing · {life.Regrown:N0} regrown\n";
            var links=v.National[y].Provinces.Select((a,i)=>(i,n:v.Country.Role switch {
                Strata.Simulation.CityRole.Capital=>a.ToCourt,Strata.Simulation.CityRole.MarketTown=>a.ToMarket,_=>a.ToPort}))
                .Where(a=>a.n!=0).OrderByDescending(a=>Math.Abs(a.n)).Take(3);
            string traffic=$"{plan.BusyRoads} busy road sections\n"+
                (plan.Site==CityPlan.Ground.Delta?$"{1+plan.Lanes.Count(l=>l.Bridge && l.Opened<=plan.Year)} river crossings\n":"")+
                (plan.RampartYear<=plan.Year?$"Old walls   ·   Y{plan.RampartYear}\n":"")+
                $"Cart freight   {c.Road:N0} rations\nRiver freight   {c.River:N0} rations\n"+
                string.Join("\n",links.Select(a=>$"Province {a.i+1}   {a.n:+#,0;-#,0} people"))+"\n";
            pickedBody.Text=eventText+$"Next census   {c.NextPeople:N0}\nBirths   {life.Births:N0}   ·   Deaths   {life.Deaths:N0}\nNet migration   {c.NetMigration:+#,0;-#,0;0}\n\n"+
                (m.HousingLayer==7?traffic+"\n"+service:service+"\n"+traffic)+"\n"+pickedBody.Text;
            yearSummary.Text="Select a roof to trace its route to market. Traffic estimates residents served. A damaged home can shelter its household temporarily nearby.";
        }
        if(m.SocietyVisible || m.FreightVisible || m.TradesVisible)DescribeUrban(plan,v,y);
    }
}

public partial class ExploreMap
{
    internal bool PlanVisible=>CityVisible && Report==12;
    internal CityPlan? Plan;
    internal int HousingLayer;
    internal CityPlan.Plot? ChosenPlot;
    internal CityPlan.Ward? ChosenWard;
    internal CityPlan.Patch? ChosenLand;
    internal CityPlan.Ward? WardAt(Vector2 cursor)=>Plan?.Wards.Find(w=>w.Stage>0 && w.Footprint.HasPoint(PlanWorld(cursor)));
    internal Action<CityPlan.Plot?>? PlanPicked;
    private float planZoom=1;
    private Vector2 planEye;
    private float PlanScale=>Math.Min(Size.X/960,Size.Y/620)*planZoom/(Plan?.FrameFactor??1);
    private Vector2 PlanWorld(Vector2 cursor)=>(cursor-Size/2)/PlanScale+planEye;
    internal void ResetPlanCamera(){planZoom=1;planEye=Vector2.Zero;ChosenPlot=null;ChosenWard=null;ChosenLand=null;}
    internal CityPlan.Plot? PlanAt(Vector2 cursor)
    {
        var at=PlanWorld(cursor);
        return Plan?.Plots.LastOrDefault(p=>p.Built && p.Hit(at));
    }
    private void PlanInput(InputEventMouseButton b)
    {
        GrabFocus();
        if(b.ButtonIndex==MouseButton.Right)
        {
            ResetPlanCamera();PlanPicked?.Invoke(null);
        }
        else if(b.ButtonIndex==MouseButton.Left)
        {
            ChosenWard=WardAt(b.Position);
            var plot=PlanAt(b.Position);
            ChosenLand=HousingLayer==4 && plot==null && ChosenWard==null?
                Plan?.Land.Find(p=>p.Contains(PlanWorld(b.Position))):null;
            PlanPicked?.Invoke(plot);
        }
        else if(b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            var at=PlanWorld(b.Position);
            planZoom=Math.Clamp(planZoom*(b.ButtonIndex==MouseButton.WheelUp?1.4f:1/1.4f),1,5*(Plan?.FrameFactor??1));
            var extent=new Vector2(480,310)*(1-1/planZoom)*(Plan?.FrameFactor??1);
            planEye=(planEye+at-PlanWorld(b.Position)).Clamp(-extent,extent);
            QueueRedraw();
        }
    }
}
