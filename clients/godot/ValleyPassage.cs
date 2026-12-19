using System;
using System.Linq;

internal sealed partial class FarmValley
{
    // These three villages belong to the port's first cart district. Their
    // residents and resupply change its next offer, never a second harvest.
    private sealed class Neighbour(string name,int km,int people)
    {
        internal readonly string Name=name;
        internal readonly int Km=km;
        internal int People=people,Stock=people*4,Credit=people*6;
    }
    private readonly Neighbour[] neighbours=[new("Ashford",9,242),new("Northwick",13,276),new("Lowmere",18,301)];
    internal readonly PassageYear[] Passage;
    internal readonly record struct PassageYear(string Name,int Km,int Opening,int In,int Out,int Closing,
        int StockIn,int Carried,int Restocked,int Grain,int CreditIn,int Purse,int Received,int Coins)
    {
        internal bool Balanced=>Opening-In+Out==Closing && Closing>0 && StockIn-Carried+Restocked==Grain &&
            CreditIn-Purse+Received==Coins && Grain>=0 && Coins>=0;
    }
    private PassageYear ExchangeFamilies(Roll roll,int carried,int closed)
    {
        // Nearby, well provisioned settlements can spare a household sooner.
        // People leaving the valley look for less crowded neighbours.
        int incoming=roll.Arrived,outgoing=roll.Left;
        var n=neighbours.Where(h=>h.People-incoming>0 && h.Stock>=carried)
            .OrderByDescending(h=>incoming>0?h.People-h.Km*6+h.Stock/6:-h.People-h.Km*3).First();
        int opening=n.People,food=n.Stock,cash=n.Credit;
        int purse=Math.Min(cash,incoming*2);
        n.People+=outgoing-incoming;
        n.Credit+=closed-purse;
        n.Stock-=carried;
        int refill=Math.Clamp(n.People*4-n.Stock,0,Math.Min(n.People/3,carried));
        n.Stock+=refill;
        var result=new PassageYear(n.Name,n.Km,opening,incoming,outgoing,n.People,food,carried,refill,n.Stock,
            cash,purse,closed,n.Credit);
        if(!result.Balanced)throw new InvalidOperationException("Unbalanced village migration");
        return result;
    }
}
