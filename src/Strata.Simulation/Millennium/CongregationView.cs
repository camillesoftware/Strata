namespace Strata.Simulation.Millennium;

// Congregations are reconstructed from the actual annual district census.
// Teaching and relief are two limits on the same local staff, not fresh
// contributions to either treasury. This diagnostic never credits funds.
public sealed class CongregationView
{
    public int[] Halls {get;}=new int[EmpireHistory.Plots];
    public int[] Staffed {get;}=new int[EmpireHistory.Plots];
    public int[] Unserved {get;}=new int[EmpireHistory.Plots];
    public int[] Founded {get;}=new int[EmpireHistory.Plots];
    public int Venues {get;internal set;}
    public int Serving {get;internal set;}
    public int Outside {get;internal set;}
    public int StaffLimit {get;internal set;}
    public int Retired {get;internal set;}
    internal int[] IdleYears {get;}=new int[EmpireHistory.Plots];
    public int Opened {get;internal set;}
    public int Years {get;internal set;}
    internal EmpireHistory? Owner;
    internal int City;
    internal DistrictView View=new();
    internal readonly int[] Usage=new int[EmpireHistory.Plots],Capacity=new int[EmpireHistory.Plots];
    internal readonly List<int> Active=[];
}

public sealed partial class EmpireHistory
{
    public CongregationView Congregations(int city,int year,CongregationView? reuse=null)
    {
        if(year<1 || year>Duration || city<0 || city>=Count)throw new ArgumentOutOfRangeException();
        var v=reuse??new CongregationView();
        if(v.Owner!=this || v.City!=city || v.Years>year)
        {
            Array.Clear(v.Halls);Array.Clear(v.Staffed);Array.Clear(v.Unserved);
            Array.Clear(v.IdleYears);v.Retired=0;
            Array.Clear(v.Founded);Array.Clear(v.Usage);
            v.Owner=this;v.City=city;v.Years=0;v.Venues=0;
            int baseSize=Society?.Faith switch {
                Worship.HighSee=>610,Worship.Assemblies=>395,Worship.Retreats=>1160,_=>810};
            for(int p=0;p<Plots;p++)
            {
                var site=Ground(city,p);
                int size=baseSize*(78+Roll(0,city,50000+p,45))/100;
                v.Capacity[p]=site.Hamlet>0?size*3/4:size;
            }
        }
        while(v.Years<year)
        {
            int date=++v.Years;
            var c=Years[date-1].Cities[city];
            View(city,date,v.View);
            v.Serving=0;v.Outside=c.Displaced;v.Opened=0;
            v.StaffLimit=Math.Min(c.Schools/2,c.Alms/2);
            if(Society==null || Society.Faith==Worship.Civic)v.StaffLimit=0;
            v.Active.Clear();
            for(int p=0;p<Plots;p++)
            {
                int people=v.View.People[p];
                v.Unserved[p]=people;v.Staffed[p]=0;
                if(people==0){v.Usage[p]=0;continue;}
                v.Active.Add(p);
                // Sustained demand builds one new venue at a time. A closed
                // meeting place can reopen after a shortage or war.
                int excess=people-v.Capacity[p]*v.Halls[p];
                if(excess>v.Capacity[p]/3 && v.StaffLimit>0 && c.Shortage==0)v.Usage[p]++;
                else v.Usage[p]=Math.Max(0,v.Usage[p]-1);
                if(v.Usage[p]>=3 && v.Venues<v.StaffLimit)
                {
                    v.Halls[p]++;v.Venues++;v.Opened++;v.Usage[p]=0;
                    if(v.Founded[p]==0)v.Founded[p]=date;
                }
            }
            // Offer one team per ward before allocating second teams.
            bool more=true;
            while(more && v.Serving<v.StaffLimit)
            {
                more=false;
                foreach(int p in v.Active)
                {
                    if(v.Staffed[p]>=v.Halls[p] || v.Unserved[p]==0)continue;
                    v.Unserved[p]=Math.Max(0,v.Unserved[p]-v.Capacity[p]);
                    v.Staffed[p]++;v.Serving++;more=true;
                    if(v.Serving==v.StaffLimit)break;
                }
            }
            // Pool disuse within each ward. A short disruption is reversible.
            // Extended vacancies lead to closure or conversion to another use.
            for(int p=0;p<Plots;p++)
            {
                v.Outside+=v.Unserved[p];
                int dormant=v.Halls[p]-v.Staffed[p];
                if(dormant==0){v.IdleYears[p]=Math.Max(0,v.IdleYears[p]-2);continue;}
                v.IdleYears[p]+=dormant;
                int lifespan=24+Roll(0,city,53000+p,17);
                int lost=Math.Min(dormant,v.IdleYears[p]/lifespan);
                v.IdleYears[p]-=lost*lifespan;v.Halls[p]-=lost;
                v.Venues-=lost;v.Retired+=lost;
            }
        }
        return v;
    }
}
