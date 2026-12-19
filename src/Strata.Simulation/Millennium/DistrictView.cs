namespace Strata.Simulation.Millennium;

// Closing censuses are reconstructed from the chronological building register.
// Keep the last selection hot, including during forward and reverse playback.
public sealed class DistrictView
{
    public Quarter[] Blocks {get;}=new Quarter[EmpireHistory.Plots];
    public int[] People {get;}=new int[EmpireHistory.Plots];
    internal int Cursor,Year,City;
    internal EmpireHistory? Owner;
}

public readonly record struct Hearth(int People,int Since,int Generation,int Company,int Wage,int Rent,int Food,int Balance,int Estate)
{
    public bool Present=>People>0;
}

public sealed partial class EmpireHistory
{
    public int BlockChanges=>towns.Sum(t=>t.Changes.Count);
    public int Peak(int city)=>Years.MaxBy(y=>y.Cities[city].Next)!.Year;
    public int First(int city,int population)=>Years.FirstOrDefault(y=>y.Cities[city].Next>=population)?.Year??0;
    public int Decline(int city)=>Years.MaxBy(y=>y.Cities[city].People-y.Cities[city].Next)!.Year;
    public DistrictView View(int city,int year,DistrictView? reuse=null)
    {
        if(year is <1 or >Duration)throw new ArgumentOutOfRangeException(nameof(year));
        var changes=towns[city].Changes;
        var view=reuse??new DistrictView();
        if(view.Year>year || view.Owner!=this || view.City!=city)
        {
            view.Cursor=0;
            Array.Clear(view.Blocks);
        }
        view.Owner=this;view.City=city;
        while(view.Cursor<changes.Count && changes[view.Cursor].Year<=year)
        {
            var change=changes[view.Cursor++];
            view.Blocks[change.Index]=change.Block;
        }
        view.Year=year;
        long prefix=0;
        var c=Years[year-1].Cities[city];
        int housed=c.Next-c.Displaced;
        int previous=0;
        for(int i=0;i<Plots;i++)
        {
            prefix+=view.Blocks[i].Places;
            int total=(int)(prefix*housed/c.Seats);
            view.People[i]=total-previous;
            previous=total;
        }
        return view;
    }
    // One representative family per occupied address, at most four beds.
    // An empty address breaks the tenancy. The on-demand estimates draw on
    // actual annual payrolls and rent conditions, without creating new money
    // in the regional simulation or changing history when a door is selected.
    public Hearth[] Household(int city,int plot,int door)
    {
        if(door<0 || plot<0 || plot>=Plots)throw new ArgumentOutOfRangeException();
        var result=new Hearth[Duration];
        var view=new DistrictView();
        int since=0,savings=0;
        int trade=Roll(plot,city,door+70,Houses.Length+2);
        for(int date=1;date<=Duration;date++)
        {
            var c=Years[date-1].Cities[city];
            int n=View(city,date,view).People[plot];
            if(door>=((n+3)/4)){since=savings=0;continue;}
            if(since==0)since=date;
            int members=Math.Min(n-door*4,4);
            var block=view.Blocks[plot];
            int company=trade;
            if(trade>=Houses.Length || c.Houses[trade].Staff==0 ||
                Roll(date,city,door+plot,100)<c.Idle*100/Math.Max(1,c.People/5))company=-1;
            int wage=company<0?20+Roll(date,plot,door,7):c.Houses[company].Paid/c.Houses[company].Staff;
            int earned=wage+(members>=3?10:0);
            int food=(6+c.Shortage/Math.Max(c.People,1))*members;
            int rent=c.Rent+(block.Centre?3:0)+Math.Min(5,block.Height/2);
            int division=(date-since)%27==0?Math.Max(0,savings)/3:0;
            if(Society!=null && date>since && (date-since)%27==0)
            {
                int patron=towns[city].Origins[plot].House;
                var estate=c.Estates[patron];
                int assets=Math.Max(0,savings);
                var heirs=Divide(assets,estate.Children,estate.FirstSon,estate.Rule);
                division=assets-heirs.Max();
            }
            savings+=earned-rent-food-division-Math.Max(0,savings)/16;
            result[date-1]=new(members,since,1+(date-since)/27,company,earned,rent,food,savings,division);
        }
        return result;
    }
}
