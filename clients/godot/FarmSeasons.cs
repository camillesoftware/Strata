using System;
using System.Linq;

internal sealed partial class FarmValley
{
    internal readonly record struct Season(string Crop,float Yield,float Irrigation,float Deficit,
        float Cover,float Loss,int Age,int Animals,float Stored,bool Terrace=false,int Sheltered=0);
    internal readonly record struct Profile(string Name,float MaxGrade,float MinDepth,float MaxRock,
        float MinSun,float Need,float Productivity);
    internal static readonly Profile[] Crops=[
        new("Wheat",11,54,.24f,.74f,515,31),new("Barley",13,35,.32f,.67f,420,25),
        new("Millet",12,31,.3f,.68f,335,20),new("Oats",10,42,.23f,.61f,590,30),
        new("Beans",10,41,.3f,.68f,385,22),new("Orchard",18,72,.34f,.79f,555,29)];
    internal static bool Grazing(string crop)=>crop is "Goats" or "Cattle" or "Sheep";
    internal static bool Eligible(Site s,Profile c)=>s.Grade<=c.MaxGrade && s.Depth>=c.MinDepth &&
        s.Stone<c.MaxRock && s.Sun>=c.MinSun && s.Wet<(c.Name=="Orchard"?.39f:.7f);
    private static string Herd(Parcel f)
    {
        var s=f.Soil;
        if(s.Stone>.85f||s.Grade>51||f.Reach>1050||s.Wet>.91f) return "Wild";
        if(s.Grade<16 && f.Reach<410 && s.Stone<.35f && s.Wood<.55f &&
            f.Area*(1-f.Reach/750)*(1-s.Stone)*(1-.75f*Math.Min(.24f,s.Wood))*3200>=1500) return "Cattle";
        if(s.Wood>.41f||s.Grade>25||s.Stone>.52f) return "Goats";
        return "Sheep";
    }
    private void Simulate()
    {
        // One land budget. Tenure follows the parcel through rotation and rest.
        float Cost(Parcel p)=>p.Effort+270*Clearing(p,p.Soil.Wood)+p.Soil.Grade*6-
            (p.Canal && Rain<700?130:0);
        var village=new Community(this);
        float support=1;
        var byCost=Parcels.OrderBy(Cost).ToArray();
        var byStream=Parcels.OrderBy(p=>p.X).ToArray();
        int orchards=0;
        foreach(var f in byCost)
        {
            var s=f.Soil;
            f.Use="Wild";
            if(!float.IsFinite(f.Effort)||s.Wood>.79f||s.Stone>.85f) continue;
            bool watered=f.Canal||Rain>640;
            if(watered && orchards<Math.Max(1,Lots.Count/6) && Eligible(s,Crops[5]) &&
                s.Grade>2 && f.Effort<510 && f.Area<2.3f)
            { f.Use="Orchard"; orchards++; }
            else if(s.Wet>.42f && s.Wet<.83f && s.Grade<9 && s.Stone<.3f) f.Use="Hay";
            else if(Crops.Take(5).Any(c=>Eligible(s,c))&&s.Wood<.64f&&
                (watered||Rain>410||s.Wet>.45f||Rain>=305 && Eligible(s,Crops[2]))) f.Use="Arable";
            else f.Use=Herd(f);
            // Potential use stays tied to terrain. Labour is allocated anew each year.
        }
        ReserveWorks();
        var nation=Country.Shared?new Strata.Simulation.CountryEconomy(Seed,Country,
            Trade==Strata.Simulation.MarketCase.CountrySiege,Plans[^1].Research):null;
        var city=nation==null?new Strata.Simulation.CitySupply(Seed,Trade,Plans[^1].Research,Country):null;
        for(int year=0;year<Weather.Length;year++)
        {
            var works=BeginWorks(year);
            float anomaly=R(.54f,1.45f);
            bool route=nation?.SpringRoute(anomaly)??city!.SpringRoute(anomaly);
            var census=History[year]=village.Step(year+1,support,route);
            works.Knowledge=nation?.SpringKnowledge(anomaly)??city!.SpringKnowledge(anomaly);
            Improve(works,census);
            FishRiver(year,census,anomaly);
            AllocateLand(year,census,village.Deaths,works.Watered);
            // Four growth stages. Each stage gets its own rain and diversion allowance.
            float[] rain=[R(.16f,.25f),R(.11f,.23f),R(.05f,.21f),R(.04f,.12f)];
            float[] demand=[.14f,.31f,.36f,.19f];
            for(int j=0;j<4;j++) rain[j]*=Rain*anomaly;
            Weather[year]=anomaly*Rain;
            float flow=works.Inflow=Weather[year]*Width*2.65f;
            Supply[year]=flow+works.Stored;
            float[] supply=[.3f*flow,.3f*flow,.24f*flow,.16f*flow];
            float taken=0;
            foreach(var f in byStream)
            {
                var s=f.Soil;
                var last=year==0?new Season("Wild",0,0,0,s.Wood,0,0,0,0):f.Years[year-1];
                float cover=last.Cover,loss=last.Loss,area=f.Area;
                var actual=s with{Depth=s.Depth-loss};
                string crop=f.Use;
                int start=f.Opened-1;
                if(f.Register[year].Worker<0) crop="Wild";
                // Households build contour banks only after several years of loss.
                bool terrace=last.Terrace || (crop=="Arable" && s.Grade>=8 && loss>.07f);
                if(crop=="Arable" && year>=4 && Enumerable.Range(year-4,4).All(i=>
                    f.Years[i].Crop=="Fallow"||f.Years[i].Deficit>180))
                    crop="Fallow";
                if(crop=="Fallow" && last.Crop=="Fallow" && last.Age>=2) crop="Wild";
                if(crop=="Arable")
                {
                    int rotation=(year-start+(int)(Math.Abs(f.X+f.Y)/27)%4)%5;
                    float moisture=.6f*Rain+(f.Canal && works.Watered?195:0)+90*s.Wet;
                    float Fit(Profile c)=>c.Productivity-Math.Max(0,c.Need-moisture)*.085f+
                        (c.Name=="Oats"&&Rain>950?5:0)+(rotation==2 && c.Name=="Beans"?13:0)-
                        (c.Name==last.Crop?4:0);
                    crop=rotation==4?"Fallow":Crops.Take(5).Where(c=>Eligible(actual,c)).OrderByDescending(Fit)
                        .Select(c=>c.Name).FirstOrDefault()??"Fallow";
                }
                int age=crop==last.Crop?last.Age+1:1,animals=0;
                float output=0,water=0,missing=0,stored=0;
                if(crop is "Wild" or "Fallow")
                {
                    cover=Math.Min(1,cover+.06f*anomaly);
                    loss=Math.Max(0,loss-.014f);
                }
                else if(Grazing(crop)||crop=="Hay")
                {
                    // Deduct retained ground cover before allocating edible dry matter.
                    if(last.Crop=="Wild") cover=Math.Min(cover,crop=="Goats"?.65f:.24f);
                    float browse=crop=="Goats"?.45f+.87f*cover:1-.75f*cover;
                    float access=Clamp(1-f.Reach/(crop=="Cattle"?750:1450));
                    if(crop=="Hay") {access=1;cover=Math.Min(.1f,cover);browse=1-.75f*cover;}
                    float feed=area*Clamp(Weather[year]/850)*browse*(1-s.Stone)*access*3200;
                    if(crop=="Hay") stored=feed*.76f;
                    else
                    {
                        float daily=crop=="Cattle"?10:crop=="Sheep"?1.6f:1.35f;
                        animals=(int)(feed/(daily*150));
                        output=animals*(crop=="Cattle"?24:4);
                        cover=Clamp(cover+.035f*anomaly-(crop=="Goats"?.09f:.055f)*Clamp(animals/area));
                    }
                }
                else
                {
                    var c=Crops.First(p=>p.Name==crop);
                    float capacity=Math.Min(165,actual.Depth*1.42f)*(1-s.Stone);
                    float soil=Math.Min(capacity,Rain*.10f+s.Wet*50);
                    float yield=1;
                    for(int stage=0;stage<4;stage++)
                    {
                        float need=demand[stage]*c.Need;
                        float available=soil+rain[stage]*Clamp(.91f-(terrace ? .003f : .009f)*s.Grade-.25f*s.Stone);
                        float deficit=Math.Max(0,need-available);
                        // The dam only releases water carried over from earlier years.
                        float request=f.Canal && works.Watered?deficit*area*10/works.Efficiency:0;
                        float direct=Math.Min(supply[stage],request);
                        float released=Math.Min(works.Stored,request-direct);
                        supply[stage]-=direct; works.Stored-=released; works.Released+=released;
                        float draw=direct+released;
                        taken+=draw; water+=draw;
                        available+=draw*works.Efficiency/(area*10);
                        missing+=Math.Max(0,need-available);
                        yield*=1-(stage==2?.71f:.4f)*Clamp(1-available/need);
                        soil=Math.Clamp(available-need,0,capacity);
                    }
                    float maturity=crop=="Orchard"?Clamp(age/5f):1;
                    output=area*c.Productivity*yield*maturity*(1-.5f*s.Stone)*s.Sun;
                    if(terrace)output*=.94f;
                    if(works.Grinding && crop is "Wheat" or "Barley" or "Oats" or "Millet")
                    {
                        // Rations recovered during processing, without increasing the field harvest.
                        works.Flour+=output*.12f;
                    }
                    if(crop!="Orchard") loss+=.00045f*s.Grade*anomaly*(1+s.Stone)*(terrace ? .35f : 1);
                    cover=crop=="Orchard"?maturity:.025f;
                }
                if(crop=="Wild")f.Register[year]=f.Register[year] with{Worker=-1};
                f.Years[year]=new(crop,output,water,missing,cover,loss,age,animals,stored,terrace);
            }
            Withdrawn[year]=taken;
            float unused=supply.Sum();
            float saved=works.Stage>=4?Math.Min(unused,Capacity-works.Stored):0;
            works.Stored+=saved;works.Spill=unused-saved;
            SettleStock(year);
            Feed(year,census,anomaly,nation,city);
            support=.38f*support+.62f*Food[year].Fed;
        }
    }
}
