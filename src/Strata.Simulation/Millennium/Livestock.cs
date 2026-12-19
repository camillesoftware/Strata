namespace Strata.Simulation.Millennium;

public enum HerdKind { Cattle, Sheep, Goats, Pigs, Chickens }

// Each output is a kitchen portion. Milked counts surplus after nursing,
// before two milk portions are pressed into one portion of cheese.
public readonly record struct HerdYear(HerdKind Kind,int Capacity,int Opening,int Births,int Deaths,
    int Slaughter,int Closing,int Meat,int Milked,int Cheese)
{
    public int Young {get;init;}
    public int Breeders {get;init;}
    public int Lactating {get;init;}
    public int YoungCulled {get;init;}
    public int AdultCulled=>Slaughter-YoungCulled;
    public double OpeningCondition {get;init;}
    public double ClosingCondition {get;init;}
    public int Milk=>Milked-2*Cheese;
    public bool Balanced=>Opening>=0 && Births>=0 && Deaths>=0 && Deaths<=Opening && Slaughter>=0 &&
        Closing==Opening+Births-Deaths-Slaughter && Closing>=0 && Closing<=Capacity &&
        Meat>=0 && Milk>=0 && Cheese>=0 && Young>=0 && Young<=Closing && Breeders<=Opening-Deaths &&
        Lactating>=0 && Lactating<=Breeders && YoungCulled>=0 && AdultCulled>=0 &&
        OpeningCondition is >=0 and <=1 && ClosingCondition is >=0 and <=1;
}

public sealed class LivestockYear(HerdYear[] herds)
{
    public HerdYear[] Herds {get;}=herds;
    public int Heads=>Herds.Sum(h=>h.Closing);
    public int Meat=>Herds.Sum(h=>h.Meat);
    public int Milked=>Herds.Sum(h=>h.Milked);
    public int Milk=>Herds.Sum(h=>h.Milk);
    public int Cheese=>Herds.Sum(h=>h.Cheese);
    public bool Balanced=>Herds.All(h=>h.Balanced);
}

public sealed partial class CityLedger
{
    public LivestockYear Livestock=null!;
}

public sealed partial class EmpireHistory
{
    private void RaiseLivestock(int date,int city,Town t)
    {
        var site=Sites[city];
        var weather=t.Row.Climate;
        var prior=date==1?null:Years[date-2].Cities[city].Livestock;
        var ecology=weather?.Season?.Ecology;
        double winterShort=0;
        // Distant village commons and crop residues are separate from the
        // stables' meadow hay and the edible grain already in the accounts.
        int tended=Math.Min(t.Rural,t.Active*1150);
        int hay=Math.Clamp(weather?.HayIndex??t.Rain,35,120);
        int grass=tended*hay/180;
        if(t.Row.River is {} r)
        {
            hay=weather!.Season!.PastureIndex;
            r.PastureFeed=tended*hay/180;
            r.StrawFed=Math.Min(r.Residue,tended/10);
            int opening=date==1?0:Years[date-2].Cities[city].Climate!.Season!.Ecology.HayClosing;
            int mouths=prior==null?0:prior.Herds[0].Closing*8+prior.Herds[1].Closing*2;
            ecology!.Feed(opening,mouths,r.PastureFeed,r.StrawFed);
            winterShort=ecology.HayShort/(double)Math.Max(1,ecology.HayNeeded);
            grass=r.PastureFeed-ecology.HayCut+r.StrawFed;
        }
        int cattleShare=Math.Clamp(55+(site.Water-90)/2-site.Slope,30,70);
        int cattleGrass=grass*cattleShare/100;
        int browse=tended*(4+site.Slope)/120;
        int mast=site.Product==Staple.Wood?36:12;
        int press=site.Product==Staple.Salt?60:32+site.Slope*2;
        var herds=new HerdYear[5];
        // Annual births and natural losses per 100 head, meat per slaughter,
        // and saleable milk per birth. Rates average over sexes and ages.
        Raise(HerdKind.Cattle,cattleGrass/8,31,5,620,2400);
        Raise(HerdKind.Sheep,(grass-cattleGrass)/2,51,8,85,180);
        Raise(HerdKind.Goats,browse*(100+hay)/200,56,7,66,680);
        int scraps=t.Row.River is {} feed?feed.Residue-feed.StrawFed:t.Harvest;
        int pigFeed=t.Row.River==null?scraps/280:scraps/2/12;
        int poultryFeed=t.Row.River==null?scraps/38:(scraps-scraps/2)/2;
        Raise(HerdKind.Pigs,Math.Min(tended/8,pigFeed+t.Active*mast),104,11,220,0);
        Raise(HerdKind.Chickens,Math.Min(tended,poultryFeed),186,25,7,0);
        t.Row.Livestock=new(herds);

        void Raise(HerdKind kind,int capacity,int fecundity,int mortality,int meat,int milk)
        {
            int k=(int)kind;
            int opening=prior?.Herds[k].Closing??capacity*9/10;
            int risk=mortality+(weather?.SnowDays??0)/50+Roll(date,city,256000+k,4);
            if(kind is HerdKind.Cattle or HerdKind.Sheep)risk+=(int)Math.Round(12*winterShort);
            if(ecology!=null)risk+=Math.Min(6,(int)(ecology.HeatLoad/(kind==HerdKind.Chickens?55:110)));
            int deaths=opening*risk/100;
            int survivors=opening-deaths;
            int breeding=Math.Min(survivors,capacity);
            if(t.Row.River!=null)
            {
                int immature=(prior?.Herds[k].Young??opening/5)/2;
                breeding=Math.Min(Math.Max(0,survivors-immature),capacity);
            }
            int births=breeding<2?0:breeding*fecundity/100;
            double startCondition=prior?.Herds[k].ClosingCondition??1;
            double condition=1;
            if(ecology!=null && milk>0)
            {
                double hungry=kind==HerdKind.Goats?0:winterShort;
                double spring=Math.Clamp(startCondition-.25*hungry,.4,1);
                births=(int)Math.Round(births*(.65+.35*spring));
                double grazing=Math.Clamp(hay/100d,.2,1);
                condition=Math.Clamp(.40*spring+.60*grazing-Math.Min(.18,ecology.HeatLoad*.00035),.4,1);
            }
            // Retain replacements before the winter cull. After a poor year
            // the herd must breed back up, even if grazing has recovered.
            int closing=Math.Min(capacity,survivors+births);
            int slaughter=survivors+births-closing;
            // Retain replacement stock, then cull surplus young ahead of
            // mature breeders. Young stock supplies smaller carcasses.
            int target=closing*(kind switch {HerdKind.Cattle=>18,HerdKind.Sheep or HerdKind.Goats=>25,_=>35})/100;
            int youngCull=ecology==null?0:Math.Min(slaughter,Math.Max(0,births-target));
            int meatOutput=(slaughter-youngCull)*meat+(int)((long)youngCull*meat*(milk>0?55:85)/100);
            int lactating=milk==0?0:Math.Min(breeding,births);
            int milked=t.Row.River==null?births*milk:
                (int)((long)lactating*milk*Math.Min(100,hay)/100);
            if(ecology!=null && milked>0)
            {
                double heat=Math.Min(.32,ecology.HeatLoad*(kind==HerdKind.Cattle?.00085:.00042));
                milked=(int)(milked*(1-heat)*(kind==HerdKind.Goats?1:1-.22*winterShort)*(.8+.2*startCondition));
            }
            int cheese=(int)((long)milked*press/200);
            herds[k]=new(kind,capacity,opening,births,deaths,slaughter,closing,meatOutput,milked,cheese)
                {Young=Math.Min(births-youngCull,closing),Breeders=breeding,Lactating=lactating,YoungCulled=youngCull,
                    OpeningCondition=startCondition,ClosingCondition=condition};
        }
    }
}
