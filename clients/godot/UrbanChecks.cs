using Godot;
using System;
using System.Linq;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private static void CheckUrbanHistory(FarmValley v,CityPlan plan)
    {
        var courts=plan.Tenancies.ToArray();
        var options=new[]{new CustomHistory(CityCustom.Hereditary,40,CityCustom.Hereditary),
            new CustomHistory(CityCustom.Guild,40,CityCustom.Guild),
            new CustomHistory(CityCustom.Open,40,CityCustom.Open),
            new CustomHistory(CityCustom.Hereditary,40,CityCustom.Open),
            new CustomHistory(CityCustom.Open,40,CityCustom.Hereditary)};
        UrbanFamily[]? closed=null,open=null;
        int closedEntries=0,openEntries=0;
        foreach(var option in options)
        {
            var series=new UrbanHistory(v.Seed,v.Market,courts,option,plan.RentValue);
            int entries=0,rises=0,losses=0,heirs=0,moves=0,refused=0;
            int outsider=0,graduates=0,higher=0,lower=0,same=0;
            for(int date=1;date<=160;date++)
            {
                var row=series.At(date);
                if(option==options[0] && date<=50)
                {
                    plan.Populate(v,date-1);
                    var registered=new int[plan.Plots.Count];
                    for(int i=0;i<row.Families.Length;i++)
                        registered[series.Leases[i].Plot]+=row.Families[i].Members;
                    Require(plan.Plots.All(p=>p.Residents==registered[p.Id]),"Household count differs from the map");
                }
                Require(row.People==Math.Min(v.Market[date-1].People,courts.Sum(c=>c.Beds)) &&
                    row.Families.Sum(f=>f.Members)==row.People,"Tenant population mismatch");
                Require(row.Families.All(f=>f.Balanced && f.Members>0 && f.Rent>0) &&
                    row.Families.Select(f=>f.Id).Distinct().Count()==row.Families.Length,"Invalid household account");
                Require(row.Custom==option.In(date),"Custom date");
                if(date==39)
                {
                    if(option==options[0])closed=row.Families;
                    if(option==options[2])open=row.Families;
                    if(option==options[3])Require(row.Families.SequenceEqual(closed!),"Early opening");
                    if(option==options[4])Require(row.Families.SequenceEqual(open!),"Early closure");
                }
                if(date==50)GD.Print($"URBAN50 {option.First}/{option.Later} families={row.Families.Length} nonpositive={row.Zero} top={row.TopShare():F2}% moves={row.Moves} apprentices={row.Apprentices}");
                if(date<40 || date>80)continue;
                entries+=row.Entered;rises+=row.Promoted;losses+=row.Fell;heirs+=row.Heirs;moves+=row.Moves;refused+=row.Refused;
                foreach(var h in row.Families)
                {
                    if(h.LastRise==date && h.Route==Advancement.Apprenticeship)
                    {
                        graduates++;
                        if(h.Parent==Livelihood.Labour)outsider++;
                    }
                    if(h.HeirYear>0 && date-h.HeirYear==15)
                    {
                        if(h.Work>h.Parent)higher++;
                        else if(h.Work<h.Parent)lower++;
                        else same++;
                    }
                }
            }
            var last=series.At(80);
            var result=series.Mobility(40,80);
            Require(result.Total<=higher+same+lower && result.NewLines==outsider && result.Qualified==entries,"Mobility report");
            GD.Print($"COHORT {option.First}/{option.Later} higher={result.Higher} same={result.Same} lower={result.Lower} n={result.Total}");
            Require(graduates==entries && moves>0 && heirs>0 && losses>0,"Missing household events");
            if(option==options[0]){closedEntries=outsider;Require(outsider==0,"Hereditary restriction");}
            if(option==options[2]){openEntries=outsider;Require(openEntries>closedEntries,"Training remained closed");}
            if(option==options[3])Require(outsider>closedEntries,"No access after reform");
            if(option==options[4])Require(outsider<openEntries,"Closure failed");
            GD.Print($"URBAN80 {option.First}/{option.Later} entries={entries} newlines={outsider} rises={rises} losses={losses} heirs={heirs} moves={moves} denied={refused} higher={higher} same={same} lower={lower} families={last.Families.Length} nonpositive={last.Zero} top={last.TopShare():F2}%");
        }
    }
    private static void CompareCustoms(FarmValley valley)
    {
        var layout=new CityPlan(valley.Seed,CityPlan.Ground.Delta,CityPlan.Supply.Local);
        layout.Populate(valley,79);
        var stock=layout.Tenancies.ToArray();
        foreach(var custom in Enum.GetValues<CityCustom>())
        {
            var series=new UrbanHistory(valley.Seed,valley.Market,stock,new(CityCustom.Hereditary,40,custom),layout.RentValue);
            var r=series.Mobility(40,80);
            Require(custom!=CityCustom.Hereditary || r.Higher==0,"Family gate broken");
            GD.Print($"SAMPLE seed={valley.Seed} rule={custom} higher={r.Higher} n={r.Total} newlines={r.NewLines}");
        }
    }
}
