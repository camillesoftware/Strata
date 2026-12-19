using System;
using System.Linq;
using System.Text;
using System.IO;
using Godot;
using Strata.Simulation.Millennium;

internal partial class EmpireCanvas
{
    internal int SpeciesIndex;
    internal double[] WildDensity=[];
    private void DrawWildlife()
    {
        if(WildDensity.Length!=outlines.Length)return;
        var species=WildlifeYear.Species[SpeciesIndex];
        var weights=species.PerKm2;
        // The reference scale stays fixed through time. Mark saturated wards
        // with the + on the legend and keep the exact value in the inspector.
        double top=new[]{weights.Woods,weights.Fields,weights.Meadow,weights.Wetland,weights.Town}.Max();
        var low=new Color("183137");var mid=new Color("439887");var high=new Color("FFDA75");
        Color Tint(double d)
        {
            float t=(float)Math.Clamp(d,0,1);
            return t<.5f?low.Lerp(mid,t*2):mid.Lerp(high,t*2-1);
        }
        DrawRect(new Rect2(World(Vector2.Zero),Size/MapZoom),new Color("10212A"));
        for(int p=0;p<outlines.Length;p++)
        {
            var poly=outlines[p];
            DrawColoredPolygon(poly,Tint(WildDensity[p]/top));
            DrawPolyline(poly,new Color("10242D42"),.85f/MapZoom,true);
        }
        Water();
        if(Plot>=0)DrawPolyline([..outlines[Plot],outlines[Plot][0]],new Color("FFFBDB"),3/MapZoom,true);
        DrawSetTransform(Vector2.Zero);
        for(int i=0;i<junctions.Length;i++)
        {
            int village=valley.Wards[i].Soil.Hamlet;
            bool centre=i==EmpireHistory.Centre;
            if(!centre && village==0)continue;
            var pt=Screen(junctions[i]);
            DrawCircle(pt,centre?6:4,new Color("10262B"));
            DrawCircle(pt,centre?4:2,new Color("FAF3DA"));
            if(centre || zoom>1.65f)Label(pt+new Vector2(0,24),centre?Site.Name:Villages[village],14);
        }
        var font=GetThemeDefaultFont();
        var ink=new Color("F5ECD2");
        DrawRect(new Rect2(14,14,306,86),new Color("0A1A21F2"));
        DrawString(font,new(28,39),species.Name,fontSize:17,modulate:ink);
        for(int i=0;i<92;i++)DrawRect(new Rect2(28+3*i,51,3,9),Tint(i/91d));
        DrawString(font,new(28,85),"0",fontSize:14,modulate:ink);
        DrawString(font,new(28,85),$"{top/2:N0}",HorizontalAlignment.Center,276,14,ink);
        DrawString(font,new(28,85),$"{top:N0}+ / km²",HorizontalAlignment.Right,276,14,ink);
    }
}

public partial class SurveyView
{
    private OptionButton wildlifeSpecies=null!,wildlifeGroup=null!;
    private int WildPopulation(int year)=>em.History.Years[year-1].Cities[em.City].Wildlife.Count(em.SpeciesIndex);

    private void FillSpecies(SpeciesGroup group)
    {
        wildlifeGroup.Select((int)group);
        wildlifeSpecies.Clear();
        for(int i=0;i<WildlifeYear.Species.Count;i++)
            if(WildlifeYear.Species[i].Group==group)wildlifeSpecies.AddItem(WildlifeYear.Species[i].Name,i);
    }

    private void SelectGroup(int group)
    {
        FillSpecies((SpeciesGroup)group);
        SelectSpecies(wildlifeSpecies.GetItemId(0));
    }

    private void SelectSpecies(int index)
    {
        em.SpeciesIndex=index;
        var group=WildlifeYear.Species[index].Group;
        if(wildlifeGroup.Selected!=(int)group)FillSpecies(group);
        wildlifeSpecies.Select(wildlifeSpecies.GetItemIndex(index));
        emScroll.ScrollVertical=0;
        RefreshEmpire();
    }

    private string WildlifeReport(WildlifeYear survey)
    {
        int i=em.SpeciesIndex;
        var species=WildlifeYear.Species;
        var area=survey.Area;
        em.WildDensity=em.History.WildlifeMap(em.City,em.Date,i);
        string change=em.Date==1?"First survey":$"{survey.Count(i)-WildPopulation(em.Date-1):+#,0;-#,0;0} since last year";
        emRank.Text=$"WILDLIFE    /    {species[i].Group.ToString().ToUpperInvariant()}    /    Y{em.Date}";
        emStat.Text=$"Est. {survey.Count(i):N0}    ·    {survey.Density(i):N1} / km²";
        emMessage.Text=$"   Active season     ·     Survey area   {area.Total:N2} km²     ·     {change}     ·     Rainfall index   {survey.Rain}     ·     {em.History.Years[em.Date-1].Cities[em.City].Next:N0} residents";
        var text=new StringBuilder();
        if(em.Plot>=0)text.AppendLine($"Ward {em.Plot+1}     {em.WildDensity[em.Plot]:N1} / km²\n");
        if(species[i].Maturity>0)
        {
            var rates=species[i].PerKm2;
            var preferred=new[]{("Woodland",rates.Woods),("Fields",rates.Fields),("Meadow",rates.Meadow),
                ("Wetland",rates.Wetland),("Built land",rates.Town)}.MaxBy(pair=>pair.Item2).Item1;
            string unit=species[i].Group==SpeciesGroup.Trees?"trees":"flowering plants";
            text.AppendLine($"Estimated {unit}");
            text.AppendLine($"{preferred}   ·   Maturity {species[i].Maturity} yr\n");
        }
        text.AppendLine("VALLEY   /   LAND COVER");
        text.AppendLine($"Woods  {area.Woods/area.Total:P0}    ·    Crops  {area.Fields/area.Total:P0}");
        text.AppendLine($"Meadow  {area.Meadow/area.Total:P0}    ·    Wetland  {area.Wetland/area.Total:P0}");
        text.AppendLine($"Built land  {area.Town/area.Total:P0}");
        foreach(var group in Enum.GetValues<SpeciesGroup>().OrderByDescending(g=>g==species[i].Group))
        {
            text.AppendLine($"\n{group.ToString().ToUpperInvariant()}    /    COUNT   ·   PER KM²");
            for(int s=0;s<species.Count;s++)
            {
                if(species[s].Group!=group)continue;
                string name=species[s].Name;
                text.AppendLine($"{(s==i?"› ":"")}{name}   {survey.Count(s):N0}  ·  {survey.Density(s):N1}");
            }
        }
        return text.ToString().ReplaceLineEndings("\n");
    }

    private async System.Threading.Tasks.Task CheckWildlife(string folder)
    {
        Directory.CreateDirectory(folder);
        SwitchMap(9);
        foreach(var (index,year,name) in new[]{(0,100,"Wildlife"),(4,420,"Game"),(11,900,"Insects"),
            (12,100,"Trees"),(19,420,"Willow"),(28,100,"Flowers"),(30,900,"Iris")})
        {
            SelectSpecies(index);SeekEmpire(year);
            SurveyChecks.Require(em.WildDensity.Length==EmpireHistory.Plots && em.WildDensity.Max()>0 && emReport.Selected==16 &&
                wildlifeSpecies.GetSelectedId()==index && wildlifeGroup.Selected==(int)WildlifeYear.Species[index].Group,"Wildlife layer");
            if(DisplayServer.GetName()=="headless")continue;
            for(int i=0;i<4;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=GetViewport().GetTexture().GetImage();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),image.SavePngToBuffer());
        }
        using(var csv=new StreamWriter(Path.Combine(folder,"Wildlife.csv")))
        {
            csv.WriteLine("Settlement,Year,Group,Species,EstimatedCount,PerSquareKm,SurveySquareKm,WoodsKm2,FieldsKm2,MeadowKm2,WetlandKm2,BuiltKm2,RainIndex");
            foreach(var year in em.History.Years)
            {
                var w=year.Cities[em.City].Wildlife;var a=w.Area;
                for(int s=0;s<WildlifeYear.Species.Count;s++)
                {
                    var spec=WildlifeYear.Species[s];
                    csv.WriteLine(FormattableString.Invariant($"{em.History.Sites[em.City].Name},{year.Year},{spec.Group},{spec.Name},{w.Count(s)},{w.Density(s):F5},{a.Total:F6},{a.Woods:F6},{a.Fields:F6},{a.Meadow:F6},{a.Wetland:F6},{a.Town:F6},{w.Rain}"));
                }
            }
        }
        GD.Print($"WILDLIFE_SURVEY {em.History.Sites[em.City].Name} {em.History.CompletedYears} years");
        SelectSpecies(0);SeekEmpire(100);SwitchMap(8);
    }
}
