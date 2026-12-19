using Godot;
using System;
using System.Linq;

internal sealed partial class FarmValley
{
    internal enum Part { Hall, Chamber, Bay, Fold, Coop, Hutch, Garden }
    internal readonly record struct Shelter(string? Kind,int Head,int Since)
    {
        internal bool Exists=>Since>0;
        internal string Label=>Kind switch
        {
            "Cattle"=>"Cattle byre", "Goats"=>"Goat shed", "Sheep"=>"Sheepfold",
            "Chickens"=>"Chicken coop", "Rabbits"=>"Rabbit hutch", _=>"Empty yard"
        };
    }
    internal readonly record struct Yard(Shelter Fold,Shelter Coop,Shelter Hutch)
    {
        internal Shelter For(Part part)=>part switch{Part.Fold=>Fold,Part.Coop=>Coop,Part.Hutch=>Hutch,_=>default};
        internal int Buildings=>(Fold.Exists?1:0)+(Coop.Exists?1:0)+(Hutch.Exists?1:0);
    }
    internal static readonly Part[] Parts=Enum.GetValues<Part>();
    // Metres relative to the original hall. Drawing, selection and site checks all share this plan.
    internal static Rect2 Shape(Lot l,Part part)=>part switch
    {
        Part.Hall=>new(-l.House.W,-l.House.H,l.House.W*2,l.House.H*2),
        Part.Chamber when l.Rooms>0=>new(-4+2*(l.Plan/2%3),3,4,4.5f),
        Part.Bay when l.Rooms>1=>new(4,-3,4,6),
        Part.Fold when l.Stock.Fold.Exists=>new(-8.6f,8.45f,11.6f,6.35f),
        Part.Coop when l.Stock.Coop.Exists=>new(4.25f,4,4.4f,5),
        Part.Hutch when l.Stock.Hutch.Exists=>new(4.25f,10,4.4f,4.45f),
        Part.Garden when l.House.Kind=="Home"&&l.House.Occupied=>new(-8.6f,-2.4f,3.9f,l.Plan%3==1?7.8f:9.9f),
        _=>default
    };
    internal static string Label(Lot l,Part part)=>part switch
    {
        Part.Hall=>l.House.Label,Part.Chamber=>"Rear chamber",Part.Bay=>"Side bay",Part.Garden=>"Kitchen garden",
        _=>l.Stock.For(part).Label
    };
    internal static float LivingArea(Lot l)=>Shape(l,Part.Hall).Area+Shape(l,Part.Chamber).Area+Shape(l,Part.Bay).Area;
    // Head at pasture plus head in the yard always equals the grazing ledger.
    private void SettleStock(int year)
    {
        var sites=History[year].Sites;
        var works=Works[year];
        int[] order=Enumerable.Range(0,sites.Length).Where(i=>sites[i] is {House.Occupied:true} &&
            sites[i]!.Value.House.Kind!="Granary").OrderBy(i=>sites[i]!.Value.House.Kind=="Barn"?0:1)
            .ThenBy(i=>(i*373+Seed)%97).ToArray();
        Shelter Keep(Shelter prior,string species,int n,int i)
        {
            if(n==0)return prior with{Head=0};
            if(prior.Kind==species)return prior with{Head=n};
            if(!prior.Exists && !works.Spend(species is "Chickens" or "Rabbits" ? new(0,0,1) : new(2,0,0),ref works.Yards))
                return default;
            var shelter=new Shelter(species,n,year+1);
            Chronicle.Add((year+1,i,prior.Exists?$"The shelter became a {shelter.Label.ToLowerInvariant()}.":
                $"Built a {shelter.Label.ToLowerInvariant()}."));
            return shelter;
        }
        for(int i=0;i<sites.Length;i++)
        {
            if(sites[i] is not {} lot)continue;
            var prev=year>0?History[year-1].Sites[i]?.Stock??default:default;
            int people=lot.House.Residents.Length;
            bool hens=people>0 && (i*7+Seed)%5!=0;
            bool rabbits=people>0 && (i*11+Seed)%7<3;
            // Household flocks and litters are estimates. They add no second food yield.
            int birds=hens?Math.Clamp(people+2+(lot.Plan+year)%3,2,9):0;
            int kits=rabbits?Math.Min(6,1+people/2+(year+i)%3):0;
            var yard=new Yard(prev.Fold with{Head=0},Keep(prev.Coop,"Chickens",birds,i),Keep(prev.Hutch,"Rabbits",kits,i));
            sites[i]=lot with{Stock=yard};
        }
        foreach(string species in new[]{"Cattle","Sheep","Goats"})
        {
            var pastures=Parcels.Where(f=>f.Years[year].Crop==species && f.Years[year].Animals>0).ToArray();
            int total=pastures.Sum(f=>f.Years[year].Animals);
            int remaining=species=="Cattle"?total:(total+1)/2;
            int reserve=remaining;
            // Use existing stalls first, then free ground. Keep the balance with the grazing flock.
            foreach(int i in order.OrderBy(i=>sites[i]!.Value.Stock.Fold.Kind==species?0:sites[i]!.Value.Stock.Fold.Exists?2:1))
            {
                if(remaining==0)break;
                var lot=sites[i]!.Value;
                if(lot.Stock.Fold.Head>0)continue;
                int head=Math.Min(remaining,species=="Cattle"?4:10);
                var fold=Keep(lot.Stock.Fold,species,head,i);
                if(!fold.Exists)continue;
                sites[i]=lot with{Stock=lot.Stock with{Fold=fold}};
                remaining-=head;
            }
            int home=reserve-remaining;
            foreach(var p in pastures)
            {
                var a=p.Years[year];
                int sheltered=Math.Min(home,a.Animals);
                p.Years[year]=a with{Sheltered=sheltered};
                home-=sheltered;
            }
        }
    }
}
