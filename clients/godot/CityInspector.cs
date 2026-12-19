using Godot;
using System;
using System.Linq;
using Strata.Simulation;

public partial class SurveyView
{
    private OptionButton tradeMenu=null!;
    private OptionButton realmMenu=null!,roleMenu=null!,policyMenu=null!;
    private void ChangeRealm(int size,int role)
    {
        realmMenu.Select(size);roleMenu.Select(role);
        ChangeTrade(tradeMenu.Selected);
    }
    private HFlowContainer mapControls=null!;

    private void ChangeTrade(int item)
    {
        var m=explorerMap;
        if(m.Valley is not {} old || !m.CityVisible)return;
        bool shared=(MarketCase)item is MarketCase.Country or MarketCase.CountrySiege;
        var country=new Realm(new[]{2,6,12,12}[realmMenu.Selected],(CityRole)roleMenu.Selected,realmMenu.Selected==3,shared,shared?(WorksPolicy)policyMenu.Selected:WorksPolicy.Regular,
            shared?(FreightLaw)freightLaw.Selected:FreightLaw.Open,
            shared?(ToolPriority)toolMenu.Selected:ToolPriority.Mixed,
            shared?new CustomHistory((CityCustom)firstCustom.Selected,(int)changeDate.Value,(CityCustom)laterCustom.Selected):null);
        if(item==(int)old.Trade && country==old.Country)return;
        PlayHistory(0);
        m.Valley=shared && item==(int)old.Trade && (old.Country with {Role=country.Role})==country
            ?old.Refocus(country.Role):new FarmValley(old.Seed,(MarketCase)item,country,old.Rules);
        m.SeasonIndex=Math.Min(m.Valley.Market.Length-1,m.SeasonIndex);
        if(shared)groundMenu.Select((int)country.Role);
        if(m.Valley.InRealm && country.Role==CityRole.MerchantPort)groundMenu.Select(0);
        if(m.Valley.InRealm && !old.InRealm && !m.SocietyVisible)
        {
            housingMenu.Select(2);m.HousingLayer=2;
        }
        if(old.Country!=country || old.InRealm!=m.Valley.InRealm)m.ResetPlanCamera();
        m.ChosenLand=null;
        scrollInfo.ScrollVertical=0;
        DescribeLocal();RefreshClock();
    }

    private void DescribeCity(FarmValley v,int y)
    {
        var c=v.Market[y];
        if(explorerMap.PlanVisible){DescribePlan(v,y);return;}
        int item=explorerMap.Report;
        if(v.Country.Shared && item==11)c=v.National[y].Port;
        pickedKind.Text=$"{v.Name.ToUpperInvariant()}   /   YEAR {y+1}";
        pickedName.Text=worksMenu.GetItemText(item);
        pickedPlace.Text=$"{c.People:N0} people · {c.Scholars} funded scholars";
        string route=c.Blocked?"River and teaching route blocked":c.Link?"Valley route open":
            v.Trade==MarketCase.IsolatedValley?"Valley isolated":"Valley route closed by weather";
        bool remote=v.Country.Shared && v.Country.Role!=CityRole.MerchantPort;
        if(item==9)
        {
            pickedBody.Text=(c.Reason!=""?"Study paused · "+c.Reason:c.Research>=FarmValley.Plans[^1].Research?
                "All designs researched":"Scholars are working")+
                $"\n{Math.Min(c.SecureYears,3)} / 3 secure years · {c.Villages} suppliers\n\n"+
                $"Specialists\n{c.Carriers} carriers · {c.Millers} millers\n{c.Builders} builders · {c.Clerks} clerks\n\n"+
                $"Market dues · {c.Revenue-c.OfficeIncome} coins\n"+
                (v.InRealm?$"{v.Country.Income} · {c.OfficeIncome} coins\n":"")+
                $"Services · {c.Upkeep} due\nScholar stipends · {c.ScholarPay} paid\n\n"+
                $"City research · {c.Research}\n"+
                (remote?"Valley route serves Reedhaven\n\n":$"Taught in {v.Name} · {c.Received}\n{route}\n\n")+
                "A research city needs 5,000 people, four trades, three secure years and 50 coins per scholar. Each secure year needs 20 suppliers, no hunger and two months of grain.";
        }
        else if(item==10)
        {
            pickedBody.Text=$"Food in monthly rations\n{c.Sent:N0} sent · {c.TransitLoss:N0} lost in transit\n"+
                $"{c.Road:N0} by road · {c.River:N0} by water\n\nOpening grain   {c.Opening:N0}\nDelivered   +{c.Imports:N0}\n"+
                $"Eaten   −{c.Eaten:N0}\nSpoiled   −{c.Spoiled:N0}\nOverflow   −{c.Overflow:N0}\n"+
                $"To village   −{c.ToValley:N0}\nClosing grain   {c.Stock:N0} / {c.Capacity:N0}\nUnmet demand   {c.Shortage:N0}\n\n"+
                $"Nearby fields · included by road\n{c.Fields} blocks · {c.LocalHarvest:N0} arrived\n\n"+
                (remote?"":$"{v.Name} · included above\n{route}\n{c.LocalSurplus} available · {c.LocalSent} sent\n{c.LocalArrived} arrived at market\n\n"+
                $"The valley covers local meals and targets {v.Rules.ReserveMonths} months in store before selling grain. ")+
                $"Other villages are grouped into {8+3*c.Served} districts."+
                (c.Exchanges==0?"":$"\n\n{c.DistantFood:N0} rations from distant farms, included in deliveries above.");
        }
        else
        {
            string Date(Func<int,bool> met)
            {
                for(int i=0;i<=y;i++)if(met(i))return (i+1).ToString();
                return "—";
            }
            pickedBody.Text=route+"\nYears of discovery, arrival and construction\n";
            for(int i=0;i<FarmValley.Plans.Length;i++)
            {
                var p=FarmValley.Plans[i];
                pickedBody.Text+=$"\n{p.Name} · {p.Research} points\nCity {Date(t=>(v.Country.Shared?v.National[t].Port:v.Market[t]).Research>=p.Research)}"+
                    $"   Taught {Date(t=>(v.Country.Shared?v.National[t].Port:v.Market[t]).Received>=p.Research)}   Built {Date(t=>v.Works[t].Stage>i)}\n";
            }
            pickedBody.Text+="\nA teacher can deliver last year's designs on an open route. Builders still need workers, timber and iron.";
        }
        yearSummary.Text="Change the trade scenario above to replay the same seed and year. Choose Village to return to the map.";
        if(!v.Country.Shared)return;
        var snapshot=v.National[y];
        pickedKind.Text=$"SHARED COUNTRY   /   YEAR {y+1}";
        pickedName.Text=item==9?CityTitle(v.Country.Role):pickedName.Text;
        if(item==11)pickedPlace.Text="Teaching route from Reedhaven";
        if(item==9)
        {
            var provinces=snapshot.Provinces;
            pickedBody.Text=$"{c.Served} of {provinces.Length} provinces in reach\n"+
                $"{c.River:N0} rations by water\n{c.Road:N0} rations by road\n"+
                $"{c.Stock/(float)Math.Max(1,c.People):0.0} months stored   ·   "+
                (c.Shortage>0?$"{c.Shortage:N0} short":"fed all year")+
                $"\nNet migration   {c.NetMigration:+#,0;-#,0;0}\n{c.Civic.Births:N0} births · {c.Civic.Deaths:N0} deaths\n"+
                (c.People==CountryEconomy.CityLimit?"At the 100,000 simulation limit\n":"")+
                $"\nAll provinces   ·   rations\nHarvest   {provinces.Sum(p=>p.Harvest):N0}\n"+
                $"Local needs   {provinces.Sum(p=>p.Reserved):N0}\nShipped   {provinces.Sum(p=>p.Shipped):N0}\n"+
                $"Unshipped   {provinces.Sum(p=>p.Remaining):N0}\n\n"+pickedBody.Text;
        }
        yearSummary.Text="Select a city role, then Plans for its streets. The valley trades and learns through Reedhaven.";
    }
    private static string CityTitle(CityRole role)=>role switch {
        CityRole.MerchantPort=>"Reedhaven",CityRole.Capital=>"Highscar",_=>"Kilnwick"};
}
