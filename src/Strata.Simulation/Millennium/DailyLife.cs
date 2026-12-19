using System.Numerics;

namespace Strata.Simulation.Millennium;

public enum Ambition { Security, Craft, Neighbours, Devotion, Learning, Prosperity }
public readonly record struct Outlook(Ambition Goal,int Caution,int Gifts,bool Local=false);
public enum Duty { Sleep, Breakfast, Supper, Household, Play, Care, Convalesce, Shelter, Work, Study,
    Apprentice, Worship, BuyFood, Visit, Deliver, Harvest, Treatment, Repair, Rest, Outbound, Returning, Accompany }
public sealed record Errand(Entrance Door,string Place,Vector2[] Points,float Metres);
public sealed record Episode(int Start,int End,Duty Action,string Reason,Errand? Trip=null)
{
    public bool Walking=>Action is Duty.Outbound or Duty.Returning;
    public string Label=>Action switch {
        Duty.Outbound=>"Walking to "+Trip!.Place,Duty.Returning=>"Walking home",
        Duty.Household=>"At home",Duty.Care=>"Caring for family",Duty.Shelter=>"Sheltering",
        Duty.BuyFood=>"Buying food",Duty.Deliver=>"Sharing food",Duty.Convalesce=>"Recovering",
        Duty.Harvest=>"Field work",_=>Action.ToString()};
}
public sealed class PersonDay(Resident member,int index,int age,Outlook traits,Character character)
{
    public Character Character {get;internal set;}=character;
    public Resident Member {get;}=member;
    public int Index {get;}=index;
    public int Age {get;}=age;
    public Outlook Traits {get;internal set;}=traits;
    public int Fatigue {get;internal set;}
    public int Practice {get;internal set;}
    public int SickDays {get;internal set;}
    public List<Episode> Agenda {get;}=[];
    internal readonly List<(int Day,string Topic,string Detail)> Recollections=[];
    internal readonly List<int> NeighbourVisits=[];
    internal Conversation? LastTalk;
    internal int LastTalkMinute;
    internal void Remember(int day,string topic,string detail)
    {
        Recollections.RemoveAll(m=>m.Topic==topic);
        Recollections.Add((day,topic,detail));
        if(Recollections.Count>12)Recollections.RemoveAt(0);
    }
    public Episode At(int minute)
    {
        foreach(var e in Agenda)if(minute>=e.Start && minute<e.End)return e;
        throw new ArgumentOutOfRangeException(nameof(minute));
    }
    internal int FreeAt=>Agenda.Count==0?0:Agenda[^1].End;
    internal void Stay(int until,Duty duty,string why,Errand? trip=null)
    {
        if(until<=FreeAt)return;
        Agenda.Add(new(FreeAt,until,duty,why,trip));
    }
}
public sealed class LivingHouse(Entrance door,Property title,PersonDay[] members)
{
    internal WalkingPlan? Town {get;init;}
    public Entrance Door {get;}=door;
    public Property Title {get;}=title;
    public PersonDay[] Members {get;}=members;
    public LivingHouse? Neighbour {get;internal set;}
    public int Trust {get;internal set;}
    public int Food {get;internal set;}=members.Length*(1+title.Means/16);
    public int Coins {get;internal set;}=title.Means/4;
    public int Hungry {get;internal set;}
    public int Arrears {get;internal set;}
    public string FoodConstraint {get;internal set;}="";
    public int Condition {get;internal set;}=title.Condition;
    public int OpeningFood,OpeningCoins,Bought,Earned,Spent,Given,Received,Eaten;
    public int Relief {get;internal set;}
    public string Memory {get;internal set;}="";
    public int MemoryDay {get;internal set;}
    internal void Remember(int day,string note){Memory=note;MemoryDay=day;}
}

// A representative street sample. Replaying from the beginning of the
// selected year makes a visit independent of the order of clock selections.
public sealed partial class DailyLife
{
    private readonly WalkingPlan plan;
    private readonly CityLedger ledger;
    private readonly WeatherDay[] calendar;
    private readonly Dictionary<(Entrance,Entrance),Errand> routes=[];
    private readonly Dictionary<(Entrance,Facility),Errand> nearest=[];
    private readonly Dictionary<Entrance,Errand> farm=[];
    private readonly ILookup<Facility,Building> open;
    private readonly Dictionary<int,int> schoolSeats=[];
    private readonly int seed;
    private readonly int year;
    private readonly double? villageSupply;
    internal int PortionPrice=>!villageSupply.HasValue && ledger.River!=null?
        (Day>260?ledger.River.PriceAfterHarvest(Day-261):
            year>1?plan.History.Years[year-2].Cities[plan.City].River!.PriceAfterHarvest(Day+99):1):
        (villageSupply.HasValue?villageSupply.Value<.83:ledger.Events.HasFlag(Crisis.Hunger))?2:1;
    public LivingHouse[] Homes {get;}
    public int Day {get;private set;}
    public int Stock {get;internal set;}
    public int OpeningStock {get;private set;}
    public int NewStock {get;private set;}
    public int Spoiled {get;private set;}
    public int PoorBox {get;internal set;}
    public int Contributions {get;private set;}
    public int Relief {get;private set;}
    public int RouteCount=>routes.Count;
    public static Dictionary<string,Outlook> ReadOutlooks(IEnumerable<string> lines)
    {
        var choices=new Dictionary<string,Outlook>();
        foreach(var line in lines)
        {
            var p=line.Split('\t');
            if(p.Length==4 && Enum.TryParse<Ambition>(p[1],out var goal) && Enum.IsDefined(goal) &&
                int.TryParse(p[2],out int caution) && caution is >=1 and <=3 &&
                int.TryParse(p[3],out int gifts) && gifts is >=1 and <=3)
                choices.TryAdd(p[0],new(goal,caution,gifts,true));
        }
        return choices;
    }
    public DailyLife(WalkingPlan map,IEnumerable<(Entrance Door,Property Title)> sample,WeatherDay[] weather,
        IReadOnlyDictionary<string,Outlook>? profiles=null):this(map,sample,weather,profiles,map.Year,null){}
    internal DailyLife(WalkingPlan map,IEnumerable<(Entrance Door,Property Title)> sample,WeatherDay[] weather,
        IReadOnlyDictionary<string,Outlook>? profiles,int simulationYear,double? localSupply)
    {
        year=simulationYear;villageSupply=localSupply;
        plan=map;calendar=weather;ledger=map.History.Years[year-1].Cities[map.City];
        seed=unchecked(map.History.Seed*2539+map.City*433+year);
        open=map.Sites.Where(s=>s.Available>0).ToLookup(s=>s.Kind);
        int strength=Origin.Strength(map.History.Years[year-1].People,ledger.People,year);
        Homes=sample.OrderBy(h=>h.Door.Plot).ThenBy(h=>h.Title.Number).Select(h=>
        {
            int patron=map.History.OriginsOf(map.City,h.Door.Plot,year).House;
            Estate? estate=(uint)patron<ledger.Estates.Length?ledger.Estates[patron]:null;
            int line=h.Title.Deeds.LastOrDefault(d=>d.Action==DeedKind.Sale).Year;
            var origin=Origin.Address(map,h.Door,unchecked(h.Title.Number*1009+line));
            var norms=origin.Norms(map.History.Society??new Customs(),estate);
            var members=h.Title.Residents.Select((r,k)=>
            {
                var key=$"{map.History.Seed}/{map.City}/{year}/{h.Title.Plot}/{h.Title.Number}/{k}/{r.Born}/{r.Name}";
                int n=Roll(h.Title,k,0,541,1009);
                var traits=profiles!=null && profiles.TryGetValue(key,out var ai)?ai:new Outlook((Ambition)(n%6),1+n/6%3,1+n/18%3);
                var nature=origin.Create(unchecked(r.Born*101+k));
                return new PersonDay(r,k,year-r.Born,traits,new(origin,nature,norms,strength));
            }).ToArray();
            return new LivingHouse(h.Door,h.Title,members){Town=localSupply.HasValue?null:map};
        }).ToArray();
        if(!villageSupply.HasValue)
        foreach(var h in Homes)
        foreach(var p in h.Members)
        {
            // The street survey has no preceding diaries. Estimate training from years in trade.
            int key=unchecked(((h.Title.Plot*65537+h.Title.Number)*101+p.Member.Born)*31+p.Index);
            var latent=Exceptional.Draw(unchecked(map.History.Seed*31+map.City),key);
            if(latent==Potential.Ordinary)continue;
            var setting=Context(h,p,ledger.People,Math.Max(0,p.Age-13)*60,0);
            p.Character=p.Character with {Expression=setting.Reveal(latent)};
        }
        // Pair nearby households so visits and gifts refer to the same
        // relationship from both sides. Kin are preferred within a street.
        for(int i=0;i<Homes.Length;i++)
        {
            var a=Homes[i];if(a.Neighbour!=null)continue;
            var b=Homes.Skip(i+1).Where(h=>h.Neighbour==null && plan.Connected(a.Door.Gate,h.Door.Gate)).MinBy(h=>
                Vector2.Distance(a.Door.Gate,h.Door.Gate)+(Surname(a)==Surname(h)?0:24));
            if(b==null || Vector2.Distance(a.Door.Gate,b.Door.Gate)>165)continue;
            a.Neighbour=b;b.Neighbour=a;
            a.Trust=b.Trust=Surname(a)==Surname(b)?55:25;
        }
        static string Surname(LivingHouse h)=>h.Title.Owner.Split(' ')[^1];
    }
    internal Setting Context(LivingHouse h,PersonDay p,int population,int practice,int study)
    {
        bool secure=h.Hungry==0 && h.Arrears==0 && h.Coins>=h.Members.Length*2 && h.Condition>=45;
        bool school=Near(h,Facility.School)!=null || Near(h,Facility.Library)!=null;
        bool market=Near(h,Facility.Shop)!=null || h.Members.Any(m=>m.Age>=18 && m.Member.Job==Occupation.Merchant);
        bool patron=Near(h,Facility.Church)!=null || h.Neighbour is {Title.Means:>=70,Coins:>=25};
        return new(p.Age,p.Member.Job,population,h.Title.Means,secure,school,market,patron,p.Index==0,practice,study);
    }
    private int Roll(Property t,int k,int day,int slot,int max)
    {
        uint n=unchecked((uint)(seed+t.Plot*37547+t.Number*6251+k*337+day*101+slot*7));
        n=unchecked((n^(n>>16))*0x7feb352du);n=unchecked((n^(n>>15))*0x846ca68bu);
        return (int)((n^(n>>16))%max);
    }
    private Errand Route(LivingHouse h,Entrance door,string place)
    {
        if(routes.TryGetValue((h.Door,door),out var prior))return prior;
        var pts=new List<Vector2>{h.Door.Gate};
        float metres=0;
        foreach(var e in plan.Route(h.Door,door).Steps)
        {
            if(e.Kind is AccessKind.Private or AccessKind.Forecourt || pts[^1]==e.B)continue;
            metres+=Vector2.Distance(pts[^1],e.B)*WalkingPlan.MetresPerUnit;pts.Add(e.B);
        }
        return routes[(h.Door,door)]=new(door,place,pts.ToArray(),metres);
    }
    private Errand? Near(LivingHouse h,Facility kind)
    {
        if(nearest.TryGetValue((h.Door,kind),out var known))return known;
        if(!open.Contains(kind))return null;
        var b=open[kind].Where(s=>plan.Connected(h.Door.Gate,plan.Venue(s.Id).Gate))
            .DefaultIfEmpty().MinBy(s=>s==default?float.PositiveInfinity:Vector2.DistanceSquared(h.Door.Gate,plan.Venue(s.Id).Gate));
        if(b==default)return null;
        return nearest[(h.Door,kind)]=Route(h,plan.Venue(b.Id),kind.ToString().ToLowerInvariant()+" "+b.Id);
    }
    private Errand? Field(LivingHouse h)
    {
        if(farm.TryGetValue(h.Door,out var known))return known;
        var f=plan.Fields.Values.Where(f=>plan.Connected(h.Door.Gate,f.Gate))
            .MinBy(f=>Vector2.DistanceSquared(h.Door.Gate,f.Gate));
        if(f==null)return null;
        return farm[h.Door]=Route(h,new(f.Plot,0,0,-2,f.Gate,f.Gate,0),"field "+(f.Plot+1));
    }
    public void AdvanceTo(int day)
    {
        if(day<Day || day<1 || day>calendar.Length)throw new ArgumentOutOfRangeException(nameof(day));
        while(Day<day){Day++;Simulate(calendar[Day-1]);}
    }
    private void Simulate(WeatherDay weather)
    {
        schoolSeats.Clear();Contributions=Relief=0;
        int mouths=Homes.Sum(h=>h.Members.Length);
        double supply=villageSupply??(1-ledger.Shortage/(double)Math.Max(1,ledger.People*12));
        OpeningStock=Stock;
        NewStock=open.Contains(Facility.Shop) || plan.Fields.Count>0?(int)Math.Round(mouths*1.12*supply*
            (weather.Events.HasFlag(Hazard.Flood)?.55:1)):0;
        Stock+=NewStock;
        foreach(var h in Homes)
        {
            h.OpeningCoins=h.Coins;h.OpeningFood=h.Food;
            h.Relief=h.Given=h.Received=h.Bought=h.Spent=h.Earned=h.Eaten=0;
            foreach(var p in h.Members)
            {
                // Only completed days enter the street resident's memory. The village keeps full diaries.
                if(!villageSupply.HasValue && Day>1 && p.Age>=3)
                {
                    if(h.MemoryDay==Day-1)p.Remember(Day-1,"Home",h.Memory);
                    if(h.Hungry>0)p.Remember(Day-1,"Meals","Our household was short of food at supper.");
                    foreach(var e in p.Agenda)
                        if(e.Action is Duty.Study or Duty.Worship or Duty.Repair or Duty.Convalesce or Duty.Shelter or Duty.Harvest or Duty.Visit or Duty.Deliver)
                            p.Remember(Day-1,e.Action.ToString(),e.Label+" · "+e.Reason+(e.Trip==null?"":" at "+e.Trip.Place));
                }
                p.Agenda.Clear();
                if(p.SickDays>0)p.SickDays--;
                else if(Roll(h.Title,p.Index,Day,12,1000)<3+h.Hungry*2+(ledger.Events.HasFlag(Crisis.Epidemic)?32:0))
                    p.SickDays=2+Roll(h.Title,p.Index,Day,42,3);
                p.Stay(350+Roll(h.Title,p.Index,Day,21,52),Duty.Sleep,"Rest before the working day");
                p.Stay(420,Duty.Breakfast,h.Food>0?"Share the morning meal":"The larder is empty");
            }
        }
        // Rotate first claim on limited stock and school places.
        for(int j=0;j<Homes.Length;j++)Plan(Homes[(j+Day)%Homes.Length],weather);
        foreach(var h in Homes)
        {
            if(h.Neighbour is not {} other || h.Members[0].FreeAt>1070 || other.Members[0].FreeAt>1070)continue;
            var p=h.Members[0];
            if(p.SickDays>0 || p.Fatigue>80 || p.Age<18 || other.Members[0].Age<18)continue;
            bool give=(other.Hungry>0 || other.OpeningFood<other.Members.Length) &&
                other.Food<other.Members.Length && h.Food>=2*h.Members.Length &&
                h.Trust>=p.Character.ShareThreshold(p.Traits);
            if(!give && (other.Members[0].SickDays>0 ||
                Roll(h.Title,0,Day,76,100)>=p.Character.VisitChance(p.Traits.Goal)))continue;
            var visit=Route(h,other.Door,other.Title.Owner);
            if(!Go(p,visit,1070,1150,give?Duty.Deliver:Duty.Visit,
                give?"A neighbour has too little to eat":"Spend time with a nearby household",weather,15))continue;
            other.Members[0].Stay(1070,Duty.Household,"Finish the day's chores");
            other.Members[0].Stay(1150,Duty.Household,"Hosting "+p.Member.Name);
            if(!villageSupply.HasValue)
            {
                p.NeighbourVisits.Add(Day);
                other.Members[0].NeighbourVisits.Add(Day);
            }
            h.Trust=other.Trust=Math.Min(100,h.Trust+(give?5:2));
            if(give)
            {
                int count=Math.Min(other.Members.Length-other.Food,h.Food-h.Members.Length);
                h.Given=count;other.Received=count;h.Food-=count;other.Food+=count;
            }
            h.Remember(Day,(give?"Shared food with ":"Visited ")+other.Title.Owner);
            other.Remember(Day,(give?"Received food from ":"Hosted ")+p.Member.Name);
        }
        if(villageSupply.HasValue)
        {
            // Once households have tried to provide for themselves and their
            // neighbours, the common purse pays for unclaimed market food.
            for(int j=0;j<Homes.Length && Stock>0 && PoorBox>=PortionPrice;j++)
            {
                var h=Homes[(j+Day)%Homes.Length];
                if(h.Food>=h.Members.Length || h.Hungry==0 && h.FoodConstraint!="cash")continue;
                h.Relief=Math.Min(Math.Min(Stock,PoorBox/PortionPrice),h.Members.Length-h.Food);
                Stock-=h.Relief;PoorBox-=h.Relief*PortionPrice;Relief+=h.Relief;h.Food+=h.Relief;
            }
        }
        foreach(var h in Homes)
        {
            // Weekly household outgoings follow local rents. Keep tomorrow's
            // minimum food money available and carry unpaid charges forward.
            if(villageSupply.HasValue && Day%7==0)
            {
                int surplus=Math.Max(0,h.Coins-30*h.Members.Length);
                int levy=Math.Min((surplus+99)/100,Math.Max(0,mouths*30-PoorBox));
                Contributions+=levy;PoorBox+=levy;
                // Fuel, household goods, livestock and tool replacement.
                int purchases=Math.Min(surplus-levy,h.Members.Length*4+surplus/35);
                h.Coins-=levy+purchases;h.Spent+=levy+purchases;
            }
            int rent=villageSupply.HasValue?2+Homes.Length/45:ledger.Rent;
            if(Day%7==0)h.Arrears+=rent+h.Members.Length*2;
            int payment=Math.Clamp(h.Coins-h.Members.Length,0,h.Arrears);
            h.Coins-=payment;h.Spent+=payment;h.Arrears-=payment;
            h.Eaten=Math.Min(h.Members.Length,h.Food);h.Food-=h.Eaten;
            h.Hungry=h.Eaten<h.Members.Length?Math.Min(10,h.Hungry+1):0;
            // One dish for the household, sampled from the meals actually
            // prepared this year. The street survey does not spend food twice.
            var kitchen=ledger.Kitchen;
            bool rural=villageSupply.HasValue;
            int portions=rural?kitchen.RuralMeals:kitchen.Meals;
            string supper=h.Eaten==0?"The larder is empty":h.Hungry>0?"Stretch the remaining food":
                portions==0?"Share the remaining stores":
                "Share "+kitchen.Name(kitchen.ServingOn(Day,Roll(h.Title,0,Day,208,portions),rural));
            foreach(var p in h.Members)
            {
                p.Stay(1150,Duty.Household,"Finish the day's chores");
                p.Stay(1195,Duty.Supper,supper);
                p.Stay(1250+Roll(h.Title,p.Index,Day,201,57),Duty.Rest,"Time with the household");
                p.Stay(1440,Duty.Sleep,"Rest for tomorrow");
                int travel=p.Agenda.Where(e=>e.Walking).Sum(e=>e.End-e.Start);
                p.Fatigue=Math.Clamp(p.Fatigue+travel/5+Math.Min(h.Hungry,3)*5-12,0,100);
            }
        }
        Spoiled=Math.Max(0,Stock-mouths*4);
        Stock-=Spoiled;
    }
}
