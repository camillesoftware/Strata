using System.Numerics;

namespace Strata.Simulation.Millennium;

// Rights of passage survive subsequent rebuilding. Within a ward, the
// entrance of each new branch is on an older lane or a public street.
public readonly record struct BackLane(int Plot,int Since,Vector2 Gate,Vector2 Turn,Vector2 End,bool Cart);
public sealed partial class EmpireHistory
{
    public IReadOnlyList<BackLane> Alleys(int city,int plot)=>towns[city].Haul?.Lanes[plot]??[];

    public static Vector2 Bend(Vector2 a,Vector2 b,int first,int second)
    {
        var d=b-a;
        int key=Teamsters.Key(first,second);
        float offset=(key%13-6)*.013f;
        return (a+b)*.5f+new Vector2(d.Y,-d.X)*(first<second?offset:-offset);
    }

    private static void Subdivide(Town t,int date,ref int crews)
    {
        var h=t.Haul!;var v=t.Row.Transport!;var wards=t.Valley.Wards;
        int budget=crews/12;
        v.LaneCount=h.LaneCount;
        if(budget==0 || t.Row.Shortage>0)return;
        for(int step=0;step<Plots && budget>0;step++)
        {
            int i=(date*37+step)%Plots;
            var b=t.Streetscape[i];
            if(b.Founded==0 || b.Kind==QuarterKind.Gardens)continue;
            var prior=h.Lanes[i];
            int n=prior.Count;
            if(n>=7 || date-(n==0?b.Founded:prior[^1].Since)<4)continue;
            int occupied=(int)((long)b.Places*Math.Min(t.People,t.Seats)/t.Seats);
            if(occupied<280+n*620)continue;
            var w=wards[i];var poly=w.Outline;
            float best=7;
            Vector2 start=default,end=default;
            for(int j=0;j<poly.Length;j++)
            {
                var edge=Vector2.Lerp(poly[j],poly[(j+1)%poly.Length],.32f+(i*77+j*21)%34*.01f);
                var target=Vector2.Lerp(w.Point,edge,.75f);
                if(!Contains(poly,target))continue;
                float distance=float.MaxValue;
                Vector2 root=default;
                void Try(Vector2 a,Vector2 z)
                {
                    var d=z-a;
                    float u=Math.Clamp(Vector2.Dot(target-a,d)/Math.Max(.01f,d.LengthSquared()),0,1);
                    var p=a+u*d;
                    float gap=Vector2.Distance(p,target);
                    if(gap<distance){distance=gap;root=p;}
                }
                foreach(var e in w.Links)
                {
                    if(!h.Network.ContainsKey(Teamsters.Key(i,e.To)))continue;
                    if(e.Crossing==0)Try(w.Point,Bend(w.Point,wards[e.To].Point,i,e.To));
                    else
                    {
                        var x=t.Valley.Crossings[e.Crossing-1].X;
                        Try(w.Point,new(x,t.Valley.River(x)+(w.South?1:-1)*(t.Valley.HalfWidth(x)+3)));
                    }
                }
                foreach(var lane in prior){Try(lane.Gate,lane.Turn);Try(lane.Turn,lane.End);}
                if(distance==float.MaxValue || distance<=best || !Contains(poly,Vector2.Lerp(root,target,.5f)))continue;
                best=distance;start=root;end=target;
            }
            if(best<=7)continue;
            var d=end-start;
            var mid=Vector2.Lerp(start,end,.57f)+new Vector2(d.Y,-d.X)*(((i*41+n*7)%13-6)*.021f);
            if(!Contains(poly,mid))mid=Vector2.Lerp(start,end,.5f);
            bool cart=n==0 && (b.Centre || w.Soil.Trunk || w.Soil.Grade<9);
            int work=(cart?3:1)+(int)best/14+w.Soil.Grade/14;
            if(work>budget)continue;
            prior.Add(new(i,date,start,mid,end,cart));
            budget-=work;crews-=work;v.RoadWork+=work;v.LaneCount=++h.LaneCount;
        }
    }

    internal static bool Contains(Vector2[] poly,Vector2 point)
    {
        bool inside=false;
        for(int i=0,j=poly.Length-1;i<poly.Length;j=i++)
        {
            var a=poly[i];var b=poly[j];
            if((a.Y>point.Y)!=(b.Y>point.Y) && point.X<(b.X-a.X)*(point.Y-a.Y)/(b.Y-a.Y)+a.X)
                inside=!inside;
        }
        return inside;
    }
}
