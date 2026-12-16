using System.Collections.Immutable;

namespace Strata.Simulation;

public enum PlantHabitat { Field, Grove, Wood, Scrub, Grass, Marsh, Desert, Alpine, Marine, Coast }
public enum PlantUse { Food, Timber, Fodder, Fibre, Oil, Herbs, Reeds, Cover }
public enum SeedRoute { Seed, Wind, Fruit, Tuber, Water }
public enum PlantOrigin { Wild, Farm, Both }
public enum Season { Spring, Summer, Autumn, Winter }

// Strata gameplay traits, not measured botanical constants. A season is three model months.
public sealed record Plant(int Id, string Name, string Group, PlantHabitat Habitat, PlantUse Product,
    SeedRoute Spread, PlantOrigin Origin, int MinDepth, int MaxSlope, int MaxFlood, int FavouredSoil,
    int Reach, int Summer, int Rain, int Maturity, int Life, double Output, int PeakMonth,
    bool Toxic, bool Medicinal)
{
    public bool Farmable => Origin != PlantOrigin.Wild;
    public bool Natural => Origin != PlantOrigin.Farm;
    public string Unit => Product == PlantUse.Food ? "rations" : Product.ToString().ToLowerInvariant() + " units";
    public bool Annual => Life == 1;
}

public static class Flora
{
    public static readonly ImmutableArray<Plant> All = Build();
    public static Plant Named(string name) => All.First(p => p.Name == name);

    private static ImmutableArray<Plant> Build()
    {
        var plants = ImmutableArray.CreateBuilder<Plant>();
        void Group(string group, PlantHabitat habitat, PlantUse product, SeedRoute spread, PlantOrigin origin,
            int depth, int slope, int flood, int soil, int reach,
            params (string name, int summer, int rain, int maturity, int life, double output, int peak)[] rows)
        {
            foreach (var (name, summer, rain, maturity, life, output, peak) in rows)
            {
                var habitatHere = name switch
                {
                    "Eelgrass" or "Turtle grass" or "Surfgrass" => PlantHabitat.Marine,
                    "Red mangrove" or "Black mangrove" => PlantHabitat.Coast,
                    "Apple" => PlantHabitat.Grove,
                    _ => habitat
                };
                var use = name switch
                {
                    "Sunflower" or "Sesame" or "Rapeseed" or "Safflower" => PlantUse.Oil,
                    "Eelgrass" or "Turtle grass" or "Surfgrass" => PlantUse.Cover,
                    "Red mangrove" or "Black mangrove" => PlantUse.Timber,
                    _ => product
                };
                var source = habitatHere switch
                {
                    PlantHabitat.Marine or PlantHabitat.Coast => PlantOrigin.Wild,
                    _ when name is "Rice" or "Taro" => PlantOrigin.Farm,
                    _ => origin
                };
                plants.Add(new(plants.Count, name, group, habitatHere, use, name == "Apple" ? SeedRoute.Fruit : spread,
                    source, name switch { "Apple" => 65, "Wheat" => 48, _ => depth },
                    name == "Apple" ? 19 : slope, name == "Apple" ? 35 : flood, soil, reach,
                    summer, rain, maturity, life, output, peak,
                    name is "Foxglove" or "Monkshood" or "Lily of the valley" or "Hellebore",
                    name is "Yarrow" or "Chamomile" or "Peppermint" or "Plantain herb" or "Lemon balm"));
            }
        }
        // Name, ideal summer °C, rain mm/yr, years to maturity, lifespan, output, local peak month.
        Group("Field staples", PlantHabitat.Field, PlantUse.Food, SeedRoute.Seed, PlantOrigin.Farm, 23, 12, 68, 3, 1,
            ("Wheat", 24, 1150, 1, 1, 3.1, 9),
            ("Barley", 22, 980, 1, 1, 3, 8),
            ("Oats", 23, 1640, 1, 1, 2.8, 8),
            ("Rye", 19, 1140, 1, 1, 2.7, 8),
            ("Millet", 30, 970, 1, 1, 2.9, 9),
            ("Beans", 27, 1630, 1, 1, 2.7, 9),
            ("Apple", 25, 1620, 4, 50, 3.3, 9),
            ("Maize", 29, 1050, 1, 1, 4.4, 9),
            ("Sorghum", 32, 660, 1, 1, 3.6, 9),
            ("Buckwheat", 21, 880, 1, 1, 2.6, 8));
        Group("Pulses", PlantHabitat.Field, PlantUse.Food, SeedRoute.Seed, PlantOrigin.Farm, 22, 14, 50, 3, 1,
            ("Lentil", 22, 550, 1, 1, 2.2, 7),
            ("Chickpea", 27, 610, 1, 1, 2.4, 8),
            ("Green pea", 19, 820, 1, 1, 2.3, 6),
            ("Pigeon pea", 30, 1060, 1, 4, 2.8, 9),
            ("Soybean", 28, 1050, 1, 1, 3.1, 9),
            ("Cowpea", 31, 760, 1, 1, 2.5, 8),
            ("Mung bean", 30, 860, 1, 1, 2.4, 8),
            ("Broad bean", 18, 930, 1, 1, 2.6, 7),
            ("Peanut", 29, 1120, 1, 1, 3.2, 9),
            ("White lupin", 21, 700, 1, 1, 2.1, 8));
        Group("Roots and tubers", PlantHabitat.Field, PlantUse.Food, SeedRoute.Tuber, PlantOrigin.Farm, 35, 12, 48, 3, 1,
            ("Potato", 18, 980, 1, 1, 4.5, 9),
            ("Sweet potato", 27, 1240, 1, 1, 4.1, 9),
            ("Cassava", 30, 1480, 1, 3, 4.7, 10),
            ("Carrot", 20, 800, 1, 2, 2.8, 9),
            ("Turnip", 17, 890, 1, 2, 3, 10),
            ("Parsnip", 18, 840, 1, 2, 2.5, 10),
            ("Beetroot", 21, 760, 1, 2, 3.1, 8),
            ("Yam", 29, 1740, 1, 4, 3.8, 10),
            ("Radish", 16, 770, 1, 1, 1.9, 5),
            ("Jerusalem artichoke", 23, 960, 1, 6, 3.4, 10));
        Group("Garden vegetables", PlantHabitat.Field, PlantUse.Food, SeedRoute.Seed, PlantOrigin.Farm, 25, 11, 45, 4, 1,
            ("Cabbage", 18, 1040, 1, 2, 3.2, 9),
            ("Lettuce", 17, 1080, 1, 1, 1.8, 5),
            ("Onion", 24, 710, 1, 2, 2.7, 8),
            ("Leek", 19, 970, 1, 2, 2.3, 10),
            ("Garlic", 21, 690, 1, 1, 1.8, 7),
            ("Pumpkin", 26, 1050, 1, 1, 3.7, 10),
            ("Cucumber", 27, 1130, 1, 1, 2.7, 7),
            ("Tomato", 26, 840, 1, 1, 3.2, 8),
            ("Eggplant", 29, 950, 1, 1, 2.6, 8),
            ("Spinach", 16, 920, 1, 1, 2, 5));
        Group("Orchards", PlantHabitat.Grove, PlantUse.Food, SeedRoute.Fruit, PlantOrigin.Both, 49, 20, 42, 6, 2,
            ("Pear", 24, 1150, 5, 70, 3.1, 9),
            ("Plum", 23, 1050, 4, 40, 2.8, 8),
            ("Sweet cherry", 21, 970, 5, 55, 2.4, 6),
            ("Apricot", 27, 690, 4, 38, 2.7, 7),
            ("Peach", 26, 870, 3, 25, 2.9, 7),
            ("Quince", 24, 990, 4, 47, 2.3, 10),
            ("Fig", 29, 680, 3, 55, 2.5, 9),
            ("Olive", 30, 630, 6, 220, 2.3, 11),
            ("Pomegranate", 31, 580, 4, 55, 2.4, 10),
            ("Grapevine", 26, 730, 3, 58, 2.7, 9));
        Group("Fruit and nuts", PlantHabitat.Grove, PlantUse.Food, SeedRoute.Fruit, PlantOrigin.Both, 50, 24, 45, 3, 2,
            ("Hazel", 20, 1050, 4, 55, 2.1, 9),
            ("Walnut", 25, 1060, 8, 150, 2.3, 10),
            ("Sweet chestnut", 23, 1160, 9, 180, 2.6, 10),
            ("Almond", 28, 550, 4, 50, 2.1, 8),
            ("Pistachio", 33, 470, 7, 125, 1.9, 9),
            ("Mango", 31, 1510, 6, 90, 3.4, 7),
            ("Banana", 30, 2090, 1, 7, 4.1, 6),
            ("Orange", 28, 1280, 4, 60, 3.1, 11),
            ("Coconut", 30, 2250, 6, 85, 3.2, 7),
            ("Breadfruit", 29, 2450, 5, 75, 4, 9));
        Group("Broadleaf trees", PlantHabitat.Wood, PlantUse.Timber, SeedRoute.Seed, PlantOrigin.Wild, 26, 42, 65, 3, 3,
            ("English oak", 22, 970, 30, 360, 4, 10),
            ("European beech", 19, 1240, 29, 230, 3.7, 10),
            ("Silver birch", 17, 870, 14, 95, 2.6, 9),
            ("Sugar maple", 21, 1190, 25, 215, 3.5, 9),
            ("Common ash", 21, 1080, 21, 160, 3.6, 10),
            ("Wych elm", 20, 1010, 20, 170, 3.2, 9),
            ("Hornbeam", 22, 1090, 22, 155, 3.3, 10),
            ("Small-leaved lime", 21, 920, 26, 260, 3.6, 9),
            ("Aspen", 17, 820, 11, 74, 2.7, 8),
            ("Sycamore maple", 21, 1150, 19, 155, 3.4, 9));
        Group("Conifers", PlantHabitat.Wood, PlantUse.Timber, SeedRoute.Wind, PlantOrigin.Wild, 14, 55, 42, 2, 4,
            ("Scots pine", 17, 720, 23, 185, 3.2, 10),
            ("Norway spruce", 16, 1100, 26, 210, 3.7, 10),
            ("European larch", 14, 1050, 22, 190, 3.3, 9),
            ("Silver fir", 18, 1380, 32, 255, 3.9, 10),
            ("Douglas fir", 22, 1440, 27, 320, 4.3, 9),
            ("Western red cedar", 20, 1780, 30, 410, 4.1, 9),
            ("Stone pine", 27, 690, 24, 170, 2.8, 10),
            ("Black spruce", 12, 730, 31, 145, 2.3, 9),
            ("White pine", 20, 1010, 26, 210, 3.8, 10),
            ("Mediterranean cypress", 28, 620, 20, 245, 2.6, 9));
        Group("Tropical trees", PlantHabitat.Wood, PlantUse.Timber, SeedRoute.Fruit, PlantOrigin.Wild, 33, 42, 78, 6, 3,
            ("Teak", 31, 1640, 16, 135, 4.1, 9),
            ("Mahogany", 29, 1960, 25, 210, 4.6, 10),
            ("Kapok", 30, 2170, 14, 140, 3.6, 8),
            ("African ebony", 29, 1580, 40, 185, 3.2, 10),
            ("Balsa", 28, 2450, 5, 32, 3.1, 8),
            ("Rosewood", 30, 1710, 26, 170, 4.2, 10),
            ("Iroko", 31, 1540, 20, 175, 4, 9),
            ("Brazil nut tree", 29, 2280, 19, 320, 3.8, 10),
            ("Camphor tree", 27, 1600, 18, 195, 3.5, 9),
            ("Rain tree", 30, 1860, 12, 95, 3.4, 8));
        Group("Berries and shrubs", PlantHabitat.Scrub, PlantUse.Food, SeedRoute.Fruit, PlantOrigin.Both, 14, 40, 58, 3, 3,
            ("Blackberry", 22, 1140, 2, 14, 1.8, 8),
            ("Raspberry", 19, 1050, 2, 12, 1.7, 7),
            ("Bilberry", 15, 1210, 3, 28, 1.3, 8),
            ("Lingonberry", 13, 860, 3, 32, 1.2, 9),
            ("Gooseberry", 18, 990, 2, 16, 1.5, 7),
            ("Blackcurrant", 19, 1160, 2, 15, 1.6, 7),
            ("Wild strawberry", 20, 1060, 1, 5, 1.2, 6),
            ("Serviceberry", 19, 830, 4, 36, 1.7, 7),
            ("Mulberry", 26, 900, 4, 70, 2.1, 7),
            ("Cloudberry", 12, 1130, 3, 23, 1.1, 8));
        Group("Meadow grasses", PlantHabitat.Grass, PlantUse.Fodder, SeedRoute.Wind, PlantOrigin.Both, 8, 36, 68, 3, 4,
            ("Perennial ryegrass", 19, 930, 1, 6, 3.2, 6),
            ("Timothy grass", 17, 880, 1, 7, 2.8, 7),
            ("Meadow fescue", 18, 890, 1, 9, 2.9, 7),
            ("Orchard grass", 21, 840, 1, 8, 3.1, 6),
            ("Blue grama", 26, 440, 1, 17, 1.8, 8),
            ("Switchgrass", 27, 890, 2, 16, 3.5, 9),
            ("Big bluestem", 26, 820, 2, 18, 3.3, 8),
            ("Buffalo grass", 29, 480, 1, 12, 2.1, 8),
            ("White clover", 20, 1020, 1, 5, 2.5, 6),
            ("Alfalfa", 25, 740, 1, 7, 3.6, 7));
        Group("Fibre and oil", PlantHabitat.Field, PlantUse.Fibre, SeedRoute.Seed, PlantOrigin.Farm, 24, 13, 54, 4, 1,
            ("Flax", 20, 840, 1, 1, 2.7, 7),
            ("Cotton", 31, 920, 1, 1, 3.1, 10),
            ("Jute", 30, 1930, 1, 1, 3.6, 8),
            ("Ramie", 28, 1670, 2, 9, 3.5, 8),
            ("Sisal", 29, 720, 3, 12, 3.2, 9),
            ("Kenaf", 29, 1290, 1, 1, 3.3, 8),
            ("Sunflower", 26, 730, 1, 1, 2.6, 9),
            ("Sesame", 31, 680, 1, 1, 2.1, 9),
            ("Rapeseed", 20, 850, 1, 1, 2.8, 7),
            ("Safflower", 28, 480, 1, 1, 2.2, 8));
        Group("Herbs", PlantHabitat.Scrub, PlantUse.Herbs, SeedRoute.Seed, PlantOrigin.Both, 12, 35, 51, 3, 3,
            ("Thyme", 25, 660, 1, 7, 1.2, 6),
            ("Rosemary", 27, 650, 2, 16, 1.5, 7),
            ("Lavender", 26, 710, 2, 14, 1.4, 7),
            ("Sage", 24, 700, 1, 6, 1.3, 6),
            ("Peppermint", 21, 1310, 1, 6, 1.6, 7),
            ("Chamomile", 20, 860, 1, 1, 1.2, 6),
            ("Yarrow", 21, 830, 1, 8, 1.1, 7),
            ("Plantain herb", 20, 1010, 1, 6, 1.2, 7),
            ("Lemon balm", 23, 1040, 1, 7, 1.4, 6),
            ("Fennel", 26, 790, 1, 4, 1.3, 8));
        Group("Wetlands", PlantHabitat.Marsh, PlantUse.Reeds, SeedRoute.Water, PlantOrigin.Wild, 1, 18, 100, 5, 3,
            ("Common reed", 24, 1120, 1, 18, 3, 9),
            ("Broadleaf cattail", 23, 1260, 1, 13, 2.8, 9),
            ("Papyrus", 30, 1570, 2, 12, 3.6, 8),
            ("Soft rush", 18, 1220, 1, 10, 2.2, 8),
            ("Marsh sedge", 17, 1280, 1, 12, 2, 8),
            ("Water lily", 23, 1280, 2, 14, 1.4, 7),
            ("Pondweed", 19, 1080, 1, 6, 1.6, 7),
            ("Duckweed", 24, 1200, 1, 1, 1.7, 7),
            ("Bulrush", 22, 1180, 1, 15, 2.5, 9),
            ("Lotus", 28, 1420, 2, 18, 2.2, 8));
        Group("Drylands", PlantHabitat.Desert, PlantUse.Cover, SeedRoute.Seed, PlantOrigin.Wild, 4, 48, 26, 2, 2,
            ("Prickly pear", 31, 390, 3, 45, 1.6, 9),
            ("Saguaro", 35, 250, 35, 150, 0.8, 7),
            ("Agave", 30, 420, 6, 18, 1.2, 9),
            ("Yucca", 29, 390, 4, 36, 1, 8),
            ("Creosote bush", 34, 230, 5, 95, 0.8, 7),
            ("Saltbush", 30, 360, 2, 28, 1.4, 8),
            ("Sagebrush", 23, 390, 3, 58, 1.1, 9),
            ("Camel thorn", 32, 330, 6, 70, 1.3, 8),
            ("Desert marigold", 29, 310, 1, 3, 0.7, 6),
            ("Spinifex grass", 33, 350, 2, 14, 1.3, 9));
        Group("Highlands", PlantHabitat.Alpine, PlantUse.Cover, SeedRoute.Wind, PlantOrigin.Wild, 0, 76, 62, 1, 4,
            ("Arctic willow", 10, 520, 4, 45, 0.9, 7),
            ("Dwarf birch", 13, 710, 6, 62, 1.2, 8),
            ("Mountain avens", 12, 640, 2, 18, 0.8, 7),
            ("Moss campion", 9, 680, 3, 40, 0.6, 7),
            ("Purple saxifrage", 8, 740, 2, 24, 0.7, 7),
            ("Alpine gentian", 14, 1030, 2, 12, 0.9, 7),
            ("Edelweiss", 15, 860, 2, 10, 0.8, 8),
            ("Alpine bluegrass", 12, 780, 1, 8, 1.3, 7),
            ("Tufted hairgrass", 14, 1030, 1, 11, 1.5, 8),
            ("Arctic poppy", 10, 560, 1, 6, 0.6, 7));
        Group("Forest floor", PlantHabitat.Scrub, PlantUse.Cover, SeedRoute.Seed, PlantOrigin.Wild, 6, 46, 60, 3, 3,
            ("Bracken", 20, 1150, 2, 30, 1.6, 7),
            ("Lady fern", 18, 1430, 2, 19, 1.5, 7),
            ("Wood sorrel", 17, 1140, 1, 7, 1.1, 6),
            ("Foxglove", 18, 1130, 2, 2, 0.9, 7),
            ("Monkshood", 16, 1280, 2, 9, 0.8, 7),
            ("Lily of the valley", 17, 1020, 2, 12, 1, 5),
            ("Bluebell", 18, 980, 3, 14, 1.1, 5),
            ("Wild ginger", 23, 1440, 2, 10, 1.3, 6),
            ("Wood anemone", 16, 1040, 2, 14, 0.9, 5),
            ("Hellebore", 17, 1120, 3, 16, 0.7, 4));
        Group("Water and shore", PlantHabitat.Marsh, PlantUse.Food, SeedRoute.Water, PlantOrigin.Both, 1, 18, 100, 5, 2,
            ("Rice", 29, 1790, 1, 1, 4.1, 9),
            ("Taro", 28, 2000, 1, 3, 3.6, 10),
            ("Watercress", 18, 1350, 1, 5, 1.8, 6),
            ("Wild rice", 22, 1250, 1, 1, 2.1, 9),
            ("Water chestnut", 27, 1490, 1, 2, 2.4, 9),
            ("Eelgrass", 18, 1050, 1, 7, 1, 8),
            ("Turtle grass", 29, 1280, 1, 9, 1.3, 8),
            ("Surfgrass", 16, 1380, 2, 12, 1.2, 7),
            ("Red mangrove", 30, 2110, 7, 75, 3.4, 9),
            ("Black mangrove", 28, 1560, 6, 62, 3, 9));
        return plants.ToImmutable();
    }
}
