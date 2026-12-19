namespace Strata.Simulation;

// A holding is a family-run farm with dependent households. Land stays put
// when a dependent household seeks a tenancy in town.
public readonly record struct HoldingYear(int Opening,int Sales,int Tools,int Closing,int Fertility,int Life,int Harvest)
{
    public bool Balanced=>Opening+Sales==Closing+Tools*4 && Closing>=0 && Life>=0;
}
public sealed record FarmDistrict(int Province,int District,int People,int Harvest,int Reserved,
    int Loaded,int Opening,int Sales,int Tools,int Closing,int Resting,HoldingYear[] Holdings)
{
    public bool Balanced=>Opening+Sales==Closing+Tools*4 && Closing>=0 && Reserved+Loaded<=Harvest;
}
public readonly record struct Move(int Province,int Holding,CityRole City,int Household,int People)
{
    public bool ToCity=>People>0;
}
public sealed record RegionalYear(IndustryYear[] Towns,FarmDistrict[] Farms,Move[] Moves,ToolPriority Rule)
{
    public IndustryYear At(CityRole role)=>Towns[(int)role];
    public bool Balanced=>Towns.All(t=>t.Balanced) && Farms.All(f=>f.Balanced) &&
        Towns.Sum(t=>t.Exports)==Farms.Sum(f=>4*f.Tools) && Towns.Sum(t=>t.GrainCost)==Farms.Sum(f=>f.Sales);
}

internal sealed class RuralHoldings
{
    private struct Farm
    {
        internal int Cash,Fertility,Life,Harvest,Spent,Soil;
    }
    private readonly Farm[] farms;
    private readonly int serial;
    private int year,opening,tools,crop,workers,rest;
    internal int Count=>farms.Length;
    internal bool WantsWork(int index,int roll)=>roll%100<(farms[index].Cash<14?85:farms[index].Life==0?69:52);
    internal RuralHoldings(int seed,int district,int count)
    {
        serial=district;
        farms=new Farm[count];
        var r=new Random(seed^district*7919);
        for(int i=0;i<count;i++)
            farms[i]=new(){Cash=r.Next(6,17),Fertility=r.Next(75,101),Life=r.Next(0,7),Soil=r.Next(89,112)};
    }
    internal int Grow(int people,double yield,int[] reach,LocalIndustry[] buyers,int[] quota)
    {
        year++;
        workers=people;opening=tools=crop=rest=0;
        int n=Count;
        for(int step=0;step<n;step++)
        {
            int i=(step+year*37)%n;
            ref var f=ref farms[i];
            opening+=f.Cash;f.Spent=0;
            if(f.Life>0)f.Life--;
            if(f.Life==0 && f.Cash>=4+(100-f.Fertility)/8)
            {
                for(int j=0;j<3;j++)
                {
                    int city=(year+i+j)%3;
                    if(quota[city]==0 || serial/3>=reach[city] || buyers[city].ToolStock==0)continue;
                    if(buyers[city].SellTools(1,true)==0)continue;
                    quota[city]--;f.Life=6;f.Cash-=4;f.Spent=1;tools++;break;
                }
            }
            // Rotate a depleted strip, sacrificing this year's saleable grain.
            bool fallow=f.Fertility<75+(f.Cash>=8?7:0);
            if(fallow)rest++;
            int land=f.Soil+(f.Life>0?6:0)+(f.Fertility-86)/3-(fallow?13:0);
            int mouths=people/n+(i<people%n?1:0);
            f.Harvest=(int)(mouths*yield*land/100);
            crop+=f.Harvest;
            f.Fertility=Math.Clamp(f.Fertility+(fallow?13:f.Life>0?-2:-4),60,100);
        }
        return crop;
    }
    internal FarmDistrict Settle(int loaded,int paid)
    {
        int prior=0,sum=0;
        var history=new HoldingYear[Count];
        for(int i=0;i<Count;i++)
        {
            ref var f=ref farms[i];
            sum+=f.Harvest;
            int due=(int)((long)sum*paid/Math.Max(1,crop));
            int start=f.Cash+4*f.Spent;
            f.Cash+=due-prior;
            history[i]=new(start,due-prior,f.Spent,f.Cash,f.Fertility,f.Life,f.Harvest);
            prior=due;
        }
        return new(serial/3+1,serial%3+1,workers,crop,Math.Min(crop,workers*15),loaded,opening,paid,
            tools,opening+paid-tools*4,rest,history);
    }
}

// Each applicant ranks towns using wages, contacts, crowded housing and
// access to grain routes. Applications are exclusive, including during wars.
internal sealed class SettlementRoll(int seed)
{
    private readonly record struct Petition(int Province,int Holding);
    private readonly List<Petition>[] queue=[[],[],[]];
    private readonly Occupation[][] next=[[],[],[]];
    private readonly List<Move> transfers=[];
    private int year;
    private readonly Random choices=new(seed^0x582791);
    internal Occupation[] Start(int city,int people)
    {
        var roster=next[city];
        if(roster.Length==0)
        {
            roster=new Occupation[Census.Count(people)];
            for(int i=0;i<roster.Length;i++)roster[i]=new(100000+i,0,0,0,0,0,0);
        }
        return roster;
    }

    internal void Apply(CountryAllocation[] buyers,LocalIndustry[] industry,int[] population,
        RuralHoldings[] land,int[] reach,bool blocked)
    {
        year++;
        transfers.Clear();
        var scores=new int[3];
        for(int k=0;k<3;k++)
        {
            queue[k].Clear();
            scores[k]=industry[k].Appeal+Math.Min(6,industry[k].Openings/10)
                -(industry[k].Homes.Length>22000?4:0);
        }
        int count=buyers[0].Provinces;
        int total=buyers[0].Rural/90;
        int[] applied=new int[count];
        // Select a distinct set of holdings in each province, limited by its
        // population. A farm may send one petition per year.
        for(int step=0;step<land.Length && total>0;step++)
        {
            int j=(step+year*7)%land.Length,p=j/3;
            if(p>=count)continue;
            var district=land[j];
            int n=district.Count,first=choices.Next(n);
            int quota=Math.Min((population[p]+269)/270,population[p]/45-applied[p]);
            for(int offset=0;offset<n && quota>0 && total>0;offset++)
            {
                int i=(first+offset)%n;
                if(!district.WantsWork(i,choices.Next(100)))continue;
                int pick=-1,high=int.MinValue;
                for(int k=0;k<3;k++)
                {
                    int score=scores[k]+choices.Next(28)+(p<reach[k]?4:0)
                        -(blocked && k==0?8:0)-queue[k].Count*2800/Math.Max(1000,buyers[k].Rural);
                    if(score>high){high=score;pick=k;}
                }
                int people=Math.Min(Math.Min(quota,total),4);
                queue[pick].Add(new(p+1,1+i+(j%3)*1000));
                buyers[pick].Migrants+=people;total-=people;quota-=people;applied[p]+=people;
            }
        }
        // A partial first lease and a partial last lease can each take a
        // petition. Reserve two petitions so no household is ever used twice.
        foreach(var b in buyers)b.Migrants=Math.Max(0,b.Migrants-8);
    }
    internal Move[] Settle(IndustryYear[] industries,CityYear[] rows,int[,] ledger)
    {
        for(int city=0;city<3;city++)
        {
            var c=rows[city];
            var old=industries[city].Homes;
            int count=Census.Count(c.NextPeople);
            var roster=next[city]=new Occupation[count];
            Array.Copy(old,roster,Math.Min(count,old.Length));
            for(int i=old.Length;i<roster.Length;i++)roster[i]=new((year+1)*100000+i,0,0,0,0,0,0);
            int natural=c.People+c.Civic.Births-c.Civic.Deaths;
            int begin=Math.Min(natural,c.NextPeople),end=Math.Max(natural,c.NextPeople);
            int pos=0;
            var rehoused=new HashSet<int>();
            for(int person=begin;person<end;)
            {
                int slot=Census.Count(person+1)-1;
                int number=Math.Min(end,Census.Start(slot+1))-person;
                bool arriving=c.NetMigration>0;
                var home=arriving?roster[slot]:old[Math.Min(slot,old.Length-1)];
                if(!arriving && slot>=count && number==Census.Size(slot) && count>1)
                {
                    // A displaced family can take a room vacated by a more
                    // vulnerable family. Equal-size exchanges conserve beds.
                    int Risk(Occupation h)=>(h.Carrier==0 && h.Firm==0?7:0)+
                        (h.Province!=0 && h.Province<=ledger.GetLength(0)?3:0)-
                        Math.Min(4,h.Practice/3)+choices.Next(4);
                    int best=Risk(home),leave=-1;
                    for(int trial=0;trial<18;trial++)
                    {
                        int i=choices.Next(count-1);
                        if(Census.Size(i)!=number || rehoused.Contains(i))continue;
                        int score=Risk(roster[i]);
                        if(score>best){best=score;leave=i;}
                    }
                    if(leave>=0)
                    {
                        (home,roster[leave])=(roster[leave],home);
                        rehoused.Add(leave);
                    }
                }
                int p=home.Province,holding=home.Holding;
                if(arriving)
                {
                    var origin=queue[city][pos++];
                    p=origin.Province;holding=origin.Holding;
                    if(slot>=old.Length)roster[slot]=home with {Province=(byte)p,Holding=(ushort)holding};
                }
                else if(p==0 || p>ledger.GetLength(0))
                {
                    p=1+choices.Next(ledger.GetLength(0));holding=0;
                }
                int signed=arriving?number:-number;
                transfers.Add(new(p,holding,(CityRole)city,home.Id,signed));
                ledger[p-1,city]+=signed;
                person+=number;
            }
        }
        return transfers.ToArray();
    }
}
