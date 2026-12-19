using Strata.Simulation;
using System;
using System.Linq;

internal sealed partial class FarmValley
{
    internal enum Succession { Shares, Eldest, Youngest, Reversion }
    internal readonly record struct Customs(Succession First,int From,Succession Later,int ReserveMonths,LandRight Vacant)
    {
        internal Succession At(int year)=>year<From?First:Later;
        internal static Customs Local(int seed)
        {
            var law=(Succession)((seed-1)%4);
            return new(law,60,law,4,(LandRight)(seed%3));
        }
    }
    internal readonly Customs Rules;
    internal readonly FoodYear[] Food;
    internal readonly FishYear[] Fish;
    internal readonly record struct FishYear(int Opening,int Growth,int Catch,int Remaining,int Limit,float Work);

    private void FishRiver(int y,Roll roll,float anomaly)
    {
        // Stock is edible catch in ration equivalents. Low flows and the dam
        // reduce recruitment. Leave a breeding stock even in a hungry year.
        int limit=(int)(Width*28);
        int opening=y==0?limit:Fish[y-1].Remaining;
        float rate=.92f*Math.Clamp(anomaly,.5f,1)*(Works[y].Stage>=4?.74f:1);
        int growth=Math.Min(limit-opening,(int)Math.Round(rate*opening*(1-opening/(float)limit)));
        int workers=roll.Members.Count(a=>a.Worker);
        int need=roll.Sites.Sum(h=>h?.House.Demand??0);
        bool lean=y==0 || Food[y-1].Stock<need/5 || Food[y-1].Short>0;
        int available=opening+growth;
        int fishing=Math.Min(need/4,Math.Min(workers*(lean?6:2),Math.Max(0,available-limit/3)));
        Fish[y]=new(opening,growth,fishing,available-fishing,limit,fishing*.035f);
    }
    internal readonly record struct FoodYear(int Need,int Opening,int Harvest,int Spoiled,int Capacity,int Target,
        int Ordered,int Loaded,int Lost,int Sent,int Eaten,int Stock,int Overflow,int CreditIn,int Earnings,
        int Paid,int Credit,int LeanYears)
    {
        internal int Carried {get;init;}
        internal int Purse {get;init;}
        internal int ClosedAccount {get;init;}
        internal int Imported=>Loaded-Lost;
        internal int Short=>Need-Eaten;
        internal float Fed=>Need==0?1:Eaten/(float)Need;
        internal bool Balanced=>Opening+Carried+Harvest+Imported==Eaten+Sent+Spoiled+Stock+Overflow &&
            CreditIn+Purse+Earnings+Sent==Paid+Credit+ClosedAccount && Credit>=0 && Imported>=0 && Ordered>=Loaded &&
            Loaded>=0 && (Sent==0 || Ordered==0) && Stock>=0 && Stock<=Capacity && Opening>=Spoiled &&
            Eaten>=0 && Short>=0 && (Short==0 || Stock+Sent+Overflow==0);
    }
    internal CityYear Exchange(int t)=>Country.Shared?National[t].Port:Market[t];

    private void Feed(int y,Roll roll,float anomaly,CountryEconomy? nation,CitySupply? city)
    {
        var prior=y==0?default:Food[y-1];
        int need=roll.Sites.Sum(l=>l?.House.Demand??0);
        // The founders arrive with provisions. There is no automatic replenishment.
        int opening=y==0?need*2/3:prior.Stock;
        // Unattended grain is exposed to vermin and pilfering.
        int spoiled=y==0?0:roll.Count==0?(opening+1)/2:(opening*6+50)/100;
        int harvest=(int)(Parcels.Sum(p=>p.Years[y].Yield)+Works[y].Flour);
        int grain=(int)Parcels.Sum(p=>p.Years[y].Crop is "Wheat" or "Oats" or "Barley" or "Millet" ?
            p.Years[y].Yield:0);
        int capacity=roll.Sites.Sum(h=>h?.House.Kind switch {
            "Granary"=>200,"Barn"=>96,"Home" when h.Value.House.Occupied=>12,_=>0});
        int target=Math.Min(capacity,need*Rules.ReserveMonths/12);
        // Settlers provision themselves for the journey and the first four months.
        int carried=Returns[y].Settled?need/3:0;
        int local=opening+carried-spoiled+harvest+Fish[y].Catch;
        int offer=Math.Clamp(local-need-target,0,grain);
        // A small off-season craft income, plus work left after tending the land.
        // A unit of credit buys one ration at source before the cart charge.
        int workers=roll.Members.Count(m=>m.Worker);
        float worked=Fish[y].Work+Parcels.Where(p=>p.Register[y].Worker>=0).Sum(p=>Labour(p,y));
        int earnings=workers*4+Math.Min(workers*6,(int)(Math.Max(0,roll.Budget-worked)*5));
        int closed=roll.Count==0?prior.Credit:0;
        var trip=Passage[y]=ExchangeFamilies(roll,carried,closed);
        int credit=prior.Credit+earnings+trip.Purse-closed;
        // Buy ahead against the same reserve target used when deciding to sell.
        int shortage=Math.Max(0,need+target-local);
        int order=Math.Min(Math.Min(credit*5/6,workers*12),(shortage*100+95)/96);
        if(nation!=null)
        {
            National[y]=nation.Advance(offer,anomaly,order,roll.Left-roll.Arrived,trip.Restocked);
            Market[y]=National[y].At(Country.Role);
        }
        else Market[y]=city!.Advance(offer,anomaly,order,roll.Left-roll.Arrived,trip.Restocked);
        var market=Exchange(y);
        int loaded=market.ToValley,loss=(loaded*4+50)/100;
        int paid=loaded+(loaded+4)/5;
        int available=local+loaded-loss-market.LocalSent;
        int eaten=Math.Min(available,need);
        int stock=Math.Min(capacity,available-eaten);
        int streak=need>0 && eaten<need*.9f?prior.LeanYears+1:0;
        var food=Food[y]=new(need,opening,harvest+Fish[y].Catch,spoiled,capacity,target,order,loaded,loss,market.LocalSent,
            eaten,stock,available-eaten-stock,prior.Credit,earnings,paid,credit+market.LocalSent-paid,streak){Carried=carried,ClosedAccount=closed,Purse=trip.Purse};
        if(!food.Balanced)throw new InvalidOperationException("Village food balance failed in year "+(y+1));
    }
}
