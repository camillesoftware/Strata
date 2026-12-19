namespace Strata.Simulation;

public enum Industry { Farms, Works, Builders, Dealers }
public enum ToolPriority { Mixed, FarmTools, HouseFrames }

// The census number of a tenancy is independent of its current street address.
// Adjacent tenancies together have eight places, allowing exact prefix counts.
public static class Census
{
    public static int Size(int index)
    {
        int first=2+(index/2*17+index/14)%5;
        return (index&1)==0?first:8-first;
    }
    public static int Count(int people)
    {
        int pairs=people/8,tail=people%8;
        return pairs*2+(tail==0?0:tail>Size(pairs*2)?2:1);
    }
    public static int Start(int slot)=>8*(slot/2)+((slot&1)==1?Size(slot-1):0);
    public static int RoundUp(int places)=>Start(Count(places));
}

// A job belongs to one household member. Zero firm means independent work.
// Province and rural holding numbers are one-based, zero for founding residents.
public readonly record struct Occupation(int Id,ushort Carrier,byte Firm,byte Previous,byte Practice,byte Province,ushort Holding)
{
    public bool Switched=>Previous!=0 && Previous!=Firm;
    public int Sector=>Firm==0?-1:(Firm-1)/2;
}
public sealed record Enterprise(int Number,int Opening,int Offers,int Wage,int Staff,int Produced,
    int Sold,int OpeningStock,int Stock,int Spoiled,int Receipts,int Wages,int Materials,int Dividend,int Closing)
{
    public Industry Branch=>(Industry)((Number-1)/2);
    public bool Balanced=>Staff<=Offers && Wages==Wage*Staff && Opening+Receipts==Closing+Wages+Dividend+Materials &&
        Closing>=0 && OpeningStock+Produced==Sold+Spoiled+Stock && Stock>=0 && Sold>=0;
}
public sealed record IndustryYear(Occupation[] Homes,Enterprise[] Firms,int Forest,int Regrown,int Cut,
    int Tools,int FarmTools,int FrameTools,int Frames,int Bill,int Exports,int GrainCost,int WoodIncome)
{
    public int Payroll=>Firms.Sum(f=>f.Wages);
    public int Dividend=>Firms.Sum(f=>f.Dividend);
    public bool Balanced=>Firms.All(f=>f.Balanced) && Forest>=0 && Bill>=0 &&
        Tools==FarmTools+FrameTools && Bill+Exports+Firms.Sum(f=>f.Opening)==
        GrainCost+WoodIncome+Payroll+Dividend+Firms.Sum(f=>f.Closing);
}

// Two competing enterprises per activity in each town. Money and unconsumed
// goods carry forward. Incoming orders are settled after actual grain dispatch.
internal sealed class LocalIndustry(int seed,int city)
{
    private sealed class Shop
    {
        internal int Cash=120,Stock,Offer,Wage,Hands,Output,Units,Cost,Sales,Old,Loss;
        internal int Room=>Offer-Hands;
    }
    private readonly Shop[] shops=Enumerable.Range(0,8).Select(_=>new Shop()).ToArray();
    private readonly int[] rotation=new int[30];
    private IndustryYear? last;
    private Occupation[] homes=[];
    private int forest=46000,cut,regrown,year,frames,farmTools,frameTools,grainCost;
    private int residents;
    internal int ToolStock=>shops[2].Stock+shops[3].Stock;
    internal int Appeal=>shops.Sum(s=>s.Wage)/8;
    internal int Openings=>shops.Sum(s=>s.Room);
    internal Occupation[] Homes=>homes;
    private static uint Mix(int id,int stream)
    {
        uint v=unchecked((uint)id*0x9e3779b9u+(uint)stream*0xc2b2ae35u);
        v=(v^(v>>16))*0x7feb352du;
        return v^(v>>15);
    }
    internal void Recruit(CitySupply town,CountryAllocation buyer,Occupation[] roster,CityCustom custom,bool closed)
    {
        year++;
        homes=roster;
        residents=town.Residents;
        var n=homes.Length;
        int needed=town.Crews;
        int[] targets=[Math.Min(residents/15+2,Math.Max(12,town.Fields*2)),residents/54+3,
            residents/66+3,residents/49+3];
        for(int k=0;k<8;k++)
        {
            var firm=shops[k];
            var prior=last?.Firms[k];
            int want=(targets[k/2]+(k&1))/2;
            int reserve=firm.Cash/(want+want/8);
            int priorPay=prior?.Wage??(24+k%3);
            int margin=prior==null?0:prior.Receipts-prior.Wages-prior.Materials;
            int raise=margin>2*want?1:margin<0?-2:0;
            // Anticipated sales cover the guaranteed piece rate. Higher bids
            // and speculative expansion require retained working capital.
            firm.Wage=Math.Clamp(Math.Min(22+reserve,priorPay+raise),20,30+(k%3)*2);
            firm.Offer=Math.Max(1,want+Math.Min(want/8,firm.Cash/90)
                -(prior!=null && prior.Stock>prior.Produced/2?want/7:0));
            if(closed && k>=6)firm.Offer=Math.Max(1,firm.Offer*3/4);
            firm.Hands=firm.Output=firm.Units=firm.Loss=firm.Cost=firm.Sales=0;
            firm.Old=firm.Stock;
        }
        // Renew carrier posts first. Vacancies cannot also pay a second wage.
        var occupied=new bool[needed+1];
        for(int i=0;i<n;i++)
        {
            homes[i]=homes[i] with {Previous=homes[i].Firm};
            int index=homes[i].Carrier;
            if(index>0 && index<=needed)occupied[index]=true;
            else if(index>0)homes[i]=homes[i] with {Carrier=0};
        }
        int first=(int)(Mix(seed+year,city+5)%n);
        for(int step=0,slot=1;step<n && slot<=needed;step++)
        {
            while(slot<=needed && occupied[slot])slot++;
            if(slot>needed)break;
            ref var h=ref homes[(step+first)%n];
            if(h.Carrier==0)h=h with {Carrier=(ushort)slot++};
        }
        // Established employees apply first, then unattached households.
        // Training restrictions affect skilled production and wholesale work.
        int remaining=shops.Sum(s=>s.Offer);
        for(int pass=0;pass<2;pass++)
        for(int step=0;step<n;step++)
        {
            int i=(step+first)%n;
            ref var h=ref homes[i];
            if((h.Previous==0?1:0)!=pass)continue;
            int prior=h.Firm;
            if(h.Carrier!=0 || remaining==0)
            {
                h=h with {Previous=h.Firm,Firm=0,Practice=0};
                continue;
            }
            uint traits=Mix(h.Id,seed+city);
            int preference=(int)(traits%4);
            int outside=20+(int)(traits/7%7);
            int best=-1,value=outside;
            for(int k=0;k<8;k++)
            {
                var s=shops[k];
                if(s.Room==0)continue;
                bool familiar=prior==k+1;
                if(!familiar && k/2 is 1 or 3 && custom!=CityCustom.Open &&
                    preference!=k/2 && (custom==CityCustom.Hereditary || traits%5!=0))continue;
                int score=s.Wage+(k/2==preference?4:0)+(familiar?Math.Min(4,1+h.Practice):0)
                    -(int)((traits>>(k*2))&3);
                if(score>value){value=score;best=k;}
            }
            if(best>=0){shops[best].Hands++;remaining--;}
            int practice=best<0?0:prior==best+1?Math.Min(24,h.Practice+1):1;
            h=h with {Previous=(byte)prior,Firm=(byte)(best+1),Practice=(byte)practice};
        }
        farmTools=frameTools=grainCost=0;
        int pivot=(year-1)%rotation.Length;
        regrown=rotation[pivot];
        forest+=regrown;
        cut=Math.Min(forest,Math.Min(1540,shops[2].Hands+shops[3].Hands+shops[4].Hands+shops[5].Hands));
        rotation[pivot]=cut;forest-=cut;
        int timber=cut;
        // The private woodland supplies both workshops and carpenters. Only
        // actual cuts enter the thirty-year rotation.
        int available=shops[2].Hands+shops[3].Hands;
        int millWood=Math.Min(available,(cut+1)*54/100);
        timber-=millWood;
        for(int k=2;k<=3;k++)
        {
            var s=shops[k];
            int wood=k==3?millWood:millWood*s.Hands/Math.Max(1,available);
            millWood-=wood;
            s.Cost=wood*2;
            // Two repaired implements per hand, plus one newly timbered
            // implement per load. Wares and both kinds of tools share labour.
            s.Output=s.Hands*2+wood;
            s.Stock+=s.Output;
        }
        buyer.Wood=timber;
        buyer.MarketPower=Math.Clamp((shops[6].Hands+shops[7].Hands)*100/targets[3],65,115);
        buyer.FarmPower=Math.Clamp((shops[0].Hands+shops[1].Hands)*100/targets[0],70,110);
    }

    // At four coins per tool, sales and capacity are cleared once at source.
    internal int SellTools(int requested,bool toFarms)
    {
        int sold=0;
        for(int i=0;i<2;i++)
        {
            var s=shops[2+(i+year)%2];
            int take=Math.Min(requested-sold,s.Stock);
            s.Stock-=take;s.Units+=take;s.Sales+=4*take;sold+=take;
        }
        if(toFarms)farmTools+=sold;else frameTools+=sold;
        return sold;
    }
    internal void Build(CountryAllocation buyer,int allowance)
    {
        int wood=buyer.Wood;
        frames=0;
        for(int i=0;i<2;i++)
        {
            var s=shops[4+(i+year)%2];
            int used=Math.Min(s.Hands,wood);
            wood-=used;
            int tools=SellTools(Math.Min(allowance,2*s.Hands),false);
            allowance-=tools;
            s.Cost=2*used+4*tools;
            s.Output=2*s.Hands+used+tools;
            s.Stock+=s.Output;
            frames+=s.Stock;
        }
        // Unused timber goes to the local fuel market.
        buyer.FrameCapacity=Math.Max(0,frames-residents/23);
    }

    internal IndustryYear Close(CityYear c,int purchases)
    {
        grainCost=purchases;
        var rows=new Enterprise[8];
        int sales=0,used=0;
        for(int k=0;k<8;k++)
        {
            var s=shops[k];
            if(k<2)
            {
                int total=shops[0].Hands+shops[1].Hands;
                s.Output=k==0?(int)((long)c.LocalHarvest*s.Hands/Math.Max(1,total)):c.LocalHarvest-shops[0].Output;
                s.Sales=s.Hands*22+s.Output/12;
                s.Units=s.Output;
            }
            else if(k<4)
            {
                // Domestic wares are a separate order from frame and farm tools.
                int sale=Math.Min(s.Stock,residents/46+1);
                s.Units+=sale;s.Stock-=sale;
                s.Sales+=sale*5+22*s.Hands+s.Cost;
                s.Loss=s.Stock/5;s.Stock-=s.Loss;
            }
            else if(k<6)
            {
                int demand=residents/23+Math.Max(0,c.NetMigration)+c.Civic.Repaired;
                int order=k==4?(int)((long)demand*s.Stock/Math.Max(1,frames)):demand-used;
                int sale=Math.Min(s.Stock,order);
                s.Units=sale;s.Stock-=sale;used+=sale;
                s.Sales=22*s.Hands+sale*3+s.Cost;
                s.Loss=s.Stock/4;s.Stock-=s.Loss;
            }
            else
            {
                int total=shops[6].Hands+shops[7].Hands;
                s.Output=k==6?(int)((long)c.Sent*s.Hands/Math.Max(1,total)):c.Sent-shops[6].Output;
                s.Units=s.Output;
                s.Cost=k==6?(int)((long)purchases*s.Hands/Math.Max(1,total)):purchases-shops[6].Cost;
                s.Sales=s.Cost+22*s.Hands+s.Output/60;
            }
            int wages=s.Hands*s.Wage;
            int closing=s.Cash+s.Sales-s.Cost-wages;
            int dividend=Math.Max(0,closing-90-16*s.Hands);
            rows[k]=new(k+1,s.Cash,s.Offer,s.Wage,s.Hands,s.Output,s.Units,s.Old,s.Stock,s.Loss,
                s.Sales,wages,s.Cost,dividend,closing-dividend);
            s.Cash=closing-dividend;
            sales+=s.Sales;
        }
        int wood=shops[2].Cost+shops[3].Cost+shops[4].Cost+shops[5].Cost-frameTools*4;
        last=new(homes,rows,forest,regrown,cut,farmTools+frameTools,farmTools,frameTools,used,
            sales-(farmTools+frameTools)*4,farmTools*4,grainCost,wood);
        if(!last.Balanced)throw new InvalidOperationException($"Enterprise balance {city}, Y{year}");
        return last;
    }
}
