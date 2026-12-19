using System;
using System.Linq;
using System.Collections.Generic;
using Godot;

internal partial class StreetWorld
{
    // These indices describe a microsite. Grade and wetness are surveyed.
    // Substrate and ease of gathering are estimates, not extra economic output.
    private readonly record struct Habitat(float Water,float Rich,float Cool,float Use)
    {
        internal float Heath=>(2-Water-Rich)*.5f;
    }
    private float rainBalance,coolness,fertility,harvest,canopy;
    private Vector2[] settlements=[];
    private static float Unit(float x)=>Math.Clamp(x,0,1);
    private void ReadForestHistory()
    {
        var history=plan.History;
        var years=history.Years.Take(plan.Year).TakeLast(12).Select(y=>y.Cities[plan.City]).ToArray();
        var site=history.Sites[plan.City];
        var normal=history.NormalTemperature(plan.City);
        coolness=Unit((14-(float)years.Average(y=>y.Climate?.Mean??normal))/9);
        rainBalance=(float)years.Average(y=>(y.Wildlife.Rain-100)/95.0-
            (y.Climate?.Events.HasFlag(Strata.Simulation.Millennium.Hazard.Drought)==true?.12:0))+(site.Water-90)*.003f;
        fertility=(site.Fertility-19)*.047f;
        canopy=(float)years[^1].Wildlife.Canopy;
        double cut=years.Sum(y=>(double)y.Timber.Produced);
        harvest=(float)(cut/Math.Max(1,cut+years[^1].StandingTimber));
        // One point per occupied block, plus rural settlements before annexation.
        settlements=homeLots.GroupBy(l=>(l.At/28).Floor()).Select(g=>g.First().At)
            .Concat(valley.Wards.Where(w=>w.Soil.Hamlet>0 && history.Years[plan.Year-1].Land[plan.City].People>0)
            .Select(w=>V(w.Point))).ToArray();
    }
    private readonly Dictionary<Vector2,string> forestNames=[];
    private void NameWoods()
    {
        foreach(var g in groves)
        {
            var h=habitats[g];
            var trees=stands.Where(b=>(b.Key-CellAt(g)).LengthSquared()<=2)
                .SelectMany(b=>b.Value).Where(t=>t.At.DistanceSquaredTo(g)<55*55).ToList();
            var dominant=trees.GroupBy(t=>t.Species).OrderByDescending(group=>group.Count()).Take(2).ToArray();
            string kind=GladeOpening(g)>.85f?"Clearing":h.Use>.63f?"Worked wood":
                h.Water>.86f?"Wet woodland":h.Heath>.72f?"Dry woodland":h.Use<.16f?"Wild wood":"Woodland";
            forestNames[g]=kind+"   ·   "+string.Join(" / ",dominant.Select(group=>group.Key));
        }
    }
    private int PlantWard(Vector2 p)
    {
        if(plantWards.TryGetValue(CellAt(p),out var wards))
            foreach(int i in wards)
                if(Geometry2D.IsPointInPolygon(p,plantBounds[i]))return i;
        return -1;
    }
    private Habitat SiteAt(Vector2 p,int ward)
    {
        var soil=valley.Wards[ward].Soil;
        float slope=Unit(soil.Grade/30f);
        float river=Unit(1-Bank(p)/84);
        float drain=Local(LocalSeed,p,901,114);
        float wet=Unit(.49f+rainBalance+.16f*(coolness-.5f)+river*.59f+soil.Wet*.014f
            -.23f*slope-.32f*drain+.17f*Local(LocalSeed,p,903,41));
        float rich=Unit(.58f+fertility-.21f*slope-.25f*drain+.35f*Local(LocalSeed,p,905,86)+.14f*river);
        float nearest=500*500;
        foreach(var home in settlements)nearest=Math.Min(nearest,home.DistanceSquaredTo(p));
        float access=Unit(1-MathF.Sqrt(nearest)/425);
        float road=0;
        if(cells.TryGetValue(CellAt(p),out var cell))
            foreach(var way in cell.Paths)road=Math.Max(road,Unit(1-way.Nearest(p).DistanceTo(p)/62));
        float use=Unit((access*(.94f+.38f*harvest)+road*(.09f+.21f*harvest))*(1-.25f*slope-.16f*river));
        return new(wet,rich,Unit(coolness+.15f*(slope-.5f)),use);
    }
    // Log preferences multiply the local wildlife population. No species
    // can be introduced where its simulation population is zero.
    private static float Preference(string name,Habitat h,float light)
    {
        float moist=1-Math.Abs(h.Water-.58f)*2;
        return name switch
        {
            "Scots pine"=>10*(h.Heath-.51f)+2.3f*(light-.55f)-2*h.Water,
            "Norway spruce"=>3.3f*(h.Cool-.5f)+2.6f*moist-1.3f*h.Rich-1.1f*light,
            "European beech"=>3*h.Rich+2.2f*moist-2.15f*light-1.25f,
            "English oak"=>1.7f*h.Rich+1.6f*h.Water+1.6f*light-1.9f,
            "Silver birch"=>3.9f*light+1.3f*h.Heath-2.5f,
            "Aspen"=>3.6f*light+h.Water-2.3f,
            "Common ash"=>2.4f*h.Rich+1.8f*h.Water-1.85f,
            "White willow"=>9*(h.Water-.72f)+light,
            _=>-3+2*h.Use
        };
    }
    private string? Establish(Vector2 p,int ward,Habitat site,float light)
    {
        Span<double> weights=stackalloc double[treeMaps.Count];
        double total=0;
        for(int i=0;i<treeMaps.Count;i++)
        {
            var (name,density)=treeMaps[i];
            float seedSource=Local(LocalSeed,p,100+i,53)*2.3f;
            total+=density[ward]*Math.Exp(seedSource+Preference(name,site,light));
            weights[i]=total;
        }
        double roll=total*(Sample(TreeSeed(p),118)+1)*.5;
        for(int i=0;i<weights.Length;i++)if(roll<weights[i])return treeMaps[i].Name;
        return null;
    }
}
