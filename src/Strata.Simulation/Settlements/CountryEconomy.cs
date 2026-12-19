namespace Strata.Simulation;

// Residents eat 12 monthly grain rations per year. Each shipment has exactly
// one source and one buyer. Uncollected offers stay with their producers.
internal sealed record Consignment(int Offer,int Villages,int Km,bool Water)
{
    internal int Loaded;
}
internal sealed class CountryAllocation(int provinces,int rural)
{
    internal int Provinces=>provinces;
    internal int Rural=>rural;
    internal int Taxes,Migrants,Staff,Visitors,Wood,FrameCapacity,FarmPower,MarketPower;
    internal readonly List<Consignment> Shipments=[];
}
public readonly record struct ProvinceAccount(int People,int Harvest,int Reserved,int Port,int Court,int Market)
{
    public int ToPort {get;init;}
    public int ToCourt {get;init;}
    public int ToMarket {get;init;}
    public int NetMigration=>ToPort+ToCourt+ToMarket;
    public int Shipped=>Port+Court+Market;
    public int Remaining=>Harvest-Reserved-Shipped;
}
public sealed record CountryYear(int Year,CityYear Port,CityYear Capital,CityYear Market,
    ProvinceAccount[] Provinces,int RuralIncrease,int NextRural)
{
    public required RegionalYear Economy {get;init;}
    public required FreightYear Freight {get;init;}
    public int Rural=>Provinces.Sum(p=>p.People);
    public int Urban=>Port.People+Capital.People+Market.People;
    public int Migrants=>Port.NetMigration+Capital.NetMigration+Market.NetMigration;
    public CityYear At(CityRole role)=>role switch {
        CityRole.Capital=>Capital,CityRole.MerchantPort=>Port,CityRole.MarketTown=>Market,
        _=>throw new ArgumentOutOfRangeException(nameof(role))};
    public bool Balanced=>Economy.Balanced && Freight.Balanced && Provinces.All(p=>p.Remaining>=0 && p.Reserved>=0) &&
        Provinces.Sum(p=>p.Port)==Port.ProvincialLoad &&
        Provinces.Sum(p=>p.Court)==Capital.ProvincialLoad &&
        Provinces.Sum(p=>p.Market)==Market.ProvincialLoad &&
        Provinces.Sum(p=>p.ToPort)==Port.NetMigration && Provinces.Sum(p=>p.ToCourt)==Capital.NetMigration &&
        Provinces.Sum(p=>p.ToMarket)==Market.NetMigration &&
        NextRural==Rural+RuralIncrease-Migrants && Port.Balanced && Capital.Balanced && Market.Balanced;
}

public sealed class CountryEconomy
{
    public const int CityLimit=100_000;
    public const int Duration=360;
    private sealed record District(int Villages,int Yield,int CartKm,int BargeKm,bool Water);
    private readonly District[] farms;
    private readonly int[] rural;
    private readonly int[] landLimit;
    private readonly CitySupply[] towns=new CitySupply[3];
    private readonly Random weather;
    private readonly Realm realm;
    private readonly bool siege;
    private readonly FreightMarket freight;
    private readonly RuralHoldings[] holdings;
    private readonly LocalIndustry[] employers=new LocalIndustry[3];
    private readonly SettlementRoll roll;
    private int year;

    public CountryEconomy(int seed,Realm territory,bool blockade,int completion)
    {
        if(territory.Provinces is <1 or >12)throw new ArgumentOutOfRangeException(nameof(territory));
        realm=territory with {Shared=true}; siege=blockade;
        freight=new(seed,realm.Freight);
        var land=new Random(seed ^ 0x125A6);
        weather=new Random(seed ^ 0x1DA63);
        rural=new int[realm.Provinces];landLimit=new int[rural.Length];
        farms=new District[rural.Length*3];
        holdings=new RuralHoldings[farms.Length];
        roll=new(seed);
        for(int p=0;p<rural.Length;p++)
        {
            rural[p]=land.Next(36_000,46_001);
            landLimit[p]=rural[p]*7/4;
            for(int j=0;j<3;j++)
                farms[p*3+j]=new(land.Next(65,91),land.Next(18,22),land.Next(12,39),
                    land.Next(38,71)+p*6,j!=0);
        }
        for(int j=0;j<holdings.Length;j++)holdings[j]=new(seed,j,rural[j/3]/96);
        for(int i=0;i<3;i++)employers[i]=new(seed,i);
        for(int i=0;i<3;i++)
            towns[i]=new CitySupply(seed+101*i,blockade?MarketCase.TradeSiege:MarketCase.TradeHub,
                completion,realm with {Role=(CityRole)i,Shared=true});
    }
    // The recorded farm valley is linked to the port, regardless of camera focus.
    public bool SpringRoute(float rain)=>towns[0].SpringRoute(rain);
    public int SpringKnowledge(float rain)=>towns[0].SpringKnowledge(rain);

    public CountryYear Advance(int valleySurplus,float rainfall,int order=0,int fromValley=0,int provisions=0)
    {
        if(valleySurplus<0 || !float.IsFinite(rainfall) || rainfall<0 || order<0 || order>0 && valleySurplus>0)throw new ArgumentOutOfRangeException();
        year++;
        int count=realm.SizeAt(year);
        int people=rural.Take(count).Sum();
        bool closed=siege && year is >=320 and <=327;
        var buyers=towns.Select(_=>new CountryAllocation(count,people)).ToArray();
        freight.HireCrews(towns,buyers,closed);
        var reaches=towns.Select(t=>Math.Min(count,t.NextExchanges(closed,count)*3)).ToArray();
        var rule=year<210?ToolPriority.Mixed:realm.Supply;
        var custom=(realm.Customs??new CustomHistory(CityCustom.Hereditary,40,CityCustom.Open)).In(year);
        int share=rule switch {ToolPriority.FarmTools=>85,ToolPriority.HouseFrames=>12,_=>40};
        var quota=new int[3];
        for(int k=0;k<3;k++)
        {
            employers[k].Recruit(towns[k],buyers[k],roll.Start(k,towns[k].Residents),custom,closed);
            quota[k]=employers[k].ToolStock*share/100;
        }
        var crops=new int[count];var reserved=new int[count];
        var routes=new Consignment?[count*3,3];
        // A village-to-depot cart leg precedes every river shipment. The long
        // haul by barge uses less carrier time per kilometre than a cart.
        double[] weatherByDistrict=new double[farms.Length];
        for(int i=0;i<farms.Length;i++)weatherByDistrict[i]=.92+.08*rainfall+weather.Next(-13,14)/100.0;
        for(int step=0;step<count*3;step++)
        {
            int j=(step+year*5)%(count*3);
            int p=j/3;
            double factor=weatherByDistrict[j];
            var farm=farms[j];
            int workers=rural[p]/3+(j%3<rural[p]%3?1:0);
            int crop=holdings[j].Grow(workers,farm.Yield*factor,reaches,employers,quota);
            int kept=Math.Min(crop,workers*15);
            crops[p]+=crop;reserved[p]+=kept;
            if(crop<=kept || farm.Water && closed)continue;
            var bids=new double[3];var costs=new int[3];
            for(int k=0;k<3;k++)
            {
                if(p>=reaches[k])continue;
                int distance=farm.CartKm+(farm.Water?farm.BargeKm/3:0);
                costs[k]=distance+(k==0 && !farm.Water?16:k==2?p*4:0);
                // Tax collection, wholesale port trade and short-distance fairs
                // give different access to the same harvest.
                double pull=k switch {0=>farm.Water?1.6:.65,1=>1.45,_=>farm.Water?.48:1.1};
                bids[k]=pull*buyers[k].MarketPower/100*Math.Pow(towns[k].Requested,.65)/(40+costs[k]);
                if(k==1)buyers[k].Taxes+=workers/48;
            }
            double total=bids.Sum();
            if(total==0)continue;
            for(int k=0;k<3;k++)
            {
                int offer=(int)Math.Floor((crop-kept)*bids[k]/total);
                if(offer==0)continue;
                var cargo=new Consignment(offer,Math.Min(farm.Villages,1+offer/650),costs[k],farm.Water);
                routes[j,k]=cargo;
                buyers[k].Shipments.Add(cargo);
            }
        }
        for(int k=0;k<3;k++)
            employers[k].Build(buyers[k],employers[k].ToolStock);
        roll.Apply(buyers,employers,rural,holdings,reaches,closed);
        var rows=new CityYear[3];
        for(int i=0;i<3;i++)
        {
            rows[i]=towns[i].Advance(i==0?valleySurplus:0,rainfall,buyers[i],i==0?order:0,i==0?fromValley:0,i==0?provisions:0);
        }
        int growth=0;
        var ledger=new ProvinceAccount[count];
        var moves=new int[count,3];
        var ruralBooks=new FarmDistrict[count*3];
        var purchases=new int[3];
        for(int j=0;j<ruralBooks.Length;j++)
        {
            int sales=0,shipped=0;
            for(int k=0;k<3;k++)
            {
                int load=routes[j,k]?.Loaded??0;
                purchases[k]+=load/6;sales+=load/6;shipped+=load;
            }
            ruralBooks[j]=holdings[j].Settle(shipped,sales);
        }
        var books=new IndustryYear[3];
        for(int k=0;k<3;k++)books[k]=employers[k].Close(rows[k],purchases[k]);
        var region=new RegionalYear(books,ruralBooks,roll.Settle(books,rows,moves),rule);
        for(int p=0;p<count;p++)
        {
            int Load(int k)=>(routes[p*3,k]?.Loaded??0)+(routes[p*3+1,k]?.Loaded??0)+(routes[p*3+2,k]?.Loaded??0);
            int opening=rural[p];
            ledger[p]=new(opening,crops[p],reserved[p],Load(0),Load(1),Load(2))
                {ToPort=moves[p,0],ToCourt=moves[p,1],ToMarket=moves[p,2]};
            int added=Math.Max(0,Math.Min(landLimit[p]-opening,opening/500));
            growth+=added;
            rural[p]+=added-ledger[p].NetMigration;
        }
        var result=new CountryYear(year,rows[0],rows[1],rows[2],ledger,growth,rural.Take(count).Sum()){Freight=freight.Settle(rows),Economy=region};
        if(!result.Balanced)throw new InvalidOperationException("Unbalanced country accounts.");
        return result;
    }
}
