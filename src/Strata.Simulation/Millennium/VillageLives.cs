using System.Text.Json.Serialization;

namespace Strata.Simulation.Millennium;

public enum Evidence { Register, Personal, Family }
public sealed record LifeNote(int Year,int Day,string Kind,string Text,Evidence Source,int? Other=null);
public sealed record LifeYear(int Year,int Home,string Trade,int[] Household,int WorkDays,int StudyDays,
    int SickDays,int HungryDays,int Visits,int FieldDays,int CoinsAtDawn,int CoinsAtClose,int Practice,
    Character? Character=null,string[]? Voice=null);
public sealed record VillageYear(int Year,int Opening,int Births,int Deaths,int Closing,int Weddings,
    int Homes,int HungryDays,int Shared,int FieldDays,int CropIndex,int FoodSupply,int Relief,int CommonPurse);
public sealed record PersonHistory(int Id,string Name,bool Female,int Born,int? Mother,int? Father,Outlook Temperament)
{
    // Only the research archive exposes unrealised potential. Dialogue sees the current expression.
    public Potential Latent {get;init;}
    // Older saved diaries have no appearance record.
    public HumanGenome? Genome {get;init;}
    internal Origin Roots;
    internal Disposition Nature=null!;
    [JsonInclude] public int? Died {get;internal set;}
    public List<LifeYear> Years {get;init;}=[];
    public List<LifeNote> Notes {get;init;}=[];
    internal int Home,Partner,LastBirth=-100,LostPartner=-100,Practice,Fatigue,SickDays,Shift;
    internal Occupation Job;
    internal HashSet<int> Ancestors=[];
    internal void Note(int year,string kind,string text,int? other=null,Evidence source=Evidence.Personal,int day=1)=>
        Notes.Add(new(year,day,kind,text,source,other));
    // Only dated, attributed recollections may cross the boundary into dialogue.
    public LifeNote[] Recall(int year,int day,int limit=24)
    {
        if(day<1 || day>360 || year<1 || year<Born || year>Years[^1].Year || limit is <1 or >100)
            throw new ArgumentOutOfRangeException(nameof(year),"Choose a date within this recorded life.");
        var known=Notes.Where(n=>n.Source!=Evidence.Register && n.Year-Born>=3 &&
            (n.Year<year || n.Year==year && n.Day<=day)).ToArray();
        var ties=known.Where(n=>n.Kind is "Family" or "Partner" or "Marriage" or "Child born" or "Bereavement" or "Move")
            .TakeLast(limit/2).ToArray();
        var recent=known.Reverse().Except(ties).DistinctBy(n=>(n.Kind,n.Other)).Take(limit-ties.Length);
        return ties.Concat(recent).OrderBy(n=>n.Year).ThenBy(n=>n.Day).ToArray();
    }
}

public sealed partial class VillageLives
{
    public const int Valley=6;
    public const int FoundingHomes=75;
    private sealed class Holding(int id,Entrance door,int means)
    {
        internal readonly int Id=id,Means=means;
        internal readonly Entrance Door=door;
        internal readonly List<PersonHistory> Members=[];
        internal int Coins,Food,Hungry,Debt,Condition=93;
    }
    private readonly List<Holding> cottages=[];
    private readonly List<PersonHistory> people=[];
    private readonly List<VillageYear> census=[];
    private readonly Dictionary<(int,int),int> trust=[];
    private readonly EmpireHistory world;
    private readonly WalkingPlan roads;
    private readonly Random random;
    private int stock,poorBox;
    private int year;
    private int births,weddings;
    public Dictionary<string,int> MissedMeals {get;}=[];
    public int Seed=>world.Seed;
    public IReadOnlyList<PersonHistory> People=>people;
    public IReadOnlyList<VillageYear> Census=>census;
    private IEnumerable<PersonHistory> Alive=>people.Where(p=>p.Died==null);
    private PersonHistory ById(int id)=>people[id-1];
    private Holding House(PersonHistory p)=>cottages[p.Home-1];
    private static readonly string[] Surnames=("Rush Bell Lark Goodwin Cooper Holt Crow Dale Field Wren Wick Oak Brook Clay Moss Ash Wood Ford Fox Weaver Reed Flint Shaw Stone Cross West Pike Marsh Tanner Green Thorne Black Fell Hart Long Finch Frost Dyer Baker Miller Weaver Nash Lake Birch Greene Cole Page Key Hay Crane North Westley Quill Hill Turner Poole Grove Pearce Rye Ward Hall Garth Wells Smith Carr Lane Woodruff Drake Hawke May Swan Porter Down Vale Shawley Hale Holtby").Split(' ');
    private static readonly string[] Women="Alys Nell Mae Elin Ada Willa Joan Hester Tess Rowan Bryn Bess Edith Maud Anne Rose Agnes Mira Grace Marian Lettice Fenna Gwen Alice Sage Lysa Eliza Hannah Linet Sara".Split(' ');
    private static readonly string[] Men="Bran Edric Isen Tomas Oren William Hugo Edmund Adam Ellis Alwin Henry Daniel Gilbert Kit Ralph Simon Walter Elias Martin Leon Rowan Theo Soren Jonas Oswin Abel Hugh Jack Ben".Split(' ');
    private Occupation Trade()=>random.Next(16) switch {
        <8=>Occupation.Farmer,8 or 9=>Occupation.Labourer,10=>Occupation.Carrier,11=>Occupation.Joiner,
        12=>Occupation.Weaver,13=>Occupation.Potter,14=>Occupation.Baker,_=>Occupation.Merchant};
    private PersonHistory Add(Holding h,int born,bool female,string surname,PersonHistory? mother=null,PersonHistory? father=null)
    {
        var names=female?Women:Men;
        int first=random.Next(names.Length);
        while(h.Members.Any(p=>p.Name==names[first]+" "+surname))first=(first+1)%names.Length;
        var p=new PersonHistory(people.Count+1,names[first]+" "+surname,female,born,mother?.Id,father?.Id,
            new((Ambition)random.Next(6),random.Next(1,4),random.Next(1,4)))
        {
            Home=h.Id,Job=father?.Job??Trade(),Shift=random.Next(3),
            Latent=Exceptional.Draw(world.Seed,people.Count+1),
            Genome=mother?.Genome is {} mGenes && father?.Genome is {} fGenes
                ? HumanGenome.Child(world.Seed,people.Count+1,mGenes,fGenes)
                : HumanGenome.Founder(world.Seed,people.Count+1,world.Sites[Valley],h.Door.Point)
        };
        // A new family gets its own key even if it occupies a vacated cottage.
        int line=mother!=null && father!=null
            ? mother.Roots.Family==father.Roots.Family?mother.Roots.Family:unchecked(-mother.Id*65537-father.Id)
            : h.Id;
        p.Roots=Origin.Address(roads,h.Door,line);
        p.Nature=p.Roots.Create(p.Id,mother?.Nature,father?.Nature);
        foreach(var parent in new[]{mother,father})
        {
            if(parent==null)continue;
            p.Ancestors.Add(parent.Id);
            if(parent.Mother is int m)p.Ancestors.Add(m);
            if(parent.Father is int f)p.Ancestors.Add(f);
        }
        people.Add(p);h.Members.Add(p);
        return p;
    }

    public VillageLives(int seed,int years)
    {
        if(years is <1 or >EmpireHistory.Duration)throw new ArgumentOutOfRangeException(nameof(years));
        random=new Random(seed);
        world=new(seed,society:new Customs(),walking:true,throughYear:years,climate:true);
        roads=world.Walks(Valley,1);
        // A frontage represents several addresses sharing one public entrance.
        var gates=roads.Doors.Where(d=>d.Home).ToArray();
        var slots=gates.SelectMany(g=>Enumerable.Range(g.First,g.Last-g.First+1)
            .Select(n=>(Door:g with {First=n,Last=n},Order:n-g.First))).OrderBy(x=>x.Order).ToArray();
        if(slots.Length<FoundingHomes)throw new InvalidOperationException("Too few addresses in the opening survey");
        for(int i=0;i<slots.Length;i++)cottages.Add(new(i+1,slots[i].Door,random.Next(30,76)));
        for(int i=0;i<FoundingHomes;i++)
        {
            var h=cottages[i];
            string name=Surnames[i];
            int age=random.Next(23,45);
            var father=Add(h,1-age-random.Next(0,6),false,name);
            var mother=Add(h,1-age,true,name);
            father.Partner=mother.Id;mother.Partner=father.Id;
            if(i%5<2)Add(h,1-random.Next(56,74),i%2==0,name);
            int childAge=random.Next(3,Math.Min(18,age-18)+1);
            for(int k=0;k<(i%5<3?2:1);k++)
            {
                var child=Add(h,1-childAge,random.Next(2)==0,name,mother,father);
                childAge=Math.Max(0,childAge-random.Next(2,5));
                mother.LastBirth=child.Born;
            }
            h.Food=h.Members.Count*(2+h.Means/16);h.Coins=h.Means/4;
            foreach(var p in h.Members)
            {
                p.Note(1,"Census",$"Recorded at house {h.Id}, aged {1-p.Born}.",source:Evidence.Register);
                if(p.Partner!=0)p.Note(1,"Partner","Sharing a home with "+ById(p.Partner).Name+".",p.Partner);
            }
        }
    }

    private void Move(PersonHistory p,Holding dest,string reason)
    {
        var from=House(p);if(from==dest)return;
        int coins=from.Coins/from.Members.Count,food=from.Food/from.Members.Count;
        from.Coins-=coins;dest.Coins+=coins;from.Food-=food;dest.Food+=food;
        from.Members.Remove(p);dest.Members.Add(p);p.Home=dest.Id;
        p.Note(year,"Move",$"Moved from house {from.Id} to {dest.Id}. "+reason);
    }
    private void Families()
    {
        foreach(var empty in cottages.Where(h=>h.Members.Count==0 && h.Debt>0))empty.Debt=0;
        foreach(var h in cottages.Where(h=>h.Members.Count>0 && h.Members.All(p=>year-p.Born<18)).ToArray())
        {
            var dest=cottages.Where(x=>x.Members.Any(p=>year-p.Born>=18))
                .OrderByDescending(x=>x.Members.Any(p=>h.Members.Any(c=>p.Ancestors.Overlaps(c.Ancestors))))
                .ThenBy(x=>x.Members.Count).FirstOrDefault();
            if(dest!=null)foreach(var p in h.Members.ToArray())Move(p,dest,"Taken in by "+dest.Members[0].Name+".");
        }
        foreach(var p in Alive)
        {
            if(year-p.Born==13)
            {
                var teacher=House(p).Members.FirstOrDefault(m=>year-m.Born>=18);
                p.Job=teacher!=null && random.Next(4)!=0?teacher.Job:Trade();
                p.Note(year,"Apprenticeship",$"Began learning the trade of a {p.Job.ToString().ToLowerInvariant()}.");
            }
            if(year-p.Born==18)p.Note(year,"Trade",$"Started adult work as a {p.Job.ToString().ToLowerInvariant()}.");
        }
        var singles=Alive.Where(p=>p.Partner==0 && year-p.Born is >=18 and <=52 && year-p.LostPartner>=2).ToArray();
        foreach(var a in singles.Where(p=>p.Female && year-p.Born<44).OrderBy(_=>random.Next()))
        {
            if(random.NextDouble()>(year-a.Born<21?.12:.34))continue;
            var b=singles.Where(p=>!p.Female && p.Partner==0 && p.Home!=a.Home && Math.Abs(a.Born-p.Born)<=13 &&
                !p.Ancestors.Contains(a.Id) && !a.Ancestors.Contains(p.Id) && !a.Ancestors.Overlaps(p.Ancestors))
                .MinBy(p=>Math.Abs(p.Born-a.Born)+random.Next(12)+(p.Temperament.Goal==a.Temperament.Goal?0:2));
            if(b==null)continue;
            var left=House(a);var right=House(b);
            var home=left.Members.Count==1?left:right.Members.Count==1?right:
                cottages.FirstOrDefault(h=>h.Members.Count==0)??(left.Members.Count<=right.Members.Count?left:right);
            a.Partner=b.Id;b.Partner=a.Id;weddings++;
            foreach(var (p,spouse) in new[]{(a,b),(b,a)})
            {
                p.Note(year,"Marriage","Married "+spouse.Name+".",spouse.Id);
                var dependants=House(p).Members.Where(c=>year-c.Born<18 && (c.Mother==p.Id || c.Father==p.Id)).ToArray();
                Move(p,home,"Set up a married household.");
                foreach(var c in dependants)Move(c,home,"Moved with "+p.Name+".");
            }
        }
        foreach(var a in Alive.Where(p=>p.Female && p.Partner!=0 && year-p.Born is >=19 and <=41 && year-p.LastBirth>=2).ToArray())
        {
            var h=House(a);var b=ById(a.Partner);
            double chance=(year-a.Born<35?.31:.17)*(h.Hungry>0?.52:1)*(h.Members.Count>6?.5:1);
            if(random.NextDouble()>chance)continue;
            var child=Add(h,year,random.Next(2)==0,b.Name.Split(' ')[^1],a,b);
            births++;a.LastBirth=year;
            child.Note(year,"Birth",$"Born in house {a.Home} to {a.Name} and {b.Name}.",source:Evidence.Register);
            foreach(var p in new[]{a,b})p.Note(year,"Child born","My child "+child.Name+" was born.",child.Id);
        }
    }
}
