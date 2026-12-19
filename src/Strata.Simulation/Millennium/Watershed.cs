namespace Strata.Simulation.Millennium;

public enum WaterRule { Negotiated, FarmsFirst, EqualShares }
public enum Bedrock { Granite, Volcanic, CoalMeasures, Limestone, Alluvium }
public enum WaterOutcome { Quiet, Petition, Agreement, Walkout }

// Optional experiments all start from the same weather and random streams.
// A delayed storm is shifted by 140 days, never into a different year.
public sealed record WatershedRules(int Start=118,int Seasons=3,int RainDelayPercent=0,
    WaterRule Council=WaterRule.Negotiated,bool CoastalFamilies=false,bool FishTrade=true)
{
    internal bool Active(int year)=>year>=Start && year-Start<Seasons;
    internal void Validate()
    {
        if(Start<1 || Seasons<1 || RainDelayPercent is <0 or >100 || !Enum.IsDefined(Council))
            throw new ArgumentOutOfRangeException(nameof(WatershedRules));
    }
}

public sealed class GrowingSeason
{
    public SeasonalEcology Ecology {get;}=new();
    public Bedrock Rock;
    public int SoilLimit,MillDaysLost,ThirstDays,GrainIndex,PastureIndex;
    public double FarmShare,DeferredRain,Diverted,Passed,Available,Requested,MillDeficit;
    public double Canopy,Biomass,GrainFill,HeatUnits,Evaporation,Upstream,Outflow;
    public int FillDays;
    // One representative spring barley stand. Soil already paid for evaporation.
    internal void Grow(int day,double temp,double soil,double snow,Hazard events)
    {
        if(day is <85 or >260)return;
        double water=Math.Clamp((soil-9)/(SoilLimit*.36),0,1);
        if(water<.4)ThirstDays++;
        double heat=Math.Clamp(temp-3,0,21);
        if(snow>2)heat=0;
        HeatUnits+=heat;
        if(HeatUnits<65)return;
        bool filling=HeatUnits>=870 || day>=202;
        if(!filling)Canopy+=.052*(1-Canopy)*water*heat/12;
        else
        {
            GrainFill+=water*Math.Clamp(1-Math.Max(0,temp-28)*.07,0,1);
            FillDays++;
            Canopy*=.989-.014*(1-water);
        }
        if((events&Hazard.Hail)!=0)Canopy*=.95;
        if((events&Hazard.Flood)!=0)Canopy*=.975;
        Biomass+=Canopy*water*Math.Min(1,heat/10);
    }

    internal void Finish(ClimateYear year)
    {
        Ecology.Peas.Rest();Ecology.Cabbage.Rest();Ecology.Squash.Rest();
        double fill=GrainFill/Math.Max(1,FillDays);
        // Blend the barley response with the other crops in the existing harvest.
        double barley=Math.Clamp(Biomass/62,0,1.18)*(.48+.52*fill);
        GrainIndex=Math.Clamp((int)Math.Round(year.CropIndex*.70+barley*30),40,120);
        PastureIndex=Math.Clamp(year.HayIndex-ThirstDays/6,20,120);
    }
}
public sealed partial class ClimateYear
{
    public GrowingSeason? Season;
}
public sealed class RiverYear
{
    public int OpeningBuffer,ClosingBuffer,Deposited,Released;
    public int ChangeInStorage=>ClosingBuffer-OpeningBuffer;
    public int GrossGrain,SeedKept,MillLoss,Residue,StrawFed,PastureFeed,PortionPrice=1;
    public int PriceDays;
    public int PriceAfterHarvest(int elapsedDays)=>elapsedDays<PriceDays?PortionPrice:1;
    public int FarmGrievance,MillGrievance,Trust,NextShare,Arrivals,Teachers;
    public WaterOutcome Council;
    public double Knowledge,Practice,PreyTaken;
    public bool Balanced(int harvested)=>GrossGrain==harvested+SeedKept+MillLoss &&
        SeedKept>=0 && MillLoss>=0 && StrawFed>=0 && StrawFed<=Residue &&
        OpeningBuffer+Deposited==ClosingBuffer+Released && ClosingBuffer>=0 && Released<=OpeningBuffer &&
        Knowledge is >=0 and <=1 && Practice is >=0 and <=1 && NextShare is >=0 and <=100;
}
public sealed partial class CityLedger
{
    public RiverYear? River;
}
public sealed partial class EmpireHistory
{
    public WatershedRules? Watershed {get;}
    private sealed partial class Town
    {
        internal int[]? FarmStores;
    }
    public Bedrock RockAt(int city)=>(city%6) switch
    {
        0=>Bedrock.Granite,1=>Bedrock.Volcanic,2=>Bedrock.Alluvium,3=>Bedrock.CoalMeasures,
        4=>Bedrock.Limestone,_=>Roll(0,city,28701,2)==0?Bedrock.Alluvium:Bedrock.Limestone
    };

    private GrowingSeason StartSeason(int year,int city)
    {
        var rock=RockAt(city);
        int depth=rock switch {Bedrock.Granite=>101,Bedrock.Volcanic=>148,Bedrock.Limestone=>120,
            Bedrock.CoalMeasures=>155,_=>181};
        var prior=year>1?Years[year-2].Cities[city].River:null;
        var rules=Watershed!;
        int share=year<rules.Start?prior?.NextShare??60:rules.Council switch {
            WaterRule.FarmsFirst=>92,WaterRule.EqualShares=>50,_=>prior?.NextShare??60};
        var field=new GrowingSeason{Rock=rock,SoilLimit=depth+Roll(0,city,28702,13)-6,FarmShare=share*.01};
        if(year>1)
        {
            var last=Years[year-2].Cities[city];
            field.Ecology.Pollinators=last.Wildlife.PollinatorIndex;
            field.Ecology.OpeningFrost=field.Ecology.FrostDepth=last.Climate!.Season!.Ecology.FrostDepth;
            field.Ecology.Rotate(last.Climate.Season.Ecology);
        }
        return field;
    }

    private ClimateYear[] RiverWeather(int year)
    {
        // The vote in one year can change next year's withdrawals. Recreate a
        // basin from its own previous stores rather than using a future cache.
        var result=new ClimateYear[Count];
        WaterMemory Start(int i)=>year==1?default:Years[year-2].Cities[i].Climate!.Closing;
        for(int band=0;band<4;band++)RunBasin(band,year,result,Start);
        return result;
    }

    private RiverYear? GrowProvince(int date,int city,ClimateYear? climate)
    {
        if(climate?.Season is not {} season)return null;
        var prior=date>1?Years[date-2].Cities[city].River:null;
        return new() {Trust=prior?.Trust??55,Knowledge=prior?.Knowledge??(Sites[city].Port?.92:.08),
            NextShare=(int)Math.Round(season.FarmShare*100)};
    }

    private static int Thresh(RiverYear r,GrowingSeason season,int crop)
    {
        // Existing productivity is net of sowing in a normal year. Reconstruct
        // gross ears first. Straw is a separate byproduct, never edible grain.
        int gross=crop+crop/9;
        int seed=Math.Min(gross,gross*10/Math.Max(85,season.GrainIndex));
        int spoil=(gross-seed)*season.MillDaysLost/900;
        r.GrossGrain+=gross;r.SeedKept+=seed;r.MillLoss+=spoil;
        r.Residue+=gross/12;
        return gross-seed-spoil;
    }

    private static int BufferGrain(RiverYear river,Town town,int village,int mouths,int crop)
    {
        var stores=town.FarmStores??=new int[Villages];
        int opening=stores[village];
        int release=Math.Min(opening,Math.Max(0,mouths*12-crop));
        int deposit=Math.Min(Math.Max(0,mouths*8-opening),Math.Max(0,crop-mouths*15)/2);
        stores[village]+=deposit-release;
        river.OpeningBuffer+=opening;river.ClosingBuffer+=stores[village];
        river.Deposited+=deposit;river.Released+=release;
        return crop+release-deposit;
    }

    private int CouncilMeeting(int date,int city,Town t)
    {
        var c=t.Row;
        if(c.River is not {} r)return 0;
        var season=c.Climate!.Season!;
        var prior=date>1?Years[date-2].Cities[city].River:null;
        // A missed irrigation request matters most when it hurt the crop.
        double stakes=Math.Clamp((119-season.GrainIndex)/50d,.20,1);
        int farms=(int)Math.Round(65*stakes*(season.Requested-season.Diverted)/Math.Max(1,season.Requested));
        int mills=(int)Math.Round(70*season.MillDeficit/90);
        r.FarmGrievance=Math.Clamp(farms+(prior?.FarmGrievance??0)/4,0,100);
        r.MillGrievance=Math.Clamp(mills+(prior?.MillGrievance??0)/4,0,100);
        int pressure=Math.Max(r.FarmGrievance,r.MillGrievance);
        bool open=Watershed!.Council!=WaterRule.FarmsFirst || date<Watershed.Start;
        bool bargain=Watershed.Council==WaterRule.Negotiated || date<Watershed.Start;
        int voice=Society?.Authority==HouseholdPower.Council?8:0;
        int willingness=r.Trust+voice+Math.Min(10,c.Relief*50/Math.Max(1,c.People));
        if(pressure>=32)
        {
            r.Council=WaterOutcome.Petition;
            if(open && willingness+Roll(date,city,28703,32)>=pressure+9)
            {
                r.Council=WaterOutcome.Agreement;
                if(bargain)r.NextShare=Math.Clamp(r.NextShare+Math.Clamp((r.FarmGrievance-r.MillGrievance)/3,-12,12),30,78);
            }
            else if(pressure>48 && pressure+Roll(date,city,28704,24)>r.Trust+12)
                r.Council=WaterOutcome.Walkout;
        }
        r.Trust=Math.Clamp(r.Trust+(r.Council switch {WaterOutcome.Agreement=>pressure>=70?-2:3,WaterOutcome.Walkout=>-8,
            WaterOutcome.Petition=>-2,_=>Math.Clamp(60-r.Trust,-3,3)}),5,90);
        // Mill stoppages disrupt sales briefly. Only a grain deficit can
        // sustain high prices for a full year. City reserves cushion delays.
        int cover=c.Store/Math.Max(1,c.People);
        int scarcity=(int)Math.Ceiling(360d*c.Shortage/Math.Max(1,c.People*12));
        int stoppage=r.Council==WaterOutcome.Walkout?Math.Clamp(2+season.MillDaysLost/8-cover,2,14):0;
        r.PriceDays=Math.Max(scarcity,stoppage);
        r.PortionPrice=r.PriceDays>0?2:1;
        return r.Council switch {WaterOutcome.Agreement=>-4,WaterOutcome.Petition=>4,WaterOutcome.Walkout=>18,_=>0};
    }

    private void LearnRecipes(int date,int city)
    {
        var c=towns[city].Row;
        if(c.River is not {} r)return;
        var sea=c.Kitchen[Ingredient.SeaFish];
        r.Practice=sea.Used/(double)Math.Max(1,c.Kitchen.Meals);
        // Teachers are actual migrants. Knowledge decays slowly without a
        // teacher or a chance to cook. Access to fish alone teaches no recipe.
        double teachers=Math.Min(1,r.Teachers/(double)Math.Max(1,c.Next));
        double learning=Society?.Change switch {Tradition.Continuity=>.015,Tradition.Experimental=>.05,_=>.03};
        double contacts=Math.Min(1,r.Practice*6);
        double inherited=r.Knowledge*(1-teachers)+teachers;
        r.Knowledge=Math.Clamp(inherited+learning*contacts*inherited*(1-inherited)
            -inherited*(1-contacts)*.012,0,1);
    }
}
