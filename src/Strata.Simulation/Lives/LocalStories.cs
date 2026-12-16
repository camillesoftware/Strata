using static Strata.Simulation.DistrictAction;

namespace Strata.Simulation;

public enum BellStage { Unknown, Missing, Ribbon, Crossing, Found, Carrying, Returned, Donated, Told, Replaced }
public sealed record DistrictPlace(Street Point, string Name, string Sight, bool Visited);
public sealed record LocalScene(string Speaker, string Greeting, string Look, string Goal, BellStage Bell, bool SpareBell,
    string[] Notes, DistrictPlace[] Places);

public sealed partial class DistrictRun
{
    private readonly HashSet<Street> seen = [];
    private readonly List<string> notes = [];
    private BellStage bell;
    private bool spareBell, climbed;
    private bool AtHome => position == Plan.Home;
    private bool AtPier => position == Plan.Landing;
    private bool AtTrees => position == Plan.Orchard;
    private string Speaker => AtHome && inside ? "Mira" : AtShop ? "Tavi" : AtPier ? "Sen" : AtTrees ? "Ivo" : "";
    private string PackExtra => bell == BellStage.Carrying ? "Brass bell" : spareBell ? "New bell" : "";
    private string Landmark(Street p) =>
        p == Plan.Home ? "Home" : p == Plan.Shop ? "Cooperative shop" : p == Plan.Landing ? "Old landing" :
        p == Plan.Orchard ? "Pear orchard" : p == Plan.Garden ? "Kitchen garden" : p == Plan.Lookout ? "Flood lookout" :
        p == Plan.Chamber && KnowsSite ? "Stone sanctuary" :
        p.X == 6 ? "Plank bridge" : p.X < 6 ? "Market bank" : "Orchard bank";

    private string DescribeHere()
    {
        if (AtSite) return inside ? "A crack runs from the stone shelves to the foot of a sealed arch. Dust lies thick in the joints." :
            input.Collapsed ? "The wall collapsed across the only doorway. Contents unknown." :
            !CanEnter ? "An iron grille bars the doorway. A notice asks for a store permit." : "A broken roof above a narrow doorway. Shallow grooves mark the threshold.";
        if (AtHome) return inside ? "Mira is stirring an iron pot. Above the hearth, a short red cord hangs from a nail. A cedar chest stands by the wall." :
            "Smoke curls from a red roof. Through the open door you hear Mira coaxing a fire back to life.";
        if (AtShop) return (inside ? "Jars of dye crowd the shelves. Tavi leans over an ink-stained desk. " :
            "Apples spill from crates under the striped awning. Tavi looks up from the scales. ") +
            (RecordsLost ? "The register is missing." : "A wooden knot marks the cover of the daybook.");
        if (AtPier) return "Sen is mending a rope on the old mooring. The river has shifted away from the piers. A carving catches the light on the lowest stone.";
        if (AtTrees) return "Ivo is tying young pear trees to their stakes. Flood silt has dried in a pale band around the trunks.";
        if (position == Plan.Garden) return "A row of onions lies flat. Something red flutters on a splintered fence rail.";
        if (position == Plan.Lookout) return "A ladder climbs to a platform above the flood line. The last rung shines from use.";
        if (position.X == 6) return "The boards bow under your boots. Fast water runs between the piles. You can cross east or west.";
        string ground = settings.Season switch
        {
            LifeSeason.Spring => "Small white flowers have opened in the grass.",
            LifeSeason.Summer => "Crickets fall quiet as you pass.",
            LifeSeason.Autumn => "Copper leaves turn in slow circles at your feet.",
            _ => "Fine snow has filled the hoofprints."
        };
        string detail = position.X switch
        {
            5 or 7 => "Reeds scrape the bank. The water here is too deep to ford.",
            0 => "A low stone boundary runs along the edge of the fields.",
            12 => "The last line of fruit trees gives way to a steep drop.",
            _ when position.Y < 2 => "The wind carries the smell of woodsmoke from the north.",
            _ when position.Y > 4 => "A ditch drains the low fields into the river.",
            _ => position.X < 6 ? "Cart wheels have cut deep tracks in the market road." : "A narrow trail winds through the grass between the pear trees."
        };
        return $"{ground} {detail}";
    }

    private IEnumerable<DistrictPlace> VisiblePlaces()
    {
        if (inside) yield break;
        DistrictPlace PlaceAt(Street p, string sight) => new(p, Landmark(p), sight, seen.Contains(p));
        yield return PlaceAt(Plan.Home, "A red roof, smoke and an open door.");
        yield return PlaceAt(Plan.Garden, "Fenced vegetable beds beside the house.");
        yield return PlaceAt(Plan.Shop, "A striped stall and the cooperative shop.");
        yield return PlaceAt(Plan.Landing, "The old ferry stones on the west bank.");
        yield return PlaceAt(new(6, Plan.Landing.Y), "Wooden planks span the water.");
        yield return PlaceAt(Plan.Orchard, "Rows of pear trees on the east bank.");
        yield return PlaceAt(Plan.Lookout, "A watch platform above the southern fields.");
        if (KnowsSite) yield return PlaceAt(Plan.Chamber, "A stone building stands beyond the bridge.");
    }

    private string Bearings(DistrictPlace place)
    {
        int dx = place.Point.X - position.X, dy = place.Point.Y - position.Y;
        string direction = (dy < 0 ? "north" : dy > 0 ? "south" : "") + (dx < 0 ? "west" : dx > 0 ? "east" : "");
        return $"{place.Name} to the {direction}";
    }

    public LocalScene Scene
    {
        get
        {
            var places = VisiblePlaces().ToArray();
            string look = inside ? AtHome ? "Look at the bed, hearth, table or chest. Mira stands to your right." :
                AtShop ? "Inspect the desk, stock shelves or crates. The door to the street is south." :
                "Inspect the shelves and the cracked floor. The exit leads back to the orchard bank." :
                "From here you can see " + string.Join(", ", places.Where(p => p.Point != position)
                    .OrderBy(p => Math.Abs(p.Point.X - position.X) + Math.Abs(p.Point.Y - position.Y))
                    .Take(3).Select(Bearings)) + ".";
            return new(Speaker, Greeting, look, BellGoal, bell, spareBell && bell == BellStage.Found, [.. notes], places);
        }
    }

    private string Greeting => Speaker switch
    {
        "Mira" when bell == BellStage.Carrying => "I know that sound. Did you find it?",
        "Mira" when bell is BellStage.Returned or BellStage.Replaced => "Listen. They can hear us all the way down in the fields again.",
        "Mira" when bell == BellStage.Told => "I tried the spoon and kettle. Everyone came running!",
        "Mira" when bell == BellStage.Donated => "What happened at the orchard? Is everyone all right?",
        "Mira" => "Come warm your hands. Have you seen my bell?",
        "Tavi" => "Mind the scales. Even a thumb on the brass changes the price.",
        "Sen" => "I used to take a coin a crossing. These days everyone takes the bridge.",
        "Ivo" when bell is BellStage.Donated or BellStage.Told or BellStage.Replaced => "We tested the warning. Even the pickers on the high ground heard it.",
        "Ivo" => "Watch the roots. The water nearly took these trees last spring.",
        _ => ""
    };
    private string BellGoal => bell switch
    {
        BellStage.Unknown => "Enter the red-roofed house and talk to Mira, or explore on your own.",
        BellStage.Missing => "Search the kitchen garden for Mira’s missing bell.",
        BellStage.Ribbon => "Ask Sen at the old landing about the torn red tie.",
        BellStage.Crossing => "Cross the bridge and ask Ivo in the pear orchard.",
        BellStage.Found when spareBell => "Give Ivo the new bell and collect Mira’s at the orchard.",
        BellStage.Found => "Decide the bell’s fate with Ivo. Tavi may have a spare at the shop.",
        BellStage.Carrying => "Return to Mira inside the house with her bell.",
        BellStage.Donated => "The orchard has a warning bell. Tell Mira what you decided.",
        BellStage.Told => "Mira agreed to leave the bell at the orchard. The pickers can sound the alarm.",
        BellStage.Replaced => "Both bells are ringing. Mira and the orchard are safe.",
        _ => "Mira has her bell back. The orchard still relies on a lookout."
    };

    private IEnumerable<DistrictAction> LocalActions()
    {
        if (Speaker == "") yield break;
        yield return AskLocal;
        yield return AskBell;
        if (AtTrees && bell == BellStage.Found)
        {
            yield return TakeBell;
            if (!spareBell) yield return KeepBell;
        }
        if (AtShop && bell == BellStage.Found && !spareBell) yield return OrderBell;
        if (AtHome && inside && bell == BellStage.Carrying) yield return ReturnBell;
    }

    private void Note(string line)
    {
        notes.Add($"{DistrictRules.Date(minute)} · {line}");
        Record("Local discovery", line);
    }

    private bool ExamineLocal()
    {
        if (position == Plan.Garden)
        {
            if (bell is BellStage.Unknown or BellStage.Missing)
            {
                bell = BellStage.Ribbon;
                Note("A red bell tie caught on the garden fence. Footprints head for the old landing.");
            }
            notice = "A strip of red braid is snagged on the rail. Bootprints lead towards the old ferry stones.";
        }
        else if (position == Plan.Lookout)
        {
            if (!climbed)
            {
                climbed = true;
                Note("From the lookout you spotted an old stone building and marked it on your map.");
            }
            notice = $"You climb above the treetops. Through a gap you see a stone roof at {Plan.Chamber.X},{Plan.Chamber.Y}. The ladder creaks on the way down.";
        }
        else if (AtHome && inside)
        {
            notice = "Inside the cedar chest you find a note in Mira’s hand. “One ring for supper. Three for rising water.”";
            if (bell == BellStage.Unknown) { bell = BellStage.Missing; Note("Mira’s kitchen bell is gone. Check the garden."); }
        }
        else if (AtTrees) notice = "Notches in the bark count six floods. The highest is level with your chin.";
        else return false;
        return true;
    }

    private void LocalExchange(DistrictAction a)
    {
        string line;
        switch (a)
        {
            case AskLocal:
                line = Speaker switch
                {
                    "Mira" => "The garden feeds three households. I ring them in for supper. The old flood code is in the chest if you’ve forgotten it.",
                    "Sen" => "The river moved, but the stones stayed put. Examine the lowest one. I reckon you’ll recognise the mark from Tavi’s sign.",
                    "Tavi" => RecordsLost ? "The book is gone. Whatever happened to that order, you’ll have to ask around." :
                        "A finder came looking for work. Ask about the order or read it yourself, if you know the script.",
                    _ => "If you climb the lookout to the south you can see above these trees. There’s stonework out there older than the river."
                };
                break;
            case AskBell:
                line = BellReply();
                break;
            case OrderBell:
                spareBell = true;
                line = "Two coins, as agreed. Try this one. Hear how long the note holds? Take it to Ivo.";
                Note("Bought a second bell from Tavi for 2 coins.");
                break;
            case KeepBell:
                bell = BellStage.Donated;
                actor = actor with { Standing = Math.Min(100, actor.Standing + 6) };
                line = "Thank you. Three rings if the water rises. Tell Mira I’ll send the pickers to bring her firewood.";
                Note("Left the bell with Ivo for flood warnings. Gained up to 6 standing.");
                break;
            case TakeBell:
                bell = BellStage.Carrying;
                line = spareBell ? "A new one for us? I’ll hang it now. Here’s Mira’s. Mind the sharp edge." :
                    "It’s hers. Take it. We’ll post someone on the platform until we can afford another.";
                Note(spareBell ? "Exchanged Tavi’s bell for Mira’s." : "Collected Mira’s bell. Ivo will rely on the lookout.");
                break;
            case ReturnBell:
                bell = spareBell ? BellStage.Replaced : BellStage.Returned;
                spareBell = false;
                actor = actor with { Trust = Math.Min(100, actor.Trust + 4) };
                line = bell == BellStage.Replaced ? "Two bells, one on each bank. Now that’s a sound I want to hear. Take these three coins." :
                    "There it is. I’ll send soup to whoever takes first watch. Three coins, as promised.";
                Note("Returned the brass bell. Earned 3 coins and up to 4 trust.");
                break;
            default: throw new InvalidOperationException();
        }
        notice = $"{Speaker}   “{line}”";
        caption = a is OrderBell or TakeBell or ReturnBell ? "A brass bell rings." : $"{Speaker} speaks.";
    }

    private string BellReply()
    {
        if (bell == BellStage.Donated && AtHome)
        {
            bell = BellStage.Told;
            Note("Mira agreed to let the orchard keep her bell.");
            return "I’ll call them with a spoon on the kettle. Better that bell saves lives.";
        }
        if (bell is BellStage.Donated or BellStage.Told) return "Three rings for high water. You can hear it clear across the river now.";
        if (bell == BellStage.Replaced) return "Two bells. One for the kitchen, one for the flood watch.";
        if (bell == BellStage.Returned) return "The bell’s back in the kitchen. The orchard is taking turns on watch.";
        if (bell == BellStage.Carrying) return AtHome ? "That chipped rim! I’d know it anywhere. Can I have it back?" : "Take it to Mira. She’s in the house.";
        if (AtHome)
        {
            if (bell == BellStage.Unknown)
            {
                bell = BellStage.Missing;
                Note("Mira offered 3 coins to find her brass bell. Last seen in the kitchen garden.");
            }
            return "Brass, with a red tie. I left it on the garden fence. Three coins if you bring it back.";
        }
        if (bell == BellStage.Found && AtShop) return spareBell ? "Ivo’s waiting for that new bell." : "I have a bell the ferry never collected. Two coins and it’s yours.";
        if (bell is BellStage.Unknown or BellStage.Missing)
            return AtTrees ? "Lots of bells in this valley. Can you show me what was tied to it?" : "Look along the kitchen garden fence. Mira hangs it there while she weeds.";
        if (AtPier)
        {
            if (bell == BellStage.Ribbon)
            {
                bell = BellStage.Crossing;
                Note("Sen saw Ivo carrying the bell to the pear orchard.");
            }
            return "That red tie! I saw Ivo cross with the bell. Try the pear trees on the far bank.";
        }
        if (AtTrees)
        {
            if (bell != BellStage.Found)
            {
                bell = BellStage.Found;
                Note("Ivo found the bell. The pickers need a flood warning. Tavi might sell a spare.");
            }
            return "That braid matches. I thought the bell was lost. We need it to warn the pickers when the river rises. Could we keep it?";
        }
        return "Sen watches everyone who crosses. Show him that braid at the landing.";
    }
}
