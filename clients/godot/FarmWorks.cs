using System;
using System.Linq;
using Godot;

internal sealed partial class FarmValley
{
    // Each unit represents one usable load, both standing and in the yard.
    internal readonly record struct Wood(int Pine,int Oak,int Willow)
    {
        internal int Total=>Pine+Oak+Willow;
        internal int this[int i]=>i==0?Pine:i==1?Oak:Willow;
        internal bool Covers(Wood cost)=>Pine>=cost.Pine && Oak>=cost.Oak && Willow>=cost.Willow;
        internal Wood Limit(Wood cap)=>new(Math.Min(Pine,cap.Pine),Math.Min(Oak,cap.Oak),Math.Min(Willow,cap.Willow));
        public static Wood operator +(Wood a,Wood b)=>new(a.Pine+b.Pine,a.Oak+b.Oak,a.Willow+b.Willow);
        public static Wood operator -(Wood a,Wood b)=>new(a.Pine-b.Pine,a.Oak-b.Oak,a.Willow-b.Willow);
        public override string ToString()=>$"{Pine} pine · {Oak} oak · {Willow} willow";
    }
    internal static readonly string[] Species=["Pine","Oak","Willow"];
    internal static readonly int[] Rotation=[30,60,12];
    internal static readonly Wood Hall=new(3,1,0), RoomFrame=new(2,0,0);
    internal readonly record struct Project(string Name,int Research,Wood Cost,int Iron);
    internal static readonly Project[] Plans=[
        new("Feeder ditches",16,new(4,1,6),0),
        new("Iron mine",42,new(8,3,0),0),
        new("Windmill",84,new(12,5,2),4),
        new("River dam",144,new(14,7,8),8),
        new("Lined channels",216,new(6,2,12),6)];
    internal const int Capacity=6000;
    internal readonly WorksYear[] Works;
    internal Parcel[] Woods=null!;
    internal Parcel MillSite=null!,MineSite=null!;
    internal Vector2 Intake=>Warp(-780,Channel(-780));
    internal Wood Forest;
    internal sealed class WorksYear
    {
        internal Wood Mature,Regrown,Cut,Stock,Housing,Yards,Construction,Props,Repairs;
        internal Wood Used=>Housing+Yards+Construction+Props+Repairs;
        internal int Stage,Knowledge,Iron,Ore,Deferred;
        internal Wood Harvested;
        internal bool Watered,Grinding;
        internal float Stored,Released,Inflow,Spill,Flour;
        internal float Efficiency=>Stage>=5?.82f:.6f;
        internal string News="";
        internal bool Spend(Wood cost,ref Wood ledger)
        {
            if(!Stock.Covers(cost)){Deferred++;return false;}
            Stock-=cost;ledger+=cost;
            return true;
        }
        internal bool Frame(Wood cost)=>Spend(cost,ref Housing);
    }

    private void ReserveWorks()
    {
        // Dedicate separate parcels. Never harvest wood on land used for crops or pasture.
        var free=Parcels.Where(p=>p.Area>.2f && float.IsFinite(p.Effort)).ToList();
        Parcel Take(Func<Parcel,float> score)
        {
            var p=free.MaxBy(score)!;
            free.Remove(p);p.Use="Wild";return p;
        }
        // Small stands can be dense but cannot supply a whole village. Compare
        // total usable timber and the work of hauling it back to the lane.
        float Stand(Parcel p)=>p.Area*(.45f+p.Soil.Wood)/(1+p.Effort/2000);
        Woods=[
            Take(p=>Stand(p)*(1+.01f*p.Soil.Grade)),
            Take(p=>Stand(p)*(.7f+.004f*p.Soil.Depth)),
            Take(p=>Stand(p)*(1+p.Soil.Wet)/(1+p.Reach/290))];
        int Loads(int i,int perHa)=>(int)(Woods[i].Area*perHa*(.45f+Woods[i].Soil.Wood)*Math.Clamp(Rain/700f,.55f,1.2f));
        Forest=new(Math.Max(54,Loads(0,66)),Math.Max(22,Loads(1,42)),Math.Max(18,Loads(2,40)));
        MineSite=Take(p=>p.Soil.Stone+.007f*p.Soil.Grade-.0003f*p.Effort);
        MillSite=Take(p=>p.Soil.Sun-.4f*p.Soil.Wood-.0015f*p.Effort-.015f*p.Soil.Grade);
    }

    private WorksYear BeginWorks(int y)
    {
        var prev=y==0?new WorksYear{Mature=Forest}:Works[y-1];
        int Return(int i)=>y<Rotation[i]?0:Works[y-Rotation[i]].Cut[i];
        var w=Works[y]=new WorksYear{
            Regrown=new(Return(0),Return(1),Return(2)),Stage=prev.Stage,
            Iron=prev.Iron,Stock=prev.Stock,Stored=prev.Stored
        };
        w.Mature=prev.Mature+w.Regrown;
        // Founders fell timber before moving in. Later crews replenish a finite yard.
        int crew=y==0?0:Math.Clamp((int)History[y-1].Budget/14,0,4);
        var target=y==0?new Wood(48,16,14):new Wood(22,12,16);
        var rate=y==0?target:new Wood(1+crew,1+crew/2,1+crew/2);
        if(y>0 && History[y-1].Budget==0)rate=default;
        w.Cut=(target-w.Stock.Limit(target)).Limit(rate).Limit(w.Mature);
        w.Harvested=prev.Harvested+w.Cut;
        w.Mature-=w.Cut;w.Stock+=w.Cut;
        return w;
    }

    private void Improve(WorksYear w,Roll roll)
    {
        if(roll.Budget==0)return;
        // Only methods delivered from the regional city are available to local builders.
        if(w.Stage<Plans.Length)
        {
            var plan=Plans[w.Stage];
            if(w.Knowledge>=plan.Research && w.Iron>=plan.Iron && roll.Budget>=8 &&
                w.Spend(plan.Cost,ref w.Construction))
            {
                w.Iron-=plan.Iron;
                w.Stage++;w.News=plan.Name+" completed.";
            }
        }
        // Props are used up in a working year. Stop extracting once the tool store is full.
        if(w.Stage>=2 && w.Iron<14 && roll.Budget>=8 && w.Spend(new(2,0,0),ref w.Props))
        {
            w.Ore=2;w.Iron+=w.Ore;
        }
        w.Watered=w.Stage>=1 && w.Spend(new(0,0,1),ref w.Repairs);
        w.Grinding=w.Stage>=3 && w.Spend(new(1,0,0),ref w.Repairs);
    }
}
