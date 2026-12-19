using System;
using System.Linq;
using Godot;
using Strata.Simulation;

public partial class SurveyView
{
    private HFlowContainer freightBar=null!;
    private OptionButton freightLaw=null!,firmMenu=null!;
    private Button otherCity=null!,changedJob=null!,findCarrier=null!,seeBudget=null!;
    private static readonly string[] Firms=["Salt Wharf","Reed & Oar","Tideway","Crown Road","White Crag",
        "King’s Post","Clay Cart","Red Wheel","Mill Lane"];
    private static readonly string[] Towns=["Reedhaven","Highscar","Kilnwick"];

    private async System.Threading.Tasks.Task OpenEconomy()
    {
        await OpenCityLife();
        ChangeHousing(8);
    }

    private void SelectFleet(int index)
    {
        firmMenu.Select(index);
        explorerMap.ResetPlanCamera();
        InspectPlan(null);
    }

    private void FindCarrier(int kind)
    {
        var m=explorerMap;
        if(!m.FreightVisible || m.Urban is not {} year)return;
        int current=year.Find(tracked);
        for(int step=1;step<=year.Families.Length;step++)
        {
            var f=year.Families[(current+step)%year.Families.Length];
            if(f.Carrier<1)continue;
            var h=m.Valley!.National[m.SeasonIndex].Freight.At(m.Valley.Country.Role).Residents[f.Carrier-1];
            if(!Matches(h) || kind==1 && h.Fare==0 || kind==2 && !h.Changed)continue;
            if(!information.Visible)ToggleDetails();
            FollowFamily(f.Id);
            m.CentreCarrier();
            return;
        }
    }
    private bool Matches(Hire job)=>firmMenu.Selected==0 || job.Firm==firmMenu.Selected-1;
    private void SeeBudget()
    {
        int id=tracked;
        ChangeHousing(3);
        if(id>=0)FollowFamily(id);
    }
    private static string CarrierPay(FarmValley v,int y,UrbanFamily family)
    {
        var job=v.National[y].Freight.At(v.Country.Role).Residents[family.Carrier-1];
        return $"{Firms[job.Firm]}  ·  {Towns[job.Firm/3]}\nWage {job.Wage}   −   lodging {job.Fare}   =   {job.Net} coins";
    }

    private void DescribeFreight(CityPlan plan,FarmValley v,UrbanYear year,UrbanHistory book,int y)
    {
        var m=explorerMap;
        var report=v.National[y].Freight;
        var office=report.At(v.Country.Role);
        int filter=firmMenu.Selected-1;
        m.Fleet=filter;
        m.JobByPlot=new int[plan.Plots.Count];
        int count=0,travelling=0,changed=0;
        int followed=year.Find(tracked);
        if(followed>=0)m.FollowHome(plan.Plots[book.Leases[followed].Plot]);
        else if(tracked>=0)m.ChosenPlot=null;
        for(int i=0;i<year.Families.Length;i++)
        {
            ref var f=ref year.Families[i];
            if(f.Carrier<1)continue;
            var contract=office.Residents[f.Carrier-1];
            if(!Matches(contract))continue;
            count++;
            if(contract.Fare>0)travelling++;
            if(contract.Changed)changed++;
            int plot=book.Leases[i].Plot;
            m.JobByPlot[plot]=Math.Max(m.JobByPlot[plot],contract.Fare>0?3:contract.Changed?2:1);
            if(plot==m.ChosenPlot?.Id)
            {
                tenantList.AddItem(FamilyName(f.Id),f.Id);
                if(tracked<0){tracked=f.Id;followed=i;}
                if(tracked==f.Id)tenantList.Select(tenantList.ItemCount-1);
            }
        }
        tenantList.Visible=tenantList.ItemCount>0 && tenantList.GetSelectedId()==tracked;
        otherCity.Disabled=travelling==0;
        changedJob.Disabled=changed==0;
        findCarrier.Disabled=count==0;
        seeBudget.Disabled=followed<0;
        pickedKind.Text=$"FREIGHT   /   YEAR {y+1}";
        if(tracked>=0)
        {
            pickedName.Text=FamilyName(tracked);
            if(followed<0)
            {
                pickedPlace.Text="No lease this year";
                pickedBody.Text="This household is outside the city register.";
                yearSummary.Text="Rewind or select another family.";
                return;
            }
            var f=year.Families[followed];
            pickedPlace.Text=$"Plot {book.Leases[followed].Plot+1}  ·  {f.Members} people  ·  Gen. {f.Generation}";
            string job="No carrier contract this year.";
            if(f.Carrier>0)
            {
                var h=office.Residents[f.Carrier-1];
                string status=h.Previous<0?"New berth":h.Changed?$"Previously with {Firms[h.Previous]}":
                    $"With this firm for {h.Experience}"+(h.Experience==12?"+":"")+" seasons";
                job=CarrierPay(v,y,f)+"\n"+status+"\n"+(h.Fare>0?"Working away this season":"Working in the home city");
            }
            pickedBody.Text=job+$"\n\nHousehold income   {f.Income:N0}\nIncluding business receipts   {f.Distribution+f.BusinessIncome:N0}\nCosts and rent   {f.Needs+f.Rent:N0}\nIncluding freight   {f.FreightCharge:N0}\nFees and succession   {f.Fee+f.InheritanceCost:N0}\nBalance   {f.Opening:N0} → {f.Balance:N0}";
            yearSummary.Text="The household keeps its address during seasonal work. Open Household to see training, rent and succession.";
            return;
        }
        if(filter>=0)
        {
            var f=report.Firms[filter];
            pickedName.Text=Firms[filter];
            pickedPlace.Text=$"{Towns[filter/3]}  ·  {f.Hired:N0} of {f.Vacancies:N0} posts filled";
            pickedBody.Text=$"{count:N0} hires from {plan.Name}\nWage offer   {f.Bid} before bonuses\nGrain loaded   {f.Loaded:N0} rations\n\nOpening cash     {f.Opening:N0}\nSales   +{f.Sales:N0}\nPayroll   −{f.Payroll:N0}\nUpkeep   −{f.Costs:N0}\nDuties   −{f.Duty:N0}\nDividends   −{f.Dividend:N0}\nClosing cash   {f.Closing:N0}";
            yearSummary.Text="Only homes in this city are highlighted. Select another city to see workers who travel here.";
        }
        else
        {
            pickedName.Text=plan.Name;
            pickedPlace.Text=$"{office.Staff:N0} working here  ·  {office.Visiting:N0} visiting";
            pickedBody.Text=$"{count:N0} resident carriers\n{travelling:N0} working away   ·   {changed:N0} changed jobs\n{v.Market[y].Sent:N0} grain rations loaded\n\n"+
                string.Join("\n",report.Firms.Where(f=>f.City==v.Country.Role).Select(f=>$"{Firms[f.Id]}   ·   {f.Hired:N0} at {f.Bid} coins"))+
                $"\n\nFreight treasury   ·   {office.Opening:N0} opening\nDuties   +{office.Duty:N0}\nHiring bonuses   −{office.Premium:N0}\nBuyer rebates   −{office.Rebates:N0}\nClosing balance   {office.Closing:N0}\n\nHousehold freight bill   {office.Bill:N0}\nSupplier income   {office.Suppliers:N0}\nDividends   {office.Dividends:N0}";
            yearSummary.Text="Choose a firm for its accounts. Roofs mark carrier homes. A season away takes colour priority over a change of employer. Right-click to return.";
        }
        if(m.ChosenPlot is {Home:true})pickedBody.Text="No matching carrier at this address.\n\n"+pickedBody.Text;
    }
}

public partial class ExploreMap
{
    internal bool FreightVisible=>PlanVisible && HousingLayer==8 && Valley!.Country.Shared;
    internal int[] JobByPlot=[];
    internal int Fleet=-1;
    internal static readonly string[] JobInks=["766B5D","136C7D","CC5939","EAB13F"];

    internal void CentreCarrier()
    {
        if(ChosenPlot is not {} home || Plan==null)return;
        planZoom=Math.Max(planZoom,1.55f*Plan.FrameFactor);
        planEye=home.At;
        QueueRedraw();
    }

    private void MarkCarrier(Vector2 origin,float scale)
    {
        if(!(FreightVisible || TradesVisible) || ChosenPlot is not {Home:true,Built:true} home || Urban==null)return;
        var centre=origin+home.At*scale;
        float radius=Math.Max(10,scale*11);
        DrawCircle(centre,radius,new("102A35"),false,5,true);
        DrawCircle(centre,radius,new("93FFF1"),false,2,true);
        var label=centre-new Vector2(54,radius+33);
        DrawRect(new(label,new Vector2(108,25)),new("112731FA"));
        DrawString(GetThemeDefaultFont(),label+new Vector2(0,18),$"Plot {home.Id+1}",HorizontalAlignment.Center,108,15,new("93FFF1"));
    }

    private void DrawFreightTrend()
    {
        if(!FreightVisible || Size.X<690 || Size.Y<470)return;
        var v=Valley!;
        var corner=new Vector2(12,Size.Y-102);
        var font=GetThemeDefaultFont();
        DrawRect(new(corner,new Vector2(288,90)),new("112731F2"));
        int start=Math.Max(0,SeasonIndex-39);
        int Value(int i)
        {
            var report=v.National[i].Freight;
            return Fleet<0?report.At(v.Country.Role).Staff:report.Firms[Fleet].Hired;
        }
        int max=Math.Max(1,Enumerable.Range(start,SeasonIndex-start+1).Max(Value));
        DrawString(font,corner+new Vector2(12,22),$"{(Fleet<0?"Carriers at work":"Firm hires")}   ·   Years {start+1}–{SeasonIndex+1}",fontSize:15,modulate:new("FAE9BD"));
        for(int t=start;t<=SeasonIndex;t++)
        {
            float height=48f*Value(t)/max;
            DrawRect(new(corner+new Vector2(12+6.6f*(t-start),79-height),new Vector2(5,height)),new(t==SeasonIndex?"FFCF68":"69CBB9"));
        }
    }
}
