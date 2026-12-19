namespace Strata.Simulation.Millennium;

// The caller may stream exact appointments to disk before the agenda is reused.
public interface IVillageDiary
{
    void Record(int year,int day,int id,PersonDay resident);
    void EndYear(int year);
}

public sealed partial class VillageLives
{
    private sealed class Season
    {
        internal int Work,Study,Sick,Hungry,Visits,Fields,Coins;
        internal Hazard Seen;
    }
    private (Entrance,Property) Survey(Holding h)
    {
        h.Members.Sort((a,b)=>a.Born==b.Born?a.Id.CompareTo(b.Id):a.Born.CompareTo(b.Born));
        var head=h.Members[0];
        var residents=h.Members.Select(p=>new Resident(p.Name,p.Born,p.Job,p.Id,p.Shift)
            {Genome=p.Genome!.Value}).ToArray();
        var title=new Property(h.Door.Plot,h.Id,1,1,h.Condition,h.Means,BuildingFabric.Frame,default,head.Job,
            [new(1,DeedKind.Built,head.Name,h.Condition,0,0)],residents);
        return (h.Door,title);
    }
    private static (int,int) Pair(int a,int b)=>a<b?(a,b):(b,a);
    private static string Role(PersonHistory p,int year)=>year-p.Born<13?"Child":
        (year-p.Born<18?"Apprentice ":"")+p.Job;
    public VillageYear RunYear(IVillageDiary? diary=null)
    {
        if(year==world.CompletedYears)throw new InvalidOperationException("No further weather years");
        int opening=Alive.Count();year++;births=weddings=0;
        if(year>1)Families();
        var weather=world.Calendar(Valley,year);
        var ledger=world.Years[year-1].Cities[Valley];
        var crop=ledger.Climate!.Season?.GrainIndex??ledger.Climate.CropIndex;
        // Last season's labour and crop conditions affect this season's provisions.
        // Trade cushions a poor local harvest. A fixed land base limits expansion.
        double labour=year<=2?1:Math.Clamp(census[^1].FieldDays/(double)Math.Max(1,census[0].FieldDays),.6,1.18);
        double harvest=year==1?1:census[^1].CropIndex/100d;
        int mouths=opening+births;
        double supply=Math.Clamp(.41+.61*labour*harvest*300/Math.Max(1,mouths),.55,1.24);
        var living=cottages.Where(h=>h.Members.Count>0).ToArray();
        var sim=new DailyLife(roads,living.Select(Survey),weather,null,year,supply){Stock=stock,PoorBox=poorBox};
        var counts=new Season[people.Count+1];
        int strength=Origin.Strength(world.Years[year-1].People,mouths,year);
        foreach(var h in sim.Homes)
        {
            var house=cottages[h.Title.Number-1];
            if(year>1)
            {
                int wear=random.Next(1,6)+(ledger.Climate.FloodDays>5?3:0);
                if((ledger.Climate.Events & (Hazard.Quake|Hazard.Landslide))!=0 && random.Next(5)==0)wear+=25;
                h.Condition=house.Condition=Math.Max(5,house.Condition-wear);
            }
            h.Food=house.Food;h.Coins=house.Coins;h.Hungry=house.Hungry;h.Arrears=house.Debt;
            if(h.Neighbour!=null)
                h.Trust=trust.GetValueOrDefault(Pair(h.Members[0].Member.Kin,h.Neighbour.Members[0].Member.Kin),h.Trust);
        }
        // Read neighbours only after every home has received its opening balances.
        foreach(var h in sim.Homes)
        {
            var house=cottages[h.Title.Number-1];
            foreach(var s in h.Members)
            {
                var p=ById(s.Member.Kin);
                if((year==1 && year-p.Born>=4 || year-p.Born==4) && p.Mother is int mother && p.Father is int father &&
                    house.Members.Any(m=>year-m.Born>=18))
                {
                    p.Note(year,"Family",$"My family named {ById(mother).Name} as my mother.",mother,Evidence.Family);
                    p.Note(year,"Family",$"My family named {ById(father).Name} as my father.",father,Evidence.Family);
                }
                s.Traits=p.Temperament;s.Fatigue=p.Fatigue;s.Practice=p.Practice;s.SickDays=p.SickDays;
                var local=s.Character.Learned;
                var previous=p.Years.LastOrDefault()?.Character;
                var learned=previous?.Learned??p.Roots.Norms(world.Society!);
                if(previous==null && p.Mother is int ma && p.Father is int pa)
                {
                    var m=ById(ma);var f=ById(pa);
                    var maternal=m.Years.LastOrDefault()?.Character?.Learned??m.Roots.Norms(world.Society!);
                    var paternal=f.Years.LastOrDefault()?.Character?.Learned??f.Roots.Norms(world.Society!);
                    learned=learned.Learn(maternal.Learn(paternal,.5),.65);
                }
                double rate=(s.Age<16?.27:.10)*(.5+p.Nature.Sensitivity/100d);
                Expression? expression=null;
                if(p.Latent!=Potential.Ordinary)
                {
                    var situation=sim.Context(h,s,mouths,p.Practice,p.Years.Sum(y=>y.StudyDays));
                    expression=situation.Reveal(p.Latent);
                    if(expression!=null && previous?.Expression==null)
                        p.Note(year,"Opportunity",Exceptional.Focus(expression.Kind)+". "+expression.Opportunity+".");
                    else if(expression==null && previous?.Expression!=null)
                        p.Note(year,"Change","The circumstances that shaped my routine have changed.",source:Evidence.Register);
                }
                s.Character=new(p.Roots,p.Nature,learned.Learn(local,rate),strength,expression);
                counts[p.Id]=new(){Coins=house.Coins};
            }
        }
        int shared=0,relief=0;
        for(int day=1;day<=360;day++)
        {
            sim.AdvanceTo(day);
            int net=0,purchases=0;
            foreach(var h in sim.Homes)
            {
                if(h.Food!=h.OpeningFood+h.Bought+h.Received+h.Relief-h.Given-h.Eaten || h.Coins!=h.OpeningCoins+h.Earned-h.Spent ||
                    h.Coins<0 || h.Food<0)throw new InvalidDataException($"Household imbalance at Y{year} D{day}");
                shared+=h.Given;net+=h.Given-h.Received;purchases+=h.Bought;
                if(h.Relief>0)
                {
                    relief+=h.Relief;
                    ById(h.Members[0].Member.Kin).Note(year,"Relief",$"The village purse paid for {h.Relief} portions.",day:day);
                }
                if(h.Hungry>0)MissedMeals[h.FoodConstraint]=MissedMeals.GetValueOrDefault(h.FoodConstraint)+h.Members.Length-h.Eaten;
                foreach(var s in h.Members)
                {
                    int id=s.Member.Kin;
                    Track(ById(id),counts[id],h,s,weather[day-1]);
                    diary?.Record(year,day,id,s);
                }
            }
            if(net!=0 || sim.Stock!=sim.OpeningStock+sim.NewStock-purchases-sim.Spoiled-sim.Relief ||
                sim.PoorBox!=poorBox+sim.Contributions-sim.Relief*sim.PortionPrice || sim.PoorBox<0)throw new InvalidDataException("Village food or relief imbalance");
            poorBox=sim.PoorBox;
        }
        diary?.EndYear(year);
        stock=sim.Stock;
        foreach(var h in sim.Homes)
        {
            var house=cottages[h.Title.Number-1];
            house.Food=h.Food;house.Coins=h.Coins;house.Hungry=h.Hungry;house.Debt=h.Arrears;house.Condition=h.Condition;
            if(h.Neighbour!=null)trust[Pair(h.Members[0].Member.Kin,h.Neighbour.Members[0].Member.Kin)]=h.Trust;
            int[] family=house.Members.Select(m=>m.Id).ToArray();
            foreach(var s in h.Members)
            {
                var p=ById(s.Member.Kin);var c=counts[p.Id];
                p.Practice=s.Practice;p.Fatigue=s.Fatigue;p.SickDays=s.SickDays;
                string[] voice=Enumerable.Range(0,4).Select(t=>s.Character.Answer(t,s.Age)).ToArray();
                p.Years.Add(new(year,p.Home,Role(p,year),family,c.Work,c.Study,c.Sick,c.Hungry,c.Visits,c.Fields,c.Coins,h.Coins,p.Practice,s.Character,voice));
            }
        }
        int deaths=Mortality(ledger);
        var result=new VillageYear(year,opening,births,deaths,Alive.Count(),weddings,living.Length,
            counts.Where(s=>s!=null).Sum(s=>s.Hungry),shared,counts.Where(s=>s!=null).Sum(s=>s.Fields),crop,(int)Math.Round(supply*100),relief,poorBox);
        if(result.Opening+births-deaths!=result.Closing)throw new InvalidDataException("Census imbalance");
        census.Add(result);return result;
    }

    private void Track(PersonHistory p,Season c,LivingHouse h,PersonDay s,WeatherDay sky)
    {
        int minute=0;
        bool work=false,learning=false,ill=false;
        foreach(var e in s.Agenda)
        {
            if(e.Start!=minute || e.End<=minute)throw new InvalidDataException("Overlapping activities");
            minute=e.End;
            switch(e.Action)
            {
                case Duty.Work:case Duty.Apprentice:work=true;break;
                case Duty.Study:learning=true;break;
                case Duty.Harvest:work=true;c.Fields++;break;
                case Duty.Convalesce:ill=true;break;
                case Duty.Repair:p.Note(year,"Repair",$"Repaired house {p.Home}.",day:sky.Day);break;
                case Duty.Visit:case Duty.Deliver:
                    var other=ById(h.Neighbour!.Members[0].Member.Kin);
                    if(h.Given>0)
                    {
                        p.Note(year,"Shared food",$"Gave {h.Given} portions to {other.Name}.",other.Id,day:sky.Day);
                        other.Note(year,"Received food",$"{p.Name} brought {h.Given} portions.",p.Id,day:sky.Day);
                    }
                    else if(c.Visits==0)
                    {
                        p.Note(year,"Visit","Visited "+other.Name+".",other.Id,day:sky.Day);
                        other.Note(year,"Guest","Welcomed "+p.Name+" into my home.",p.Id,day:sky.Day);
                    }
                    c.Visits++;break;
                case Duty.Shelter:
                    var observed=sky.Hours[e.Start/60].Events & (Hazard.Hail|Hazard.Thunder|Hazard.Ashfall|Hazard.Quake|Hazard.Tsunami|Hazard.DamBreak);
                    if((observed & ~c.Seen)!=0)p.Note(year,"Shelter","Stayed inside during "+observed.ToString().ToLowerInvariant()+".",day:sky.Day);
                    c.Seen|=observed;break;
            }
        }
        if(minute!=1440)throw new InvalidDataException("Incomplete day");
        if(work)c.Work++;
        if(learning)c.Study++;
        if(ill && ++c.Sick==1)p.Note(year,"Illness","Had to rest because I was ill.",day:sky.Day);
        if(h.Hungry>0 && ++c.Hungry==1)p.Note(year,"Shortage","Our household was short of food at supper.",day:sky.Day);
    }

    private int Mortality(CityLedger ledger)
    {
        var lost=new List<PersonHistory>();
        foreach(var p in Alive)
        {
            int age=year-p.Born;
            double risk=age switch {0=>.13,<5=>.034,<15=>.006,<35=>.006,<50=>.012,<60=>.026,
                <70=>.055,<80=>.125,<90=>.25,<100=>.48,_=>1};
            var yr=p.Years[^1];
            double privation=.00035*yr.HungryDays;
            double illness=.0008*yr.SickDays+(ledger.Events.HasFlag(Crisis.Epidemic)?.025:0);
            double draw=random.NextDouble();
            if(draw>=risk+privation+illness)continue;
            string cause=draw<risk?"background mortality":draw<risk+privation?"food shortage":"illness";
            p.Died=year;lost.Add(p);
            p.Note(year,"Death","Died at age "+age+" ("+cause+").",source:Evidence.Register,day:360);
        }
        foreach(var p in lost)
        {
            var h=House(p);h.Members.Remove(p);
            foreach(var q in Alive)
            {
                string? tie=q.Partner==p.Id?"partner":q.Mother==p.Id?"mother":q.Father==p.Id?"father":
                    p.Mother==q.Id || p.Father==q.Id?"child":null;
                if(tie==null)continue;
                q.Note(year,"Bereavement",$"My {tie} {p.Name} died.",p.Id,Evidence.Family,360);
                if(q.Partner==p.Id){q.Partner=0;q.LostPartner=year;}
            }
            if(h.Members.Count!=0)continue;
            var heirs=Alive.Where(q=>q.Mother==p.Id || q.Father==p.Id).OrderBy(q=>q.Id).ToList();
            if(heirs.Count==0)continue;
            for(int i=0;i<heirs.Count;i++)
            {
                var q=heirs[i];int n=heirs.Count-i;
                int coins=h.Coins/n,food=h.Food/n;
                h.Coins-=coins;h.Food-=food;House(q).Coins+=coins;House(q).Food+=food;
                q.Note(year,"Inheritance",$"Inherited {coins} coins and {food} portions from {p.Name}.",p.Id,day:360);
            }
        }
        return lost.Count;
    }
}
