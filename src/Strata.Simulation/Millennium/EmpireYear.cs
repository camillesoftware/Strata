namespace Strata.Simulation.Millennium;

public sealed partial class EmpireHistory
{
    partial void Establish();
    partial void BeforeTrade(int date,int i,Town t);
    partial void PublicLife(int date,int i,Town t,ref int cash,ref int crews);
    partial void Develop(int date,int i,Town t,int crews);
    partial void EndYear(int date,int i,Town t);
    private ImperialYear Advance(int date,ClimateYear[]? weather)
    {
        bool war=Policy==ImperialPolicy.Invasion && date is >=700 and <722;
        bool distributed=Policy==ImperialPolicy.FreeCities && date>=ChangeYear;
        var paths=war?invasion:network;
        int taxes=0;
        for(int i=0;i<Count;i++)
        {
            var t=towns[i];
            var river=GrowProvince(date,i,weather?[i]);
            Harvest(date,i,t,weather?[i],river);taxes+=t.Tax;
            t.Row=new(){People=t.People,Opening=t.Stock,OpeningCash=t.Money,Taxes=t.Tax,Climate=weather?[i],River=river};
            if(TransportEnabled)Hitch(t);
            BeforeTrade(date,i,t);
            RaiseLivestock(date,i,t);
        }
        // Fund local government, remit the balance to the capital. Tax is
        // measured in coins and does not create additional grain.
        int remitted=taxes;
        foreach(var t in towns)
        {
            t.Row.Grant=t.Tax*(distributed?91:54)/100;
            remitted-=t.Row.Grant;
        }
        towns[Seat].Row.Grant+=remitted;
        Patronage(date);
        var loads=new int[Routes.Length];
        // Weather limits available service this year, separately from the
        // road and port capacity inherited by the next year.
        int[]? permanent=weather==null?null:(int[])capacity.Clone();
        if(weather!=null)
        for(int j=0;j<Routes.Length;j++)
        {
            var r=Routes[j];
            int Lost(ClimateYear c)=>r.Mode switch {
                TradeRouteMode.River=>c.IceDays+c.FloodDays*2+c.DryDays/4,
                TradeRouteMode.Sea=>c.StormDays*2+(int)(c.WaveMetres*15),
                _=>c.SnowDays/4+c.FloodDays*2+c.DamagePerThousand/2};
            int days=Math.Min(250,Math.Max(Lost(weather[r.From]),Lost(weather[r.To])));
            capacity[j]=(int)((long)capacity[j]*(360-days)/360);
        }
        // Everyone can buy local staples before the state bids abroad. Then
        // fill the current year's meals before speculating on storage.
        foreach(int i in Enumerable.Range(0,Count))Ship(i,paths[i][0],loads,towns[i].People*13);
        for(int turn=0;turn<2;turn++)
        for(int k=0;k<Count;k++)
        {
            int i=(Seat+k)%Count;
            var t=towns[i];var c=t.Row;
            int wanted=c.People*12+(turn==0?0:t.Storage)-c.Opening;
            foreach(var route in paths[i])
            {
                int need=wanted-c.Food;
                if(need<=0)break;
                Ship(i,route,loads,need+need/12);
            }
        }
        var traffic=new Traffic[Routes.Length];
        for(int j=0;j<Routes.Length;j++)
        {
            var r=Routes[j];
            bool blocked=war && Cut(r);
            int old=capacity[j];
            int baseLoad=r.Mode==TradeRouteMode.Road?44000:r.Mode==TradeRouteMode.Sea?240000:140000;
            int crews=(towns[r.From].Streets+towns[r.To].Streets)/3;
            int add=loads[j]>old*6/10?Math.Min(old/10,crews):0;
            int built=permanent?[j]??old;
            capacity[j]=Math.Max(baseLoad,built-built/(blocked?22:160)+add);
            traffic[j]=new(old,loads[j],capacity[j],blocked);
        }
        // Compete for a common pool of workers. A move is debited at its
        // source before the next buyer can fill a vacancy.
        var mobile=towns.Select(t=>t.Rural/230).ToArray();
        for(int k=0;k<Count;k++)
        {
            int i=(date+k)%Count;
            var t=towns[i];var c=t.Row;
            int n=t.People;
            int usable=c.Opening+c.Food;
            c.Decay=c.Opening/(25+Math.Min(25,t.Practice[1]));
            usable-=c.Decay;
            c.Eaten=Math.Min(n*12,usable);
            c.Store=Math.Min(t.Storage,usable-c.Eaten);
            c.Decay+=usable-c.Eaten-c.Store;t.Stock=c.Store;
            int product=Sites[i].Product switch {
                Staple.Wood=>9,Staple.Iron=>11,Staple.Cloth=>14,Staple.Salt=>18,_=>7};
            int labor=t.Rural*product/100+c.Transit/75;
            c.Jobs=labor+(i==Seat?c.Grant*4:c.Grant)+t.Knowledge*6;
            c.Income=Math.Max(0,Math.Min(n,c.Jobs)/4+c.Transit/180-c.SupplyCost/5);
            // An unstaffed office cannot administer the entire grant.
            int available=t.Money+c.Grant+c.Income;
            c.Maintenance=Math.Min(available,(t.Streets+t.Water+t.Storage/4)/30);
            if(c.Events.HasFlag(Crisis.War))c.Maintenance/=3;
            else if(c.Events.HasFlag(Crisis.Revolt))c.Maintenance/=2;
            int cash=available-c.Maintenance;
            double hunger=c.Shortage/(12.0*n);
            c.Births=n*30/1000;
            c.Deaths=(int)(n*(.031+.035*hunger));
            int crews=Math.Max(12,n/20);
            PublicLife(date,i,t,ref cash,ref crews);
            bool supported=c.Shortage==0 && t.Stock>=2*n && n>=CitySupply.LargeCity && crews>=80;
            if(Society?.Academies==true && supported && cash>=240+n/100)
            {
                c.AcademyCost=n/100;
                cash-=c.AcademyCost;
            }
            int workforce=Math.Min(crews,Math.Max(0,cash/3));
            c.Works=available-c.Maintenance-cash+workforce*3;
            t.Money=c.Treasury=cash-workforce*3;
            if(supported && workforce>=80)
                c.Scholars=Math.Min(n/(c.AcademyCost>0?(Society!.FieldTrials?1875:1650):2100),workforce/10);
            Learn(t,date,i);
            if(Society!=null)c.Jobs+=Math.Min(n/40,c.Offices*8+c.Craft*280);
            c.Research=t.Knowledge;
            Develop(date,i,t,workforce);
            c.Seats=t.Seats;c.Water=t.Water;c.Roads=t.Streets;c.Warehouses=t.Storage;
            c.Absorbed=t.Annexed;
            int local=n+c.Births-c.Deaths+t.Annexed;
            int ceiling=Math.Min(Math.Min(t.Water,t.Seats),Math.Min(t.Streets,Math.Min(c.Jobs,t.Administration*2250)));
            int wanted=Math.Min(n/42+3+(Society==null?0:Math.Min(n/700,c.Offices)),Math.Min(ceiling-local,c.Store/5));
            if(c.Shortage>0 || local>ceiling)
            {
                int loss=Math.Min(local/7,Math.Max(0,local-ceiling)/6+c.Shortage/18);
                c.Migration=-loss;
                Transfer(t,-loss,date);
            }
            else if(wanted>0 && c.Store>=n)
            {
                foreach(var path in paths[i])
                {
                    int supply=path.Supplier;
                    int take=Math.Min(wanted,mobile[supply]);
                    if(take<=0)continue;
                    int arrived=Transfer(towns[supply],take,date);
                    if(c.River is {} culture && Sites[supply].Port) culture.Teachers+=arrived;
                    c.Migration+=arrived;mobile[supply]-=arrived;wanted-=arrived;
                    if(wanted==0)break;
                }
            }
            // Matched relocation experiment. Each river basin sends coastal
            // families to its first inland grain town, debiting the source.
            if(Watershed is {CoastalFamilies:true} scenario && date==scenario.Start && i%6==2 && c.Migration>=0)
            {
                int source=i+3;
                int move=Transfer(towns[source],Math.Min(mobile[source],n/16),date);
                mobile[source]-=move;c.Migration+=move;
                c.River!.Arrivals=move;c.River.Teachers+=move;
            }
            t.People=c.Next=local+c.Migration;
            EndYear(date,i,t);
        }
        var land=towns.Select(t=>new Hinterland(t.Rural,t.Births,t.Deaths,t.Departures,t.Annexed,
            t.Harvest,t.LocalGrain,t.Harvest-t.LocalGrain-t.Surplus-(t.Row.Transport?.Fodder??0)-(t.Services?.RuralCost??0)
                -(t.Row.River?.ChangeInStorage??0),t.Tax,t.Active)
            {Fodder=t.Row.Transport?.Fodder??0,VillageWorks=t.Services?.RuralCost??0,StoredOnFarms=t.Row.River?.ChangeInStorage??0}).ToArray();
        SupplyKitchens(date,paths,traffic);
        if(Watershed!=null)for(int i=0;i<Count;i++)LearnRecipes(date,i);
        if(WalkingEnabled)SupplyBuilders(date,paths,traffic);
        SupplyFoundries(date,paths,traffic);
        SurveyWildlife(date);
        var result=new ImperialYear(date,Seat,land,towns.Select(t=>t.Row).ToArray(),traffic);
        if(!result.Balanced)throw new InvalidOperationException($"National balance in year {date}.");
        return result;
    }
    private static int Transfer(Town t,int number,int date)
    {
        int remaining=number;
        // Preserve working populations on the farms. Returnees settle in the
        // first village with an open holding.
        for(int step=0;remaining!=0 && step<Villages;step++)
        {
            int j=(step+date*47)%Villages;
            int n=t.Farmers[j];
            if(n==0)continue;
            int move=number>0?Math.Min(remaining,Math.Max(0,(n-280)/9)):Math.Max(remaining,-Math.Max(20,n/4));
            t.Farmers[j]-=move;
            remaining-=move;
        }
        if(remaining<0)
        {
            t.Farmers[Array.FindIndex(t.Farmers,p=>p>0)]-=remaining;
            remaining=0;
        }
        t.Departures+=number-remaining;
        return number-remaining;
    }
}
