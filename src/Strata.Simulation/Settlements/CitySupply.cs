namespace Strata.Simulation;

// Annual accounts, four seasonal deliveries. One ration feeds one resident for a month.
// These are scenario parameters, not estimates of medieval population or trade volumes.
public enum MarketCase { Connected, Blockade, IsolatedValley, NoGranaries, TradeHub, TradeSiege, Country, CountrySiege }

public enum CityRole { MerchantPort, Capital, MarketTown }
public readonly record struct Realm(int Provinces,CityRole Role,bool ShiftingBorders=false,bool Shared=false,WorksPolicy Policy=WorksPolicy.Regular,FreightLaw Freight=FreightLaw.Open,
    ToolPriority Supply=ToolPriority.Mixed,CustomHistory? Customs=null)
{
    public int SizeAt(int year)=>!ShiftingBorders?Provinces:Shared?
        Math.Min(Provinces,year<120?2:year<210?6:year<310?12:2):
        Math.Min(Provinces,year<50?2:year<80?6:year<125?12:2);
    public string Office=>Role switch { CityRole.Capital=>"Capital",CityRole.MerchantPort=>"Merchant port",_=>"Regional market" };
    public string Income=>Role switch { CityRole.Capital=>"Provincial taxes",CityRole.MerchantPort=>"Cargo duties",_=>"Fair dues" };
    public static Realm ImperialPort=>new(12,CityRole.MerchantPort);
}

public readonly record struct CityYear(
    int People, int NextPeople, int Opening, int Capacity, int Spoiled, int Overflow,
    int Road, int River, int Sent, int TransitLoss, int Eaten, int Stock, int Villages,
    int LocalSent, int LocalArrived, int LocalSurplus, bool Link, bool Blocked,
    int Carriers, int Millers, int Builders, int Clerks, int Revenue, int Upkeep,
    int ScholarPay, int Scholars, int SecureYears, int Research, int Received, string Reason,
    int Fields, int LocalHarvest, int FarmlandLost, int Cleared)
{
    public CivicYear Civic {get;init;}
    public int NetMigration=>NextPeople-People+Civic.Deaths-Civic.Births;
    public int Exchanges {get;init;}
    public int ProvincePopulation {get;init;}
    public int Served {get;init;}
    public int OfficeIncome {get;init;}
    public int ServiceJobs {get;init;}
    public int DistantFood {get;init;}
    public int ProvincialLoad {get;init;}
    public int MigrantsTurnedAway {get;init;}
    public int ToValley {get;init;}
    public int Imports => Road + River;
    public int Shortage => People * 12 - Eaten;
    public int Trades => Carriers + Millers + Builders + Clerks;
    public bool Balanced => Civic.Balanced && Opening + Imports == Eaten + Spoiled + Overflow + Stock + ToValley &&
        ToValley>=0 && (ToValley==0 || Link && LocalSent==0 && Shortage==0 && Stock>=People*3) &&
        Sent == Imports + TransitLoss && Stock >= 0 && Stock <= Capacity &&
        ServiceJobs>=0 && ServiceJobs<=OfficeIncome && DistantFood >= 0 && DistantFood <= Imports-LocalHarvest-LocalArrived && LocalSent <= LocalSurplus && LocalArrived <= LocalSent && Shortage >= 0;
}

public sealed class CitySupply
{
    public const int LargeCity = 5000;
    public const int Stipend = 50;
    public const int StableYears = 3;
    private readonly record struct District(int Villages, int Residents, int Yield, int Km, bool River);
    private readonly District[] districts;
    private readonly MarketCase scenario;
    private readonly District[] hinterland;
    private readonly Random distantWeather;
    private int exchanges;
    private readonly CivicWorks works;
    private int beltChange;
    private readonly Realm realm;
    private readonly Random weather;
    private int people, stock, capacity, stable, research, received;
    private int haul, milling, building, records;
    private int year,peak,fields=16,converted,cleared;
    private readonly int completion;

    public CitySupply(int seed, MarketCase scenario, int completion, Realm? country=null)
    {
        if (completion <= 0 || !Enum.IsDefined(scenario)) throw new ArgumentOutOfRangeException();
        realm=country??Realm.ImperialPort;
        if(realm.Provinces is <1 or >12 || !Enum.IsDefined(realm.Role))throw new ArgumentOutOfRangeException(nameof(country));
        this.scenario = scenario;
        works=new CivicWorks(seed,realm.Role,realm.Policy);
        this.completion = completion;
        var land = new Random(seed ^ 0x27513);
        weather = new Random(seed ^ 0x5A4413);
        people = land.Next(240, 401);
        haul = (people+31) / 32;
        milling = (people+94) / 95;
        building = (people+139) / 140;
        records = (people+239) / 240;
        capacity = scenario == MarketCase.NoGranaries ? 0 : people * 5;
        stock = capacity / 2;
        districts = new District[8];
        for (int i = 0; i < districts.Length; i++)
        {
            bool byWater = i >= 4;
            int villages = land.Next(11, 22);
            districts[i] = new(villages, villages * land.Next(130, 211), land.Next(18, 23),
                byWater ? land.Next(32, 91) : land.Next(8, 33), byWater);
        }
        // Independent weather keeps the original eight suppliers identical across runs.
        distantWeather=new Random(seed ^ 0x26931);
        hinterland=new District[scenario is MarketCase.TradeHub or MarketCase.TradeSiege?realm.Provinces*3:0];
        for(int i=0;i<hinterland.Length;i++)
        {
            bool water=i%3!=0;
            int villages=land.Next(13,20);
            hinterland[i]=new(villages,villages*land.Next(150,210),land.Next(19,23),
                water?land.Next(86,151):land.Next(34,57),water);
        }
    }

    private bool Blocked(int date) => scenario == MarketCase.Blockade && date is >= 45 and <= 52 ||
        scenario == MarketCase.TradeSiege && (realm.Shared?date is >= 320 and <=327:date is >= 100 and <= 107);
    private bool Connected(int date, float rain) =>
        scenario != MarketCase.IsolatedValley && !Blocked(date) && rain is > .57f and < 1.42f;

    public bool SpringRoute(float rain) => Connected(year + 1, rain);
    public int SpringKnowledge(float rain) => SpringRoute(rain) ? research : received;

    public CityYear Advance(int surplus,float rainfall,int order=0,int fromValley=0,int provisions=0)=>
        Advance(surplus,rainfall,null,order,fromValley,provisions);

    internal int Fields=>fields;
    internal int Crews=>haul;
    internal bool Trading=>exchanges>0;
    internal int Residents=>people;
    internal int Requested=>Math.Max(0,people*12+capacity-stock);
    internal int NextExchanges(bool closed,int provinces)
    {
        int desks=16+exchanges*23;
        bool canOpen=!closed && stable>=3 && exchanges*3<provinces && records>=desks &&
            haul>=desks*6 && building>=desks && stock>=people*2 &&
            (realm.Role!=CityRole.MerchantPort || haul>=125);
        return exchanges+(canOpen?1:0);
    }
    internal CityYear Advance(int surplus,float rainfall,CountryAllocation? allocation,int order=0,int fromValley=0,int provisions=0)
    {
        if(order<0 || order>0 && surplus>0)throw new ArgumentOutOfRangeException(nameof(order));
        if (surplus < 0 || !float.IsFinite(rainfall) || rainfall < 0) throw new ArgumentOutOfRangeException();
        received = SpringKnowledge(rainfall);
        year++;
        int population = people, opening = stock, space = capacity;
        peak=Math.Max(peak,population);
        // Land is measured in farming blocks. A block absorbed by streets stays urban.
        int lost=Math.Min(fields,Math.Max(0,(peak-400)/96-converted));
        converted+=lost;
        fields-=lost;
        int newlyCleared=Math.Clamp(Math.Min(160,14+peak/68)-fields,0,1+building/5);
        cleared+=newlyCleared;
        fields+=newlyCleared;
        int harvest=(int)(fields*160*Math.Clamp(.65f+.35f*rainfall,.6f,1.14f));
        if(allocation!=null)harvest=harvest*allocation.FarmPower/100;
        int carriers = haul, millers = milling, builders = building, clerks = records;
        bool blocked = Blocked(year);
        bool link = Connected(year, rainfall);
        int road = 0, river = 0, sent = 0, loss = 0, villages = 0;
        int localSent = 0, localArrived = 0;
        // Contracts open in stages. Each needs a staffed exchange, grain reserves
        // and three consecutive years of dependable supplies before it can open.
        bool port=realm.Role==CityRole.MerchantPort,capital=realm.Role==CityRole.Capital;
        // A city has to train the people to organise the next group of routes.
        // The realm sets the number of reachable districts, never a population target.
        int provinces=allocation?.Provinces??(hinterland.Length==0?0:realm.SizeAt(year));
        exchanges=NextExchanges(blocked,provinces);
        int served=Math.Min(exchanges*3,provinces);
        int active=(served+2)/3;
        int working=allocation?.Staff??carriers;
        int cartLimit=working*(210+active*(capital?36:port?0:18));
        int boatLimit=working*(440+active*(port?112:capital?55:24));
        int orders = Math.Max(0, population * 12 + space - stock);
        void Dispatch(int offer, int count, int km, bool water, bool local)
        {
            if (water && blocked) return;
            int remaining = water ? boatLimit : cartLimit;
            int available = Math.Min(offer, remaining * 100 / (100 + km));
            int load = Math.Min(orders, available);
            if (load == 0) return;
            int cost = load + load * km / 100;
            int lost = load * (water ? 2 : 3 + km / 6) / 100;
            int arrived = load - lost;
            if (water) { boatLimit -= cost; river += arrived; }
            else { cartLimit -= cost; road += arrived; }
            if (local) { localSent = load; localArrived = arrived; }
            villages += Math.Min(count, load);
            orders -= arrived; sent += load; loss += lost;
        }
        if (link) Dispatch(surplus, 1, 16, false, true);
        // The belt outside the settlement is distinct from the selected outlying valley.
        int before=road;
        Dispatch(harvest,0,2+cleared/25,false,false);
        int nearby=road-before;
        beltChange+=fromValley;
        for(int index=0;index<districts.Length;index++)
        {
            var d=districts[index];
            int residents=d.Residents+(index==0?beltChange:0);
            // Draw even on closed routes to keep weather identical across policy comparisons.
            float factor = .78f + .22f * rainfall + weather.Next(-16, 17) / 100f;
            int crop = (int)(residents * d.Yield * factor);
            // Keep 12 for food, two for sowing and one for contingencies per rural resident.
            int offer = Math.Max(0, crop - 15 * residents - (index==0?provisions:0));
            Dispatch(offer, d.Villages, d.Km, d.River, false);
        }

        int localNetwork=road+river,localLoad=sent;
        int taxes=0,rural=0;
        if(allocation!=null)
        {
            rural=allocation.Rural;
            taxes=allocation.Taxes;
            foreach(var shipment in allocation.Shipments)
            {
                int prior=sent;
                Dispatch(shipment.Offer,shipment.Villages,shipment.Km,shipment.Water,false);
                shipment.Loaded=sent-prior;
            }
        }
        else for(int i=0;i<hinterland.Length;i++)
        {
            var source=hinterland[i];
            if(i<provinces*3)rural+=source.Residents;
            float factor=.92f+.08f*rainfall+distantWeather.Next(-12,13)/100f;
            if(i>=served*3 || source.River && blocked)continue;
            int surplusGrain=Math.Max(0,(int)(source.Residents*source.Yield*factor)-15*source.Residents);
            // A provincial fair competes with nearer towns. A court can requisition
            // grain by road, while a harbour buys more of the waterborne surplus.
            int share=capital?90:port?(source.River?96:62):Math.Max(12,86-source.Km/2);
            int offer=surplusGrain*share/100;
            Dispatch(offer,source.Villages,source.Km,source.River,false);
            if(surplusGrain>0)taxes+=source.Residents/36;
        }
        int distant=road+river-localNetwork;
        // Port dues follow cargo actually handled. A court instead collects
        // provincial taxes; blocked routes cannot remit taxes or send grain.
        int income=capital?taxes:port?river/175:distant/380;
        if(served==0)income=0;
        int jobs=Math.Min(income*3/4,Math.Min(population/12,clerks*15));
        int eaten = 0, spoiled = 0, overflow = 0, delivered = 0;
        // Cumulative shares prevent rounding losses when splitting loads between seasons.
        foreach (int percent in new[] { 36, 63, 80, 100 })
        {
            int toDate = (road + river) * percent / 100;
            int decay = stock / 100;
            stock += toDate - delivered - decay;
            spoiled += decay; delivered = toDate;
            int meals = Math.Min(stock, Math.Min(population * 3, millers * 300));
            stock -= meals; eaten += meals;
            overflow += Math.Max(0, stock - space);
            stock = Math.Min(space, stock);
        }

        // Market dues pay essential services first. The workforce is part of the population.
        int revenue = Math.Min((road + river) / 100, clerks * 36)+income;
        int upkeep = carriers + millers + builders + clerks + space / 250+jobs;
        int funded = Math.Min(population / 1900, Math.Max(0, revenue - upkeep) / Stipend);
        int missing = 12 * population - eaten;
        // The valley can contract for excess deliveries first, then stored grain.
        // The city feeds its own people and protects a quarter-year reserve.
        int outbound=0;
        if(order>0 && link && missing==0 && stock>=population*3)
        {
            outbound=Math.Min(Math.Min(order,carriers*24),overflow+stock-population*3);
            int diverted=Math.Min(outbound,overflow);
            overflow-=diverted;
            stock-=outbound-diverted;
        }
        bool supported = missing == 0 && stock >= population * 2 && villages >= 20;
        stable = supported ? stable + 1 : 0;
        string reason = population < LargeCity ? "Below 5,000 residents" :
            missing > 0 ? "Seasonal food shortage" :
            stock < population * 2 ? "Below two months of grain" :
            villages < 20 ? "Too few supplying villages" :
            stable < StableYears ? "Rebuilding food security" :
            carriers < 120 || millers < 45 || builders < 30 || clerks < 18 ? "Missing specialist crews" :
            funded == 0 ? "No stipend available" : "";
        int scholars = reason.Length == 0 ? funded : 0;
        research = Math.Min(completion, research + scholars * 2);

        var civic=allocation==null?default:works.Settle(population,rainfall,missing,blocked,
            Math.Max(0,revenue-upkeep-scholars*Stipend),builders,carriers);
        upkeep+=civic.Income;
        int turnedAway=0;
        // Net migration changes next year's demand. Empty stores cannot attract newcomers.
        if (missing > 0) people -= Math.Min(population / 9, (missing + 11) / 12);
        else if(civic.Displaced>0)people-=civic.Displaced;
        else if (stock >= population * 3 && (population<1800 || villages >= 20))
        {
            // Households moving to a new market can bring their own skilled labour.
            int offers=population<2400?population/6:population<5000?population/13:population/24;
            // A new village can double more quickly than an established city.
            // These are upper bounds on net arrivals, before supply checks.
            if(allocation!=null)
                offers=population<5000?population/38:population/(capital?60:port?64:81);
            if(served>0)
            {
                // Paid posts support incoming households. Food, milling and
                // building crews can still bind even with many jobs on offer.
                offers=Math.Min(offers,Math.Max(0,population/80+jobs*2));
            }
            int incomingCrews=population<5000 && revenue>=upkeep ? (offers+99)/100:0;
            people+=Math.Max(0,Math.Min(offers,Math.Min(builders*(population<2400?25:12),
                (millers+incomingCrews)*100-population)));
            if(allocation!=null)
            {
                // Seasonal hands need lodgings too. Their rooms remain outside
                // the permanent census, but compete for this year's vacancies.
                int vacancies=Math.Max(0,Math.Min(people-population,Math.Min(allocation.FrameCapacity,civic.Admissions))-allocation.Visitors);
                int permitted=population+Math.Min(vacancies,allocation.Migrants);
                turnedAway=Math.Max(0,people-permitted);
                people-=turnedAway;
            }
        }
        if(allocation!=null)
        {
            people+=civic.Births-civic.Deaths;
            turnedAway+=Math.Max(0,people-CountryEconomy.CityLimit);
            people=Math.Min(people,CountryEconomy.CityLimit);
        }
        if (space > 0 && revenue > upkeep + scholars * Stipend && stock >= population * 2)
            capacity += Math.Min(Math.Max(0, people * 6 - space), builders * (population<2400?135:population<5000?72:32));
        // A skilled crew can train only a few entrants. Shortages interrupt apprenticeships.
        int Train(int current, int target) => Math.Min(target,
            current + (missing == 0 && revenue >= upkeep ? 1 + current / 18 + Math.Max(0,people-population)*current/population : 0));
        haul = Train(carriers, (people + 31) / 32);
        milling = Train(millers, (people + 94) / 95);
        building = Train(builders, (people + 139) / 140);
        records = Train(clerks, (people + 239) / 240);
        var result = new CityYear(population, people, opening, space, spoiled, overflow, road, river, sent, loss,
            eaten, stock, villages, localSent, localArrived, surplus, link, blocked, carriers, millers,
            builders, clerks, revenue, upkeep, scholars * Stipend, scholars, stable, research, received, reason,
            fields,nearby,converted,cleared){Civic=civic,Exchanges=exchanges,DistantFood=distant,Served=served,ProvincePopulation=rural,
            OfficeIncome=income,ServiceJobs=jobs,ProvincialLoad=sent-localLoad,MigrantsTurnedAway=turnedAway,ToValley=outbound};
        if (!result.Balanced) throw new InvalidOperationException("Unbalanced city supply.");
        return result;
    }
}
