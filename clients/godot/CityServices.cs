using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class CityPlan
{
    internal sealed class Courtyard(Vector2 at)
    {
        internal readonly Vector2 At=at;
        internal readonly List<Plot> Plots=[];
        internal int Residents,First,Well,Trade,Chapel;
        internal float Space;
        internal int Id=>Plots[0].Id;
    }
    internal readonly List<Courtyard> Yards=[];
    internal int WellCount,Drained,Watered;
    private readonly List<(int First,int End,Plot Plot,int Seats)> repairs=[];
    private Plot[] serviceOrder=[];
    private void RoutesToMarkets()
    {
        foreach(var n in nodes){n.Effort=float.PositiveInfinity;n.MarketWay=null;}
        var queue=new PriorityQueue<int,float>();
        void Offer(int node,string name,float cost)
        {
            if(cost>=nodes[node].Effort)return;
            nodes[node].Effort=cost;nodes[node].Destination=name;
            queue.Enqueue(node,cost);
        }
        Offer(centreNode,"Central market",0);
        foreach(var w in Wards.Where(w=>w.Stage>0 && w.Exchange>0 &&
            w.Role is Function.Market or Function.Harbour or Function.Court))
        {
            int i=Closest(w.Bounds.GetCenter());
            Offer(i,w.Name,Node(i).DistanceTo(w.Bounds.GetCenter())+(w.Role==Function.Market?0:45));
        }
        while(queue.TryDequeue(out int i,out float cost))
        {
            var n=nodes[i];
            if(cost>n.Effort)continue;
            foreach(var road in n.Edges)
            {
                if(road.Opened>Year)continue;
                int j=road.Other(i);
                float climb=Site==Ground.Ridge?.54f*Math.Abs(n.At.Y-Node(j).Y):0;
                float effort=cost+road.Length+climb+(road.Bridge?16:0);
                if(effort>=nodes[j].Effort)continue;
                Offer(j,n.Destination,effort);
                nodes[j].MarketWay=road;
            }
        }
    }
    private void DateBlocks()
    {
        repairs.Clear();
        var years=growthRegion!.Market;
        foreach(var b in Yards)
        {
            b.First=b.Well=b.Trade=b.Chapel=int.MaxValue;
            if(b.Plots.Count==0)continue;
            b.Space=Around(b.At).Select(p=>p.At.DistanceTo(b.At)-8).DefaultIfEmpty(0).Min();
            if(Wards.Any(w=>w.Bounds.Grow(10).HasPoint(b.At)) || b.At.DistanceTo(Centre)<59)b.Space=0;
            var dates=b.Plots.Where(p=>p.FirstYear>0).Select(p=>p.FirstYear).Order().ToArray();
            if(dates.Length==0)continue;
            b.First=dates[0];
            if(dates.Length>=4 && b.Space>5)b.Trade=dates[3];
            if(dates.Length>=6 && b.Space>=12 && b.Id%5==0)b.Chapel=dates[5]+4;
        }
        var active=Yards.Where(b=>b.First!=int.MaxValue).OrderBy(b=>b.First).ThenBy(b=>b.Id).ToArray();
        var candidates=active.Where(b=>b.Space>=4).ToArray();
        int wells=0;
        var queue=new Queue<int>();
        var remaining=new Dictionary<int,int>();
        for(int t=0;t<years.Length;t++)
        {
            var c=years[t].Civic;
            while(wells<candidates.Length && candidates[wells].First<=t+1 && wells*625<c.Water)
                candidates[wells++].Well=t+1;
            int fix=c.Repaired;
            while(fix>0 && queue.TryPeek(out int id))
            {
                var row=repairs[id];
                int done=Math.Min(fix,row.Seats);
                fix-=done;
                remaining[row.Plot.Id]-=done;
                repairs[id]=(row.First,t+1,row.Plot,done);
                if(done==row.Seats)queue.Dequeue();
                else
                {
                    repairs.Add((row.First,int.MaxValue,row.Plot,row.Seats-done));
                    queue.Dequeue();queue.Enqueue(repairs.Count-1);
                }
            }
            if(c.Burned==0)continue;
            // Fire spreads out from one occupied street. Use only leases that
            // already exist at ignition. Later extensions cannot burn early.
            var stock=new int[Plots.Count];
            int occupied=years[t].People;
            foreach(var w in Works)
            {
                if(w.Year>t+1 || occupied<=0)break;
                int take=Math.Min(w.Places,occupied);
                stock[w.Site.Id]+=take;occupied-=take;
            }
            var exposed=homes.Where(p=>stock[p.Id]>0).ToArray();
            if(exposed.Length==0)continue;
            var origin=exposed[(int)(((long)Seed*173+47*t)%exposed.Length)];
            int lost=c.Burned;
            foreach(var p in exposed.OrderBy(p=>p.At.DistanceSquaredTo(origin.At)*(p.Fabric=="Timber frame"?.75f:1.2f)))
            {
                int seats=Math.Min(lost,stock[p.Id]-remaining.GetValueOrDefault(p.Id));
                if(seats<=0)continue;
                queue.Enqueue(repairs.Count);repairs.Add((t+1,int.MaxValue,p,seats));
                remaining[p.Id]=remaining.GetValueOrDefault(p.Id)+seats;
                lost-=seats;if(lost==0)break;
            }
        }
        serviceOrder=homes.Where(p=>p.FirstYear>0).OrderBy(p=>p.FirstYear)
            .ThenBy(p=>p.Walk).ToArray();
    }
    private void ServeBlocks()
    {
        int water=SupplyYear.Civic.Clean,drains=SupplyYear.Civic.Drains;
        WellCount=Watered=Drained=0;
        foreach(var p in serviceOrder)
        {
            p.Damage=0;
            p.Watered=Math.Min(water,p.Residents);water-=p.Watered;Watered+=p.Watered;
            p.Drained=Math.Min(drains,p.Residents);drains-=p.Drained;Drained+=p.Drained;
        }
        foreach(var r in repairs)if(r.First<=Year && r.End>Year)r.Plot.Damage+=r.Seats;
        foreach(var b in Yards)
        {
            b.Residents=b.Plots.Sum(p=>p.Residents);
            if(b.Well<=Year)WellCount++;
        }
    }
}
