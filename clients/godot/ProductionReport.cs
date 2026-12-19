using System;
using System.Linq;
using System.Text;
using Strata.Simulation.Millennium;

public partial class SurveyView
{
    private string KitchenReport(KitchenYear k)
    {
        var text=new StringBuilder();
        text.AppendLine($"{k.Style.ToString().ToUpperInvariant()} KITCHENS");
        text.AppendLine($"Town suppers   {k.Meals:N0}");
        foreach(var dish in Enum.GetValues<Dish>().OrderByDescending(d=>k.Servings(d)))
        {
            int count=k.Servings(dish);
            if(count>0)text.AppendLine($"{k.Name(dish)}   {count:N0}");
        }
        if(k.Garden is {} garden)
        {
            text.AppendLine("\nKITCHEN GARDENS");
            foreach(var bed in new[]{garden.Peas,garden.Cabbage,garden.Squash})
            {
                var food=k[bed.Crop];
                string harvest=bed.HarvestDay>0?$"picked day {bed.HarvestDay}":"no harvest";
                text.AppendLine($"{bed.Crop}   ·   {harvest}");
                text.AppendLine($"Soil fertility   {bed.SoilAtSowing:P0} → {bed.SoilAtClose:P0}");
                if(bed.Sown>0)text.AppendLine($"Sown day {bed.Sown}   ·   {bed.DryDays} dry days");
                text.AppendLine($"Grown   {bed.Output:N0}   ·   Used in town   {food.Used:N0}");
                if(food.Used>0)text.AppendLine($"Town menu from day {k.ReadyDay(bed.Crop)}");
            }
        }
        text.AppendLine("\nFISHERIES   /   local catch");
        text.AppendLine($"Fresh water   {k.River.Catch:N0}");
        if(k.Garden is {} basin)
        {
            text.AppendLine($"Spawning days   {basin.SpawningDays}");
            text.AppendLine($"Matured   {k.River.Recovery:N0}");
            text.AppendLine($"Adult stock left   {k.River.Closing:N0}");
            text.AppendLine($"Young for next year   {k.River.Juveniles:N0}");
        }
        text.AppendLine(k.Sea.Opening>0?$"Salt water   {k.Sea.Catch:N0}":"Inland · no sea catch");
        text.AppendLine("\nIMPORTS   /   portions received");
        if(k.Deliveries.Count==0)text.AppendLine("Local ingredients only");
        else text.AppendLine($"Inbound loads   {k.Deliveries.Sum(d=>d.Loads):N0}");
        foreach(var d in k.Deliveries.OrderByDescending(d=>d.Arrived))
        {
            string food=d.Food switch {
                Ingredient.SeaFish=>"Salt herring",Ingredient.RiverFish=>"Smoked river fish",
                Ingredient.Meat=>"Cured meat",_=>d.Food.ToString()};
            text.AppendLine($"{food}   {d.Arrived:N0}");
            if(d.ArrivalDay>0)text.AppendLine($"Arrived day {d.ArrivalDay}");
            text.AppendLine($"from {em.History.Sites[d.Source].Name}   ·   lost {d.Lost:N0}");
        }
        text.AppendLine("\nEXPORTS   /   portions sent");
        foreach(var food in Enum.GetValues<Ingredient>())
            if(k[food].Sent>0)text.AppendLine($"{food.ToString().Replace("Fish"," fish")}   {k[food].Sent:N0}");
        if(!Enum.GetValues<Ingredient>().Any(f=>k[f].Sent>0))text.AppendLine("No outgoing shipments");
        text.AppendLine("\nVILLAGE SUPPERS");
        foreach(var dish in Enum.GetValues<Dish>())
            if(k.Servings(dish,true)>0)text.AppendLine($"{k.Name(dish)}   {k.Servings(dish,true):N0}");
        return text.ToString();
    }

    private static string HerdReport(CityLedger c)
    {
        var stock=c.Livestock;
        var text=new StringBuilder();
        text.AppendLine($"FOOD HERDS   /   {stock.Heads:N0} head");
        text.AppendLine($"Meat portions   {stock.Meat:N0}");
        text.AppendLine($"Milk collected   {stock.Milked:N0}");
        text.AppendLine($"Fresh milk   {stock.Milk:N0}");
        text.AppendLine($"Cheese   {stock.Cheese:N0}");
        text.AppendLine("Two milk portions per cheese.");
        if(c.Climate?.Season?.Ecology is {} field)
        {
            text.AppendLine("\nWINTER FEED");
            text.AppendLine($"Opening hay   {field.HayOpening:N0}");
            text.AppendLine($"Spoiled   {field.HaySpoiled:N0}   ·   Fed   {field.HayEaten:N0}");
            text.AppendLine($"Shortfall   {field.HayShort:N0}");
            text.AppendLine($"New cutting   {field.HayCut:N0}");
            text.AppendLine($"Next winter   {field.HayClosing:N0}");
        }
        foreach(var herd in stock.Herds)
        {
            text.AppendLine($"\n{herd.Kind.ToString().ToUpperInvariant()}   /   {herd.Closing:N0}");
            text.AppendLine($"Winter capacity   {herd.Capacity:N0}");
            text.AppendLine($"Born   {herd.Births:N0}   ·   Died   {herd.Deaths:N0}");
            text.AppendLine($"Slaughtered   {herd.Slaughter:N0}");
            if(c.River!=null)
            {
                text.AppendLine($"Young   {herd.YoungCulled:N0}   ·   Adults   {herd.AdultCulled:N0}");
                if(herd.Kind is HerdKind.Cattle or HerdKind.Sheep or HerdKind.Goats)
                    text.AppendLine($"Condition   {herd.OpeningCondition:P0} → {herd.ClosingCondition:P0}");
            }
            text.AppendLine($"Meat   {herd.Meat:N0}");
            if(herd.Milked>0)text.AppendLine($"Milk   {herd.Milk:N0}   ·   Cheese   {herd.Cheese:N0}");
        }
        return text.ToString();
    }

    private static string MineralReport(MineralYear m)
    {
        var text=new StringBuilder();
        text.AppendLine("FOUNDRIES   /   finished ingots");
        text.AppendLine($"Iron   {m.Iron:N0}   ·   Bronze   {m.Bronze:N0}");
        text.AppendLine($"Gold   {m.Gold:N0}   ·   Silver   {m.Silver:N0}");
        text.AppendLine($"Copper   {m.PureCopper:N0}   ·   Tin   {m.PureTin:N0}");
        text.AppendLine("Copper and tin exclude bronze.");
        text.AppendLine("\nRAW MATERIALS   /   loads");
        foreach(var kind in Enum.GetValues<Mineral>())
        {
            var a=m[kind];
            string name=kind==Mineral.Limestone?"Limestone (calcium)":kind.ToString().Replace("Ore"," ore");
            text.AppendLine($"\n{name}   ·   {a.Remaining:N0} in ground");
            text.AppendLine($"Mined   {a.Extracted:N0}   ·   Stock   {a.Closing:N0}");
            text.AppendLine($"Imports   {a.Imports:N0}   ·   Exports   {a.Exports:N0}");
            text.AppendLine($"Used   {a.Used:N0} / {a.Required:N0} needed");
        }
        return text.ToString();
    }
}
