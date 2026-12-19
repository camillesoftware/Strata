using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Strata.Simulation;

internal sealed partial class CityPlan
{
    // Every addition is a new group of leases at a stable address. The same
    // chronological order fills both the map and the household register.
    internal readonly record struct Work(Plot Site,int Year,int Stage,int Places);
    internal readonly List<Work> Works=[];
    internal IEnumerable<UrbanCourt> Tenancies=>Works.Select(w=>
        new UrbanCourt(w.Site.Id,w.Places,RentValue(w.Year,w.Site.Id)));
    internal int AddedBeds,Rebuilt,NewCourts,RecentWorks;
    private int capacity;
    private Plot[] homes=[];
    private void PrepareStreets()
    {
        homes=Plots.Where(p=>p.Home).ToArray();
        foreach(var p in homes)
        {
            p.Nearby=Around(p.At).Where(q=>q!=p && q.At.DistanceSquaredTo(p.At)<47*47).OrderBy(q=>q.Id).ToArray();
            var d=p.At-Centre;
            // The two bridgeheads are Reedhaven's centres. A cliff town grows
            // along the contour, while the plain favours its gate roads.
            float depth=Site==Ground.Delta?Math.Abs(d.Y)-100:Math.Abs(d.Y);
            float travel=Site switch {
                Ground.Delta=>new Vector2(d.X,depth*1.28f).Length(),
                Ground.Ridge=>new Vector2(d.X*.78f,(p.At.Y-Bend(d.X))*1.4f).Length(),
                _=>d.Length()};
            float local=18*MathF.Sin(d.X/51+Phase+depth/64)+15*MathF.Cos(d.Y/37-d.X/72+Phase);
            p.Access=local-travel*.47f+Near(MainRoadDistance(p.At),79,26)
                +(Site==Ground.Delta?Near(Math.Abs(depth),65,22):0);
            if(Network)
            {
                // A remote quay can become a second centre, but access still runs along real streets.
                p.Access=local*.82f-p.Walk*.30f+(p.Frontage!.Trunk?38:0);
                if(p.Borough>0)
                    p.Access=Math.Max(p.Access,local*.7f-152-.34f*p.At.DistanceTo(Boroughs[p.Borough-1].Centre.Bounds.GetCenter()));
            }
            else if(p.Borough>0)
            {
                var ward=Boroughs[p.Borough-1].Centre;
                var offset=p.At-ward.Bounds.GetCenter();
                p.Access=local-125-offset.Length()*.47f+Near(Math.Abs(offset.X),80,18);
                if(p.Fringe)p.Access=local-210-p.At.DistanceTo(new Vector2(Math.Sign(p.At.X)*480,Math.Sign(p.At.Y)*245))*.36f;
            }
        }
    }
    private void ResetConstruction()
    {
        Works.Clear();capacity=0;
        foreach(var p in homes)
            p.FirstYear=p.LastWork=p.Seats=p.Neighbours=p.Quarter=p.Stage=0;
    }
    private float Attraction(Plot p)
    {
        float best=0;
        foreach(var w in Wards)
        {
            if(w.Stage==0)continue;
            var centre=w.Bounds.GetCenter();
            if(Site==Ground.Delta && Math.Abs(centre.Y)<60)continue;
            float d=p.At.DistanceTo(centre);
            int pull=w.Role is Function.Mills or Function.Harbour or Function.Industry?62:38;
            best=Math.Max(best,Near(d,150,pull+9*w.Stage));
        }
        return best;
    }
    private void BuildYear(CityYear c,int year)
    {
        if(capacity>=c.People)return;
        int remaining=c.People-capacity;
        // Builders can extend several existing courts per season. Some sites
        // need time to mature, and rebuilding is suspended during a shortage.
        int allowance=c.Shortage==0 && c.Revenue>=c.Upkeep?
            Math.Min(c.Builders*18,remaining*(RoadGrade==1?48:RoadGrade==2?66:73)/100):0;
        if(Network && year>1)allowance=Math.Min(allowance,growthRegion!.National[year-2].Economy.At(Country!.Value.Role).Frames);
        var appeal=new float[Plots.Count];
        foreach(var p in homes)
            appeal[p.Id]=p.Access+Attraction(p)+values[year-1][p.Id].Score*.28f;
        while(capacity<c.People)
        {
            Plot? best=null;
            float highest=float.NegativeInfinity;
            foreach(var p in homes)
            {
                if(p.Borough>0 && Boroughs[p.Borough-1].Centre.Stage==0 && !Network)continue;
                if(p.Fringe && c.People<34000 && p.Seats==0)continue;
                bool adding=p.Seats>0;
                float score=appeal[p.Id]+Math.Min(p.Neighbours,7)*(Network?7:5);
                if(Network && p.Borough>0 && Boroughs[p.Borough-1].Centre.Stage==0)score-=88;
                if(Network)
                {
                    float risk=p.Soil is "Wet silt" or "Seasonally wet clay"?1:p.Soil=="Slope debris"?.55f:.15f;
                    if(!adding)score-=risk*(c.Civic.Drains<c.People?55:16);
                    if(adding && c.Civic.Clean<c.People*.90f)score-=45;
                    if(p.Frontage!.Trunk && c.Road>c.River)score+=18;
                }
                if(adding)
                {
                    int extra=Country?.Shared==true && c.People>=37000 && p.MaxFloors>1 && p.Width>=10.4f?2:0;
                    if(allowance<=0 || p.Stage>=p.Limit+extra ||
                       year-p.LastWork<3+p.Tone%4 || p.Neighbours<3 ||
                       p.Stage>=1 && RoadGrade<2 || p.Stage>=2 && RoadGrade<3)continue;
                    score+=30-18*p.Stage+Math.Min(18,year-p.FirstYear);
                }
                else
                {
                    // A gap can persist beside an expensive frontage. Busy
                    // workshops can also attract a separate cluster of homes.
                    score-=((p.Id*37+Seed*13)%101)*.53f;
                    if(p.Neighbours==0 && capacity>0)score-=26;
                }
                if(score>highest){highest=score;best=p;}
            }
            if(best==null)break;
            var site=best;
            bool rebuild=site.Seats>0;
            if(!rebuild)
            {
                site.FirstYear=year;
                site.Quarter=RoadGrade-1;
                // An infill court belongs to the street that already surrounds it.
                if(site.Neighbours>=5 && site.Nearby.Any(p=>p.Seats>0 && p.At.DistanceSquaredTo(site.At)<29*29))
                    site.Quarter=site.Nearby.Where(p=>p.Seats>0)
                        .OrderBy(p=>p.At.DistanceSquaredTo(site.At)).First().Quarter;
                foreach(var near in site.Nearby)near.Neighbours++;
            }
            else site.Stage++;
            int places=site.BaseSeats;
            if(site.Stage>site.MaxFloors)places-=4;
            if(Country?.Shared==true && site.Stage>site.Limit)places+=4;
            // Narrow rented rooms and shop lofts make more intensive use
            // of each rebuilt frontage close to the main thoroughfare.
            if(rebuild && site.Quarter==0)places+=Near(MainRoadDistance(site.At),110,5);
            var tier=values[year-1][site.Id].Tier;
            places+=tier==Housing.Low?places/4:tier==Housing.High?-places/4:0;
            if(Network)places=Census.RoundUp(capacity+places)-capacity;
            site.LastWork=year;
            site.Seats+=places;capacity+=places;
            if(rebuild)allowance-=places;
            Works.Add(new(site,year,site.Stage,places));
        }
    }
    private void Occupy()
    {
        foreach(var p in homes)p.Residents=p.Seats=p.Stage=p.LastWork=0;
        foreach(var b in Boroughs){b.Residents=b.Buildings=0;b.Radius=0;}
        AddedBeds=Rebuilt=NewCourts=RecentWorks=0;
        int remaining=People;
        foreach(var work in Works)
        {
            if(work.Year>Year)break;
            var p=work.Site;
            p.LastWork=work.Year;p.Stage=work.Stage;p.Seats+=work.Places;
            int taken=Math.Min(remaining,work.Places);
            p.Residents+=taken;remaining-=taken;
            if(p.Borough>0 && !p.Fringe)
            {
                var b=Boroughs[p.Borough-1];
                b.Residents+=taken;
                if(work.Stage==0)b.Buildings++;
                b.Radius=Math.Max(b.Radius,p.At.DistanceTo(b.Centre.Bounds.GetCenter())+16);
            }
            if(work.Stage==1)Rebuilt++;
            if(work.Stage>0)AddedBeds+=work.Places;
            if(Year-work.Year<3)
            {
                if(work.Stage==0)NewCourts++;
                else RecentWorks++;
            }
        }
    }
    internal string QuarterName(int quarter)=>quarter switch {
        0=>Peak<900?"Village centre":"Old town",
        1=>Site==Ground.Delta?"Inner wards":Site==Ground.Ridge?"Terrace quarter":"Gate quarter",
        _=>"Outer suburbs"};
    internal string QuarterSummary()
    {
        var rows=homes.Where(p=>p.Built).GroupBy(p=>p.Quarter).OrderBy(q=>q.Key);
        return string.Join("\n\n",rows.Select(q=>$"{QuarterName(q.Key)}   ·   from Y{q.Min(p=>p.FirstYear)}\n"+
            $"{q.Sum(p=>p.Residents):N0} people in {q.Count()} courts\n"+
            $"{q.Average(p=>p.Residents):0.0} per court   ·   {q.Count(p=>p.Stage>0)} enlarged"));
    }
    internal string Construction(Plot p)=>string.Join("\n",Works.Where(w=>w.Site==p && w.Year<=Year)
        .Select(w=>$"Y{w.Year}   "+(w.Stage==0?"First house":w.Stage<p.MaxFloors?"Upper floor":
            w.Stage==p.MaxFloors?"Rear dwellings":"Rooms divided")+$"   +{w.Places}"));
}
