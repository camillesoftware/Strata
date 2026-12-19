using Godot;
using Strata.Core;
using System;
using System.Linq;

public partial class SurveyView
{
    private MapPick FirstHome(int t,int preferred)
    {
        var town=CurrentPage.Towns[t];
        for(int n=0;n<town.Districts.Length;n++)
        {
            int d=(Math.Max(0,preferred)+n)%town.Districts.Length;
            int h=Array.FindIndex(town.Districts[d].Buildings,VillagePlan.CanOpen);
            if(h>=0) return new(t,d,h);
        }
        return new(t);
    }
    private void Navigate(int level)
    {
        if (explorerMap.Page==null) return;
        if(explorerMap.Valley!=null){LocalFrame(level);return;}
        int t=explorerMap.HighlightTown;
        var pick=explorerMap.Selection;
        int d=pick.Town==t && pick.District>=0 ? pick.District : 0;
        var diagram=explorerMap.Layouts[t];
        switch(level)
        {
            case 0: explorerMap.PlanetView(); break;
            case 1: explorerMap.RegionView(); break;
            case 2:
                explorerMap.Frame(explorerMap.TownOrigin(t)+diagram.Bounds.GetCenter(),diagram.Bounds.Size,.96f);
                break;
            case 3:
                var ward=diagram.Districts[d];
                explorerMap.Frame(explorerMap.TownOrigin(t)+ward.GetCenter(),ward.Size,.80f);
                break;
            case 4:
                if(pick.Town!=t || pick.Building<0 ||
                   !VillagePlan.CanOpen(ActiveTown.Districts[d].Buildings[pick.Building]))
                    pick=FirstHome(t,d);
                if(pick.Building>=0)
                {
                    if(explorerMap.RoofMode==2) { explorerMap.RoofMode=0; roofMenu.Select(0); }
                    InspectPoint(pick,true);
                }
                break;
        }
        explorerMap.GrabFocus();
    }
    private void FocusOn(MapPick p)
    {
        if(explorerMap.Valley is {} v)
        {
            if(explorerMap.PlanVisible && v.Country.Shared && explorerMap.HousingLayer is 2 or 6 or 7)
            {
                PlayHistory(0,false);
                for(int n=1;n<=v.Market.Length;n++)
                {
                    int t=(explorerMap.SeasonIndex+n)%v.Market.Length;
                    var c=v.Market[t].Civic;
                    if(c.Burned+c.Illness==0)continue;
                    ChangeHousing(6);SeekHistory(t+1);return;
                }
                pickedPlace.Text="No fires or outbreaks in this replay";
                return;
            }
            int id=v.Returns[explorerMap.SeasonIndex].Example;
            if(explorerMap.Report==13 && id>=0)
            {
                PlayHistory(0,false);
                VisitLocal(v.Parcels[id].Centre,true);
            }
            else FocusLocal();
            return;
        }
        if(p.Town>=0)
        {
            var t=CurrentPage.Towns[p.Town];
            var origin=explorerMap.TownOrigin(p.Town);
            var layout=explorerMap.Layouts[p.Town];
            if(p.Building>=0)
            {
                var house=t.Districts[p.District].Buildings[p.Building];
                explorerMap.Frame(explorerMap.BuildingCentre(p.Town,p.District,p.Building),house.Area.Size*2,.76f);
            }
            else if(p.Garden>=0)
            {
                var g=t.Districts[p.District].Gardens[p.Garden];
                var r=new Rect2(g[0]*2,g[1]*2,g[2]*2,g[3]*2);
                explorerMap.Frame(origin+layout.Districts[p.District].Position+r.GetCenter(),r.Size,.65f);
            }
            else if(p.Plot>=0)
            {
                var field=layout.Plots[p.Plot];
                explorerMap.Frame(origin+field.GetCenter(),field.Size,.72f);
            }
            else Navigate(3);
        }
        else if(p.Cell>=0)
        {
            if(explorerMap.Across>600000) Navigate(1);
            else explorerMap.Frame(explorerMap.CellCentre(p.Cell),new(18000,9000));
        }
        else if(p.Planet>=0) explorerMap.FocusPlanetSample(p.Planet);
        explorerMap.GrabFocus();
    }
    private void InspectPoint(MapPick p,bool focus)
    {
        if(explorerMap.Page==null || p.Planet<0 && p.Cell<0 && p.Town<0) return;
        observed=p;
        observedTown=p.Town<0 ? null : CurrentPage.Towns[p.Town];
        if (!information.Visible) ToggleDetails();
        Describe(p,true);
        if (focus) FocusOn(p);
    }
    private void ReadExplorerRecord(int n)
    {
        var p=explorerMap.Selection;
        if(p.Building<0) return;
        var records=CurrentPage.Towns[p.Town].Districts[p.District].Buildings[p.Building].Records;
        if(records.Length==0) return;
        recordIndex=Math.Clamp(n,0,records.Length-1);
        recordPrev.Disabled=recordIndex==0; recordNext.Disabled=recordIndex==records.Length-1;
        recordBody.Text=$"Record {recordIndex+1} of {records.Length}\n"+records[recordIndex];
    }
    private void Describe(MapPick p, bool reset)
    {
        explorerMap.Selection=p;
        if(p.Town>=0) explorerMap.HighlightTown=p.Town;
        var town=ActiveTown;
        var f=town.Farm;
        townsMenu.Select(Array.IndexOf(townsOrder,explorerMap.HighlightTown));
        travelIn.Disabled=FirstHome(explorerMap.HighlightTown,0).Building<0;
        bookRow.Visible=recordBody.Visible=false;
        recordBody.Text="";
        if(reset) { recordIndex=0; scrollInfo.ScrollVertical=0; }
        pickedPlace.Text="";
        focusPick.Text=focusPick.AccessibilityName="Focus selection";
        yearSummary.Text=$"{town.Name}   /   Year {CurrentPage.Year}\n{town.Population:N0} residents · {town.Districts.Sum(w=>w.Buildings.Count(b=>b.Kind=="Home" && b.Occupied))} homes\n"+
            $"{f.Food:N0} food produced · {f.Demand:N0} required\n{f.Imports:N0} imported · {f.Exports:N0} exported\n{Ha(f.Worked)} worked · {Ha(f.Resting)} resting";
        if(p.Planet>=0)
        {
            var w=explorerMap.World!;
            var sample=w.Points[p.Planet];
            pickedKind.Text="PLANET   /   TERRAIN";
            pickedName.Text=w.Names.Settings[sample.Setting];
            pickedPlace.Text=Coords(WorldRelief.At(p.Planet));
            pickedBody.Text=$"Elevation  {sample.Height:N0} m\nSurface  {w.Names.Rocks[sample.Rock]}\nSediment  {sample.Cover:N0} m\nMineral potential  {sample.Prospect}/100\n\nThe highlighted Edrin survey has detailed settlement history. Use Region to return to it.";
        }
        else if(p.Cell>=0)
        {
            var land=explorerMap.Land!;
            int i=p.Cell;
            var a=land.Data; var names=land.Legend;
            pickedKind.Text=$"EDRIN   /   CELL {i}";
            pickedName.Text=a.Water[i]!=0 ? names.Water[a.Water[i]] : names.Biomes[a.Biome[i]];
            pickedPlace.Text=Coords(Geography.Project(land.Center,i%land.Width,i/land.Width,land.Width,land.Rows));
            pickedBody.Text=$"Elevation  {a.Height[i]:N0} m\nSlope  {a.Slope[i]}%\nRock  {names.Rocks[a.Rock[i]]}\n"+
                $"Soil  {names.Soils[a.Soil[i]]} · {a.SoilDepth[i]} cm\nRain  {a.Rain[i]:N0} mm/year\nTemperature  {a.Temp[i]/10d:0.#} °C\n"+
                $"Food  {a.Food[i]}   Timber  {a.Timber[i]}\nFlood risk  {a.Flood[i]}/100\n\nTerrain survey · 1 km². The timeline changes settlement records.";
        }
        else if(p.Plot>=0)
        {
            var field=f.Plots[p.Plot];
            pickedKind.Text=town.Name.ToUpperInvariant()+"   /   FIELD";
            pickedName.Text=field.Label;
            pickedPlace.Text=$"{Ha(field.Area)} · survey cell {field.Cell}";
            pickedBody.Text=$"{field.Workers} workers\n{field.Harvest} rations harvested\n{field.Harvest*10000.0/field.Area:0.#} rations per ha\n"+
                (field.Workers>0 ? $"Household  {field.House}" : "Land at rest")+
                "\n\nRecorded survey square. Area estimated from crop and labour. The exact boundaries and tracks are reconstructed.";
        }
        else if(p.Building>=0)
        {
            var ward=town.Districts[p.District];
            var b=ward.Buildings[p.Building];
            pickedKind.Text=$"{town.Name.ToUpperInvariant()}   /   {ward.Name}";
            pickedName.Text=b.Label;
            pickedPlace.Text=$"{b.Material} · {2*b.W} × {2*b.H} m · built {b.Built}";
            string detail=$"Condition {b.Condition}% · {(b.Occupied?"Occupied":"Vacant")}";
            if(p.Fixture>=0) detail=VillagePlan.InteriorItems(b)[p.Fixture]+"\n\n"+detail;
            if(b.Residents.Length>0)
            {
                detail+="\n\n"+string.Join("\n",b.Residents)+$"\n\n{b.Demand} rations needed per year";
                if(f.Harvest>0) detail+=$"\n{Ha((double)b.Demand*f.Worked/f.Harvest)} at local field yield";
                var managed=f.Plots.Where(q=>q.Workers>0 && q.House==b.Name).ToArray();
                if(managed.Length>0) detail+=$"\n{Ha(managed.Sum(q=>q.Area))} worked · {managed.Sum(q=>q.Harvest)} grown";
            }
            if(VillagePlan.CanOpen(b)) detail+="\n\n"+VillagePlan.InteriorSummary(b);
            pickedBody.Text=detail;
            if(b.Records.Length>0)
            {
                bookRow.Visible=recordBody.Visible=true;
                ReadExplorerRecord(recordIndex);
            }
        }
        else if(p.Garden>=0)
        {
            var g=town.Districts[p.District].Gardens[p.Garden];
            pickedKind.Text=town.Name.ToUpperInvariant()+"   /   GARDEN";
            pickedName.Text="Kitchen garden";
            pickedPlace.Text=$"{g[2]*2} × {g[3]*2} m · {g[2]*g[3]*4} m²";
            pickedBody.Text="A garden beside the homes. Its area and produce are separate from the field accounts.";
        }
        else
        {
            pickedKind.Text="SETTLEMENT   /   "+town.Cell;
            pickedName.Text=town.Name;
            pickedPlace.Text=p.District<0 ? (town.Districts.Length==1 ? "1 district" : $"{town.Districts.Length} districts") : town.Districts[p.District].Name;
            pickedBody.Text=string.Join("\n\n",town.Districts.Select(d=>$"{d.Name} · {d.Form}\n{d.Buildings.Length} buildings · {d.Gardens.Length} gardens · {d.Buildings.Sum(b=>b.Records.Length)} records"))+
                $"\n\n{f.Plots.Length} agricultural strips\n{f.Harvest:N0} field rations";
            focusPick.Text=focusPick.AccessibilityName="View settlement";
        }
        explorerMap.AccessibilityDescription=$"{pickedName.Text}. {pickedPlace.Text}. {pickedBody.Text}. {yearSummary.Text}";
        explorerMap.QueueRedraw();
    }
}
