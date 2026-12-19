namespace Strata.Simulation.Millennium;

[Flags] public enum Crisis { None=0, Fire=1, Epidemic=2, Revolt=4, War=8, Failure=16, Hunger=32 }
public readonly record struct Charter(int Cash,int Debt,int Land,int Staff,int Wage,int Sales,int Paid,int Borrowed,
    int Interest,int WrittenOff,int Works,int Heir,int Influence,int Rent,int Purchase,int Payout)
{
    public bool Insolvent=>WrittenOff>0;
}
public sealed partial class CityLedger
{
    public Charter[] Houses=[];
    public int Bank,Loans,Deposit,Defaults,Interest,Repaid,Issued,LandPrice,Rent,Crime,Unrest,
        Inequality,Health,Illness,Victims,Concessions,Watch,Relief,Leader,Idle,LostTrade;
    public Crisis Events;
    public int DamageDeaths=>Illness+Victims;
}
public sealed partial class EmpireHistory
{
    public static readonly string[] Houses=["Vale","Bracken","Flint","Carrow","Fen","Hearth","Alder","Weir"];
    public static readonly string[] Businesses=["Grain factors","Shipwrights","Builders","Cloth hall","Ironworks","Grain mill","Timber yard","Carriers"];
    private sealed partial class Town
    {
        internal int Bank=500,Rate=12,Price=55,Rent=4,Crime=8,Unrest=12,Concentration=12;
        internal int Rebellion,War,Foreclosed=2000;
        internal readonly Charter[] Books=Enumerable.Range(0,8).Select(k=>
            new Charter(120+k*15,0,650+k*100,0,23,0,0,0,0,0,0,1,0,0,0,0)).ToArray();
    }
    partial void BeforeTrade(int date,int i,Town t)
    {
        // Frontier conflicts are local. A contested succession can instead
        // close the central river and the sea lanes across the entire realm.
        if(Roll(date,i,145,1200)==0)t.War=2+Roll(date,i,146,6);
        if(Policy==ImperialPolicy.Invasion && date is >=700 and <722 && (i==Seat || Sites[i].Port))t.War=1;
        if(t.War>0){t.Row.Events|=Crisis.War;t.War--;}
        if(t.Rebellion>0){t.Row.Events|=Crisis.Revolt;t.Rebellion--;}
    }
    private void Credit(int date,int i,Town t,bool reform,ref int cash)
    {
        var c=t.Row;
        int n=c.People;
        int oldBank=t.Bank;
        int oldDebt=t.Books.Sum(b=>b.Debt);
        // Municipal deposits fund working credit. Every loan reduces reserves
        // when made. A default writes down the loan asset only once.
        c.Deposit=Math.Min(cash,Math.Max(0,n/6-t.Bank)/10);
        cash-=c.Deposit;t.Bank+=c.Deposit;
        int open=Math.Max(0,t.Seats-n);
        int heat=Math.Clamp(100-open*1000/n,0,100);
        int risk=(c.Events.HasFlag(Crisis.War)?48:0)+(c.Events.HasFlag(Crisis.Revolt)?33:0);
        int target=24+heat+t.Concentration+n/20000+c.Transit/500000-risk;
        c.LandPrice=t.Price=Math.Max(15,(t.Price*5+target)/6);
        int rent=Math.Max(2,t.Price/18+(reform?0:t.Concentration/13));
        c.Rent=t.Rent=reform?Math.Min(7,rent):rent;
        c.RentPressure=heat;
        int dominant=0,power=0,failed=0,employment=0;
        var records=c.Houses=new Charter[Houses.Length];
        for(int j=0;j<Houses.Length;j++)
        {
            var b=t.Books[j];
            int coin=b.Cash,owed=b.Debt;
            int price=Math.Max(1,t.Price*n/200000);
            int desired=n/(j is 0 or 5?32:40);
            if(j==7)desired+=Math.Min(n/85,c.Transit/2000);
            int wage=Math.Clamp(23+j%4+t.Rent/3+(b.Staff<desired?2:0)-t.Crime/22,18,34);
            int collateral=Society==null?b.Land:t.Families[j].Controlled;
            int loanLimit=Math.Min(t.Bank/3,Math.Max(0,desired*10+price*collateral/4-owed));
            if(BuildingsEnabled && date>1)
                loanLimit=Math.Min(t.Bank/3,loanLimit+Years[date-2].Cities[i].Services!.Accounts/16);
            int speculate=heat>18 && price>0 && t.Foreclosed>0 && !reform?Math.Min(28,t.Foreclosed):0;
            if(Society!=null && t.Families[j].Rule==Descent.CommonEstate)speculate/=3;
            int need=Math.Max(0,desired*7+speculate*price-coin);
            int borrowed=Math.Min(loanLimit,need);
            coin+=borrowed;owed+=borrowed;t.Bank-=borrowed;
            int staff=Math.Min(desired,coin/5);
            int disruption=risk+t.Crime/5+Math.Min(65,c.Shortage*5/n);
            int rate=31+Roll(date,i,240+j,9)+(j==7 && c.Transit>n?4:0);
            if(j==1 && !Sites[i].Port)rate-=3;
            int sales=(int)((long)staff*rate*Math.Max(10,100-disruption)/100);
            int rental=(int)((long)n*b.Land*t.Rent*(100-risk)/6000000);
            // Sales include the ordinary purchases of unmodelled trades.
            int expenses=staff*wage;
            int shared=Society==null || b.Land==0?0:(int)((long)rental*(b.Land-t.Families[j].Titles[0])/b.Land);
            c.InheritedRent+=shared;
            int balance=coin+sales+rental-expenses-shared;
            int paid=Math.Min(owed/5+Math.Min(1,owed),Math.Max(0,balance/3));
            int interest=Math.Min(Math.Max(0,balance-paid),owed*t.Rate/100);
            balance-=paid+interest;t.Bank+=paid+interest;owed-=paid;
            int land=b.Land,purchase=0;
            if(balance<0 && land>0)
            {
                // The steward of a pooled estate cannot liquidate the homestead.
                int movable=Society!=null && t.Families[j].Rule==Descent.CommonEstate?land/3:land;
                int sell=Math.Min(movable,(-balance+price-1)/price);
                land-=sell;t.Foreclosed+=sell;
                purchase=-price*sell;balance-=purchase;
            }
            else if(t.Foreclosed>0 && balance>staff*7+price && (!reform || land<1700))
            {
                int lots=Math.Min(t.Foreclosed,Math.Min(16+speculate,(balance-staff*7)/price));
                t.Foreclosed-=lots;land+=lots;purchase=lots*price;balance-=purchase;
            }
            int write=0;
            if(balance<0)
            {
                // Bankruptcy discharges outstanding debt. Unpaid wages are
                // deducted from the payroll, then a successor reopens.
                expenses+=balance;balance=0;write=owed;owed=0;failed++;
                c.Events|=Crisis.Failure;
            }
            int investment=Math.Min(Math.Max(0,balance-staff*6)/5,desired/4);
            balance-=investment;
            int payout=Math.Max(0,balance-12*desired-100);
            balance-=payout;
            int voice=Math.Min(100,land/30+balance/Math.Max(1,desired/3));
            voice=FamilyVoice(t,j,date,i,land,voice);
            if(voice>power){power=voice;dominant=j;}
            employment+=staff;
            records[j]=new(balance,owed,land,staff,wage,sales,expenses,borrowed,interest,
                write,investment,b.Heir+(write>0 || (date+3*j)%28==0?1:0),voice,rental,purchase,payout+shared);
            c.Defaults+=write;c.Issued+=borrowed;c.Repaid+=paid;c.Interest+=interest;c.Investment+=investment;
            if(b.Cash+sales+borrowed+rental!=balance+paid+interest+investment+payout+shared+expenses+purchase || balance<0)
                throw new InvalidOperationException("Private account mismatch");
        }
        Array.Copy(records,t.Books,records.Length);
        c.Loans=records.Sum(h=>h.Debt);c.Bank=t.Bank;
        if(c.Loans!=oldDebt+c.Issued-c.Repaid-c.Defaults || c.Bank!=oldBank+c.Deposit+c.Repaid+c.Interest-c.Issued ||
            c.Bank<0 || t.Foreclosed+records.Sum(h=>h.Land)!=10000)throw new InvalidOperationException("Credit or title mismatch");
        t.Rate=5+Math.Min(11,c.Loans/Math.Max(1,c.Bank/5));
        c.Leader=dominant;
        c.Inequality=t.Concentration=records.Max(h=>h.Land)/100;
        c.Idle=Math.Max(0,n/5-employment);
        c.Concessions=Math.Min(cash,(int)((long)n*power/(reform?16000:3500)));
        cash-=c.Concessions;
        records[dominant]=t.Books[dominant]=records[dominant] with { Cash=records[dominant].Cash+c.Concessions };
        c.LostTrade=failed*(n/22)+n*risk/170;
        c.Jobs=Math.Max(n/3,c.Jobs-c.LostTrade-c.Idle);
    }
    partial void PublicLife(int date,int i,Town t,ref int cash,ref int crews)
    {
        var c=t.Row;
        int n=c.People;
        bool reform=Policy==ImperialPolicy.Reform && date>=ChangeYear;
        if(c.Shortage>0)c.Events|=Crisis.Hunger;
        Kinship(t,date,i);
        Credit(date,i,t,reform,ref cash);
        Institutions(t,date,i,ref cash,ref crews);
        if(BuildingsEnabled)MunicipalWorks(date,i,t,ref cash,ref crews);
        int hunger=c.Shortage*8/n;
        int crowd=Math.Max(0,n-t.Drainage)*100/n;
        int cost=Math.Max(0,c.Rent-6)*4;
        int hardship=cost+hunger+crowd/2+c.Idle*110/n+t.Concentration/2;
        c.Relief=Math.Min(cash,Math.Min(n/(reform?15:45),hardship*n/1600));
        cash-=c.Relief;
        c.Relief+=c.Alms;
        c.Watch=Math.Min(cash,n/58);cash-=c.Watch;
        int safety=(c.Watch*650+(c.Services?.Watch??0)*325)/n;
        t.Crime=c.Crime=Math.Clamp((t.Crime*3+hardship+8-safety)/4,0,100);
        int cohesion=Society==null?0:(50-t.Freedom)/6;
        int anger=hardship-cohesion+t.Crime/2-c.Relief*520/n+(c.Events.HasFlag(Crisis.War)?35:0)+CouncilMeeting(date,i,t);
        t.Unrest=c.Unrest=Math.Clamp((t.Unrest*4+anger)/5,0,100);
        // Shortages can provoke a sudden riot before general discontent
        // catches up with conditions. Repeated grievances sustain a revolt.
        int flash=t.Unrest+hunger/2+(c.Events.HasFlag(Crisis.War)?15:0);
        if(flash>=42 && Roll(date,i,701,100)<flash-33)
        {
            t.Rebellion=2;t.Unrest/=2;c.Events|=Crisis.Revolt;
        }
        int danger=c.Unrest+(c.Events.HasFlag(Crisis.War)?100:0);
        c.Health=Math.Clamp(100-crowd-hunger/3+c.Relief*100/n,0,100);
        if(n>3500 && Roll(date,i,702,1000)<7+crowd+Math.Min(22,n/60000)+hunger/2)
        {
            c.Events|=Crisis.Epidemic;c.Illness=n*(16+crowd/2+Roll(date,i,703,43))/1000;
        }
        if(n>1500 && (Roll(date,i,704,1000)<23+danger/3-safety || c.Climate?.Events.HasFlag(Hazard.LightningFire)==true))
        {
            c.Events|=Crisis.Fire;c.Damage=n*(12+Roll(date,i,705,37))/1000;
        }
        if(c.Climate is {} weather)
        {
            c.Damage+=(int)((long)n*weather.DamagePerThousand/1000);
            t.Streets=Math.Max(100,t.Streets-(int)((long)t.Streets*weather.DamagePerThousand/2100));
            t.Water=Math.Max(100,t.Water-(int)((long)t.Water*weather.DamagePerThousand/3400));
        }
        c.Victims=c.Damage/34+(c.Events.HasFlag(Crisis.Revolt)?n/160:0)+(c.Events.HasFlag(Crisis.War)?n/100:0);
        c.Deaths+=c.DamageDeaths+crowd*n/15000;
        if(BuildingsEnabled)CloseFacilities(t);
        if(c.Events.HasFlag(Crisis.Revolt) || c.Events.HasFlag(Crisis.War))crews/=2;
        crews=crews*(100-t.Crime/3)/100;
    }
}
