namespace Strata.Simulation.Millennium;

public enum Facility { Cemetery, Church, Hospital, Bank, Library, Tavern, Shop, Camp, School }
public enum BuildingEvent { Founded, Extended, Fire, Restored, Closed, Reopened, Annexed, War, Disaster }
public enum ServiceState { Open, Vacant, Damaged }
public readonly record struct BuildingChange(int Year,int Size,ServiceState State,BuildingEvent Reason);
public readonly record struct Building(int Id,Facility Kind,int Plot,int Slot,int Village,int Founded,
    int Changed,int Size,ServiceState State,BuildingEvent Reason)
{
    public int Capacity=>Places(Kind,Size);
    public int Available=>State==ServiceState.Open?Capacity:0;
    public static int Places(Facility kind,int size)
    {
        if(size<=0)return 0;
        int scale=size switch {1=>1,2=>3,3=>8,4=>18,_=>36};
        return scale*(kind switch {
            Facility.Cemetery=>750,Facility.Church=>150,Facility.Hospital=>8,Facility.Bank=>160,
            Facility.Library=>120,Facility.Tavern=>12,Facility.Shop=>6,Facility.Camp=>45,_=>28});
    }
    public static string Unit(Facility kind)=>kind switch {
        Facility.Cemetery=>"grave spaces",Facility.Church=>"worshippers",Facility.Hospital=>"beds",
        Facility.Bank=>"accounts",Facility.Library=>"volumes",Facility.Tavern=>"guest beds",
        Facility.Shop=>"retail stalls",Facility.Camp=>"troops",_=>"pupils"};
}
public readonly record struct VillageCensus(int People,int Graves,int Spent,int Treated,int PartOfCity);
public sealed class ServiceYear
{
    public int Spent,Upkeep,Work,Opened,Expanded,Repaired,Lost,Graves,Overflow,Admissions,DeathsAvoided;
    public int Pupils,Readers,Watch,Jobs,Accounts,Guests,Stalls,Active,RuralPupils,RuralCarriers;
    public int[] Capacity {get;}=new int[9];
    public int Supply(Facility f)=>Capacity[(int)f];
}
public sealed partial class CityLedger
{
    public ServiceYear? Services;
}

public sealed partial class EmpireHistory
{
    public bool BuildingsEnabled {get;}
    private sealed partial class Town
    {
        internal WorksBook? Services;
    }
    private sealed class SiteRecord(int id,Facility kind,int plot,int slot,int village,int since)
    {
        internal readonly int Id=id,Founded=since,Village=village;
        internal int Plot=plot,Slot=slot,Annexed,Idle;
        internal readonly Facility Kind=kind;
        internal readonly List<BuildingChange> Events=[new(since,1,ServiceState.Open,BuildingEvent.Founded)];
        internal BuildingChange Last=>Events[^1];
        internal int Supply=>Last.State==ServiceState.Open?Building.Places(Kind,Last.Size):0;
        internal void Change(int date,int size,ServiceState state,BuildingEvent reason)
            =>Events.Add(new(date,size,state,reason));
        internal Building At(int date)
        {
            int n=Events.Count-1;
            while(n>0 && Events[n].Year>date)n--;
            var b=Events[n];
            bool villageView=Village>=0 && (Annexed==0 || date<Annexed);
            return new(Id,Kind,villageView?-1:Plot,villageView?(int)Kind:Slot,Village,Founded,
                b.Year,b.Size,b.State,b.Reason);
        }
    }
    private sealed class RuralBook
    {
        internal readonly SiteRecord?[] Sites=new SiteRecord?[9];
        internal readonly int[] People=new int[Duration],Graves=new int[Duration];
        internal readonly ushort[] Spent=new ushort[Duration],Treated=new ushort[Duration];
        internal int Annexed,Role,Custom;
        internal int Capacity(Facility f)=>Sites[(int)f]?.Supply??0;
    }
    private sealed class WorksBook
    {
        internal readonly RuralBook[] Villages=Enumerable.Range(0,EmpireHistory.Villages).Select(_=>new RuralBook()).ToArray();
        internal readonly List<SiteRecord> Sites=[],Urban=[];
        internal readonly int[] Lots=new int[Plots];
        internal readonly int[] Demand=new int[9];
        internal int RuralCost,Graves,TempleCount,RuralPupils,RuralCarriers;
        internal SiteRecord Add(Facility kind,int plot,int village,int date)
        {
            var s=new SiteRecord(Sites.Count,kind,plot,plot<0?(int)kind:Lots[plot]++,village,date);
            Sites.Add(s);
            if(plot>=0)Urban.Add(s);else Villages[village].Sites[(int)kind]=s;
            return s;
        }
    }
    private WorksBook Register(int city)=>towns[city].Services??throw new InvalidOperationException("Enable buildings");
    public Building[] Buildings(int city,int year,int village=-1)
    {
        if(year<1 || year>Duration || village< -1 || village>=Villages)throw new ArgumentOutOfRangeException();
        var book=Register(city);
        if(village>=0)
        {
            var r=book.Villages[village];
            if(r.Annexed>0 && year>=r.Annexed)return [];
            return r.Sites.OfType<SiteRecord>().Where(s=>s.Founded<=year).Select(s=>s.At(year)).ToArray();
        }
        return book.Urban.Where(s=>s.Founded<=year && s.Annexed<=year).Select(s=>s.At(year)).ToArray();
    }
    public BuildingChange[] BuildingHistory(int city,int id,int year)
        =>Register(city).Sites[id].Events.Where(e=>e.Year<=year).ToArray();

    public VillageCensus Village(int city,int village,int year)
    {
        var r=Register(city).Villages[village];int j=year-1;
        return new(r.People[j],r.Graves[j],r.Spent[j],r.Treated[j],r.Annexed<=year?r.Annexed:0);
    }
    public string VillageRole(int city,int v)=>Register(city).Villages[v].Role switch {
        0=>"Road junction",1=>"Market village",2=>"Border post",3=>"Religious house",4=>"River landing",_=>"Farming village"};
    private void StartBuildings(Town t,int city)
    {
        var book=t.Services=new WorksBook();
        for(int j=0;j<Villages;j++)
        {
            var r=book.Villages[j];
            r.Role=j<5?j:Roll(0,city,81100+j,14);
            r.Custom=Roll(0,city,82700+j,100);
        }
    }
    private void Absorb(Town t,int village,int plot,int year)
    {
        var book=t.Services!;
        var r=book.Villages[village];r.Annexed=year;
        book.Graves+=r.Graves[year-1];
        foreach(var s in r.Sites)
        {
            if(s==null)continue;
            s.Plot=plot;s.Slot=book.Lots[plot]++;s.Annexed=year;
            s.Change(year,s.Last.Size,s.Last.State,BuildingEvent.Annexed);
            book.Urban.Add(s);
        }
    }
}
