namespace Strata.Simulation.Millennium;

public readonly record struct MaterialAccount(int Opening,int Produced,int Imports,int Exports,int Required,int Used,int Closing,int Source)
{
    public bool Balanced=>Opening+Produced+Imports==Exports+Used+Closing && Closing>=0 && Used>=0 && Used<=Required;
    public int Availability=>Required==0?100:(int)(100L*Used/Required);
}
public sealed partial class CityLedger
{
    public MaterialAccount Timber,Stone;
    public int StandingTimber,Regrowth;
}
public sealed partial class EmpireHistory
{
    private static int TimberCapacity(ImperialSite site)=>(site.Product==Staple.Wood?850000:225000)+site.Water*1100;
    private const int TimberRotation=36;

    // Construction has a separate physical ledger. Food takes priority on
    // corridors. Each harvested stand has a 36-year recovery time.
    private void SupplyBuilders(int year,Route[][] paths,Traffic[] edges)
    {
        var local=new int[Count];var wood=new int[Count];var stone=new int[Count];
        for(int city=0;city<Count;city++)
        {
            var site=Sites[city];var c=towns[city].Row;
            var prior=year>1?Years[year-2].Cities[city]:null;
            int land=TimberCapacity(site);
            c.Regrowth=year>TimberRotation?Years[year-1-TimberRotation].Cities[city].Timber.Produced:0;
            int trees=(prior?.StandingTimber??land)+c.Regrowth;
            int crew=c.Houses[6].Staff;
            wood[city]=Math.Min(trees,(site.Product==Staple.Wood?18000:1150)+crew*20);
            c.StandingTimber=trees-wood[city];
            stone[city]=site.Slope*site.Slope*108+c.Houses[2].Staff*3;
            local[city]=Math.Max(0,c.Seats-(prior?.Seats??0));
        }
        void Deliver(bool timber,int[] output,int weight)
        {
            var opening=new int[Count];var stock=new int[Count];var required=new int[Count];
            var incoming=new int[Count];var outgoing=new int[Count];
            var source=Enumerable.Range(0,Count).ToArray();
            var largest=new int[Count];
            for(int i=0;i<Count;i++)
            {
                var c=towns[i].Row;var prev=year>1?Years[year-2].Cities[i]:null;
                opening[i]=(timber?prev?.Timber.Closing:prev?.Stone.Closing)??0;
                stock[i]=opening[i]+output[i];
                required[i]=timber?local[i]*6+c.Seats/7+c.Damage*3:local[i]*3+c.Seats/12+c.Damage;
            }
            // Rotate priority among importing towns. Never resell an import.
            for(int j=0;j<Count;j++)
            {
                int i=(j+year)%Count;
                foreach(var route in paths[i])
                {
                    if(stock[i]>=required[i])break;
                    int from=route.Supplier;
                    int n=Math.Min(required[i]-stock[i],stock[from]-required[from]);
                    if(n<=0 || from==i)continue;
                    foreach(int e in route.Edges)
                        n=Math.Min(n,edges[e].Closed?0:(edges[e].Capacity-edges[e].Load)/weight);
                    if(n<=0)continue;
                    foreach(int e in route.Edges)edges[e]=edges[e] with {Load=edges[e].Load+n*weight};
                    stock[from]-=n;stock[i]+=n;incoming[i]+=n;outgoing[from]+=n;
                    if(n>largest[i]){source[i]=from;largest[i]=n;}
                }
            }
            for(int i=0;i<Count;i++)
            {
                int used=Math.Min(required[i],stock[i]);
                var account=new MaterialAccount(opening[i],output[i],incoming[i],outgoing[i],required[i],used,stock[i]-used,source[i]);
                if(!account.Balanced)throw new InvalidOperationException("Unbalanced building materials");
                if(timber)towns[i].Row.Timber=account;else towns[i].Row.Stone=account;
            }
        }
        Deliver(true,wood,1);Deliver(false,stone,2);
    }
}
