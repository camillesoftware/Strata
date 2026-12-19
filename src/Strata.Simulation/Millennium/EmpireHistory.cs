namespace Strata.Simulation.Millennium;

public enum ImperialPolicy { Court, FreeCities, Reform, Invasion }
public enum TradeRouteMode { Road, River, Sea }
public enum Staple { Grain, Wood, Iron, Cloth, Salt }
public sealed record ImperialSite(string Name,int X,int Y,Staple Product,int Fertility,int Slope,int Water,bool Port);
public sealed record Corridor(int From,int To,TradeRouteMode Mode,int Distance,int Loss);
public readonly record struct Traffic(int Capacity,int Load,int Next,bool Closed);
public readonly record struct Hinterland(int People,int Births,int Deaths,int Moved,int Absorbed,int Harvest,int Local,int Loaded,int Tax,int Active)
{
    public int Next=>People+Births-Deaths-Moved-Absorbed;
    public int Fodder {get;init;}
    public int VillageWorks {get;init;}
    public int StoredOnFarms {get;init;}
    public int Left=>Harvest-Local-Loaded-Fodder-VillageWorks-StoredOnFarms;
}
public sealed partial class CityLedger
{
    public int People,Next,Births,Deaths,Migration,Absorbed,Store,Opening,Food,Loss,Loaded,Eaten,Decay;
    public int Taxes,Grant,Maintenance,Works,OpeningCash,Treasury,Jobs,Transit,Warehouses,SupplyCost,Income;
    public int Water,Roads,Seats,Markets,Clerks,Scholars,Research,FieldsLost;
    public int[] Origins {get;}=new int[EmpireHistory.Count];
    public int Shortage=>People*12-Eaten;
    public bool Balanced=>Next==People+Births-Deaths+Migration+Absorbed && Next>=0 &&
        Opening+Food==Store+Eaten+Decay && Loaded==Loss+Food && Store>=0 && Shortage>=0 &&
        OpeningCash+Grant+Income==Maintenance+Works+Treasury && Treasury>=0;
}
public sealed record ImperialYear(int Year,int Seat,Hinterland[] Land,CityLedger[] Cities,Traffic[] Edges)
{
    public int Rural=>Land.Sum(f=>f.People);
    public int Urban=>Cities.Sum(c=>c.People);
    public int People=>Rural+Urban;
    public bool Balanced=>Land.All(f=>f.Left>=0 && f.Next>=0) && Cities.All(c=>c.Balanced && c.Livestock.Balanced && c.Kitchen.Balanced) &&
        !Cities.Where((c,i)=>c.River!=null && !c.River.Balanced(Land[i].Harvest)).Any() &&
        Land.Sum(f=>f.Loaded)==Cities.Sum(c=>c.Loaded) && Land.Sum(f=>f.Tax)==Cities.Sum(c=>c.Grant) &&
        Land.Sum(f=>f.Moved)==Cities.Sum(c=>c.Migration) && Land.Sum(f=>f.Absorbed)==Cities.Sum(c=>c.Absorbed) &&
        Edges.All(e=>e.Load>=0 && e.Load<=e.Capacity && (!e.Closed || e.Load==0));
}

public sealed partial class EmpireHistory
{
    public const int Duration=1000,Count=24,Villages=320,ChangeYear=420;
    public int Seed {get;}
    public int Seat {get;}
    public ImperialPolicy Policy {get;}
    public ImperialSite[] Sites {get;}=new ImperialSite[Count];
    public Corridor[] Routes {get;}
    public ImperialYear[] Years {get;}=new ImperialYear[Duration];
    private readonly Town[] towns=new Town[Count];
    private readonly int[] capacity;
    private readonly record struct Route(int Supplier,int Cost,int[] Edges);
    private readonly Route[][] network;
    private readonly Route[][] invasion;
    private sealed partial class Town
    {
        internal int People,Stock,Money,Water,Seats,Streets,Storage,Knowledge,LocalGrain,Surplus;
        internal int Rural,Tax,Harvest,Deaths,Births,Departures,Annexed,Active;
        internal readonly int[] Farmers=new int[Villages],Soil=new int[Villages];
        internal CityLedger Row=new();
    }
    private static uint Draw(int seed,int year,int id,int stream)
    {
        uint u=unchecked((uint)seed*1664525+(uint)year*2654435761u+(uint)id*2246822519u+(uint)stream*374761393);
        u^=u>>16;u*=0x7feb352d;u^=u>>15;u*=0x846ca68b;
        return u^(u>>16);
    }
    private int Roll(int year,int city,int stream,int limit)=>(int)(Draw(Seed,year,city,stream)%limit);
    public int CompletedYears {get;private set;}
    public EmpireHistory(int seed,ImperialPolicy policy=ImperialPolicy.Court,Customs? society=null,bool transport=false,bool buildings=false,bool walking=false,int throughYear=Duration,bool climate=false,WatershedRules? watershed=null)
    {
        if(seed<1 || !Enum.IsDefined(policy))throw new ArgumentOutOfRangeException();
        watershed?.Validate();Watershed=watershed;
        ClimateEnabled=climate || watershed!=null;
        if(watershed!=null)society??=new Customs();
        WalkingEnabled=walking;
        buildings|=walking;
        BuildingsEnabled=buildings;
        if(buildings)society??=new Customs();
        society?.Validate();Society=society;TransportEnabled=transport || buildings;
        Seed=seed;Policy=policy;
        Seat=9+6*Roll(0,0,5,2);
        string[] names=["Harth","Rillford","Bronze Hill","Aster","Crowmere","Eastwatch",
            "Skelwick","Oakcross","Cairn","Highscar","Willow","Reedhaven","Fallow","Greymill",
            "Kilnwick","Veyra","Rosebank","Salt Bay","Haven","Barrow","Aldermoor","Ford","Eld","Tarnmouth"];
        var edges=new List<Corridor>();
        void Connect(int a,int b,TradeRouteMode mode)
        {
            int x=Sites[a].X-Sites[b].X,y=Sites[a].Y-Sites[b].Y;
            int distance=(int)Math.Sqrt(x*x+y*y);
            edges.Add(new(a,b,mode,distance,mode==TradeRouteMode.Road?5+distance/55:mode==TradeRouteMode.River?2:1));
        }
        for(int i=0;i<Count;i++)
        {
            int col=i%6,band=i/6;
            var land=Sites[i]=new(names[i],col==5?847:82+col*151+Roll(0,i,1,51)-25,
                85+band*146+Roll(0,i,2,47)-23,col==5?Staple.Salt:col==0?Staple.Iron:
                col==1?Staple.Wood:col==4?Staple.Cloth:Staple.Grain,
                17+Math.Min(3,col)+Roll(0,i,4,3),Math.Max(1,7-col+Roll(0,i,9,4)),
                70+col*6+Roll(0,i,8,15),col==5);
            int n=540+Roll(0,i,3,860);
            var town=towns[i]=new Town{People=n,Stock=n*2,Water=n+180,Seats=n+100,Streets=n+200,Storage=n*4};
            for(int j=0;j<Villages;j++)
            {
                town.Farmers[j]=750+Roll(0,i,j+600,700);
                town.Soil[j]=land.Fertility-2+Roll(0,i,j+1500,5);
            }
            if(col>0)Connect(i-1,i,TradeRouteMode.River);
            if(band>0)Connect(i-6,i,col==5?TradeRouteMode.Sea:col==3?TradeRouteMode.River:TradeRouteMode.Road);
            if(band>0 && col==2)Connect(i-5,i,TradeRouteMode.Road);
        }
        Routes=edges.ToArray();
        capacity=Routes.Select(r=>r.Mode switch {TradeRouteMode.River=>140000,TradeRouteMode.Sea=>240000,_=>44000}).ToArray();
        network=Paths(false);invasion=Paths(true);
        Establish();
        ContinueTo(throughYear);
    }
    public void ContinueTo(int year,Action<int>? completed=null,CancellationToken cancel=default,string? weatherFolder=null)
    {
        if(year<CompletedYears || year>Duration)throw new ArgumentOutOfRangeException(nameof(year));
        var climate=ClimateEnabled && Watershed==null && year>CompletedYears?PrepareClimate(year,weatherFolder,cancel):null;
        while(CompletedYears<year)
        {
            cancel.ThrowIfCancellationRequested();
            Years[CompletedYears]=Advance(CompletedYears+1,Watershed==null?climate?[CompletedYears]:RiverWeather(CompletedYears+1));
            CompletedYears++;
            completed?.Invoke(CompletedYears);
        }
    }
    private bool Cut(Corridor r)=>r.Mode==TradeRouteMode.Sea || r.Mode==TradeRouteMode.River && (r.From==Seat || r.To==Seat);
    private Route[][] Paths(bool closed)
    {
        var dist=new int[Count,Count];var hop=new int[Count,Count];
        for(int a=0;a<Count;a++)for(int b=0;b<Count;b++)dist[a,b]=a==b?0:100000;
        for(int i=0;i<Routes.Length;i++)
        {
            var r=Routes[i];
            if(closed && Cut(r))continue;
            int a=r.From,b=r.To;
            dist[a,b]=dist[b,a]=r.Distance*(r.Mode==TradeRouteMode.Road?6:r.Mode==TradeRouteMode.River?2:1);
            hop[a,b]=hop[b,a]=i;
        }
        for(int k=0;k<Count;k++)for(int a=0;a<Count;a++)for(int b=0;b<Count;b++)
            if(dist[a,b]>dist[a,k]+dist[k,b])
            {
                dist[a,b]=dist[a,k]+dist[k,b];hop[a,b]=hop[a,k];
            }
        return Enumerable.Range(0,Count).Select(a=>Enumerable.Range(0,Count).Select(b=>
        {
            var edges=new List<int>();
            for(int n=a;n!=b;)
            {
                int index=hop[n,b];var r=Routes[index];edges.Add(index);
                n=r.From+r.To-n;
            }
            return new Route(b,dist[a,b],edges.ToArray());
        }).OrderBy(r=>r.Cost).ToArray()).ToArray();
    }
    // Representatives of small farming communities. Rain is correlated along
    // a river, while fertility, labour and the local carrying area are distinct.
    private void Harvest(int date,int i,Town t,ClimateYear? weather,RiverYear? river)
    {
        if(t.Services is {} services)services.RuralCost=services.RuralCarriers=services.RuralPupils=0;
        t.Harvest=t.Rural=t.Births=t.Deaths=t.Active=t.Annexed=t.Departures=0;
        var land=Sites[i];
        int rain=88+Roll(date,i/6,114,25)+Roll(date,i,119,9)-4;
        if(Roll(date,i/6,120,67)==0)rain-=24;
        t.Rain=weather?.RainIndex??rain;
        rain=weather?.Season?.GrainIndex??weather?.CropIndex??rain;
        // Streets permanently remove productive area. A smaller workforce
        // can retreat to the remaining fields rather than lose the first
        // villages' entire crop year after year.
        if(t.Haul!=null)t.Haul.Rain=weather?.HayIndex??rain;
        int lost=(t.Row.FieldsLost+(t.Haul?.PastureLoss??0))/Villages;
        for(int j=0;j<Villages;j++)
        {
            int people=t.Farmers[j];
            if(people==0)
            {
                // An annexed village retains the stock in its existing store.
                if(river!=null)BufferGrain(river,t,j,0,0);
                continue;
            }
            t.Active++;t.Rural+=people;
            int soil=t.Soil[j];
            int limit=920+soil*49-lost/soil;
            int crop=Math.Min(people,limit)*soil*rain/100;
            if(river!=null)crop=Thresh(river,weather!.Season!,crop);
            t.Harvest+=crop;
            if(river!=null)crop=BufferGrain(river,t,j,people,crop);
            int born=people*31/1000;
            int died=people*28/1000+Math.Max(0,people-limit*8/10)/50+
                Math.Max(0,people*12-crop)/48;
            died=Math.Min(people-1,died);
            if(BuildingsEnabled)died=VillageWorks(t,i,j,date,people,crop,died,weather);
            t.Births+=born;t.Deaths+=died;
            t.Farmers[j]+=born-died;
        }
        int available=t.Harvest-(river?.ChangeInStorage??0)-(t.Services?.RuralCost??0);
        t.LocalGrain=Math.Min(available,t.Rural*15);
        t.Surplus=available-t.LocalGrain;
        t.Tax=Math.Min(t.Rural/9,t.Surplus/44);
    }
    private void Ship(int destination,Route route,int[] loads,int target)
    {
        var buyer=towns[destination].Row;
        var seller=towns[route.Supplier];
        int quantity=Math.Min(seller.Surplus,target);
        int percent=1;
        foreach(int index in route.Edges)
        {
            quantity=Math.Min(quantity,capacity[index]-loads[index]);
            percent+=Routes[index].Loss;
        }
        quantity=BookHaul(destination,route,quantity,false);
        if(quantity<=0)return;
        foreach(int index in route.Edges)
        {
            loads[index]+=quantity;
            var r=Routes[index];
            towns[r.From].Row.Transit+=quantity/2;
            towns[r.To].Row.Transit+=quantity-quantity/2;
        }
        int loss=(int)((long)quantity*Math.Min(60,percent)/100);
        buyer.Origins[route.Supplier]+=quantity-loss;
        seller.Surplus-=quantity;buyer.Loaded+=quantity;buyer.Food+=quantity-loss;buyer.Loss+=loss;
        buyer.SupplyCost+=(int)((long)route.Cost*quantity/10000);
    }
    private int BookHaul(int destination,Route route,int quantity,bool provisions)
    {
        // Hauling at the receiving market includes the walk from a quay.
        // Long-distance road legs cost extra team time at each end.
        if(TransportEnabled)
        {
            Span<int> cost=stackalloc int[Count];
            cost.Clear();cost[destination]=1;
            foreach(int index in route.Edges)
            {
                var way=Routes[index];
                if(way.Mode!=TradeRouteMode.Road)continue;
                int effort=Math.Max(1,way.Distance/90);
                cost[way.From]+=effort;cost[way.To]+=effort;
            }
            for(int j=0;j<Count;j++)if(cost[j]>0)
            {
                var h=towns[j].Row.Transport!;
                quantity=Math.Min(quantity,(h.HaulLimit-h.HaulUsed)/cost[j]);
            }
            if(quantity<=0)return 0;
            for(int j=0;j<Count;j++)if(cost[j]>0)
            {
                var h=towns[j].Row.Transport!;
                h.HaulUsed+=cost[j]*quantity;
                h.ThroughRoad+=(cost[j]-(j==destination?1:0))*quantity;
                if(provisions && j==destination)h.ProvisionLoads+=quantity;
            }
        }
        return quantity;
    }
}
