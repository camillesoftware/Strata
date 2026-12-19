namespace Strata.Simulation.Millennium;

public enum SpeciesGroup { Birds, Game, Insects, Trees, Flowers, Predators }

public readonly record struct Habitat(double Woods,double Fields,double Meadow,double Wetland,double Town)
{
    public double Total=>Woods+Fields+Meadow+Wetland+Town;
    public double Dot(Habitat b)=>Woods*b.Woods+Fields*b.Fields+Meadow*b.Meadow+Wetland*b.Wetland+Town*b.Town;
    public Habitat Scale(double k)=>new(Woods*k,Fields*k,Meadow*k,Wetland*k,Town*k);
    public static Habitat operator +(Habitat a,Habitat b)=>new(a.Woods+b.Woods,a.Fields+b.Fields,
        a.Meadow+b.Meadow,a.Wetland+b.Wetland,a.Town+b.Town);
}

public sealed record WildSpecies(string Name,SpeciesGroup Group,Habitat PerKm2,double Response,double RainEffect,
    double InsectDiet=0,double UplandBias=0,double NectarDiet=0,int Maturity=0,bool SmallPrey=false)
{
    public double Capacity(Habitat area,Habitat upland)
    {
        double baseCount=area.Dot(PerKm2);
        if(UplandBias==0)return baseCount;
        double high=upland.Dot(PerKm2);
        return Math.Max(0,baseCount-Math.Abs(UplandBias)*(UplandBias>0?baseCount-high:high));
    }
}

public sealed class WildlifeYear
{
    // Use the botany catalogue's maturity times where available. New valley
    // species supply local maturity values to preserve the atlas plant IDs.
    private static WildSpecies PlantProfile(string name,SpeciesGroup group,Habitat density,double rain,double slope,int? maturity=null)
    {
        int years=maturity??Flora.Named(name).Maturity;
        double response=group==SpeciesGroup.Trees?1.0/years:Math.Min(.96,1.6/years);
        return new(name,group,density,response,rain,UplandBias:slope,Maturity:years);
    }

    // Game parameters for an active-season survey. One profile per species,
    // in woodland, tilled land, meadow, wet margin and settlement order.
    public static IReadOnlyList<WildSpecies> Species {get;}=Array.AsReadOnly<WildSpecies>([
        new("House sparrow",SpeciesGroup.Birds,new(6,96,52,17,240),.65,.2,.2),
        new("Barn swallow",SpeciesGroup.Birds,new(4,48,70,68,22),.78,.3,.85),
        new("Mallard",SpeciesGroup.Birds,new(1,8,5,136,2),.55,1.1),
        new("Great spotted woodpecker",SpeciesGroup.Birds,new(28,1,2,4,1),.38,.2,.55),
        new("Roe deer",SpeciesGroup.Game,new(19,4,8,2,0),.23,.35),
        new("Wild boar",SpeciesGroup.Game,new(12,3,1,7,0),.32,.5),
        new("Brown hare",SpeciesGroup.Game,new(1,28,19,1,0),.52,.4,SmallPrey:true),
        new("European rabbit",SpeciesGroup.Game,new(9,27,58,1,4),.63,.3,SmallPrey:true),
        new("Red-tailed bumblebee",SpeciesGroup.Insects,new(350,980,3600,740,640),.87,1,NectarDiet:.70),
        new("Small white butterfly",SpeciesGroup.Insects,new(110,4200,1550,280,730),.94,.75,NectarDiet:.35),
        new("Meadow grasshopper",SpeciesGroup.Insects,new(1200,5400,28000,2350,180),.91,-.5),
        new("Banded demoiselle",SpeciesGroup.Insects,new(80,45,410,6700,20),.80,1.45),
        PlantProfile("English oak",SpeciesGroup.Trees,new(6200,95,350,60,85),.16,-.38),
        PlantProfile("European beech",SpeciesGroup.Trees,new(7800,12,65,2,35),.28,.38),
        PlantProfile("Silver birch",SpeciesGroup.Trees,new(4600,52,780,820,120),.26,.35),
        PlantProfile("Common ash",SpeciesGroup.Trees,new(3800,130,280,2900,145),.35,-.72),
        PlantProfile("Aspen",SpeciesGroup.Trees,new(2400,45,610,3600,55),.33,-.36),
        PlantProfile("Scots pine",SpeciesGroup.Trees,new(8400,6,230,4,25),-.12,.92),
        PlantProfile("Norway spruce",SpeciesGroup.Trees,new(5700,2,62,12,10),.32,.76),
        PlantProfile("White willow",SpeciesGroup.Trees,new(90,18,85,12800,55),.6,-.90,10),
        PlantProfile("Apple",SpeciesGroup.Trees,new(20,1200,320,15,610),.40,-.84),
        PlantProfile("Walnut",SpeciesGroup.Trees,new(235,390,120,24,310),.28,-.65),
        PlantProfile("White clover",SpeciesGroup.Flowers,new(3100,97000,280000,19200,46000),.52,-.32),
        PlantProfile("Yarrow",SpeciesGroup.Flowers,new(2200,44000,113000,2300,12000),-.18,.42),
        PlantProfile("Lavender",SpeciesGroup.Flowers,new(800,3200,31000,0,24000),-.45,.86),
        PlantProfile("Chamomile",SpeciesGroup.Flowers,new(1500,145000,53000,5200,27000),.23,-.54),
        PlantProfile("Bluebell",SpeciesGroup.Flowers,new(230000,480,9600,2300,3100),.48,-.31),
        PlantProfile("Wood anemone",SpeciesGroup.Flowers,new(145000,85,2200,18400,970),.56,.25),
        PlantProfile("Corn poppy",SpeciesGroup.Flowers,new(140,207000,22800,1900,11400),-.12,.18,1),
        PlantProfile("Cornflower",SpeciesGroup.Flowers,new(40,173000,12600,300,2800),.31,.4,1),
        PlantProfile("Yellow flag iris",SpeciesGroup.Flowers,new(900,80,2200,181000,140),.98,-.85,3),
        PlantProfile("Meadow buttercup",SpeciesGroup.Flowers,new(3300,13000,183000,103000,7200),.62,-.42,2),
        // Append new profiles so existing street plants and map selections keep their IDs.
        new("Skylark",SpeciesGroup.Birds,new(0,66,48,2,0),.58,.25,.48),
        new("Common swift",SpeciesGroup.Birds,new(1,7,14,19,112),.56,.2,.94),
        new("Treecreeper",SpeciesGroup.Birds,new(42,1,1,4,3),.44,.3,.82),
        new("Eurasian teal",SpeciesGroup.Birds,new(1,2,3,92,0),.61,1.15,.28,-.6),
        new("Red deer",SpeciesGroup.Game,new(9,1,6,1,0),.19,.25,UplandBias:.5),
        new("Fallow deer",SpeciesGroup.Game,new(14,4,8,1,0),.22,.28,UplandBias:-.6),
        new("Red squirrel",SpeciesGroup.Game,new(138,2,5,1,8),.42,.25,SmallPrey:true),
        new("Field vole",SpeciesGroup.Game,new(74,810,1840,128,22),.85,.46,SmallPrey:true),
        new("Red fox",SpeciesGroup.Predators,new(4,3,5,1,6),.44,.08),
        new("Common buzzard",SpeciesGroup.Predators,new(3,2,2,1,0),.34,.1),
        new("Stoat",SpeciesGroup.Predators,new(6,9,13,5,1),.56,.2),
        new("Pine marten",SpeciesGroup.Predators,new(7,0,1,1,0),.25,.16,UplandBias:.35),
        new("Red mason bee",SpeciesGroup.Insects,new(420,1240,1730,130,890),.74,.48,NectarDiet:.83),
        new("Marmalade hoverfly",SpeciesGroup.Insects,new(260,1930,2410,780,480),.88,.6,NectarDiet:.78),
        new("European hedgehog",SpeciesGroup.Game,new(18,9,27,3,26),.44,.3,InsectDiet:.65),
        new("Little owl",SpeciesGroup.Predators,new(1,5,3,0,1),.37,.12)
    ]);

    public Habitat Area {get;internal set;}
    internal Habitat Upland {get;set;}
    internal static double HighGround(CityGround soil)=>Math.Clamp((soil.Grade-3-soil.Wet*.45)/20d,0,1);
    public double Canopy {get;internal init;}
    public int Rain {get;internal init;}
    public double PollinatorIndex {get;internal set;}=1;
    public double PreyBeforeHunt {get;internal set;}
    public double PreyAfterHunt {get;internal set;}
    public double Refuge {get;internal set;}
    public double HunterFood {get;internal set;}=1;
    // Retain fractional populations so slow recovery in small habitats does
    // not stall forever at the same rounded count.
    internal double[] Estimate {get;}=new double[Species.Count];
    public int Count(int species)=>(int)Math.Round(Estimate[species]);
    public double Density(int species)=>Count(species)/Area.Total;

    internal static bool[] Pastures(CityLedger ledger)
    {
        var pasture=new bool[EmpireHistory.Plots];
        if(ledger.Transport is {} haul)
            foreach(var yard in haul.Yards)
                if(yard.Kind==YardKind.Pasture && yard.Stalls>0)pasture[yard.Plot]=true;
        return pasture;
    }

    public static double SquareKm(WardSite ward)=>ward.Area*(WalkingPlan.MetresPerUnit*WalkingPlan.MetresPerUnit/1_000_000d);

    // Sample the same woodland patches used for placing trees in street view.
    public static float TreePatch(float xMetres,float yMetres)=>MathF.Sin(xMetres*.034f)+MathF.Sin(yMetres*.023f);

    // Fractions within a ward. Use the same rule for the yearly integral and
    // the on-demand historical map, without archiving a raster per species.
    internal Habitat Cover(WardSite[] wards,int p,int city,int used,Quarter block,bool pasture)
    {
        var ward=wards[p];var soil=ward.Soil;
        double wet=Math.Clamp((soil.Wet-6)*.036+(soil.Bank?.28:0),0,.94);
        if(block.Founded>0)
        {
            double built=block.Kind switch {
                QuarterKind.Gardens=>.12,QuarterKind.Hamlet=>.36,
                QuarterKind.Kilns or QuarterKind.Docks=>.93,
                _=>Math.Min(.97,.62+.07*block.Height)
            };
            wet*=1-built;
            double green=1-built-wet;
            return new(green*.32*Canopy,0,green*(1-.32*Canopy),wet,built);
        }
        double dry=1-wet;
        if(pasture)return new(0,0,dry,wet,0);
        if(!ward.Protected && WalkingPlan.IsArable(wards,p,city,used))
            return new(0,dry*.84,dry*.16,wet,0);
        var pt=ward.Point*WalkingPlan.MetresPerUnit;
        double woods=dry*Math.Clamp(.32+soil.Grade*.029+.24*TreePatch(pt.X,pt.Y),.10,.95)*Canopy;
        return new(woods,0,dry-woods,wet,0);
    }
}

public sealed partial class CityLedger
{
    public WildlifeYear Wildlife=null!;
}

public sealed partial class EmpireHistory
{
    private sealed partial class Town { internal int Rain; }

    // Timber only counts mature trees. The last 35 harvests are still growing.
    // Their habitat value recovers gradually without adding saleable timber.
    private double CanopyFraction(int date,int city,int standing)
    {
        if(!WalkingEnabled)return 1;
        double cover=standing;
        for(int age=1;age<TimberRotation && age<date;age++)
            cover+=Years[date-age-1].Cities[city].Timber.Produced*(age/(double)TimberRotation);
        return Math.Clamp(cover/TimberCapacity(Sites[city]),0,1);
    }

    private void SurveyWildlife(int date)
    {
        for(int city=0;city<Count;city++)
        {
            var t=towns[city];var row=t.Row;
            var prior=date==1?null:Years[date-2].Cities[city].Wildlife;
            var survey=row.Wildlife=new WildlifeYear {
                Rain=t.Rain,Canopy=Math.Min(1,CanopyFraction(date,city,row.StandingTimber)*(row.Climate?.Closing.Forest??1))
            };
            var wards=t.Valley.Wards;var pasture=WildlifeYear.Pastures(row);
            Habitat area=default,upland=default;
            for(int p=0;p<Plots;p++)
            {
                var cover=survey.Cover(wards,p,city,row.Districts,t.Streetscape[p],pasture[p]).Scale(WildlifeYear.SquareKm(wards[p]));
                area+=cover;
                upland+=cover.Scale(WildlifeYear.HighGround(wards[p].Soil));
            }
            survey.Area=area;survey.Upland=upland;
            double disturbance=1/(1+row.Next/(area.Total*18000)+(row.Transport?.Roads.Length??0)/1800d);
            double blooms=0;
            for(int i=0;i<WildlifeYear.Species.Count;i++)
            {
                var species=WildlifeYear.Species[i];
                if(species.Group==SpeciesGroup.Trees)Update(i,1);
                if(species.Group==SpeciesGroup.Flowers)blooms+=Update(i,1);
            }
            // Sparse blooms limit forage. Abundant patches have diminishing returns.
            double nectar=1.5*blooms/(blooms+area.Total*240000);
            double food=0,normal=0,pollinators=0,reference=0;
            for(int i=0;i<WildlifeYear.Species.Count;i++)
            {
                var species=WildlifeYear.Species[i];
                if(species.Group!=SpeciesGroup.Insects)continue;
                normal+=area.Dot(species.PerKm2);
                double nests=row.Climate?.Season?.Ecology.NestSuccess??1;
                double observed=Update(i,1+species.NectarDiet*(nectar*nests-1));
                food+=observed;
                if(species.NectarDiet>0)
                {
                    pollinators+=observed*species.NectarDiet;
                    reference+=species.Capacity(area,upland)*species.NectarDiet;
                }
            }
            survey.PollinatorIndex=reference>0?Math.Clamp(pollinators/reference,0,1.25):0;
            double insects=normal>0?Math.Clamp(food/normal,.4,1.6):0;
            double prey=0,baseline=0;
            for(int i=0;i<WildlifeYear.Species.Count;i++)
            {
                var species=WildlifeYear.Species[i];
                if(species.Group is not (SpeciesGroup.Game or SpeciesGroup.Birds))continue;
                double count=Update(i,(species.Group==SpeciesGroup.Game?disturbance:1)*(1+species.InsectDiet*(insects-1)));
                if(!species.SmallPrey)continue;
                prey+=count;
                baseline+=species.Capacity(area,upland);
            }
            // Woodland edges and wet margins shelter a fraction of small prey.
            // Last year's hunters compete for the accessible population.
            survey.PreyBeforeHunt=prey;
            if(row.River is {} river && prior!=null && prey>0)
            {
                double predators=0;
                for(int j=0;j<WildlifeYear.Species.Count;j++)
                    if(WildlifeYear.Species[j].Group==SpeciesGroup.Predators)predators+=prior.Estimate[j];
                survey.Refuge=Math.Clamp((area.Woods*.55+area.Wetland*.7+area.Meadow*.2)/Math.Max(.001,area.Total),0,.7);
                double accessible=prey*(1-survey.Refuge);
                double need=predators*28;
                double ceiling=accessible*.30;
                river.PreyTaken=ceiling*(1-Math.Exp(-need/ceiling));
                survey.HunterFood=need>0?river.PreyTaken/need:1;
                for(int j=0;j<WildlifeYear.Species.Count;j++)
                    if(WildlifeYear.Species[j].SmallPrey)survey.Estimate[j]*=1-river.PreyTaken/prey;
                prey-=river.PreyTaken;
            }
            survey.PreyAfterHunt=prey;
            double hunting=baseline>0?Math.Min(1.4,prey/baseline):0;
            if(row.River!=null)hunting*=.65+.35*survey.HunterFood;
            for(int i=0;i<WildlifeYear.Species.Count;i++)
                if(WildlifeYear.Species[i].Group==SpeciesGroup.Predators)Update(i,hunting);

            double Update(int i,double factor)
            {
                var species=WildlifeYear.Species[i];
                double weather=1+species.RainEffect*(survey.Rain-100)/100d;
                bool tree=species.Group==SpeciesGroup.Trees;
                if(row.Climate is {} season)
                {
                    double growing=Math.Clamp(season.GrowingDays/195d,.42,1.22);
                    if(season.Season is {} habitat && species.Group is SpeciesGroup.Flowers or SpeciesGroup.Insects)
                        weather*=Math.Clamp(1-habitat.ThirstDays*.0025-habitat.Ecology.HeatLoad*.00045,.48,1);
                    if(season.Season is {} range && species.Group==SpeciesGroup.Game)
                        weather*=Math.Clamp(.55+range.PastureIndex*.0045-range.Ecology.FrozenDays*.001,.46,1.12);
                    weather*=species.Group switch {
                        SpeciesGroup.Flowers or SpeciesGroup.Insects=>growing*Math.Max(.6,1-.025*season.HailDays),
                        SpeciesGroup.Game=>Math.Max(.65,1-season.SnowDays*.0015),
                        SpeciesGroup.Trees=>Math.Clamp(1+season.Anomaly*(species.UplandBias>0?-.03:.035),.7,1.25),
                        _=>.90+.10*growing};
                }
                double variation=1+(Roll(date,city,7400+i,21)-10)*(tree?.002:.01);
                double capacity=species.Capacity(area,upland);
                double target=capacity*weather*variation*factor;
                double last=prior?.Estimate[i]??target;
                // Felling and construction remove trees immediately. Do not let
                // slow recruitment keep a mature stand on land just cleared.
                if(tree && prior!=null)
                {
                    double before=species.Capacity(prior.Area,prior.Upland);
                    if(before>capacity)last*=capacity/before;
                }
                return survey.Estimate[i]=target<=0?0:last+(target-last)*species.Response;
            }
        }
    }

    public double[] WildlifeMap(int city,int year,int species)
    {
        var row=Years[year-1].Cities[city];var survey=row.Wildlife;
        var profile=WildlifeYear.Species[species];
        double capacity=profile.Capacity(survey.Area,survey.Upland);
        var density=new double[Plots];
        if(capacity<=0)return density;
        double scale=survey.Count(species)/capacity;
        var blocks=Districts(city,year);var pasture=WildlifeYear.Pastures(row);
        var wards=Valley(city).Wards;
        for(int p=0;p<Plots;p++)
        {
            var cover=survey.Cover(wards,p,city,row.Districts,blocks[p],pasture[p]);
            density[p]=profile.Capacity(cover,cover.Scale(WildlifeYear.HighGround(wards[p].Soil)))*scale;
        }
        return density;
    }
}
