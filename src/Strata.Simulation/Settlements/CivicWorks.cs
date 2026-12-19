namespace Strata.Simulation;

public enum WorksPolicy { Regular, Deferred, Prevention }

// Annual city accounts. Capacity is measured in residents served, cost in municipal coins.
public readonly record struct CivicYear(int Births,int Deaths,int Illness,int Burned,int Displaced,
    int Water,int Drains,int Watch,int Clean,int Admissions,int Opening,int Income,int Spent,int Closing,
    int Lumber,int Used,int Sawn,int Repaired,int Damaged)
{
    public int Forest {get;init;}
    public int Regrown {get;init;}
    public int Bridges {get;init;}
    public int Relief {get;init;}
    public bool Balanced=>Forest>=0 && Regrown>=0 &&Opening+Income==Spent+Closing && Closing>=0 && Spent>=0 && Water>=0 &&
        Drains>=0 && Clean>=0 && Watch>=0 && Lumber>=0 && Used>=0 && Damaged>=0 && Deaths>=Illness;
}

internal sealed class CivicWorks(int seed,CityRole role,WorksPolicy policy)
{
    private readonly Random random=new(seed^0x3C11C);
    // Municipal pine stands are separate from the farm valley's timber ledger.
    private readonly int[] rotation=new int[30];
    private int year,forest=22600+seed%4000,bridges;
    private int water=430,drains=150,watch=270,cash,wood=40,damaged;
    internal CivicYear Settle(int people,float rainfall,int missing,bool closed,int surplus,int builders,int carriers)
    {
        year++;
        bool freeze=policy==WorksPolicy.Deferred && year is >=210 and <250;
        bool prevention=policy==WorksPolicy.Prevention && year>=210;
        int opening=cash;
        int levy=freeze?0:Math.Min(surplus,people/(prevention?38:66)+2);
        cash+=levy;
        int fuel=closed?carriers/4:carriers/2;
        int slot=(year-1)%rotation.Length;
        int regrown=rotation[slot];forest+=regrown;
        int sawn=freeze?0:Math.Min(forest,Math.Clamp(fuel+builders/2,0,Math.Max(0,people/14-wood)));
        forest-=sawn;rotation[slot]=sawn;
        wood+=sawn;
        int stock=wood;
        int crews=freeze?0:builders;
        int need=bridges==0?12500:31000;
        if(role==CityRole.MerchantPort && bridges<2 && people>=need && !closed && missing==0 &&
            cash>=350 && wood>=140 && crews>=85 && water>=people)
        {
            bridges++;cash-=350;wood-=140;crews-=85;
        }
        int repaired=Math.Min(damaged,Math.Min(wood*4,Math.Min(cash*4,crews*10)));
        int expense=(repaired+3)/4;
        damaged-=repaired;wood-=expense;cash-=expense;crews-=(repaired+9)/10;
        // Neglected works wear out. Supply and construction limits bind separately.
        water-=water/(closed?42:160);drains-=drains/(closed?29:102);watch-=watch/90;
        void Extend(ref int capacity,int target,int perCrew,int cost)
        {
            int crewsNeeded=Math.Max(0,(target-capacity+perCrew-1)/perCrew);
            int use=Math.Min(crewsNeeded,Math.Min(crews,Math.Min(wood,cash/cost)));
            capacity+=use*perCrew;cash-=use*cost;crews-=use;wood-=use;
        }
        Extend(ref water,people*(prevention?13:11)/10,role==CityRole.Capital?39:48,3);
        Extend(ref drains,people,32,3);
        Extend(ref watch,people,46,2);
        double stress=Math.Max(0,.86-rainfall)+(role==CityRole.MerchantPort?.13:.05)*Math.Max(0,rainfall-1);
        int relief=prevention?Math.Min(cash,Math.Min(people/180,crews*3)):0;
        cash-=relief;
        double protection=Math.Min(1,relief*180d/people);
        int clean=Math.Min(people,(int)(water*(1-stress)));
        double dry=1-clean/(double)people,waste=Math.Max(0,1-drains/(double)people);
        double crowd=Math.Min(1,people/18000d);
        double hunger=missing/(12d*people);
        bool outbreak=random.NextDouble()<(1-.55*protection)*crowd*(.012+.13*waste+.11*dry+.18*hunger);
        int illness=outbreak?(int)(people*(.012+.026*waste+.017*dry+.035*hunger)):0;
        double danger=Math.Max(0,1-watch/(double)people);
        bool blaze=random.NextDouble()<(1-.42*protection)*crowd*(.037+dry*.1+danger*.08);
        int burned=blaze?(int)(people*(1-.48*protection)*(.009+.031*danger+.019*dry)):0;
        damaged+=burned;
        int births=(int)(people*(.031-.010*hunger));
        int deaths=Math.Min(people/5,(int)(people*.031)+illness+burned/48+
            (int)(people*(.001*crowd+.004*dry+.004*waste+.032*hunger)));
        int displaced=Math.Min(people/12,damaged/4);
        int admissions=Math.Max(0,water-people-damaged);
        int spent=opening+levy-cash;
        return new(births,deaths,illness,burned,displaced,water,drains,watch,clean,admissions,
            opening,levy,spent,cash,wood,stock-wood,sawn,repaired,damaged){Forest=forest,Regrown=regrown,Bridges=bridges,Relief=relief};
    }
}
