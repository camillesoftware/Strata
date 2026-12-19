namespace Strata.Simulation;

public enum FreightLaw { Open, LocalOnly, PortBounty }

// One entry per resident carrier household. A season away changes the destination
// of the service, not the population of either town. All accounts use whole coins.
public readonly record struct Hire(int Firm,int Previous,int Wage,int Fare,int Experience)
{
    public int Net=>Wage-Fare;
    public bool Changed=>Previous>=0 && Previous!=Firm;
}
public readonly record struct Company(int Id,int Opening,int Vacancies,int Bid,int Hired,
    int Loaded,int Sales,int Payroll,int Costs,int Duty,int Dividend,int Closing)
{
    public CityRole City=>(CityRole)(Id/3);
    public bool Balanced=>Opening+Sales==Payroll+Costs+Duty+Dividend+Closing && Closing>=0 &&
        Hired<=Vacancies && Payroll==Hired*Bid;
}
public sealed record FreightOffice(Hire[] Residents,int Visiting,int Away,int Opening,int Duty,
    int Premium,int Rebates,int Closing)
{
    // Households settle purchases net of rebates. Local suppliers receive
    // fleet maintenance and lodging fees. Owners receive distributed profit.
    public int Bill {get;init;}
    public int Suppliers {get;init;}
    public int Dividends {get;init;}
    public int Staff=>Residents.Length+Visiting-Away;
    public bool Balanced=>Opening+Duty==Premium+Rebates+Closing && Closing>=0;
}
public sealed record FreightYear(Company[] Firms,FreightOffice[] Offices)
{
    public FreightOffice At(CityRole role)=>Offices[(int)role];
    public bool Balanced=>Firms.All(f=>f.Balanced) && Offices.All(o=>o.Balanced) &&
        Firms.Sum(f=>f.Duty)==Offices.Sum(o=>o.Duty) &&
        Offices.Sum(o=>o.Visiting)==Offices.Sum(o=>o.Away) &&
        Firms.Sum(f=>f.Hired)==Offices.Sum(o=>o.Residents.Length);
}

// Merchant buyers retain transport for the season and pay the balance on
// loading. This private freight bill is separate from public road upkeep.
// Every firm is a mixed fleet. The three charters in a town prefer different
// margins and crew sizes. Quotes use only information known before dispatch.
internal sealed class FreightMarket(int seed,FreightLaw law)
{
    private FreightYear? previous;
    private readonly int[] months=[3,3,3];
    private readonly int[] cash=new int[9],bid=new int[9],places=new int[9],staff=new int[9],guests=new int[9];
    private readonly int[] premium=new int[3],fund=new int[3],away=new int[3],visitors=new int[3];
    private readonly int[] lodging=new int[3];
    private readonly Hire[][] hands=new Hire[3][];
    private int year;

    internal void HireCrews(CitySupply[] towns,CountryAllocation[] buyers,bool closed)
    {
        year++;
        bool local=year>=210 && law==FreightLaw.LocalOnly;
        bool bounty=year>=210 && law==FreightLaw.PortBounty;
        Array.Clear(lodging);Array.Clear(guests);Array.Clear(staff);Array.Clear(away);Array.Clear(visitors);
        for(int city=0;city<3;city++)
        {
            int n=towns[city].Crews;
            hands[city]=new Hire[n];
            fund[city]=previous?.Offices[city].Closing??0;
            // A thin granary triggers emergency recruitment. A port charter
            // can instead spend accumulated dues even during plentiful years.
            int target=months[city]<2?6:bounty && city==0?4:0;
            int extra=closed || local || !towns[city].Trading?0:n/9;
            premium[city]=Math.Min(target,fund[city]/Math.Max(1,n+extra));
            for(int j=0;j<3;j++)
            {
                int k=city*3+j;
                var last=previous?.Firms[k]??default;
                cash[k]=previous==null?90:last.Closing;
                int margin=last.Sales-last.Payroll-last.Costs-last.Duty;
                int wage=last.Hired==0?24+j:
                    Math.Clamp(last.Bid+(margin>last.Hired*3?1:margin<0?-2:0),20,31+j);
                // Every charter can cover its ordinary third. Expansion depends
                // on retained earnings. No bid may rely on this year's cargo.
                int seats=(n+j)/3+Math.Min((extra+j)/3,cash[k]/20);
                places[k]=seats;
                bid[k]=Math.Min(wage,20+cash[k]/Math.Max(1,seats));
            }
        }
        // Interleave the hiring queues and rotate seniority. A worker values
        // a familiar crew and trade, then compares net pay after seasonal lodging.
        int longest=hands.Max(h=>h.Length);
        for(int pos=0;pos<longest;pos++)
        for(int turn=0;turn<3;turn++)
        {
            int city=(turn+year+pos)%3;
            int n=hands[city].Length;
            if(pos>=n)continue;
            int slot=(pos+year*97)%n;
            var old=previous?.Offices[city].Residents;
            bool known=old!=null && slot<old.Length;
            int prior=known?old![slot].Firm:-1;
            int skill=known?old![slot].Experience:0;
            uint taste=unchecked((uint)(slot*2654435761u+city*1777+seed*337));
            int travel=2+(int)(taste%4);
            int best=-1,score=int.MinValue;
            for(int k=0;k<9;k++)
            {
                int dest=k/3;
                if(staff[k]>=places[k])continue;
                if(dest!=city && (closed || local || !towns[city].Trading || !towns[dest].Trading ||
                    away[city]>=n/9 || visitors[dest]>=hands[dest].Length/9))continue;
                // Visiting workers use extra berths only. Local berths cannot
                // be exhausted by visiting crews.
                if(dest!=city && guests[k]>=places[k]-(hands[dest].Length+k%3)/3)continue;
                int value=bid[k]+premium[dest]-(dest==city?0:travel)+
                    (prior==k?Math.Min(3,skill):0)+(k%3==taste%3?2:0);
                if(value>score){score=value;best=k;}
            }
            if(best<0)throw new InvalidOperationException("Carrier without a berth.");
            int hire=best/3;
            if(hire!=city){away[city]++;visitors[hire]++;guests[best]++;lodging[hire]+=travel;}
            staff[best]++;
            hands[city][slot]=new(best,prior,bid[best]+premium[hire],hire==city?0:travel,
                prior==best?Math.Min(12,skill+1):1);
        }
        for(int city=0;city<3;city++)
        {
            buyers[city].Staff=hands[city].Length-away[city]+visitors[city];
            buyers[city].Visitors=visitors[city];
        }
    }

    internal FreightYear Settle(CityYear[] cities)
    {
        var firms=new Company[9];var offices=new FreightOffice[3];
        for(int city=0;city<3;city++)
        {
            var row=cities[city];
            months[city]=row.Stock/Math.Max(1,row.People);
            int gross=0,profit=0,duty=0,assigned=0,covered=0;
            int workers=hands[city].Length+visitors[city]-away[city];
            for(int j=0;j<3;j++)
            {
                int k=city*3+j;
                covered+=staff[k];
                int loaded=(int)((long)row.Sent*covered/Math.Max(1,workers))-assigned;
                assigned+=loaded;
                int sales=22*staff[k]+loaded/24;
                int payroll=bid[k]*staff[k],cost=2*staff[k],tax=loaded/96;
                int remaining=cash[k]+sales-payroll-cost-tax;
                int dividends=Math.Max(0,remaining-14*staff[k]-90);
                firms[k]=new(k,cash[k],places[k],bid[k],staff[k],loaded,sales,payroll,cost,tax,dividends,remaining-dividends);
                duty+=tax;gross+=sales;profit+=dividends;
            }
            int bonus=premium[city]*workers;
            int rebate=Math.Max(0,fund[city]+duty-bonus-12*hands[city].Length);
            offices[city]=new(hands[city],visitors[city],away[city],fund[city],duty,bonus,rebate,fund[city]+duty-bonus-rebate)
                {Bill=gross-rebate,Suppliers=2*workers+lodging[city],Dividends=profit};
            if(assigned!=row.Sent)throw new InvalidOperationException("Unassigned cargo.");
        }
        return previous=new(firms,offices);
    }
}
