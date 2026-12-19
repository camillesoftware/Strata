using System;
using System.Linq;
using Strata.Simulation.Millennium;

public partial class SurveyView
{
    private bool useTransport;
    private Godot.Button visitCourt=null!;
    private void VisitCourt()
    {
        int plot=em.Plot;
        var yard=em.History.Years[em.Date-1].Cities[em.City].Transport?.Yards
            .FirstOrDefault(y=>y.Plot==plot && y.Kind==YardKind.House);
        if(yard is not {FirstDoor:>0} home)return;
        SwitchMap(1);em.Plot=plot;em.FocusWard(plot,7);
        Report(3);emDoor.Value=home.FirstDoor;RefreshEmpire();
    }
    private void OpenTransport()
    {
        bool start=millennium==null;
        if(start)
        {
            useCustoms=true;
            BuildEmpire();
            emSeed.Value=7;
        }
        bool rebuild=!useTransport && em.History!=null;
        useTransport=true;
        ShowEmpire();
        if(rebuild)GenerateEmpire(false);
        SwitchMap(6);
        if(start)SeekEmpire(210);
    }
    private string TeamReport(TransportYear v)
    {
        var roads=v.Roads;
        string local="";
        if(em.Plot>=0)
        {
            var site=v.Yards.FirstOrDefault(y=>y.Plot==em.Plot);
            var links=roads.Where(x=>x.A==em.Plot || x.B==em.Plot).OrderByDescending(x=>x.Trips).ToArray();
            local=$"PARCEL {em.Plot+1}   /   {links.Length} links\n";
            var lanes=em.History.Alleys(em.City,em.Plot).Where(l=>l.Since<=em.Date).ToArray();
            local+=$"{lanes.Count(l=>l.Cart)} cart lanes · {lanes.Count(l=>!l.Cart)} back alleys\n";
            if(site.Stalls>0)
            {
                local+=site.Kind switch {
                    YardKind.Pasture=>"Grazing and night pens",
                    YardKind.Livery=>"Public stabling and cart yard",
                    _=>$"{site.HomeCount} large homes · first #{site.FirstDoor}"};
                local+=$"   Y{site.Since}\n{site.Horses:N0} horses · {site.Oxen:N0} oxen\n{site.Animals:N0} of {site.Stalls:N0} stalls in use\n";
            }
            foreach(var r in links.Take(3))
                local+=$"{(r.Crossing!=0?"Bridge":r.Grade.ToString())}   {r.Trips:N0}/day · built Y{r.Since}\n";
            if(links.Length>0)
            {
                var busiest=links[0];
                local+=$"Busiest   {busiest.Trips:N0} / {busiest.Capacity:N0} daily\nLast surface change   Y{busiest.Improved}\n";
            }
            local+="\n";
        }
        string Line(YardKind kind,string name)
        {
            var sites=v.Yards.Where(y=>y.Kind==kind).ToArray();
            return $"{name}   {sites.Sum(y=>y.Animals):N0} / {sites.Sum(y=>y.Stalls):N0}\n";
        }
        return local+$"WORKING ANIMALS   /   Y{em.Date}\n{v.Horses:N0} horses   ·   {v.Oxen:N0} oxen\nNeeded   {v.Needed:N0}   ·   Short   {Math.Max(0,v.Needed-v.Animals):N0}\nArrivals   {v.Acquired:N0}   ·   Retired   {v.Retired:N0}\n\n"+
            "STALLS IN USE   /   OPENING STOCK\n"+Line(YardKind.Pasture,"Outside pens")+Line(YardKind.Livery,"Town yards")+Line(YardKind.House,"House courts")+
            $"Large homes   {v.Yards.Sum(y=>y.HomeCount):N0}\nMeadow hay   {v.MeadowHay:N0}\nGrain for feed   {v.Fodder:N0}\nFeed eaten   {v.FeedEaten:N0} rations\nWinter reserve   {v.HayClosing:N0}\n\n"+
            $"HAULAGE   /   load units\nUsed   {v.HaulUsed:N0} / {v.HaulLimit:N0}\nNext year's delay   {v.Delay}%\n\n"+
            $"STREETS   /   {roads.Length:N0} links\nMain   {roads.Count(r=>r.Grade==Way.Main)}   ·   Local   {roads.Count(r=>r.Grade==Way.Street)}   ·   Tracks   {roads.Count(r=>r.Grade==Way.Track)}\nInterior lanes   {v.LaneCount:N0}\nImproved   {v.Upgrades}   ·   Road crews   {v.RoadWork}\nStable crews   {v.StableWork}\nStalls withdrawn   {v.Relocated}";
    }

    private static string HomeStable(CityLedger c,int plot,int door)
    {
        if(c.Transport==null)return "";
        var site=c.Transport.Yards.FirstOrDefault(y=>y.Plot==plot && y.Kind==YardKind.House);
        int index=site.HomeIndex(door);
        if(index<0)return "";
        int horses=Math.Clamp(site.Horses-index*2,0,2);
        return $"\n\nLARGE HOME   /   REAR COURT\n2 stalls   ·   {horses} horses   ·   {Math.Clamp(site.Animals-index*2,0,2)-horses} oxen";
    }
}
