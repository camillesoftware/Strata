using System;
using System.Linq;
using Godot;
using Strata.Simulation;

public partial class SurveyView
{
    private HFlowContainer tradesBar=null!;
    private OptionButton toolMenu=null!,shopMenu=null!;
    private Button findWorker=null!,newArrival=null!,openBooks=null!,exitWorker=null!,farmBooks=null!;
    private bool showHolding;
    private static readonly string[] Shops=["Orchard Close","Common Furrow","Anvil Court","Wheelwrights",
        "Oak & Beam","Stone Yard","Grain Exchange","Market Factors"];
    private static readonly string[] Goods=["grain rations","tools & wares","frames","rations handled"];
    private static readonly string[] TradeNames=["Farming","Manufacturing","Construction","Commerce"];

    private async System.Threading.Tasks.Task OpenTrades()
    {
        await OpenCityLife();
        ChangeHousing(9);
    }
    private void SelectShop(int index)
    {
        showHolding=false;
        shopMenu.Select(index);
        explorerMap.ResetPlanCamera();
        InspectPlan(null);
    }
    private void FindJob(bool immigrant)
    {
        var m=explorerMap;
        if(!m.TradesVisible || m.Urban is not {} row)return;
        var town=m.Valley!.National[m.SeasonIndex].Economy.At(m.Valley.Country.Role);
        int start=row.Find(tracked);
        for(int step=1;step<=row.Families.Length;step++)
        {
            var f=row.Families[(start+step)%row.Families.Length];
            var job=town.Homes[f.JobSlot];
            if(shopMenu.Selected>0 && job.Firm!=shopMenu.Selected)continue;
            if(immigrant?job.Province==0 || row.Date-f.Arrival>=5:job.Firm==0)continue;
            showHolding=false;
            if(!information.Visible)ToggleDetails();
            FollowFamily(f.Id);m.CentreCarrier();
            return;
        }
    }
    private void NextDeparture()
    {
        var m=explorerMap;
        if(!m.TradesVisible)return;
        var v=m.Valley!;
        for(int t=m.SeasonIndex;t<v.National.Length;t++)
        {
            var move=v.National[t].Economy.Moves.FirstOrDefault(a=>a.City==v.Country.Role && a.People<0 && (t>m.SeasonIndex || a.Household!=tracked));
            if(move.People>=0)continue;
            SelectShop(0);
            SeekHistory(t+1);
            if(!information.Visible)ToggleDetails();
            FollowFamily(move.Household);m.CentreCarrier();
            return;
        }
    }
    private void ToggleHolding()
    {
        showHolding=!showHolding;
        PlayHistory(0);DescribeLocal();explorerMap.QueueRedraw();
    }
    private static string JobDetails(Occupation job,IndustryYear town)
    {
        if(job.Carrier!=0)return "Seasonal freight contract";
        if(job.Firm==0)return "Independent household work";
        var firm=town.Firms[job.Firm-1];
        return $"{TradeNames[job.Sector]}  ·  {Shops[job.Firm-1]}\nWage   {firm.Wage} coins  ·  {job.Practice}"+(job.Practice==24?"+":"")+" seasons"+
            (job.Switched?$"\nPreviously at {Shops[job.Previous-1]}":"");
    }
    private static string FromFarm(Occupation job)=>job.Province==0?"Local family":
        $"Province {job.Province}  ·  district {job.Holding/1000+1}  ·  farm {job.Holding%1000}";
    private void DescribeTrades(CityPlan plan,FarmValley v,UrbanYear row,UrbanHistory book,int y)
    {
        var m=explorerMap;
        var country=v.National[y];
        var region=country.Economy;
        var role=v.Country.Role;
        var town=region.At(role);
        var snapshot=country.At(role);
        int filter=shopMenu.Selected;
        m.TradePaint=new int[plan.Plots.Count];
        int selected=row.Find(tracked);
        if(selected>=0)m.FollowHome(plan.Plots[book.Leases[selected].Plot]);
        else if(tracked>=0)m.ChosenPlot=null;
        int recruits=0,workers=0;
        for(int i=0;i<row.Families.Length;i++)
        {
            ref var f=ref row.Families[i];
            var job=town.Homes[f.JobSlot];
            if(filter!=0 && job.Firm!=filter)continue;
            int plot=book.Leases[i].Plot;
            bool migrant=job.Province>0 && row.Date-f.Arrival<5;
            if(migrant)recruits++;
            if(job.Firm!=0)
            {
                workers++;
                if(m.TradePaint[plot]==0)m.TradePaint[plot]=1+job.Sector;
            }
            if(migrant)m.TradePaint[plot]=5;
            if(plot!=m.ChosenPlot?.Id)continue;
            tenantList.AddItem(FamilyName(f.Id),f.Id);
            if(tracked<0){tracked=f.Id;selected=i;}
            if(tracked==f.Id)tenantList.Select(tenantList.ItemCount-1);
        }
        tenantList.Visible=tenantList.ItemCount>0 && tenantList.GetSelectedId()==tracked;
        findWorker.Disabled=workers==0;newArrival.Disabled=recruits==0;
        openBooks.Disabled=selected<0;
        exitWorker.Disabled=!v.National.Skip(y).Any(r=>r.Economy.Moves.Any(a=>a.City==role && a.People<0 &&
            (r.Year>y+1 || a.Household!=tracked)));
        farmBooks.Visible=selected>=0 && town.Homes[row.Families[selected].JobSlot].Province>0;
        farmBooks.Text=farmBooks.AccessibilityName=showHolding?"Employment":"Origin farm";
        pickedKind.Text=$"{plan.Name.ToUpperInvariant()}   /   YEAR {row.Date}";
        if(tracked>=0)
        {
            pickedName.Text=FamilyName(tracked);
            if(selected<0)
            {
                var last=v.National.Take(y).SelectMany(r=>r.Economy.Moves).LastOrDefault(a=>a.City==role && a.Household==tracked && a.People<0);
                pickedPlace.Text="Outside the city register";
                pickedBody.Text=last.People<0?$"{-last.People} left for province {last.Province}.":row.Date<tracked/100000?"This household has not yet arrived.":"The tenancy has ended.";
                yearSummary.Text="Rewind to see the previous address or select Overview.";
                return;
            }
            var h=row.Families[selected];
            var job=town.Homes[h.JobSlot];
            pickedPlace.Text=$"Plot {book.Leases[selected].Plot+1}  ·  {h.Members} residents  ·  since Y{h.Arrival}";
            if(showHolding && job.Province!=0)
            {
                pickedPlace.Text=FromFarm(job);
                int district=(job.Province-1)*3+job.Holding/1000;
                if(district>=region.Farms.Length) pickedBody.Text="This province is outside the present borders.";
                else
                {
                    var d=region.Farms[district];
                    var r=d.Holdings[job.Holding%1000-1];
                    pickedBody.Text=$"Farm harvest    {r.Harvest:N0} rations\nSoil fertility    {r.Fertility} / 100\nTool life    {r.Life} seasons\n\nOpening cash    {r.Opening:N0}\nGrain sales    +{r.Sales:N0}\nTool purchases    −{4*r.Tools:N0}\nClosing cash    {r.Closing:N0}\n\nDistrict harvest    {d.Harvest:N0}\nReserved    {d.Reserved:N0}\nDispatched    {d.Loaded:N0}\n{d.Resting} of {d.Holdings.Length} holdings rotating strips";
                }
                yearSummary.Text="This is the farm the household left. The holding continues under the households who stayed.";
                return;
            }
            var depart=region.Moves.FirstOrDefault(a=>a.City==role && a.Household==tracked && a.People<0);
            pickedBody.Text=(depart.People<0?$"{-depart.People} leaving for province {depart.Province} at year end\n\n":"")+
                JobDetails(job,town)+(job.Firm==0?"":$"\n{plan.Workplace(row.Date,job.Firm).Name}   ·   ~{plan.JobDistance(row.Date,book.Leases[selected].Plot,job.Firm)} m")+"\n"+FromFarm(job)+(job.Carrier>0?"\n"+CarrierPay(v,y,h):"")+
                $"\n\nTotal earnings    {h.Income:N0}\nBusiness receipts    {h.BusinessIncome+h.Distribution:N0} included\nHousehold costs    {h.Needs:N0}\nGoods and freight    {h.BusinessBill+h.FreightCharge:N0} included\nRent and fees    {h.Rent+h.Fee+h.InheritanceCost:N0}\nBalance    {h.Opening:N0} → {h.Balance:N0}";
            yearSummary.Text="Household opens the family register. Membership of a trade and social rank are separate.";
            return;
        }
        if(filter>0)
        {
            var e=town.Firms[filter-1];
            pickedName.Text=Shops[filter-1];pickedPlace.Text=$"{TradeNames[(int)e.Branch]}   ·   {e.Staff:N0} of {e.Offers:N0} jobs";
            pickedBody.Text=$"{plan.Workplace(row.Date,filter).Name}\nWage offer    {e.Wage} coins\nOutput    {e.Produced:N0} {Goods[(int)e.Branch]}\nSold    {e.Sold:N0}    ·    Lost    {e.Spoiled:N0}\nStock    {e.OpeningStock:N0} → {e.Stock:N0}\n\nOpening cash    {e.Opening:N0}\nReceipts    +{e.Receipts:N0}\nWages    −{e.Wages:N0}\nMaterials    −{e.Materials:N0}\nDividends    −{e.Dividend:N0}\nCash retained    {e.Closing:N0}";
            yearSummary.Text="The map highlights employee homes. Find worker follows a household through later changes of job.";
            return;
        }
        var flow=region.Moves.Where(a=>a.City==role).ToArray();
        pickedName.Text="Work and trade";
        pickedPlace.Text=$"{row.Families.Length:N0} households  ·  {workers:N0} firm jobs";
        pickedBody.Text=string.Join("\n",Enumerable.Range(0,4).Select(j=>$"{TradeNames[j]}    {town.Firms[2*j].Staff+town.Firms[2*j+1].Staff:N0} workers"))+
            $"\n\nPermanent migration   {snapshot.NetMigration:+#,0;-#,0;0}\n{flow.Length:N0} household transfers\n{recruits:N0} arrivals in the last five years\n\nTools to farms    {town.FarmTools:N0}\nTools to builders    {town.FrameTools:N0}\nFrames sold    {town.Frames:N0}\nPrivate timber    {town.Forest:N0} standing\nCut    {town.Cut:N0}   ·   Regrown    {town.Regrown:N0}\n\nGrain bought    {town.GrainCost:N0} coins\nPayroll    {town.Payroll:N0} coins\nDividends    {town.Dividend:N0} coins";
        yearSummary.Text="Choose a business for its books. A gold roof houses a recent arrival. Use Origin farm to inspect what the family left behind.";
    }
}

public partial class ExploreMap
{
    internal bool TradesVisible=>PlanVisible && HousingLayer==9 && Valley!.Country.Shared;
    internal int[] TradePaint=[];
    internal static readonly string[] TradeInks=["746658","3D793C","98414A","39678F","754B91","F2B32F"];
    private void DrawTradeKey()
    {
        if(!TradesVisible || Size.X<620)return;
        var anchor=new Vector2(Size.X-251,12);
        DrawRect(new(anchor,new Vector2(239,92)),new("112731F4"));
        string[] types=["Farm","Workshop","Builder","Dealer","New arrival","Other"];
        for(int i=0;i<6;i++)
        {
            var at=anchor+new Vector2(12+i%2*116,12+i/2*25);
            DrawRect(new(at,new Vector2(14,14)),new(TradeInks[(i+1)%6]));
            DrawString(GetThemeDefaultFont(),at+new Vector2(20,12),types[i],fontSize:13,modulate:new("F3EFDB"));
        }
    }
}
