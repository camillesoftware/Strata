namespace Strata.Simulation.Millennium;

// Game parameters for separately tended kitchen gardens. The water and
// temperature observations come from the same province as the grain fields.
public sealed class GardenBed
{
    public Ingredient Crop {get;}
    private readonly int earliest,baseTemp,heatTarget,frostLimit,heatLimit,portions;
    private int readyDays,bloomDays;
    private double accumulated,productive,condition=1,visits;
    public int Sown {get;private set;}
    public int HarvestDay {get;private set;}
    public int FrostHits {get;private set;}
    public int DryDays {get;private set;}
    public int Output {get;private set;}
    public double YieldFraction {get;private set;}
    public double SoilAtSowing {get;internal set;}=.84;
    public double SoilAtClose {get;private set;}
    private int saturated;
    internal void Rest()
    {
        // A harvested legume bed leaves roots for next year's cabbage.
        // Unplanted beds recover too. The unit is a game fertility index.
        double recovery=.30*(.86-SoilAtSowing);
        double residue=Crop==Ingredient.Peas?.18*YieldFraction:0;
        double export=YieldFraction*(Crop==Ingredient.Cabbage?.14:Crop==Ingredient.Squash?.09:.04);
        SoilAtClose=Math.Clamp(SoilAtSowing+recovery+residue-export-Math.Min(.12,saturated*.003),.30,1);
    }
    public double FruitSet=>bloomDays==0?0:Math.Min(1,visits/bloomDays);
    public int FlowerDays=>bloomDays;
    public int VisitedDays {get;private set;}
    internal GardenBed(Ingredient crop,int earliest,int baseTemp,int heatTarget,int frostLimit,int heatLimit,int portions)
    {
        Crop=crop;this.earliest=earliest;this.baseTemp=baseTemp;this.heatTarget=heatTarget;
        this.frostLimit=frostLimit;this.heatLimit=heatLimit;this.portions=portions;
    }

    internal void Grow(int day,double mean,double low,double high,double wetness,double snow,
        Hazard events,double pollination)
    {
        if(day<earliest || day>275 || HarvestDay!=0)return;
        if(Sown==0)
        {
            readyDays=mean>=baseTemp+4 && wetness>.20 && snow<2?readyDays+1:0;
            if(readyDays<4 || day>earliest+78)return;
            Sown=day;
        }
        if(low<frostLimit && snow<2)
        {
            condition*=Math.Max(.35,1-(frostLimit-low)*.09);
            FrostHits++;
        }
        if((events&Hazard.Hail)!=0)condition*=.91;
        if((events&Hazard.Flood)!=0)condition*=.93;
        if(wetness>.96 || (events&Hazard.Flood)!=0)saturated++;
        double water=Math.Clamp((wetness-.07)/.43,0,1);
        if(water<.4)DryDays++;
        double units=snow>=2?0:Math.Clamp(mean-baseTemp,0,18);
        if(accumulated>=heatTarget*.38 && accumulated<heatTarget*.68)
        {
            bloomDays++;visits+=pollination;
            if(pollination>0)VisitedDays++;
            if(Crop==Ingredient.Peas && high>heatLimit)condition*=.98;
        }
        productive+=units*water*Math.Clamp(1-Math.Max(0,high-heatLimit)*.055,.25,1);
        accumulated+=units;
        if(accumulated<heatTarget)return;
        HarvestDay=day;
        double nutrition=Crop==Ingredient.Peas?.85+.15*SoilAtSowing:.50+.50*SoilAtSowing;
        YieldFraction=condition*nutrition*productive/accumulated*(Crop==Ingredient.Squash?FruitSet:1);
    }

    internal void Pick(int gardeners)=>Output=(int)Math.Floor(gardeners*portions*YieldFraction);
}

public sealed class SeasonalEcology
{
    public double OpeningFrost,FrostDepth,FrozenRunoff;
    public int FrozenGroundDays;
    // A frost index, not a water store. Snow insulates the soil. Route
    // rejected melt and rainfall directly into the existing river account.
    internal double SurfaceRunoff(double mean,double snow,double water)
    {
        double exchange=1/(1+snow/18);
        FrostDepth=Math.Clamp(FrostDepth+(mean<0?-mean*exchange: -mean*(.8+exchange)),0,90);
        if(FrostDepth>=12)FrozenGroundDays++;
        double runoff=water*.68*FrostDepth/90;
        FrozenRunoff+=runoff;
        return runoff;
    }
    public GardenBed Peas {get;}=new(Ingredient.Peas,64,4,660,-3,25,23);
    public GardenBed Cabbage {get;}=new(Ingredient.Cabbage,87,3,1070,-5,27,28);
    public GardenBed Squash {get;}=new(Ingredient.Squash,110,10,890,1,33,25);
    internal void Rotate(SeasonalEcology last)
    {
        Cabbage.SoilAtSowing=last.Peas.SoilAtClose;
        Squash.SoilAtSowing=last.Cabbage.SoilAtClose;
        Peas.SoilAtSowing=last.Squash.SoilAtClose;
    }
    public int FrostNights,HotAfternoons,LongestDrySpell,FrozenDays,LowFlowDays,WinterDays,WetCuttingDays;
    public double Snowfall,HeatLoad,Pollinators=1;
    public int HayOpening,HayCut,HaySpoiled,HayEaten,HayClosing,HayNeeded;
    public int HayShort=>HayNeeded-HayEaten;
    public int Vegetables=>Peas.Output+Cabbage.Output+Squash.Output;
    private int drySpell;
    public int FirstFlight,FlightDays,FlowerGapDays;
    public int SpawningDays;
    private double springWarmth;
    public double NestSuccess=>Math.Clamp(.72+FlightDays*.004-FlowerGapDays*.003,.45,1.08);
    public bool Balanced=>HayOpening+HayCut==HayClosing+HaySpoiled+HayEaten &&
        HayShort>=0 && HayClosing>=0 && HayEaten>=0 && HaySpoiled>=0 && HayEaten+HaySpoiled<=HayOpening;

    internal void Observe(int day,double mean,double low,double high,double rain,double snow,
        double wetness,double wind,double flow,Hazard events)
    {
        if(low<0)FrostNights++;
        if(high>=30)HotAfternoons++;
        if(high>=30)HeatLoad+=Math.Min(12,high-29)*(low>18?1.4:1);
        if(high<0)FrozenDays++;
        if(day<=90 && (snow>=2 || mean<1))WinterDays++;
        if(day is >=145 and <=210 && rain>2)WetCuttingDays++;
        drySpell=rain<1?drySpell+1:0;
        LongestDrySpell=Math.Max(drySpell,LongestDrySpell);
        if(flow<.4 && mean>8)LowFlowDays++;
        if(day is >=61 and <=180 && mean is >=6 and <=19 && flow>=.4 && (events&Hazard.Flood)==0)SpawningDays++;
        // Bees emerge after spring warming. Foraging needs both flying
        // weather and flowering habitat. Food gaps also affect next year's nests.
        double visits=0;
        if(day is >=46 and <=280)
        {
            if(snow<2)springWarmth+=Math.Max(0,mean-6);
            if(springWarmth>=135)
            {
                double bloom=Math.Clamp((wetness-.05)/.35,0,1);
                if(bloom<.5 || low<0)FlowerGapDays++;
                if(mean>=10 && high<=36 && wind<=37 && rain<=12 && snow<2)
                {
                    if(FirstFlight==0)FirstFlight=day;
                    FlightDays++;
                    visits=Pollinators*(rain>3?.55:1.25)*(.6+.4*bloom);
                }
            }
        }
        Peas.Grow(day,mean,low,high,wetness,snow,events,visits);
        Cabbage.Grow(day,mean,low,high,wetness,snow,events,visits);
        Squash.Grow(day,mean,low,high,wetness,snow,events,visits);
    }

    internal void Feed(int opening,int grazers,int pasture,int straw)
    {
        // Spring survival depends on the hay already in the barn. The new
        // cutting is inaccessible until the next winter.
        HayOpening=opening;
        HaySpoiled=opening/12;
        HayNeeded=(int)((long)grazers*(22+WinterDays)/360);
        HayEaten=Math.Min(HayNeeded,opening-HaySpoiled);
        // Plan for a winter like the last one, with a margin for spoilage.
        // Every unit cut reduces the forage available to the current herd.
        double reserveRatio=(22+WinterDays)*1.25/360;
        int target=(int)Math.Ceiling((pasture+straw)*reserveRatio/(1+reserveRatio));
        int toCut=Math.Max(0,target-(opening-HaySpoiled-HayEaten));
        int canDry=pasture*Math.Clamp(39-WetCuttingDays/3,15,39)/100;
        HayCut=Math.Min(toCut,canDry);
        HayClosing=opening-HaySpoiled-HayEaten+HayCut;
    }
}
