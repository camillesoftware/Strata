using static System.Math;

namespace Strata.Simulation.Millennium;

[Flags] public enum Hazard
{
    None=0, Thunder=1, Hail=2, LightningFire=4, Flood=8, Drought=16, Heatwave=32,
    ColdSnap=64, Gale=128, Quake=256, Tsunami=512, Eruption=1024, Landslide=2048,
    DamBreak=4096, Ashfall=8192
}

public readonly record struct WaterMemory(double Soil,double Aquifer,double Snow,double Ice,double Glacier,
    double Channel,double Lake,int Dry,int Hot,int Cold,int DroughtYears,double Forest);
public struct WeatherMonth
{
    public double Mean,Precipitation,Flow;
    public int Frost,Dry,Thunder,Hail,Flood;
}
public sealed partial class ClimateYear
{
    public int Year,City;
    public WaterMemory Opening,Closing;
    public WeatherMonth[] Months=new WeatherMonth[12];
    public double Mean,Normal,Anomaly,Aerosol,Precipitation,SnowMax,PeakFlow,Snowline,QuakeStrength,WaveMetres;
    public int Frost,IceDays,SnowDays,GrowingDays,DryDays,HotDays,HailDays,StormDays,ThunderDays,FloodDays;
    public int RainIndex,CropIndex,HayIndex,DamagePerThousand,ShockDay,ShockHours;
    public Hazard Events;
    public int[] FirstDay=new int[14];
    public int First(Hazard flag)=>FirstDay[System.Numerics.BitOperations.TrailingZeroCount((uint)flag)];
    internal void Record(int day,Hazard flags)
    {
        for(uint remaining=(uint)(flags&~Events);remaining!=0;remaining&=remaining-1)
            FirstDay[System.Numerics.BitOperations.TrailingZeroCount(remaining)]=day;
        Events|=flags;
    }
}
public readonly record struct WeatherHour(double Temperature,double Mm,double Humidity,double Pressure,
    double WindKph,double Direction,double Cloud,bool Fog,Hazard Events)
{
    public string Sky=>Events.HasFlag(Hazard.Hail)?"Hail":Events.HasFlag(Hazard.Thunder)?"Thunderstorm":
        Mm>0?Temperature<=0?"Snow":Mm>2?"Heavy rain":"Rain":Fog?"Fog":Cloud>.69?"Overcast":Cloud>.35?"Cloudy":"Clear";
}
public sealed record WeatherDay(int Day,double Mean,double Precipitation,double Snow,double Soil,double Flow,
    double Ice,Hazard Events,WeatherHour[] Hours)
{
    public string Season=>Day switch {<=60 or >330=>"Winter",<=150=>"Spring",<=240=>"Summer",_=>"Autumn"};
}

public sealed partial class CityLedger
{
    public ClimateYear? Climate;
}

// Four independent river catchments. Fronts are sampled in common world
// coordinates, so no worker's result depends on another worker's execution order.
public sealed partial class EmpireHistory
{
    public bool ClimateEnabled {get;}
    public double NormalTemperature(int city)=>7.7+(city/6)*2.25-Sites[city].Slope*.34+(city%6)*.27;
    public const int ClimateDays=360;
    public WeatherDay[] Calendar(int city,int year)
    {
        if(!ClimateEnabled || year<1 || year>CompletedYears || (uint)city>=Count)
            throw new ArgumentOutOfRangeException(nameof(year),"A completed climate year is required.");
        var days=new WeatherDay[ClimateDays];
        var output=new ClimateYear[Count];
        RunBasin(city/6,year,output,i=>Years[year-1].Cities[i].Climate!.Opening,city,days);
        return days;
    }
    private static readonly double[] Summer=Enumerable.Range(0,ClimateDays).Select(d=>Cos(Tau*(d-195)/ClimateDays)).ToArray();
    private double Noise(int tick,int region,int key)=>Draw(Seed,tick,region,key)/4294967296d;
    private double Wave(int t,int length,int region,int key)
    {
        int i=(int)Floor(t/(double)length);
        double u=(t-i*length)/(double)length;
        double a=Noise(i,region,key),b=Noise(i+1,region,key);
        return 2*(a+(b-a)*u*u*(3-2*u))-1;
    }

    // Source years are shared by every basin. A large eruption produces a
    // short-lived hemispheric cooling pulse plus local damage at the vent.
    private (int City,int Day,double Cooling) Vent(int year)
    {
        if(year<1 || Roll(year,0,21001,71)!=0)return (-1,0,0);
        return (6*Roll(year,0,21002,4),1+Roll(year,0,21003,360),.65+1.75*Noise(year,0,21004));
    }
    private void RunBasin(int band,int year,ClimateYear[] result,Func<int,WaterMemory> initial,
        int requested=-1,WeatherDay[]? calendar=null)
    {
        double[] upstream=new double[ClimateDays];
        var now=Vent(year);
        double aerosol=0;
        for(int age=1;age<=4;age++)aerosol+=Vent(year-age).Cooling*(age switch {1=>.81,2=>.39,3=>.15,_=>.045});
        double century=1.55*Wave(year,106,0,21006)+.84*Wave(year,48,band,21007);
        double decade=.68*Wave(year,9,band,21008);
        double dryCycle=Wave(year,5,band,21009);
        bool drought= dryCycle<-.63;
        bool coast=Roll(year,band,21010,4)==0;
        int epicentre=coast?5:Roll(year,band,21011,3);
        bool quake=Roll(year,band,21012,26)==0;
        int shock=1+Roll(year,band,21013,360);
        double magnitude=5.2+Noise(year,band,21014)*2.85;
        double wave=coast && quake && magnitude>6.45 ?(magnitude-6.2)*(1.2+Noise(year,band,21015)*3.4):0;
        for(int col=0;col<6;col++)
        {
            int i=band*6+col;
            var site=Sites[i];
            var state=initial(i);
            bool high=col==0;
            if(year==1)state=new(105,65,0,0,high?650:0,2,0,0,0,0,0,1);
            var c=result[i]=new ClimateYear{Year=year,City=i,Opening=state};
            var field=c.Season=Watershed==null?null:StartSeason(year,i);
            var delayed=Watershed is {RainDelayPercent:>0} rules && rules.Active(year)?new double[360*4]:null;
            double soil=state.Soil,ground=state.Aquifer,snow=state.Snow,ice=state.Ice,
                glacier=state.Glacier,channel=state.Channel,lake=state.Lake;
            int dry=state.Dry,hot=state.Hot,cold=state.Cold;
            double normal=NormalTemperature(i);
            double amplitude=14.8-col*1.08+site.Slope*.23;
            double background=century+decade+.67*Wave(year,2,i,21016);
            c.Normal=normal;
            double shaking=quake?magnitude-Abs(col-epicentre)*1.32:0;
            if(shaking>4.6){c.QuakeStrength=shaking;c.ShockDay=shock;c.ShockHours=Roll(year,band,21017,24);}
            if(site.Port)c.WaveMetres=wave;
            double cropStress=0,moisture=0;
            int cropDays=0;
            bool burst=false;
            for(int d=0;d<ClimateDays;d++)
            {
                int day=d+1,t=(year-1)*ClimateDays+d;
                double season=Summer[d];
                bool monsoon=band==3 && season>.35;
                double ash=aerosol+(day>=now.Day?now.Cooling:0);
                c.Aerosol+=ash/ClimateDays;
                double thermal=normal+amplitude*season+background-ash+
                    5.4*Wave(t-col,6,band,21018)+3.7*Wave(t,15,0,21019);
                double daily=0,mean=0;
                double low=double.PositiveInfinity,highTemp=double.NegativeInfinity,windMean=0,solidHours=0;
                Hazard events=0;
                var hours=i==requested?new WeatherHour[24]:null;
                // A synoptic system crosses one longitude band in 12 hours.
                // The summer coastal wind reverses the eastward flow in the south.
                for(int k=0;k<4;k++)
                {
                    int slot=t*4+k;
                    int front=slot+(monsoon?col:-col)*2;
                    double pressure=Wave(front,11,band,21020)*.71+Wave(front-band,17,0,21021)*.29;
                    double coastMoisture=(site.Water-90)*.0035;
                    double wet=Clamp(.49-pressure*.52+coastMoisture+dryCycle*.12+(monsoon?.19:0)-
                        (drought?.23:0)+(high?.06:col==1?-.055:0),0,1);
                    double wind=6+Abs(pressure)*29+Noise(front,band,21022)*12;
                    double cloud=Clamp(wet+Noise(front,i,21023)*.28-.09,0,1);
                    double temp=thermal+(.5-cloud)*1.9+Noise(slot,i,21024)*2-1;
                    double chance=Max(0,wet-.24)*.66;
                    double rain=Noise(front,band,21025)<chance?
                        (.45+Pow(Noise(front,i,21026),2)*13.5)*(.4+wet):0;
                    Hazard block=0;
                    if(rain>0 && temp>12 && Noise(front,band,21027)<.14)
                    {
                        block|=Hazard.Thunder;wind+=23;rain*=1.65;
                        if(Noise(slot,i,21028)<.14)block|=Hazard.Hail;
                        if(soil<38 && rain<6 && Noise(slot,i,21029)<.045)block|=Hazard.LightningFire;
                    }
                    if(delayed!=null)
                    {
                        if(day is >=121 and <=210)
                        {
                            double shift=rain*Watershed!.RainDelayPercent/100;
                            delayed[(d+140)*4+k]=shift;
                            rain-=shift;field!.DeferredRain+=shift;
                            if(rain==0)block=0;
                        }
                        rain+=delayed[d*4+k];
                    }
                    if(pressure<-.76 && Noise(front,band,21030)<.19)wind+=42;
                    if(wind>62)block|=Hazard.Gale;
                    int length=rain>0?1+Roll(front,i,21031,6):0;
                    int start=Roll(front,i,21032,7-length);
                    double swing=5.6-cloud*3.8;
                    double avg=temp+swing*(k switch {0=>-.83,1=>.22,2=>.83,_=>-.22});
                    double slope=k switch {0=>-.035,1=>.225,2=>-.035,_=>-.225};
                    double Air(int j)=>avg+swing*(j-2.5)*slope;
                    if(field!=null)
                    {
                        // Each six-hour segment is linear. Its extrema are its endpoints.
                        low=Min(low,Min(Air(0),Air(5)));highTemp=Max(highTemp,Max(Air(0),Air(5)));
                        windMean+=wind*.25;
                        for(int j=start;j<start+length;j++)if(Air(j)<=0)solidHours+=rain/length;
                    }
                    if(hours!=null)
                    {
                        for(int j=0;j<6;j++)
                        {
                            int h=k*6+j;
                            double tempHour=Air(j);
                            bool falls=j>=start && j<start+length;
                            double rh=Clamp(39+wet*53+(falls?15:0)+(h<8?10:0),15,100);
                            hours[h]=new(tempHour,falls?rain/length:0,rh,1013+pressure*25,wind,
                                (monsoon?90:270)+45*pressure,cloud,!falls && h<10 && rh>84 && wind<20,
                                falls?block:block&Hazard.Gale);
                        }
                    }
                    mean+=avg*.25;daily+=rain;events|=block;
                }
                if(day==now.Day && now.City==i)events|=Hazard.Eruption;
                if(now.City/6==band && now.City>=0 && day>=now.Day && day<now.Day+4 && col<3)events|=Hazard.Ashfall;
                if(day==c.ShockDay)events|=Hazard.Quake;
                if(wave>0 && site.Port && day==shock)events|=Hazard.Tsunami;
                // Millimetres of water equivalent. Snow, glacier storage, soil,
                // groundwater, blocked channels and river ice carry into January.
                double solid=field==null?daily*Clamp((2-mean)/4,0,1):Min(daily,solidHours);
                if(field!=null)field.Ecology.Snowfall+=solid;
                double upland=high && mean<5?solid*.28:0;
                snow+=solid-upland;glacier+=upland;
                double melt=Min(snow,Max(0,mean)*2.3);
                double thaw=Min(glacier,Max(0,mean-10)*(.065+glacier*.00008));
                snow-=melt;glacier-=thaw;
                double water=daily-solid+melt+thaw;
                double runoff=field?.Ecology.SurfaceRunoff(mean,snow,water)??0;
                water-=runoff;
                int substeps=water>18?4:1;
                for(int step=0;step<substeps;step++)
                {
                    soil+=water/substeps;
                    int limit=field?.SoilLimit??154;
                    runoff+=Max(0,soil-limit);soil=Min(limit,soil);
                    double drain=Max(0,soil-(field==null?98:limit*.64))*.09/substeps;
                    soil-=drain;ground+=drain;
                }
                double baseflow=ground*.025;
                ground-=baseflow;
                double evap=Max(.15,1.22+.116*mean+.54*season);
                if(field!=null)evap*=snow>=2?.32:Clamp(1+(windMean-21)*.006+(highTemp-mean-4)*.012,.82,1.26);
                double before=soil;
                soil=Max(0,soil-evap*Min(1,soil/41));
                if(field!=null){field.Evaporation+=before-soil;field.Upstream+=upstream[d]*.93;}
                double inflow=runoff+baseflow+upstream[d]*.93;
                if(site.Slope>=6 && (events.HasFlag(Hazard.Quake) && shaking>5.8 ||
                    water>33 && soil>124 && Noise(t,i,21034)<.0045))
                {
                    events|=Hazard.Landslide;
                    if(lake<1 && Noise(t,i,21035)<.53)
                    {
                        if(field==null)lake=1;
                        else {double trapped=Min(1-lake,inflow);inflow-=trapped;lake+=trapped;}
                    }
                }
                if(lake>0)
                {
                    lake+=inflow*.8;inflow*=.2;
                    if(lake>58 || lake>16 && water>14)
                    {inflow+=lake;lake=0;events|=Hazard.DamBreak;burst=true;}
                }
                channel+=inflow;
                double outflow=channel*(burst?.76:.45);
                channel-=outflow;burst=false;
                if(field!=null)
                {
                    if(day is >=121 and <=210)
                    {
                        double want=Min(2.8,Max(0,field.SoilLimit*.55-soil));
                        double take=Min(want,outflow*field.FarmShare);
                        field.Available+=outflow;field.Requested+=want;field.Diverted+=take;
                        soil+=take;outflow-=take;field.Passed+=outflow;
                        double need=.65+col*.24;
                        if(outflow<need)field.MillDaysLost++;
                        field.MillDeficit+=Max(0,1-outflow/need);
                    }
                    field.Outflow+=outflow;
                }
                upstream[d]=outflow;
                ice=Clamp(ice+(mean<0?-mean*.15:-mean*.29)-outflow*.013,0,55);
                if(outflow>18+col*7.2)events|=Hazard.Flood;
                dry=soil<32?dry+1:0;hot=mean>28?hot+1:0;cold=mean< -8?cold+1:0;
                if(dry>=26)events|=Hazard.Drought;
                if(hot>=4)events|=Hazard.Heatwave;
                if(cold>=4)events|=Hazard.ColdSnap;
                if(field!=null)
                {
                    field.Grow(day,mean,soil,snow,events);
                    field.Ecology.Observe(day,mean,low,highTemp,daily,snow,soil/field.SoilLimit,windMean,outflow,events);
                }
                if(hours!=null)
                {
                    for(int h=0;h<24;h++)
                    {
                        var extra=events&~(Hazard.Thunder|Hazard.Hail|Hazard.Gale|Hazard.LightningFire|Hazard.Quake|Hazard.Tsunami);
                        if(h==c.ShockHours)extra|=events&(Hazard.Quake|Hazard.Tsunami);
                        hours[h]=hours[h] with {Events=hours[h].Events|extra};
                    }
                    calendar![d]=new(day,mean,daily,snow,soil,outflow,ice,events,hours);
                }
                c.Record(day,events);
                ref var m=ref c.Months[d/30];
                m.Mean+=mean/30;m.Precipitation+=daily;m.Flow+=outflow/30;
                c.Mean+=mean/ClimateDays;c.Precipitation+=daily;
                c.SnowMax=Max(snow,c.SnowMax);c.PeakFlow=Max(outflow,c.PeakFlow);
                if(mean<2){c.Frost++;m.Frost++;}
                if(ice>6)c.IceDays++;
                if(snow>=2)c.SnowDays++;
                if(mean>=6 && soil>24 && snow<2)c.GrowingDays++;
                if(soil<32){c.DryDays++;m.Dry++;}
                if(mean>28)c.HotDays++;
                if(events.HasFlag(Hazard.Hail)){c.HailDays++;m.Hail++;}
                if(events.HasFlag(Hazard.Gale))c.StormDays++;
                if(events.HasFlag(Hazard.Thunder)){c.ThunderDays++;m.Thunder++;}
                if(events.HasFlag(Hazard.Flood)){c.FloodDays++;m.Flood++;}
                if(day is >=85 and <=260)
                {
                    cropDays++;moisture+=Min(1,soil/62);
                    cropStress+=mean<1?1.65:mean>29?1.15:0;
                    if(events.HasFlag(Hazard.Hail))cropStress+=3.2;
                    if(events.HasFlag(Hazard.Flood))cropStress+=1.3;
                }
            }
            c.Anomaly=c.Mean-normal;
            c.Snowline=Max(0,1980+(c.Mean-9)*135);
            int droughtYears=c.DryDays>75?state.DroughtYears+1:0;
            double forest=Clamp(state.Forest+.018*(1-state.Forest)-Max(0,c.DryDays-85)*.000055-
                c.HotDays*.0001+(c.GrowingDays>200?.002:0)-(c.Events.HasFlag(Hazard.LightningFire)?.045:0),.48,1.08);
            c.Closing=new(soil,ground,snow,ice,glacier,channel,lake,dry,hot,cold,droughtYears,forest);
            c.RainIndex=Clamp((int)Round(100*c.Precipitation/1000),35,150);
            double stress=Max(0,cropStress-9)*.25+Max(0,-c.Anomaly-1)*2.8+Min(12,droughtYears*3);
            c.CropIndex=Clamp((int)Round(80+33*moisture/cropDays-stress+
                Clamp((c.GrowingDays-182)*.034,-5,5)-(c.Events.HasFlag(Hazard.Ashfall)?14:0)),40,119);
            c.HayIndex=Clamp((int)Round(50+61*moisture/cropDays-stress*.55),34,117);
            field?.Finish(c);
            c.DamagePerThousand=Min(260,(int)(Max(0,shaking-4.6)*27+c.WaveMetres*17)+
                Clamp(c.FloodDays-4,0,22)+Max(0,c.StormDays-6)+(c.Events.HasFlag(Hazard.DamBreak)?41:0)+
                (c.Events.HasFlag(Hazard.Eruption)?137:0)+(c.Events.HasFlag(Hazard.Landslide)?14:0));
        }
    }
}
