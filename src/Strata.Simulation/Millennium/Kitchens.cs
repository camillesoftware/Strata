namespace Strata.Simulation.Millennium;

public enum Ingredient { Meat, Milk, Cheese, RiverFish, SeaFish, Peas, Cabbage, Squash }
public enum Cuisine { Upland, Lowland, Coast }
public enum Dish { Grain, Meat, Milk, Cheese, RiverFish, SeaFish, Chowder, MeatPie, Peas, Cabbage, Squash }

// Stocks and catches are in edible portions. Inland sites have no sea stock.
public readonly record struct Fishery(int Opening,int Recovery,int Catch)
{
    public int Juveniles {get;init;}
    public int ProtectedStock {get;init;}
    public int Closing=>Opening+Recovery-Catch;
}

public readonly record struct Provision(int Produced,int Rural,int Wanted,int Sent=0,int Received=0)
{
    public int Available=>Produced-Rural-Sent+Received;
    public int Used=>Math.Min(Available,Wanted);
    public int Surplus=>Available-Used;
    public bool Balanced=>Produced>=0 && Rural>=0 && Wanted>=0 && Sent>=0 && Received>=0 &&
        Rural+Sent<=Produced && Used>=0 && Surplus>=0;
}

public readonly record struct FoodDelivery(int Source,Ingredient Food,int Sent,int Lost)
{
    public int ArrivalDay {get;init;}
    public const int PortionsPerLoad=120;
    public int Loads=>(Sent+PortionsPerLoad-1)/PortionsPerLoad;
    public int Arrived=>Sent-Lost;
}

public sealed class KitchenYear
{
    internal static readonly Ingredient[] Foods=Enum.GetValues<Ingredient>();
    private readonly Provision[] stock=new Provision[Foods.Length];
    public Provision this[Ingredient food]
    {
        get=>stock[(int)food];
        internal set=>stock[(int)food]=value;
    }
    public Cuisine Style {get;init;}
    public Fishery River {get;init;}
    public Fishery Sea {get;init;}
    public List<FoodDelivery> Deliveries {get;}=[];
    public int Meals {get;init;}
    public int RuralMeals {get;init;}
    public SeasonalEcology? Garden {get;init;}
    public int ReadyDay(Ingredient food,bool rural=false)
    {
        int local=food switch {
            Ingredient.Peas=>Garden?.Peas.HarvestDay??0,Ingredient.Cabbage=>Garden?.Cabbage.HarvestDay??0,
            Ingredient.Squash=>Garden?.Squash.HarvestDay??0,_=>throw new ArgumentOutOfRangeException(nameof(food))};
        if(rural || this[food].Received==0)return local;
        int first=this[food].Used>this[food].Received?local:361;
        foreach(var batch in Deliveries)
            if(batch.Food==food && batch.Arrived>0)first=Math.Min(first,batch.ArrivalDay);
        return first==361?0:first;
    }

    public string Name(Dish dish)=>dish switch
    {
        Dish.Grain=>Style==Cuisine.Upland?"oatcakes":"barley porridge",
        Dish.Meat=>Style==Cuisine.Upland?"hearth-roasted meat":"meat and barley stew",
        Dish.Milk=>Style==Cuisine.Upland?"milky oats":"milk pudding",
        Dish.Cheese=>Style==Cuisine.Coast?"grilled curds":"cheese flatbread",
        Dish.RiverFish=>Style==Cuisine.Upland?"grilled trout":"river fish cakes",
        Dish.SeaFish=>Style==Cuisine.Coast?"roast herring":"salt herring on toast",
        Dish.Chowder=>"herring and milk chowder",
        Dish.MeatPie=>"meat and cheese pie",
        Dish.Peas=>Style==Cuisine.Upland?"pease pudding":"split pea soup",
        Dish.Cabbage=>Style==Cuisine.Coast?"pickled cabbage":"braised cabbage",
        Dish.Squash=>Style==Cuisine.Upland?"roasted squash":"squash porridge",
        _=>throw new ArgumentOutOfRangeException(nameof(dish))
    };

    // One grain day underlies each supper. A mixed dish uses one portion
    // from each ingredient, leaving another grain day for a plain meal.
    public int Servings(Dish dish,bool rural=false)
    {
        int Amount(Ingredient f)=>rural?this[f].Rural:this[f].Used;
        int meat=Amount(Ingredient.Meat),milk=Amount(Ingredient.Milk),cheese=Amount(Ingredient.Cheese);
        int river=Amount(Ingredient.RiverFish),sea=Amount(Ingredient.SeaFish);
        int chowder=Math.Min(milk,sea)/(Style==Cuisine.Coast?2:4);
        int pies=Math.Min(meat,cheese)/(Style==Cuisine.Upland?2:4);
        return dish switch {
            Dish.Grain=>(rural?RuralMeals:Meals)-meat-milk-cheese-river-sea+chowder+pies
                -Amount(Ingredient.Peas)-Amount(Ingredient.Cabbage)-Amount(Ingredient.Squash),
            Dish.Peas=>Amount(Ingredient.Peas),Dish.Cabbage=>Amount(Ingredient.Cabbage),Dish.Squash=>Amount(Ingredient.Squash),
            Dish.Meat=>meat-pies,Dish.Milk=>milk-chowder,Dish.Cheese=>cheese-pies,
            Dish.RiverFish=>river,Dish.SeaFish=>sea-chowder,Dish.Chowder=>chowder,Dish.MeatPie=>pies,
            _=>throw new ArgumentOutOfRangeException(nameof(dish))
        };
    }
    public Dish Serving(int index,bool rural=false)
    {
        if(index<0)throw new ArgumentOutOfRangeException(nameof(index));
        for(var dish=Dish.Grain;dish<=Dish.Squash;dish++)
        {
            index-=Servings(dish,rural);
            if(index<0)return dish;
        }
        throw new ArgumentOutOfRangeException(nameof(index));
    }
    // Daily menu weights use the annual number of meals as denominator.
    // Preserve the annual mix by replacing only plain grain after each harvest.
    public int GardenWeight(Ingredient food,int day,bool rural=false)
    {
        int Weight(int first,int amount)
        {
            if(first==0 || day<first || amount<=0)return 0;
            long total=360L*amount;
            int duration=361-first;
            return (int)(total/duration+(day-first<total%duration?1:0));
        }
        var stock=this[food];
        int harvest=ReadyDay(food,true);
        if(rural)return Weight(harvest,stock.Rural);
        int imported=Math.Min(stock.Received,stock.Used);
        int servings=Weight(harvest,stock.Used-imported);
        if(imported>0)
        foreach(var delivery in Deliveries)
        {
            if(delivery.Food!=food)continue;
            int amount=Math.Min(delivery.Arrived,imported);
            servings+=Weight(delivery.ArrivalDay,amount);
            imported-=amount;
            if(imported==0)break;
        }
        return servings;
    }
    public Dish ServingOn(int day,int index,bool rural=false)
    {
        if(day is <1 or >360 || index<0 || index>=(rural?RuralMeals:Meals))throw new ArgumentOutOfRangeException();
        if(Garden==null)return Serving(index,rural);
        int annual=0,remaining=index;
        for(var f=Ingredient.Peas;f<=Ingredient.Squash;f++)
        {
            annual+=rural?this[f].Rural:this[f].Used;
            remaining-=GardenWeight(f,day,rural);
            if(remaining<0)return Dish.Peas+(f-Ingredient.Peas);
        }
        return index<annual?Dish.Grain:Serving(index-annual,rural);
    }
    public bool Balanced=>River.Closing>=0 && Sea.Closing>=0 && stock.All(s=>s.Balanced) &&
        Servings(Dish.Grain)>=0 && Servings(Dish.Grain,true)>=0;
}

public sealed partial class CityLedger
{
    public KitchenYear Kitchen=null!;
}

public sealed partial class EmpireHistory
{
    private void SupplyKitchens(int date,Route[][] paths,Traffic[] traffic)
    {
        for(int i=0;i<Count;i++)
        {
            var t=towns[i];var c=t.Row;var site=Sites[i];var weather=c.Climate;
            var prior=date==1?null:Years[date-2].Cities[i].Kitchen;
            Fishery LandCatch(bool sea)
            {
                if(sea && !site.Port)return default;
                // A coastal fleet works a broad shelf beyond the river
                // mouth. In ordinary years it can provision inland markets
                // after keeping the coastal share.
                int habitat=sea?280000000:site.Water*420000;
                int opening=prior==null?habitat:(sea?prior.Sea:prior.River).Closing;
                int conditions=sea?100-(weather?.StormDays??0):Math.Clamp(t.Rain,35,120)-(weather?.IceDays??0)/4;
                if(!sea && weather?.Season?.Ecology is {} riverLife)
                    conditions-=Math.Min(55,riverLife.LowFlowDays/3+(int)(riverLife.HeatLoad/22));
                int recovery=(int)((long)(habitat-opening)*Math.Clamp(conditions,20,120)/300);
                int boats=Math.Min(t.Rural,t.Active*1200);
                int effort=(int)((long)boats*(sea?150:30)*Math.Clamp(conditions,20,120)/100);
                if(!sea && weather?.Season?.Ecology is {} reach)
                {
                    // Only the previous cohort can enter this year's catch.
                    // Young fish compete for the space left by adult stock.
                    int recruits=Math.Min(habitat-opening,prior?.River.Juveniles??0);
                    int adults=opening+recruits;
                    int protectedStock=Math.Min(adults,habitat/4);
                    int take=Math.Min(effort,Math.Min(adults/4,adults-protectedStock));
                    int remaining=adults-take;
                    double habitatFit=.25+.75*Math.Min(1,reach.SpawningDays/55d);
                    double nursery=habitatFit*Math.Clamp(1-reach.LowFlowDays/310d,.35,1);
                    int young=(int)Math.Floor(Math.Min(habitat-remaining,remaining*.52)*nursery);
                    return new(adults-recruits,recruits,take){Juveniles=young,ProtectedStock=protectedStock};
                }
                return new(opening,recovery,Math.Min(effort,(opening+recovery)/4));
            }
            var kitchen=c.Kitchen=new KitchenYear {
                Garden=weather?.Season?.Ecology,
                Style=site.Port?Cuisine.Coast:site.Slope>=7?Cuisine.Upland:Cuisine.Lowland,
                Meals=c.Eaten*30,RuralMeals=Math.Min(t.Rural*12,t.LocalGrain)*30,
                River=LandCatch(false),Sea=LandCatch(true)};
            // Desired portions per 360 grain days. Villages keep their share
            // first and trade only the surplus once local orders are filled.
            void Stock(Ingredient food,int output,int days)
            {
                int rural=Math.Min(output,(int)((long)kitchen.RuralMeals*days/360));
                kitchen[food]=new(output,rural,(int)((long)kitchen.Meals*days/360));
            }
            bool hills=kitchen.Style==Cuisine.Upland;
            Stock(Ingredient.Meat,c.Livestock.Meat,hills?32:24);
            Stock(Ingredient.Milk,c.Livestock.Milk,hills?60:38);
            Stock(Ingredient.Cheese,c.Livestock.Cheese,hills?18:12);
            Stock(Ingredient.RiverFish,kitchen.River.Catch,site.Port?6:hills?12:21);
            int fishDays=c.River is {} river?(int)Math.Round(64*river.Knowledge):site.Port?64:14;
            Stock(Ingredient.SeaFish,kitchen.Sea.Catch,fishDays);
            if(kitchen.Garden is {} garden)
            {
                int growers=Math.Min(t.Rural,t.Active*1450);
                void Pick(GardenBed bed,int days)
                {
                    bed.Pick(growers);
                    Stock(bed.Crop,bed.Output,days);
                }
                Pick(garden.Peas,10);Pick(garden.Cabbage,14);Pick(garden.Squash,11);
            }
        }

        for(int turn=0;turn<Count;turn++)
        {
            int i=(date+turn)%Count;
            var kitchen=towns[i].Row.Kitchen;
            foreach(var food in KitchenYear.Foods)
            {
                if(food==Ingredient.Milk)continue; // fresh milk stays local
                if(food>=Ingredient.Peas && kitchen.Garden==null)continue;
                if(food==Ingredient.SeaFish && Watershed is {FishTrade:false} rules && date>=rules.Start)continue;
                foreach(var path in paths[i])
                {
                    int need=kitchen[food].Wanted-kitchen[food].Available;
                    if(need<=0)break;
                    var seller=towns[path.Supplier].Row.Kitchen;
                    if(seller[food].Surplus==0 || path.Supplier==i)continue;
                    // Salted herring, smoked river fish, cured meat and hard
                    // cheese travel at different rates of spoilage.
                    int loss=food switch {Ingredient.Cheese=>1,Ingredient.SeaFish=>2,Ingredient.Peas=>3,
                        Ingredient.Cabbage=>13,Ingredient.Squash=>7,_=>5};
                    foreach(int e in path.Edges)loss+=Routes[e].Loss;
                    loss=Math.Min(60,loss);
                    int send=Math.Min(seller[food].Surplus,(int)((long)need*100/(100-loss)));
                    const int size=FoodDelivery.PortionsPerLoad;
                    int loads=(send+size-1)/size;
                    foreach(int e in path.Edges)
                        loads=Math.Min(loads,traffic[e].Closed?0:traffic[e].Capacity-traffic[e].Load);
                    if(loads<=0)continue;
                    loads=BookHaul(i,path,loads,true);
                    if(loads==0)continue;
                    foreach(int e in path.Edges)traffic[e]=traffic[e] with {Load=traffic[e].Load+loads};
                    send=Math.Min(send,loads*size);
                    int arrival=food>=Ingredient.Peas?seller.ReadyDay(food,true)+Math.Min(5,path.Edges.Length):0;
                    var shipment=new FoodDelivery(path.Supplier,food,send,(int)((long)send*loss/100)){ArrivalDay=arrival};
                    seller[food]=seller[food] with {Sent=seller[food].Sent+send};
                    kitchen[food]=kitchen[food] with {Received=kitchen[food].Received+shipment.Arrived};
                    kitchen.Deliveries.Add(shipment);
                }
            }
        }
    }
}
