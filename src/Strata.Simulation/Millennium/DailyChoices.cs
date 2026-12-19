namespace Strata.Simulation.Millennium;

public sealed partial class DailyLife
{
    private bool Go(PersonDay p,Errand? destination,int start,int end,Duty activity,string why,WeatherDay day,int minimum)
    {
        if(destination==null || p.FreeAt>start)return false;
        var trip=destination;
        if(activity==Duty.Study && trip.Door.Site>=0 && schoolSeats.TryGetValue(trip.Door.Site,out int seats) && seats<=0)
            return false;
        int leave=start;
        int travel=0;
        string wait="";
        for(;leave<end;leave+=15)
        {
            var air=day.Hours[leave/60];
            bool danger=(air.Events&(Hazard.Hail|Hazard.Quake|Hazard.Tsunami|Hazard.DamBreak|Hazard.Ashfall))!=0;
            double caution=Math.Clamp(p.Traits.Caution+(p.Character.Nature.Caution-50)/55d,1,3);
            bool wet=air.Mm>6-caution*1.55 || air.WindKph>74-caution*9;
            bool exposed=activity==Duty.Harvest && (day.Snow>4 || air.Mm>2 || air.Temperature<0);
            if(danger || exposed || wet && activity!=Duty.Treatment &&
                (activity!=Duty.BuyFood || air.Mm>6))
            {
                wait=danger?"Unsafe conditions outside":exposed?"The ground is unfit for work":"Waiting for the weather to ease";
                if(activity is Duty.Visit or Duty.Worship or Duty.Study &&
                    leave-start>=15+15*(p.Character.Composure/20))break;
                continue;
            }
            // The visit clock runs six times faster than real time.
            // Travel budgets allow for crowded crossings, loads and stops.
            float pace=(p.Age<14 || p.Age>60?11:15)*(air.Mm>0 || day.Snow>4?.76f:1f);
            travel=Math.Max(1,(int)Math.Ceiling(trip.Metres/pace));
            if(leave+2*travel+minimum>end)break;
            p.Stay(start,Duty.Household,"Household chores");
            p.Stay(leave,Duty.Shelter,wait);
            p.Stay(leave+travel,Duty.Outbound,why,trip);
            p.Stay(end-travel,activity,why,trip);
            p.Stay(end,Duty.Returning,"Returning from "+trip.Place,trip);
            return true;
        }
        if(wait.Length!=0)
        {
            p.Stay(start,Duty.Household,"Household chores");
            p.Stay(Math.Min(leave,end),Duty.Shelter,wait);
        }
        return false;
    }

    private void Plan(LivingHouse h,WeatherDay weather)
    {
        int n=h.Members.Length;
        int Draw(int key,int max)=>Roll(h.Title,0,Day,key,max);
        var culture=plan.History.Society;
        int patron=plan.History.OriginsOf(plan.City,h.Door.Plot,year).House;
        Estate? estate=(uint)patron<ledger.Estates.Length?ledger.Estates[patron]:null;
        var authority=estate?.Power??culture?.Authority;
        var inheritance=estate?.Rule??culture?.Succession;
        bool restDay=(Day+year*360)%7==0;
        var adults=h.Members.Where(p=>p.Age>=18).OrderBy(p=>p.SickDays>0?1:0)
            .ThenBy(p=>p.Fatigue).ThenBy(p=>(p.Index+Day)%n).ToArray();
        var carer=h.Members.Any(p=>p.Age<6 || p.Age<13 && p.SickDays>0)?
            (authority==HouseholdPower.Father?adults.FirstOrDefault(p=>p.Index!=0 && p.SickDays==0):null)??adults.FirstOrDefault():null;
        var buyer=adults.FirstOrDefault(p=>p!=carer && p.SickDays==0);
        // A widowed parent can take young children on the provisioning trip.
        // Sick children stay home, with an older apprentice sent if available.
        if(villageSupply.HasValue && buyer==null)
        {
            buyer=h.Members.FirstOrDefault(p=>p.Age is >=14 and <18 && p.SickDays==0);
            if(buyer==null && carer is {SickDays:0} && !h.Members.Any(p=>p.Age<13 && p.SickDays>0))
                buyer=carer;
        }
        h.FoodConstraint=buyer==null?(carer!=null?"care":"illness"):Stock==0?"stock":
            h.Coins==0?"cash":"travel";
        int reserve=h.Members.Any(p=>p.Traits.Goal==Ambition.Security)?4:2;
        if(buyer?.Character.Reserve>=63)reserve++;
        if(inheritance==Descent.CommonEstate)reserve++;
        if(h.Food<n*reserve && buyer!=null && Stock>0 && h.Coins>0)
        {
            int price=PortionPrice;
            int buy=Math.Min(Math.Min(Stock,h.Coins/price),n*(reserve+2)-h.Food);
            int start=420+Draw(72,40);
            var supplier=Near(h,Facility.Shop)??Field(h);
            h.FoodConstraint=buy==0?"cash":supplier==null?"access":"travel";
            if(buy>0 && supplier!=null && Go(buyer,supplier,start,(supplier.Door.Site<0?705:545)+Draw(92,28),Duty.BuyFood,
                supplier.Door.Site<0?"Collect food directly from the farm":h.Food<n?"Too little food for supper":"Replenish the larder",weather,10))
            {
                h.Spent=buy*price;h.Coins-=h.Spent;h.Bought=buy;h.Food+=buy;Stock-=buy;
                h.FoodConstraint=h.Coins<price?"cash":"stock";
                if(buyer==carer)
                foreach(var child in h.Members.Where(p=>p.Age<6))
                {
                    foreach(var episode in buyer.Agenda.Where(e=>e.Start>=420))
                        child.Stay(episode.End,episode.Action==Duty.BuyFood?Duty.Accompany:episode.Action,
                            "Accompany "+buyer.Member.Name,episode.Trip);
                }
            }
        }
        foreach(var p in h.Members)
        {
            int offset=Roll(h.Title,p.Index,Day,79,35);
            int start=Math.Max(p.FreeAt,450+p.Member.Shift*23+offset);
            var job=p.Member.Job;var goal=p.Traits.Goal;
            var expression=p.Character.Expression?.Kind;
            bool shortage=h.Food<n || h.Hungry>0 || h.Arrears>0;
            if(p==carer)
            {
                p.Stay(1150,Duty.Care,"A young or sick child needs someone at home");
                if(p.SickDays==0 && (job is Occupation.Weaver or Occupation.Potter || job==h.Title.Trade))
                    h.Earned+=2;
                continue;
            }
            if(p.SickDays>0)
            {
                if(p.Age>=18 && Go(p,Near(h,Facility.Hospital),start,780,Duty.Treatment,
                    "Seek care for an illness",weather,30))p.SickDays=Math.Max(1,p.SickDays-1);
                p.Stay(1100,Duty.Convalesce,"Rest until the illness passes");continue;
            }
            if(p.Age<13)
            {
                if(p.Age>=7 && !restDay && Near(h,Facility.School) is {} school)
                {
                    int id=school.Door.Site;
                    schoolSeats.TryAdd(id,plan.Sites.First(b=>b.Id==id).Available);
                    if(Go(p,school,start,855+offset,Duty.Study,"A place at the local school",weather,90))
                        {
                            schoolSeats[id]--;
                            if(expression!=Potential.Repetition || (Day+p.Index)%2==0)p.Practice++;
                        }
                }
                p.Stay(1050,Duty.Play,p.Age<7?"Playing near family":"Time at home after chores");
                continue;
            }
            if(p.Fatigue>75+(p.Character.Nature.Diligence-50)/5 && !shortage)
            {
                p.Stay(1050,Duty.Rest,"Recovering from a demanding day");continue;
            }
            if(!shortage && (restDay || goal==Ambition.Devotion && Day%3==0))
            {
                var faith=culture?.Faith;
                bool attend=goal==Ambition.Devotion || Roll(h.Title,p.Index,Day,182,100)<
                    Math.Clamp((faith==Worship.HighSee?80:40)+p.Character.Ceremony-50,5,95);
                if(attend && faith!=Worship.Retreats)
                    Go(p,Near(h,Facility.Church),start,710+offset,Duty.Worship,
                        faith==Worship.Assemblies?"Gather with the congregation":"Attend the local service",weather,30);
                else if(attend)p.Stay(690,Duty.Worship,"Quiet reflection at home");
                if(restDay && goal!=Ambition.Prosperity)
                {
                    p.Stay(1030,Duty.Rest,"The household's weekly rest day");continue;
                }
                start=Math.Max(start,p.FreeAt);
            }
            if(h.Condition<67 && p==adults.FirstOrDefault() && h.Coins>=3 && !shortage)
            {
                h.Condition+=3;h.Coins-=3;h.Spent+=3;
                p.Stay(1030,Duty.Repair,"Repair damage to the family home");
                h.Remember(Day,"Spent three coins on repairs");continue;
            }
            bool study=!shortage && (goal==Ambition.Learning && (Day+p.Index)%3==0 ||
                p.Character.Experiment>=60 && (Day+p.Index)%17==0 && Near(h,Facility.Library)!=null);
            bool field=!study && Day is >=75 and <=265 &&
                (job==Occupation.Farmer || job is Occupation.Carrier or Occupation.Labourer && (Day+p.Index)%3!=0);
            var destination=study?Near(h,Facility.Library):
                field?Field(h):job switch {
                Occupation.Scholar=>Near(h,Facility.Library)??Near(h,Facility.School),
                Occupation.Merchant when Day%4==0=>Near(h,Facility.Bank),
                Occupation.Farmer=>null,
                Occupation.Joiner or Occupation.Weaver or Occupation.Potter when Day%3!=0 || goal==Ambition.Craft=>null,
                _=>Near(h,Facility.Shop)};
            var task=study?Duty.Study:p.Age<18?Duty.Apprentice:field?Duty.Harvest:Duty.Work;
            int end=935+offset+(goal==Ambition.Prosperity || shortage?70:0);
            string why=study?"Set aside time to learn":h.Arrears>0?"Pay down household arrears":shortage?"Earn enough for food":p.Age<18?
                "Practise the household trade":field?"Work the seasonal farm shift":job switch {
                Occupation.Carrier=>"Carry supplies for the shops",Occupation.Baker=>"Supply fresh bread",
                Occupation.Butcher=>"Prepare meat for the market",
                Occupation.Merchant=>"Arrange the day's trade",Occupation.Scholar=>"Prepare lessons and copy texts",
                _=>"Work on today's orders"};
            bool outside=Go(p,destination,start,end,task,why,weather,45);
            if(!outside)
            {
                p.Stay(start,Duty.Household,"Help with morning chores");
                bool indoor=job is not (Occupation.Carrier or Occupation.Labourer);
                int before=p.FreeAt;
                p.Stay(end,indoor?task==Duty.Harvest?Duty.Work:task:Duty.Household,indoor?
                    (job==Occupation.Farmer?"Tend stores and mend tools":destination==null?"Work at the family bench":"Work from home"):"No accessible work today");
                if(!indoor || before>=end-40)continue;
            }
            int work=p.Agenda.Where(e=>e.Action==task).Sum(e=>e.End-e.Start);
            if(work<40)continue;
            int progress=goal==Ambition.Craft?2:1;
            if(expression==Potential.Repetition && (Day+p.Index)%2!=0)progress=0;
            if(expression is Potential.MasterCraft or Potential.Inventive)progress++;
            p.Practice+=progress;
            if(!shortage && !study && p.FreeAt<=990 && (Day+p.Index)%5==0 &&
                expression is Potential.Artist or Potential.MasterCraft or Potential.Inventive or Potential.Repetition)
            {
                p.Stay(p.FreeAt+35,Duty.Study,expression switch {
                    Potential.Artist=>"Sketch ornaments for a patron",Potential.MasterCraft=>"Refine a piece at the bench",
                    Potential.Inventive=>"Compare methods and check the results",_=>"Repeat a difficult sequence of steps"});
                p.Practice++;p.Fatigue=Math.Min(100,p.Fatigue+1);
            }
            p.Fatigue=Math.Min(100,p.Fatigue+work/56);
            if(study)continue;
            int wage=p.Age<18?1:2+h.Title.Means/36+(p.Practice>=60?1:0);
            if(goal==Ambition.Prosperity)wage++;
            if(work<240)wage=Math.Max(1,wage/2);
            h.Earned+=wage;
        }
        h.Coins+=h.Earned;
    }
}
