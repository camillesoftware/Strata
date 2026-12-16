using static Strata.Simulation.DistrictAction;

namespace Strata.Simulation;

public sealed partial class DistrictRun
{
    public bool Commit(LifeQuote quote)
    {
        if (!quote.Allowed || quote != Quote(quote.Intent)) return false;
        revision++;
        actions.Add(quote.Intent);
        var a = quote.Intent.Action;
        notice = quote.Effect;
        Clock(quote.Minutes);
        if (ending != LifeEnding.Playing) return true;
        if (quote.Intent.StopAfter.HasValue)
        {
            notice = $"Interrupted after {quote.Minutes} minutes.";
            Record("Interrupted", notice);
            return true;
        }
        string now = DistrictRules.Date(minute);
        debt += Math.Max(0, quote.Coins - coins);
        coins = Math.Max(0, coins - quote.Coins);
        switch (a)
        {
            case >= North and <= West:
                var old = position;
                position = position.Step(a);
                seen.Add(position);
                if ((old.X < 7) != (position.X < 7)) crossings++;
                steps++;
                caption = "Footsteps · " + (AtShop ? "hammer on timber" : position == Plan.Landing ? "quiet mooring, no current" :
                    position.X == 6 ? "running water under planks" : settings.Season == LifeSeason.Winter ? "snow crunches" : "wind through leaves");
                notice = Place;
                break;
            case Enter:
                inside = true;
                notice = Place;
                caption = AtSite ? "Quiet stone room." : AtShop ? "A door chime rings." : "A kettle rattles over the fire.";
                break;
            case Leave: inside = false; notice = Place; caption = "Wind outside."; break;
            case Examine:
                if (ExamineLocal()) break;
                if (position == Plan.Landing)
                    Observe("foundation", $"Foundation marked with the shop's knot. The old ferry bed is dry. The bridge reaches a sanctuary at {Plan.Chamber.X},{Plan.Chamber.Y}.", now);
                else if (AtSite && inside)
                {
                    Observe("chamber", "A sanctuary store, later roof collapse. A carved knot matches the shop sign.", now);
                    if (holder != "vault") Observe("vacant", "Dust outlines an empty shelf. Who moved the object is unclear.", now);
                }
                else if (AtSite && !CanEnter) Observe("door", Description, now);
                else if (AtShop && holder == "shop") Observe("stock", $"In stock · {item}, stamped by {maker}.", now);
                else if (AtShop && RecordsLost) Observe("missing register", Description, now);
                else notice = Description;
                break;
            case AskLocal or AskBell or KeepBell or TakeBell or ReturnBell or OrderBell:
                LocalExchange(a);
                break;
            case Ask:
                if (settings.Difficult && trade != LifeTrade.Scribe && !actor.Kin)
                    notice = "You cannot follow the merchant dialect. A scribe could.";
                else if (actor.Trust < 0) notice = "The trader wants help with work before sharing an account.";
                else if (receipts.Any(r => r.Event == "Finder sale"))
                    Observe("buyer", $"I paid the finder for {item} brought from the sanctuary.", DistrictRules.Date(FinderTime + 90));
                else Observe("witness", "I offered a finder six coins. Our orders once went by the old landing near the bridge.", "Trader's own agreement · dawn 1");
                break;
            case Read:
                if (settings.Difficult && trade != LifeTrade.Scribe) notice = "Local script. Learn it by changing to scribe work.";
                else
                {
                    Observe("ledger", $"Order by {maker} · storage at the sanctuary beyond the old landing. Look for a knot.", "Day 1 order");
                    var sale = receipts.LastOrDefault(r => r.Event == "Shop receipt");
                    if (sale != null) Observe("receipt", $"Receipt for {item} · {sale.Cause}", DistrictRules.Date(sale.Minute));
                    else if (minute >= FinderTime + 90) Observe("gap", "The signed order has no matching delivery.", now);
                }
                break;
            case Recover:
                if (holder != "vault") { Observe("vacant", "The shelf is empty.", now); break; }
                holder = title = "resident";
                recovered = true;
                Record("Recovery", "Resident reached chamber");
                Observe("discovery", $"You recovered {item}. Its stamp names {maker}.", now);
                break;
            case Work:
                actor = actor.Practice(trade);
                caption = "Tools tapping on wood.";
                notice = $"Practised {trade}. Trust {actor.Trust}, skill {actor.Skill}.";
                break;
            case ChangeWork:
                trade = trade == LifeTrade.Porter ? LifeTrade.Scribe : LifeTrade.Porter;
                actor = actor with { Skill = Math.Max(0, actor.Skill - 5) };
                notice = $"Changed to {trade}. New duties cost five proficiency points.";
                break;
            case Contract:
                contracted = true; actor = actor with { Duty = actor.Duty + 2 };
                notice = "Accepted the cooperative's grain shipment.";
                break;
            case DelegateShipment:
                delegated = true; actor = actor with { Duty = actor.Duty - 2 };
                notice = "Paid a carrier to take your grain delivery.";
                break;
            case Wear: condition = Math.Max(1, condition - 10); break;
            case Repair: condition = Math.Min(100, condition + 30); break;
            case Sell:
                holder = title = "shop"; merchantFunds -= 6;
                Record("Player sale", "Shop paid resident 6");
                Record("Shop receipt", "Resident delivered");
                break;
            case Give: holder = title = "trader"; break;
            case Take: holder = "resident"; contested = true; break;
            case Destroy or Salvage:
                condition = 0; holder = a == Destroy ? "destroyed" : "scrap";
                Observe("fragments", $"Only fragments of {item} remain.", now);
                break;
            case Pay or Negotiate or Refuse or Flee or Contest:
                Resolve(a);
                break;
            case WaitDay or WaitHour: caption = "Weather · wind at the eaves."; break;
            case Rest:
                actor = actor with { Fatigue = settings.Difficult ? actor.Fatigue / 2 : 0 };
                if (!settings.Difficult) injured = false;
                break;
            case Explain:
                bool received = clues.ContainsKey("receipt") || clues.ContainsKey("buyer") || clues.ContainsKey("delivery");
                explained = clues.ContainsKey("foundation") && clues.ContainsKey("ledger") &&
                    (received || recovered && clues.ContainsKey("gap"));
                if (explained)
                {
                    lead = LeadState.Resolved;
                    notice = recovered ? "Your recovery preceded the missing delivery. The order and foundation establish the route."
                        : "The order and foundation link the sanctuary to the shop. The finder carried the goods.";
                }
                else notice = "The journal lacks independent evidence of route, order or delivery.";
                break;
            case Finish:
                ending = recovered && explained ? LifeEnding.Explained : LifeEnding.Missed;
                notice = ending == LifeEnding.Explained ? "Recovery and explanation recorded." : "Run closed. Recovery or explanation is incomplete.";
                break;
        }
        if (a is Wear or Repair or Give or Take or Destroy or Salvage or Pay or Negotiate or Refuse or Flee or Contest or Contract or DelegateShipment)
            Record(a.ToString(), $"{quote.Minutes} min · {quote.Coins} coin · owner {title}");
        return true;
    }

    private void Resolve(DistrictAction action)
    {
        contested = false;
        if (action == Pay || action == Negotiate && actor.CanContract)
        {
            title = "resident"; notice = "Claim settled."; return;
        }
        if (action == Contest)
        {
            int result = actor.Score(actor.Kin ? 1 : 0, false) - finder.Score(1, true);
            finder = finder with { Fatigue = Math.Min(20, finder.Fatigue + 5) };
            actor = actor with { Fatigue = Math.Min(20, actor.Fatigue + 5) };
            if (result >= 0)
            {
                if (result > 0) title = "resident";
                notice = result == 0 ? "Both lost time. Possession remains with you." : "Claim upheld.";
                return;
            }
            if (injured) ending = LifeEnding.Dead;
            injured = true;
        }
        holder = title = "shop";
        actor = actor with { Trust = Math.Max(-100, actor.Trust - 20), Standing = Math.Max(-100, actor.Standing - 15) };
        excluded |= action == Refuse;
        if (action == Flee) { position = Plan.Home; inside = false; }
        notice = ending == LifeEnding.Dead ? "You died of your injuries." : "The shop retained its property. Trust fell.";
    }
}
