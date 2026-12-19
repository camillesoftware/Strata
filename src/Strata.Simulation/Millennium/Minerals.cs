namespace Strata.Simulation.Millennium;

public enum Mineral { IronOre, CopperOre, TinOre, GoldOre, SilverOre, Coal, Limestone }
public readonly record struct MineralDeposit(int Size,int Yield);
public readonly record struct MineralAccount(int OpeningDeposit,int Extracted,int Opening,int Required,
    int Imports=0,int Exports=0,int Used=0)
{
    public int Remaining=>OpeningDeposit-Extracted;
    public int Closing=>Opening+Extracted+Imports-Exports-Used;
    public bool Balanced=>Remaining>=0 && Extracted>=0 && Opening>=0 && Closing>=0 &&
        Imports>=0 && Exports>=0 && Used>=0 && Used<=Required;
}

public sealed partial class CityLedger
{
    public MineralYear Minerals {get;}=new();
}

public sealed class MineralYear
{
    internal static readonly Mineral[] Kinds=Enum.GetValues<Mineral>();
    private readonly MineralAccount[] accounts=new MineralAccount[Kinds.Length];
    public MineralAccount this[Mineral kind]
    {
        get=>accounts[(int)kind];
        internal set=>accounts[(int)kind]=value;
    }

    // All metal quantities are ingots. Copper and tin include the ingots
    // immediately cast into bronze. Leftovers go to the local metal trades.
    public int Iron=>this[Mineral.IronOre].Used/2;
    public int Copper=>this[Mineral.CopperOre].Used/2;
    public int Tin=>this[Mineral.TinOre].Used/2;
    public int Gold=>this[Mineral.GoldOre].Used/20;
    public int Silver=>this[Mineral.SilverOre].Used/10;
    public int Bronze=>Math.Min(Copper/9,Tin)*10;
    public int PureCopper=>Copper-Bronze/10*9;
    public int PureTin=>Tin-Bronze/10;

    internal void Smelt()
    {
        int fuel=this[Mineral.Coal].Closing;
        void Use(Mineral kind,int n)=>this[kind]=this[kind] with {Used=n};
        int Available(Mineral kind)=>Math.Min(this[kind].Closing,this[kind].Required);
        void Refine(Mineral kind,int loads,int limit=int.MaxValue)
        {
            int ingots=Math.Min(Math.Min(limit,fuel),Available(kind)/loads);
            Use(kind,ingots*loads);
            fuel-=ingots;
        }
        // A load of coal fires one ingot. Preserve capacity for tools
        // first and pair the copper and tin before using surplus fuel.
        Refine(Mineral.IronOre,2,Available(Mineral.Limestone));
        Use(Mineral.Limestone,Iron);
        int casts=Math.Min(fuel/10,Math.Min(Available(Mineral.CopperOre)/18,Available(Mineral.TinOre)/2));
        Refine(Mineral.GoldOre,20,fuel-casts*10);
        Refine(Mineral.SilverOre,10,fuel-casts*10);
        Refine(Mineral.CopperOre,2,fuel-casts);
        Refine(Mineral.TinOre,2);
        Use(Mineral.Coal,this[Mineral.Coal].Closing-fuel);
        if(!accounts.All(a=>a.Balanced))throw new InvalidOperationException("Unbalanced foundry stock");
    }
}

public sealed partial class EmpireHistory
{
    // Potential production at full rural employment. Each geologic belt
    // has a core seam and scattered outcrops governed by local terrain.
    public MineralDeposit Deposit(int city,Mineral kind)
    {
        var site=Sites[city];
        int stream=8500+(int)kind*10;
        (int column,int chance,int scale)=kind switch
        {
            Mineral.IronOre   =>(0,site.Product==Staple.Iron?100:site.Slope*4,1500),
            Mineral.CopperOre =>(1,site.Slope*6,600),
            Mineral.TinOre    =>(0,site.Slope*3,130),
            Mineral.GoldOre   =>(2,site.Slope*2+site.Water/12,80),
            Mineral.SilverOre =>(1,site.Slope*4,120),
            Mineral.Coal      =>(3,site.Water/2,1800),
            Mineral.Limestone =>(4,site.Port?85:75-site.Slope*4,700),
            _=>throw new ArgumentOutOfRangeException(nameof(kind))
        };
        int core=column+6*Roll(0,0,stream,4);
        if(city!=core && Roll(0,city,stream+1,100)>=chance)return default;
        int rate=scale*((city==core?110:45)+Roll(0,city,stream+2,81))/100;
        if(Watershed!=null)
        {
            var rock=RockAt(city);
            bool favourable=kind switch {
                Mineral.Coal=>rock==Bedrock.CoalMeasures,
                Mineral.Limestone=>rock==Bedrock.Limestone,
                Mineral.GoldOre=>rock is Bedrock.Alluvium or Bedrock.Granite,
                Mineral.CopperOre or Mineral.SilverOre=>rock==Bedrock.Volcanic,
                _=>rock==Bedrock.Granite};
            rate=Math.Max(1,rate*(favourable?120:55)/100);
        }
        return new(rate*(180+Roll(0,city,stream+3,1500)),rate);
    }

    private void SupplyFoundries(int year,Route[][] paths,Traffic[] edges)
    {
        for(int i=0;i<Count;i++)
        {
            var town=towns[i];var c=town.Row;
            var prior=year>1?Years[year-2].Cities[i].Minerals:null;
            int crew=c.Houses.Length>4?c.Houses[4].Staff:c.People/40;
            int iron=(crew+3)/4*(Sites[i].Product==Staple.Iron?2:1);
            int casts=(crew+59)/60,gold=(crew+499)/500,silver=(crew+159)/160;
            foreach(var kind in MineralYear.Kinds)
            {
                int required=kind switch
                {
                    Mineral.IronOre=>2*iron,Mineral.CopperOre=>18*casts,Mineral.TinOre=>2*casts,
                    Mineral.GoldOre=>20*gold,Mineral.SilverOre=>10*silver,Mineral.Limestone=>iron,
                    Mineral.Coal=>iron+10*casts+gold+silver,
                    _=>throw new ArgumentOutOfRangeException()
                };
                var deposit=Deposit(i,kind);
                int remaining=prior?[kind].Remaining??deposit.Size;
                int opening=prior?[kind].Closing??0;
                int rate=deposit.Yield*town.Active/Villages;
                if((c.Events&Crisis.War)!=0)rate/=2;
                // Stop digging once two years of exportable ore are piled up.
                int extracted=Math.Min(Math.Min(rate,remaining),Math.Max(0,required+2*rate-opening));
                c.Minerals[kind]=new(remaining,extracted,opening,required);
            }
        }
        // Keep local orders first. Rotate the first buyer and charge each
        // link of a shipment against the year's remaining freight capacity.
        for(int turn=0;turn<Count;turn++)
        {
            int city=(year+turn)%Count;
            var buyer=towns[city].Row.Minerals;
            foreach(var kind in MineralYear.Kinds)
            {
                foreach(var path in paths[city])
                {
                    int need=buyer[kind].Required-buyer[kind].Closing;
                    if(need<=0)break;
                    var seller=towns[path.Supplier].Row.Minerals;
                    int send=Math.Min(need,seller[kind].Closing-seller[kind].Required);
                    if(send<=0)continue;
                    foreach(int e in path.Edges)
                        send=Math.Min(send,edges[e].Closed?0:edges[e].Capacity-edges[e].Load);
                    if(send<=0)continue;
                    foreach(int e in path.Edges)edges[e]=edges[e] with {Load=edges[e].Load+send};
                    seller[kind]=seller[kind] with {Exports=seller[kind].Exports+send};
                    buyer[kind]=buyer[kind] with {Imports=buyer[kind].Imports+send};
                }
            }
        }
        foreach(var town in towns)town.Row.Minerals.Smelt();
    }
}
