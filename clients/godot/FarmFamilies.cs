using System;
using System.Linq;
using System.Collections.Generic;
using Godot;

internal sealed partial class FarmValley
{
    // Lots describe buildable sites. Only the annual register exposes buildings and residents.
    internal sealed record Member(string Family,int Site,string Description,int Id,string Name,
        int Age,int Partner,int ParentA,int ParentB)
    {
        internal bool Worker=>Age is >=16 and <=65;
    }
    internal sealed record Roll(Lot?[] Sites,int[] People,Member[] Members,int Families,int Homes,int Empty,
        int Born,int Died,int Arrived,int Left,int Built,int Extensions,float Budget,string[] Events)
    {
        internal int Count=>People.Length;
        internal int HungerDeaths {get;init;}
        internal int HungerDepartures {get;init;}
        internal bool UnderCharter {get;init;}
        internal int Buildings=>Sites.Count(s=>s.HasValue);
    }
    internal readonly Roll[] History;
    internal readonly List<(int Year,int Site,string News)> Chronicle=[];
    private sealed class Villager(int id,string name,string family,int born,bool mother,int site,
        Villager? parentA,Villager? parentB)
    {
        internal readonly int Id=id,Born=born;
        internal readonly string Name=name, Family=family;
        internal readonly bool Mother=mother;
        internal readonly Villager? A=parentA,B=parentB;
        internal Villager? Partner;
        internal int Site=site, LastBirth=-100;
        internal string Full=>Name+" "+Family;
        internal string Description(int y)=>$"{Full} · {y-Born}"+(Partner==null?"":" · married");
        internal bool Close(Villager p)
        {
            // Shared parents, siblings, ancestors and first cousins.
            Villager?[] kin=[this,A,B,A?.A,A?.B,B?.A,B?.B];
            return new[]{p,p.A,p.B,p.A?.A,p.A?.B,p.B?.A,p.B?.B}.Any(q=>q!=null && kin.Contains(q));
        }
    }
    private sealed class CottageSite
    {
        internal int Built,EmptySince,Rooms,LastWork,AgeLimit;
        internal string Family="";
    }
    private sealed partial class Community(FarmValley valley)
    {
        private readonly Random random=new(valley.Seed^0x5D731A);
        private readonly List<Villager> living=[];
        internal readonly HashSet<int> Deaths=[];
        private readonly CottageSite[] sites=valley.Lots.Select(_=>new CottageSite()).ToArray();
        private readonly List<string> notices=[];
        private int y,nextId,clan,births,deaths,inward,outward,builds,extensions;
        private int hungerDeaths,hungerDepartures;
        private static readonly string[] given=["Ari","Lin","Tavi","Ena","Fen","Jori","Kira","Mara","Rian","Sera","Ren","Ira","Oswin","Lena","Dara","Toma","Emil","Neli","Bren","Hale","Mira","Perrin","Isla","Erin","Cole","Ada","Pia","Rory","Nico","Linnet","Syl","Oren","Amel","Bela","Cora","Edan"];
        private static readonly string[] names=["Reed","Rowan","Brook","Vale","Thorne","Ash","Finch","Gray","West","Dale","Moss","Wood","Clay","Bell","Lark","Hill","Birch","Ford","Willow","Wren","Alder","Fenn","Holt","Marsh","Elm","Hart","Ward","Hare","Wells","Shaw","Lake","Crow"];
        private string Family()
        {
            int n=clan++;
            string root=names[(n+valley.Seed)%names.Length];
            if(n<names.Length)return root;
            string prefix=names[(n/names.Length-1)%names.Length];
            return prefix+root.ToLowerInvariant();
        }
        private Villager Add(int site,int age,string family,bool mother,Villager? a=null,Villager? b=null)
        {
            string first=given[random.Next(given.Length)];
            string shortName=first;
            for(int j=0;living.Any(p=>p.Family==family&&p.Name==first);j++)
                first=shortName+" "+given[(nextId+j)%given.Length]+(j<given.Length?"":" "+given[j/given.Length]);
            var p=new Villager(++nextId,first,family,y-age,mother,site,a,b);
            living.Add(p);return p;
        }
        private void Note(int i,string news)
        {
            valley.Chronicle.Add((y,i,news));
            notices.Add(news);
        }
        private WorksYear Works=>valley.Works[y-1];
        private bool Build(int i)
        {
            if(!Works.Frame(Hall))return false;
            var s=sites[i];var h=valley.Lots[i].House;
            s.Built=s.LastWork=y;s.EmptySince=0;
            s.AgeLimit=55+(i*61+y*7+valley.Seed)%43;
            s.Rooms=0;
            builds++;
            Note(i,$"{h.Kind} {i+1} built.");
            return true;
        }
        private void Found(int i,bool arrival)
        {
            var s=sites[i];
            if(s.Built==0 && !Build(i))return;
            string family=Family();
            int age=random.Next(24,40);
            var a=Add(i,age,family,true);var b=Add(i,age+random.Next(-3,7),family,false);
            a.Partner=b;b.Partner=a;
            int children=arrival?random.Next(0,3):Math.Clamp(valley.Lots[i].House.Residents.Length-2,1,4);
            for(int j=0;j<children;j++)
            {
                var child=Add(i,Math.Min(age-19,j*3+random.Next(3)),family,random.Next(2)==0,a,b);
                a.LastBirth=Math.Max(a.LastBirth,child.Born);
            }
            if(arrival)inward+=2+children;
            Note(i,$"The {family} family settled at {i+1}.");
        }
        private IEnumerable<int> Addresses()=>Enumerable.Range(0,sites.Length)
            .Where(i=>valley.Lots[i].House.Kind=="Home");
        private int Room(Vector2 near)
        {
            // Allow an empty property a survey and repair season before reuse.
            return Addresses().Where(i=>sites[i].Built==0 || sites[i].EmptySince>0 && y-sites[i].EmptySince>=2)
                .Where(i=>living.All(p=>p.Site!=i))
                .OrderBy(i=>valley.Lots[i].At.DistanceTo(near)+i*3.5f+(sites[i].Built==0?145:0))
                .FirstOrDefault(-1);
        }
        private void Move(Villager p,int i)
        {
            if(p.Site==i)return;
            int old=p.Site;
            p.Site=i;
            Note(old,$"{p.Full} moved to {i+1}.");
            foreach(var kid in living.Where(k=>k.Site==old && y-k.Born<18 && (k.A==p||k.B==p)))
                kid.Site=i;
        }
        private void Advance(float support)
        {
            var previous=valley.Food[y-2];
            // The harvest closing one year changes the next census. A single
            // bad season and a succession of lean winters have different risks.
            float gap=1-previous.Fed;
            float stress=Math.Clamp((gap-.1f)*(.55f+.22f*Math.Min(4,previous.LeanYears)),0,1);
            var families=living.Select(p=>p.Family).Distinct().ToArray();
            foreach(var p in living.ToArray())
            {
                int age=y-p.Born;
                double chance=age switch{<=2=>.021,<16=>.003,<48=>.004,<60=>.014,<72=>.047,<85=>.125,<96=>.29,_=>1};
                double roll=random.NextDouble();
                double extra=stress*stress*(age is <6 or >60?.31:.145);
                if(roll>=chance+extra)continue;
                bool hungry=roll>=chance;
                if(hungry)hungerDeaths++;
                if(p.Partner!=null)p.Partner.Partner=null;
                living.Remove(p);deaths++;Deaths.Add(p.Id);
                Note(p.Site,hungry?$"{p.Full} died at {age} after food shortages.":$"{p.Full} died at {age}.");
            }
            // Young dependants stay with relatives, then another inhabited home.
            foreach(var child in living.Where(k=>y-k.Born<18).ToArray())
            {
                if(living.Any(a=>a.Site==child.Site&&y-a.Born>=18))continue;
                var host=living.Where(a=>y-a.Born>=18).OrderByDescending(a=>a.Family==child.Family)
                    .ThenBy(a=>living.Count(b=>b.Site==a.Site)).FirstOrDefault();
                if(host!=null)Move(child,host.Site);
            }
            // A poor run of harvests can displace an entire household together.
            if(stress>0 && living.Count>0)
            {
                // Families working the least productive land per person tend to leave first.
                var produced=new float[sites.Length];
                foreach(var f in valley.Parcels)
                {
                    int i=f.Register[y-2].Worker;
                    if(i>=0)produced[i]+=f.Years[y-2].Yield;
                }
                var groups=living.GroupBy(p=>p.Site).OrderBy(g=>produced[g.Key]/g.Count())
                    .ThenByDescending(g=>valley.Lots[g.Key].At.DistanceTo(valley.Lots[2].At)).ToArray();
                float pressure=groups.Length*stress*(previous.LeanYears<2?.075f:.23f);
                int departing=(int)(pressure+random.NextDouble());
                foreach(var group in groups.Take(departing))
                {
                    foreach(var person in group)
                    {
                        if(person.Partner!=null)person.Partner.Partner=null;
                        RecordExit(person);living.Remove(person);outward++;hungerDepartures++;
                    }
                    Note(group.Key,$"The household at {group.Key+1} left after poor harvests.");
                }
            }
            bool welcoming=previous.Fed>=.95f && previous.Stock>=Math.Max(1,previous.Need/12)
                && valley.Exchange(y-2).Link && living.Count>0;
            if(welcoming && random.NextDouble()<.025+.045*support+(living.Count<12?.12:0))
            {
                int place=Room(valley.Lots[2].At);
                if(place>=0)Found(place,true);
            }
            // New couples reuse empty cottages first. A sole adult can inherit a
            // parent's address. Competing adult siblings need their own site.
            var singles=living.Where(p=>p.Partner==null && y-p.Born is >=19 and <=46)
                .OrderBy(_=>random.Next()).ToArray();
            foreach(var p in singles)
            {
                if(p.Partner!=null||!living.Contains(p)||random.NextDouble()>.19)continue;
                var q=singles.FirstOrDefault(a=>a.Partner==null && a.Mother!=p.Mother &&
                    living.Contains(a)&&Math.Abs(a.Born-p.Born)<=12 && !a.Close(p));
                if(q==null && (!welcoming || random.NextDouble()>.32))continue;
                bool Inherit(Villager a)=>!living.Any(b=>b.Site==a.Site && b!=a && y-b.Born is >=18 and <58);
                bool CanShare(Villager a,Villager? partner)
                {
                    int added=partner?.Site==a.Site?0:1;
                    if(partner!=null)added+=living.Count(c=>c.Site!=a.Site&&y-c.Born<18&&(c.A==partner||c.B==partner));
                    return living.Count(b=>b.Site==a.Site)+added<=6 &&
                        living.Count(b=>b.Site==a.Site && b.Partner!=null)<=2;
                }
                int shared=CanShare(p,q)?p.Site:q!=null&&CanShare(q,p)?q.Site:-1;
                int place=Inherit(p)?p.Site:q!=null&&Inherit(q)?q.Site:
                    shared>=0 && (support<.5f || random.NextDouble()<.63)?shared:Room(valley.Lots[p.Site].At);
                if(place<0 && shared>=0)place=shared;
                if(place<0)
                {
                    if(y-p.Born<=34 && !living.Any(k=>y-k.Born<18&&(k.A==p||k.B==p)))
                    {
                        RecordExit(p);living.Remove(p);outward++;
                        Note(p.Site,$"{p.Full} left to seek a home elsewhere.");
                    }
                    continue;
                }
                if(sites[place].Built==0)
                {
                    if(builds>=1+living.Count/100||random.NextDouble()>.42+.58*support)continue;
                    if(!Build(place))continue;
                }
                if(q==null){q=Add(place,random.Next(20,33),Family(),!p.Mother);inward++;}
                Move(p,place);Move(q,place);p.Partner=q;q.Partner=p;
                Note(place,$"{p.Full} and {q.Full} married at {place+1}.");
            }
            foreach(var p in living.Where(a=>a.Mother&&a.Partner!=null).ToArray())
            {
                int age=y-p.Born;
                if(age>42||y-p.LastBirth<2||living.Count(a=>a.Site==p.Site)>=8)continue;
                float chance=(age<36?.28f:.14f)*support*support*Math.Max(0,1-1.5f*gap);
                if(random.NextDouble()>=chance)continue;
                var other=p.Partner!;
                string family=random.Next(2)==0?p.Family:other.Family;
                var baby=Add(p.Site,0,family,random.Next(2)==0,p,other);
                p.LastBirth=y;births++;
                Note(p.Site,$"{baby.Full} born to {p.Full} and {other.Full}.");
            }
            foreach(string f in families)
                if(!living.Any(p=>p.Family==f))Note(-1,$"No members of the {f} family remain in the village.");
        }
        internal Roll Step(int year,float support,bool route)
        {
            y=year; births=deaths=inward=outward=builds=extensions=0;
            notices.Clear();Deaths.Clear();hungerDeaths=hungerDepartures=0;
            if(y==1)
            {
                var homes=Addresses().ToArray();
                foreach(int i in homes.Take(Math.Max(4,(homes.Length+6)/7)))Found(i,false);
            }
            else if(living.Count==0)TryReturn(route);
            else
            {
                Advance(support);
                if(living.Count==0)Abandon();
            }
            int storage=living.Count==0?0:1+living.Count/38;
            var lots=new Lot?[sites.Length];
            int homesNow=0,vacant=0;
            for(int i=0;i<sites.Length;i++)
            {
                var s=sites[i];var lot=valley.Lots[i];var b=lot.House;
                var members=living.Where(p=>p.Site==i).OrderBy(p=>p.Born).ToArray();
                bool home=b.Kind=="Home";
                if(!home && storage>0) { storage--; if(s.Built==0)Build(i); }
                if(s.Built==0)continue;
                bool occupied=home?members.Length>0:living.Count>0;
                if(!occupied)
                {
                    if(s.EmptySince==0){s.EmptySince=y;Note(i,$"Home {i+1} stood empty.");}
                    if(y-s.EmptySince>=12)
                    {
                        Note(i,$"The abandoned house at {i+1} was dismantled.");
                        s.Built=0;s.Family="";
                        continue;
                    }
                    vacant++;
                }
                else if(!home)s.EmptySince=0;
                else
                {
                    homesNow++;
                    string family=members.GroupBy(p=>p.Family).OrderByDescending(g=>g.Count()).First().Key;
                    if(s.EmptySince!=0) Note(i,$"The {family} family restored home {i+1}.");
                    else if(s.Family!="" && s.Family!=family && !members.Any(a=>a.Family==s.Family))
                        Note(i,$"Home {i+1} passed from {s.Family} to {family}.");
                    s.EmptySince=0;s.Family=family;
                    int replacement=members.Length>=6?2:members.Length>=4?1:0;
                    if(y-s.Built>=s.AgeLimit && Works.Frame(Hall+new Wood(2*replacement,0,0)))
                    {
                        s.Built=s.LastWork=y;
                        s.AgeLimit=55+(i*61+y*7+valley.Seed)%43;
                        s.Rooms=replacement;
                        builds++;
                        Note(i,$"The {family} family rebuilt the old timber house at {i+1}.");
                    }
                    // A second couple needs privacy. Children can initially share the hall.
                    int needed=members.Length>=6 || members.Count(p=>p.Partner!=null)>=4 ? 2 :
                        members.Length>=4 ? 1 : 0;
                    if(s.Rooms<needed && s.LastWork<y && Works.Frame(RoomFrame))
                    {
                        s.Rooms++;s.LastWork=y;extensions++;
                        string part=s.Rooms==1?"rear chamber":"side bay";
                        Note(i,$"The {family} family added a {part} to home {i+1} ({members.Length} residents).");
                    }
                }
                int door=(lot.Side>0?1:2+b.H)*72+2+b.W/2;
                var current=b with{
                    Id=b.Id+"@"+s.Built, Name=home?(occupied?s.Family+" · "+(i+1):"Vacant · "+(i+1)):b.Name,
                    Door=door,Built=s.Built,Occupied=occupied,
                    Condition=occupied?Math.Max(38,98-(y-s.LastWork)*2/3):Math.Max(1,90-8*(y-s.EmptySince)),
                    Residents=members.Select(p=>p.Description(y)).ToArray(),
                    Demand=members.Sum(p=>y-p.Born<6?6:y-p.Born<13?9:12)};
                lots[i]=lot with{House=current,Rooms=s.Rooms};
            }
            int workers=living.Count(p=>y-p.Born is >=16 and <=65);
            float budget=Math.Min(living.Count*1.24f,workers*2.35f);
            if(underCharter)budget*=.875f;
            var register=living.Select(p=>new Member(p.Family,p.Site,p.Description(y),p.Id,p.Full,
                y-p.Born,p.Partner?.Id??0,p.A?.Id??0,p.B?.Id??0)).ToArray();
            return new(lots,living.Select(p=>p.Id).ToArray(),register,living.Select(p=>p.Family).Distinct().Count(),
                homesNow,vacant,births,deaths,inward,outward,builds,extensions,budget,notices.ToArray())
                {UnderCharter=underCharter,HungerDeaths=hungerDeaths,HungerDepartures=hungerDepartures};
        }
    }
}
