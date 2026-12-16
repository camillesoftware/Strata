using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static SurveyChecks;

public partial class SurveyView
{
    private void FarmTests()
    {
        try
        {
            var uses=new HashSet<string>();
            var shelters=new HashSet<string>();
            int irrigated=0, plots=0,changes=0, expansions=0,empty=0, deaths=0, births=0;
            for(int seed=1;seed<=128;seed++)
            {
                var v=new FarmValley(seed);
                Require(v.Weather.Length==160 && v.Lots.Count>4 && v.Population>10,"Missing farms "+seed);
                Require(v.Stream.Length>10 && v.Bridges.Count>0 && v.Tracks.Count>=2,"Access "+seed);
                Require(v.History.Length==160,"Year count");
                Require(v.Lots.Any(l=>l.House.Kind=="Home"),"No homes");
                for(int i=0;i<v.Lots.Count;i++)
                {
                    var edge=FarmValley.Boundary(v.Lots[i]);
                    Require(v.Parcels.All(p=>!FarmValley.Touches(edge,p.Edge)),"Field overlaps yard "+seed);
                    Require(v.Lots.Take(i).All(l=>!FarmValley.Touches(edge,FarmValley.Boundary(l))),"Shared yard "+seed);
                }
                foreach(var h in v.Lots)
                {
                    Require(v.Lots.Count(b=>b.At.DistanceTo(h.At)<13)==1,"Buildings too close");
                    Require(v.Parcels.All(f=>!f.Contains(h.At)),"Home footprint");
                }
                for(int y=0;y<160;y++)
                {
                    var a=v.History[y];
                    var lots=a.Sites.OfType<FarmValley.Lot>().ToArray();
                    foreach(var lot in lots)
                    {
                        var shapes=FarmValley.Parts.Select(p=>FarmValley.Shape(lot,p)).Where(r=>r.HasArea()).ToArray();
                        for(int n=0;n<shapes.Length;n++)
                            Require(FarmValley.Court.Encloses(shapes[n]) && !shapes.Take(n).Any(r=>r.Intersects(shapes[n])),"Overlapping rooms "+seed);
                        foreach(var shelter in new[]{lot.Stock.Fold,lot.Stock.Coop,lot.Stock.Hutch})
                            if(shelter.Exists)
                            {
                                Require(shelter.Since<=y+1&&(lot.House.Occupied||shelter.Head==0),"Unattended animals");
                                if(shelter.Head>0)shelters.Add(shelter.Kind!);
                            }
                    }
                    foreach(var species in new[]{"Cattle","Sheep","Goats"})
                    {
                        int count=lots.Where(l=>l.Stock.Fold.Kind==species).Sum(l=>l.Stock.Fold.Head);
                        var paddocks=v.Parcels.Select(p=>p.Years[y]).Where(p=>p.Crop==species).ToArray();
                        Require(paddocks.All(p=>p.Sheltered<=p.Animals)&&paddocks.Sum(p=>p.Sheltered)==count,"Animal ledger");
                    }
                    Require(a.Count==a.People.Distinct().Count()&&lots.Sum(l=>l.House.Residents.Length)==a.Count,"Census "+seed);
                    Require(lots.All(l=>l.House.Built<=y+1 && (l.House.Occupied||l.House.Residents.Length==0)),"Future house");
                    Require(v.Parcels.Where(f=>f.Years[y].Crop!="Wild").Sum(f=>f.Area)<=a.Budget+.001f,"Land budget");
                    if(y>0)
                    {
                        var prev=v.History[y-1];
                        Require(prev.Count+a.Born+a.Arrived-a.Died-a.Left==a.Count,"Population balance "+seed+" "+y);
                        Require(a.People.Except(prev.People).Count()==a.Born+a.Arrived,"New people");
                        changes+=a.Built;expansions+=a.Extensions;empty+=a.Empty;births+=a.Born;deaths+=a.Died;
                    }
                    Require(v.Withdrawn[y]<=v.Supply[y]+.15f,"Overdraw "+seed);
                    Require(Math.Abs(v.Withdrawn[y]-v.Parcels.Sum(f=>f.Years[y].Irrigation))<.15f,"Water ledger");
                }
                foreach(var f in v.Parcels)
                {
                    Require(f.Area>0 && f.Contains(f.Centre) && Geometry2D.TriangulatePolygon(f.Edge).Length>0,"Polygon "+seed);
                    Require(v.Parcels.Count(q=>q.Contains(f.Centre))==1,"Shared acreage");
                    Require(v.Lots.All(h=>!f.Contains(h.At)),"Building on field");
                    plots++;
                    foreach(var a in f.Years)
                    {
                        uses.Add(a.Crop);
                        if(a.Irrigation>0){irrigated++;Require(f.Canal&&f.WaterHead>0,"Uphill diversion");}
                        Require(a.Yield>=0 && float.IsFinite(a.Yield) && (a.Crop!="Fallow" || a.Yield==0),"Harvest");
                        foreach(var c in FarmValley.Crops)
                            if(c.Name==a.Crop) Require(FarmValley.Eligible(f.Soil,c),"Unsuitable "+a.Crop);
                    }
                }
                if(seed<=12) GD.Print($"{seed} {v.Name} sites {v.Lots.Count} | people/homes/empty "+string.Join(" ",new[]{0,25,49,99,159}.Select(y=>v.History[y]).Select(a=>$"{a.Count}/{a.Homes}/{a.Empty}"))+$" built {v.History.Skip(1).Sum(a=>a.Built)} expanded {v.History.Sum(a=>a.Extensions)}");
            }
            GD.Print($"VILLAGE_HISTORY {changes} built {expansions} extended {empty} empty house years {births} births {deaths} deaths");
            Require(changes>0&&expansions>0&&empty>0&&births>0&&deaths>0,"Missing village change");
            Require(shelters.SetEquals(["Sheep","Cattle","Goats","Chickens","Rabbits"]),"Missing species");
            var a1=new FarmValley(37);var a2=new FarmValley(37);
            Require(a1.Chronicle.SequenceEqual(a2.Chronicle) && a1.History.Zip(a2.History).All(t=>
                t.First.People.SequenceEqual(t.Second.People)),"Chronology changed");
            Require(a1.Parcels.Zip(a2.Parcels).All(t=>t.First.Edge.SequenceEqual(t.Second.Edge)&&
                t.First.Years.SequenceEqual(t.Second.Years)),"Seed changed");
            Require(irrigated>0 && new[]{"Orchard","Cattle","Goats","Sheep","Wheat","Fallow"}.All(uses.Contains),"Land diversity");
            GD.Print($"FARM_TEST_OK {plots} parcels, {irrigated} irrigated field years, "+string.Join(", ",uses));
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
