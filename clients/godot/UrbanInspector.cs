using System;
using System.Linq;
using System.Collections.Generic;
using Godot;
using Strata.Simulation;

public partial class SurveyView
{
    private HFlowContainer cultureBar=null!;
    private OptionButton firstCustom=null!,laterCustom=null!,tenantList=null!;
    private SpinBox changeDate=null!;
    private UrbanHistory? register;
    private FarmValley? registerValley;
    private CityPlan? registerPlan;
    private CityPlan.Breeze registerWind;
    private int tracked=-1;
    private bool mobilityReport;
    private static readonly string[] Customs=["Hereditary","Guild sponsorship","Open trades"];
    private static readonly string[] Jobs=["Labourers","Artisans","Masters","Merchants"];
    private static readonly string[] Surnames=["Ash","Beck","Brent","Brook","Cairn","Cole","Dale","Field",
        "Gale","Grey","Hale","Hart","Lake","Marsh","Moss","Reed","Stone","Thorn","Vale","Wood","Hill","Ford","Shaw","West"];
    private static string FamilyName(int id)=>$"{Surnames[id%Surnames.Length]} · {id/100000}–{id%100000+1}";
    private void ChangeCustom()
    {
        if(!explorerMap.SocietyVisible || switchingLand)return;
        if(explorerMap.Valley?.Country.Shared==true){ChangeTrade(tradeMenu.Selected);return;}
        PlayHistory(0,false);DescribeLocal();explorerMap.QueueRedraw();
    }
    private void CityTotals()
    {
        tracked=-1;
        explorerMap.ResetPlanCamera();
        InspectPlan(null);
    }
    private void FollowMover()
    {
        var m=explorerMap;
        if(m.Urban is not {} year)return;
        int current=year.Find(tracked);
        for(int step=1;step<=year.Families.Length;step++)
        {
            var f=year.Families[(current+step)%year.Families.Length];
            if(f.LastMove==0)continue;
            FollowFamily(f.Id);return;
        }
    }
    private void FollowFamily(int id)
    {
        mobilityReport=false;
        tracked=id;
        var m=explorerMap;
        m.ChosenWard=null;
        PlayHistory(0);scrollInfo.ScrollVertical=0;
        DescribeLocal();m.QueueRedraw();
    }
    private void ShowCultureControls(bool on)
    {
        cultureBar.Visible=on;
        if(!on)tenantList.Visible=false;
    }
    private void DescribeUrban(CityPlan plan,FarmValley valley,int y)
    {
        var m=explorerMap;
        var rules=new CustomHistory((CityCustom)firstCustom.Selected,(int)changeDate.Value,(CityCustom)laterCustom.Selected);
        if(register==null || registerValley!=valley || registerPlan!=plan || registerWind!=plan.Wind || register.Customs!=rules)
        {
            if(registerPlan!=plan || registerWind!=plan.Wind || registerValley?.Seed!=valley.Seed)tracked=-1;
            registerPlan=plan;registerWind=plan.Wind;registerValley=valley;
            register=new UrbanHistory(plan.Seed,valley.Market,plan.Tenancies,rules,plan.RentValue,valley.National,valley.Country.Role,plan.JobDistance);
        }
        var book=register;
        var year=book.At(y+1);
        m.Urban=year;
        if(m.TradesVisible)
        {
            tenantList.Clear();tenantList.Visible=false;
            DescribeTrades(plan,valley,year,book,y);
            return;
        }
        if(m.FreightVisible)
        {
            tenantList.Clear();tenantList.Visible=false;
            DescribeFreight(plan,valley,year,book,y);
            return;
        }
        m.MoneyByPlot=new int[plan.Plots.Count];
        int[] counts=new int[plan.Plots.Count];
        for(int i=0;i<year.Families.Length;i++)
        {
            int plot=book.Leases[i].Plot;
            m.MoneyByPlot[plot]+=year.Families[i].Balance;
            counts[plot]++;
        }
        for(int i=0;i<counts.Length;i++)if(counts[i]>0)m.MoneyByPlot[i]=(int)Math.Floor((double)m.MoneyByPlot[i]/counts[i]);
        moverButton.Disabled=!year.Families.Any(h=>h.LastMove>0);
        string active=Customs[(int)year.Custom];
        pickedKind.Text=$"YEAR {year.Date}   /   {active.ToUpperInvariant()}";
        tenantList.Clear();tenantList.Visible=false;
        if(mobilityReport)
        {
            var data=book.Mobility(rules.ChangeYear,year.Date);
            pickedName.Text="Social mobility";
            pickedPlace.Text=$"Years {data.Start}–{year.Date} · {active}";
            pickedBody.Text=$"Training completed   {data.Qualified:N0}\nFrom labouring lines   {data.NewLines:N0}\nApplications blocked   {data.Denied:N0}\n\n"+
                $"Compared with predecessor\n15 years after succession\nHigher   {data.Higher:N0}   ·   Same   {data.Same:N0}\nLower   {data.Lower:N0}\n\n"+
                (data.Total==0?"No successors have completed 15 years under these rules.":$"{100d*data.Higher/data.Total:0.0}% moved above the previous generation's rank.")+
                $"\n\nHousehold moves   {data.Moves:N0}";
            yearSummary.Text="Only successors who took over in this period and stayed for 15 years enter the comparison. Earlier apprentices may finish under the new rules.";
            return;
        }
        int followed=year.Find(tracked);
        if(followed>=0)
        {
            int plot=book.Leases[followed].Plot;
            var home=plan.Plots.First(p=>p.Id==plot);
            m.FollowHome(home);
        }
        else if(tracked>=0)
        {
            m.ChosenPlot=null;
            pickedName.Text=FamilyName(tracked);pickedPlace.Text="No lease this year";
            pickedBody.Text=year.Date<tracked/100000?"This family has not arrived yet.":"This household has left the mapped city.";
            yearSummary.Text="Rewind to see its former home, or choose City totals.";
            return;
        }
        if(m.ChosenPlot is {Home:true} chosen)
        {
            for(int i=0;i<year.Families.Length;i++)
            {
                if(book.Leases[i].Plot!=chosen.Id)continue;
                var family=year.Families[i];
                tenantList.AddItem(FamilyName(family.Id),family.Id);
                if(tracked==family.Id || tracked<0)
                {
                    tenantList.Select(tenantList.ItemCount-1);tracked=family.Id;followed=i;
                }
            }
            tenantList.Visible=tenantList.ItemCount>0;
            if(followed>=0)
            {
                var h=year.Families[followed];
                string change=h.LastMove==0?"No moves":$"Moved from plot {h.PreviousPlot+1} in year {h.LastMove}";
                string occupation=h.Trained>0?$"Apprentice · {h.Trained} training years left":Jobs[(int)h.Work];
                pickedName.Text=occupation;
                pickedPlace.Text=$"Plot {chosen.Id+1} · {h.Members} people · Generation {h.Generation}";
                pickedBody.Text=$"Opening balance   {h.Opening:N0}\nEarnings   +{h.Income:N0}\nHousehold costs   −{h.Needs:N0}\nRent paid   −{h.Rent:N0}\nTraining or licence   −{h.Fee:N0}\nEstate division   −{h.InheritanceCost:N0}\n"+
                    (h.Balance>=0?$"Savings   {h.Balance:N0} coins":$"Debt   {-h.Balance:N0} coins")+
                    $"\n\n{change}\n{tenantList.ItemCount} households share this court.\n"+
                    (h.HeirYear>0?$"Succession in year {h.HeirYear} · previous trade {Jobs[(int)h.Parent]}\n":"")+
                    (h.LastRise>0?$"Last rise in year {h.LastRise} · {RouteName(h.Route)}\n":"")+
                    (h.LastLoss>0?$"Lost rank in year {h.LastLoss}\n":"")+
                    "\n"+Opportunity(h,year.Custom);
                if(valley.Country.Shared)
                {
                    var town=valley.National[y].Economy.At(valley.Country.Role);
                    var job=town.Homes[h.JobSlot];
                    pickedBody.Text+="\n\n"+JobDetails(job,town)+"\n"+FromFarm(job)+
                        $"\nGoods and freight in costs    {h.BusinessBill+h.FreightCharge:N0}\nReceipts in earnings    {h.BusinessIncome+h.Distribution:N0}";
                }
                if(h.Carrier>0)pickedBody.Text+="\n\n"+CarrierPay(valley,y,h);
                yearSummary.Text=(h.LastMove==year.Date?"This year's rent was paid at the old address. ":"")+
                    "Choose a co-tenant above, or use the timeline to follow this family.";
                return;
            }
        }
        if(m.ChosenPlot!=null || m.ChosenWard!=null)return;
        pickedName.Text=plan.Name;
        pickedPlace.Text=$"{year.Families.Length:N0} families · {year.People:N0} people";
        var totals=year.Families.GroupBy(f=>f.Work).ToDictionary(g=>g.Key,g=>g.Count());
        pickedBody.Text=string.Join("\n",Enum.GetValues<Livelihood>().Select(job=>$"{Jobs[(int)job]}   {totals.GetValueOrDefault(job):N0}"))+
            $"\n\n{year.Apprentices} in training · {year.Refused} denied\n{year.Promoted} rose · {year.Fell} lost rank\n{year.Heirs} successions · {year.Moves} moves\n{year.Debt} families in debt\nTop 1.4% hold {year.TopShare():0.0}% of savings"+
            (plan.People>year.People?$"\n{plan.People-year.People:N0} beyond mapped housing":"");
        yearSummary.Text=year.Custom switch {
            CityCustom.Hereditary=>"Families can regain a parent's trade. Higher ranks are reserved for established lines.",
            CityCustom.Guild=>"A sponsor or family connection opens training. Trade licences need a sponsor or merchant parent.",
            _=>"Anyone can apply. Fees, savings, vacancies and food security still matter."};
    }
    private Button moverButton=null!;
    private void ShowMobility()
    {
        PlayHistory(0);
        explorerMap.ResetPlanCamera();
        tracked=-1;mobilityReport=true;scrollInfo.ScrollVertical=0;
        if(!information.Visible)ToggleDetails();
        DescribeLocal();
    }
    private static string Opportunity(UrbanFamily h,CityCustom custom)
    {
        if(h.Trained>0)return "An existing apprenticeship continues after a rule change. A food crisis can interrupt training.";
        if(h.Work==Livelihood.Merchant)return "Highest trade rank. Blockades can cut merchant earnings.";
        if(!h.Eligible(custom))return custom==CityCustom.Hereditary?"Next rank restricted by family background.":"Next rank needs sponsorship or family ties.";
        return h.Work switch {
            Livelihood.Labour=>$"Eligible for training. Entry costs {(custom==CityCustom.Open?8:22)} coins and requires a place.",
            Livelihood.Artisan=>"Eligible for mastership with 85 coins saved. Fee 65.",
            _=>"Eligible for a trade licence with 250 coins saved. Fee 180."};
    }
    private static string RouteName(Advancement path)=>path switch {
        Advancement.FamilyWorkshop=>"family workshop",Advancement.TradingLicence=>"trade licence",
        Advancement.Mastership=>"mastership",_=>"apprenticeship"};
}

public partial class ExploreMap
{
    internal bool SocietyVisible=>PlanVisible && HousingLayer==3;
    internal UrbanYear? Urban;
    internal int[] MoneyByPlot=[];
    internal void FollowHome(CityPlan.Plot p)
    {
        if(ChosenPlot!=p && planZoom>1)planEye=p.At;
        ChosenPlot=p;
    }
}
