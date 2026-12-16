using Strata.Contracts;
using static Strata.Simulation.DistrictAction;

namespace Strata.Simulation;

// The district renderer receives View only. Facts about other places never enter that projection.
public sealed partial class DistrictRun
{
    private readonly LifeInput input;
    private readonly LifeSettings settings;
    private readonly List<LifeIntent> actions = [];
    private readonly Dictionary<string, LifeClue> clues = [];
    private readonly List<LifeReceipt> receipts = [];
    private readonly string item, maker;
    private Street position;
    private LifeActor actor, finder;
    private LifeTrade trade;
    private LeadState lead;
    private LifeEnding ending;
    private int minute, coins, revision, steps, crossings, merchantFunds = 20, condition = 100, debt;
    private bool inside, contracted, delegated, contested, injured, excluded, ready = true, recovered, explained;
    private string holder = "vault", title = "sanctuary", notice = "Dawn. Your day is yours.", caption = "Rain on the eaves.";
    private int FinderTime => settings.Difficult ? 2700 : 2880;
    private bool AtSite => position == Plan.Chamber;
    private bool AtShop => position == Plan.Shop;
    private bool CanEnter => !input.Collapsed && input.EntryGranted != false;
    private bool RecordsLost => input.Collapsed || input.RegisterDestroyed;
    public int StartDay => input.StartDay;
    private bool Held => holder == "resident";
    private bool SeeItem => Held || (AtSite && inside && holder == "vault") || (AtShop && holder == "shop");
    private bool KnowsSite => climbed || seen.Contains(Plan.Chamber) || AtSite || clues.ContainsKey("foundation") || clues.ContainsKey("chamber");
    private string Place => inside ? AtSite ? "Inner room" : AtShop ? "Shop counter" : "Home · kitchen" : Landmark(position);
    private string Description => DescribeHere();
    public DistrictPlan Plan { get; }
    public ResidentFrame View => new(position, inside, Place, Description, caption,
        (Held ? (PackExtra.Length > 0 ? PackExtra + " · " : "") + $"{item} · {condition}% · owner {title} · 2 kg" :
            PackExtra.Length > 0 ? PackExtra : "Empty pack") +
        $" · debt {debt} · {(contracted ? delegated ? "shipment delegated" : "shipment owed" : "no contract")}" +
        (injured ? " · injured" : "") + (excluded ? " · excluded" : ""),
        SeeItem && !Held ? $"{item} · {condition}%" : "", minute, coins, actor, trade, lead, [.. clues.Values],
        ending, KnowsSite, AtSite && (inside || input.Collapsed), Held, notice, [.. Available()], ready, steps, crossings);

    public DistrictRun(LifeInput present, LifeSettings rules)
    {
        if (rules.Layout is < 0 or > 2 || !Enum.IsDefined(rules.Age) || !Enum.IsDefined(rules.Role) ||
            !Enum.IsDefined(rules.Season) || !Enum.IsDefined(rules.Trade)) throw new InvalidDataException("Invalid role or district.");
        input = present;
        settings = rules;
        Plan = new(rules.Layout);
        position = Plan.Home;
        seen.Add(position);
        trade = rules.Trade;
        bool fixture = !input.Magic || string.IsNullOrWhiteSpace(input.Relic);
        item = fixture ? "Signed trade seal" : input.Relic;
        maker = fixture ? "Bank Office" : string.IsNullOrWhiteSpace(input.Maker) ? "Unknown maker" : input.Maker;
        if (input.RelicUnavailable) holder = title = "unavailable";
        bool elder = rules.Age == LifeAge.Elder, kin = rules.Role == HouseholdRole.Kin;
        actor = new(elder ? 40 : 50, elder ? 45 : 60, elder ? 40 : 60, elder ? 75 : 55,
            kin ? 65 : 50, input.Magic ? 15 : 0, elder ? 55 : 40, kin ? 12 : -8, 5, kin, kin ? 2 : 0, 0);
        finder = new(50, 55, 50, 55, 60, 0, 45, 15, 10, true, 1, 0);
        coins = rules.Difficult ? 2 : 8;
        Record("Opening", $"{(fixture ? "Authored seal" : "History item")} · maker {maker} · {present.LandId} · {present.Branch} · day {input.StartDay}");
    }

    public LifeReplay Replay() => new(input, settings, [.. actions]);
    public static DistrictRun Resume(LifeReplay replay)
    {
        var run = new DistrictRun(replay.Input, replay.Settings);
        foreach (var intent in replay.Actions)
            if (!run.Commit(run.Quote(intent))) throw new InvalidDataException("The saved action no longer applies.");
        return run;
    }
    public LifeReceipt[] Audit(bool creator) => creator ? [.. receipts] : throw new InvalidOperationException("Creator access required.");
    public void SetReady(bool available) { if (ready != available) revision++; ready = available; }

    private void Record(string what, string why) => receipts.Add(new(minute, what, why, item, holder, condition));
    private void Observe(string source, string text, string date)
    {
        notice = text;
        if (!clues.TryAdd(source, new(source, text, minute, date))) return;
        if (lead == LeadState.Resolved) return;
        lead = source switch
        {
            "fragments" => LeadState.Lost, "vacant" => LeadState.Contradicted,
            "witness" when clues.Count == 1 => LeadState.Heard, _ => LeadState.Investigated
        };
    }

    private void Clock(int elapsed)
    {
        int end = checked(minute + elapsed);
        foreach (int tick in new[] { FinderTime, FinderTime + 75, FinderTime + 90, 4320, 5760 })
        {
            if (tick <= minute || tick > end) continue;
            minute = tick;
            if (tick == FinderTime)
            {
                if (input.Collapsed) Record("Blocked journey", "Collapsed wall prevented entry");
                else if (holder == "vault")
                {
                    holder = title = "finder";
                    finder = finder.Practice(LifeTrade.Porter);
                    Record("Recovery", "Finder reached chamber");
                    if (AtSite && inside) Observe("sighting", $"A finder collects {item}.", DistrictRules.Date(tick));
                }
                else Record("Empty chamber", "Finder returns without the object");
            }
            else if (tick == FinderTime + 75 && holder == "finder") Record("Journey", "Finder crossed the old bridge");
            else if (tick == FinderTime + 90 && holder == "finder")
            {
                merchantFunds -= 6;
                holder = title = "shop";
                Record("Finder sale", "Agreed buyer paid 6");
                Record("Shop receipt", "Finder delivered");
                if (AtShop) Observe("delivery", $"You saw the finder deliver {item}.", DistrictRules.Date(tick));
            }
            else if (tick == 4320) Record("Distant rain", $"North watershed · {4 + input.Seed % 25} mm");
            else if (tick == 5760 && settings.Deadline)
            {
                ending = recovered && explained ? LifeEnding.Explained : LifeEnding.Missed;
                notice = "The inquiry closed at dawn.";
                return;
            }
        }
        minute = end;
    }

    private IEnumerable<DistrictAction> Available()
    {
        if (!ready || ending != LifeEnding.Playing) yield break;
        if (contested)
        {
            yield return Pay; yield return Negotiate; yield return Refuse; yield return Flee; yield return Contest;
            yield break;
        }
        if (!inside) { yield return North; yield return East; yield return South; yield return West; }
        yield return Examine;
        if (position == Plan.Home || AtShop) yield return inside ? Leave : Enter;
        foreach (var topic in LocalActions()) yield return topic;
        if (AtShop)
        {
            yield return Ask; yield return Read; yield return Contract; yield return DelegateShipment;
            if (holder == "shop") yield return Take;
            if (Held) { yield return Sell; yield return Give; yield return Repair; }
        }
        if (AtSite)
        {
            yield return inside ? Leave : Enter;
            if (inside && holder == "vault") yield return Recover;
        }
        if (Held) { yield return Wear; yield return Destroy; yield return Salvage; }
        if (!inside) { yield return Work; yield return ChangeWork; yield return Travel; }
        yield return Rest; yield return WaitHour; yield return WaitDay;
        if (clues.Count >= 2) yield return Explain;
        yield return Finish;
    }

    public LifeQuote Quote(LifeIntent intent)
    {
        var a = intent.Action;
        LifeQuote Deny(string why) => new(intent, revision, 0, 0, why, false);
        if (!ready) return Deny("Waiting for local state. No time charged.");
        if (!Available().Contains(a)) return Deny("Unavailable here or beyond your authority.");
        if (a == Enter && AtSite && !CanEnter) return Deny(Description);
        if (a == Read && RecordsLost) return Deny("The register is missing. No surviving entry to read.");
        if (a == Read && input.EntryGranted == false) return Deny("The register requires a permit.");
        if (a is >= North and <= West && !Plan.Open(position.Step(a))) return Deny("No open path there.");
        if (a == Contract && (contracted || excluded || !actor.CanContract)) return Deny("The cooperative declined. Build trust through work.");
        if (a == DelegateShipment && (!contracted || delegated || excluded)) return Deny("You have no shipment to redirect.");
        if (a == Sell && (excluded || merchantFunds < 6 || title != "resident")) return Deny("No funded offer.");
        if (a == Repair && condition == 100) return Deny("Already in good condition.");
        if (a == Travel && intent.Kilograms is < 0 or > 10000) return Deny("Check the load.");
        int minutes = a switch
        {
            >= North and <= West => DistrictRules.TravelMinutes(200, Held ? 2 : 0, actor.Strength, settings.Difficult),
            Travel => DistrictRules.TravelMinutes(5000, intent.Kilograms + (Held ? 2 : 0), actor.Strength, settings.Difficult),
            OrderBell => 30, WaitHour => 60, WaitDay => 1440, Work => 120, Rest => 240, Repair => 45,
            Pay or Negotiate or Refuse or Flee or Contest => 30, Finish or Explain => 0, _ => 5
        };
        if (minutes < 0) return Deny("Over capacity. Arrange help, transport or a second trip.");
        if (intent.StopAfter is int stop && (a is not (Travel or WaitDay or WaitHour) || stop < 1 || stop > minutes))
            return Deny("Interruption must fall within a wait or trip.");
        int cost = a switch { OrderBell => 2, ReturnBell => -3, Pay => 4, Repair => settings.Difficult ? 3 : 1, DelegateShipment => 1, Sell => -6, _ => 0 };
        if (cost > coins && a != Pay) return Deny("Insufficient coin.");
        string effect = a switch
        {
            AskLocal => $"Ask {Speaker} about this place", AskBell => $"Ask {Speaker} about the bell",
            KeepBell => "Leave Mira’s bell at the orchard for flood warnings. Gain 6 standing.",
            TakeBell => "Carry Mira’s bell home", OrderBell => "Buy a second bell for the orchard",
            ReturnBell => "Return the bell to Mira for 3 coins",
            Travel => $"5 km circuit · {intent.Kilograms + (Held ? 2 : 0)} kg", Sell => "Transfer original to the shop",
            Destroy or Salvage => "Irreversible loss of the original", Take => "Take shop property. A claim will follow.",
            Pay => "Settle the claim. Any shortfall becomes debt.", Contest => "Risk injury or detention.",
            Refuse => "Risk exclusion", Flee => "Lose standing", Finish => "Close this run",
            Explain => "Submit journal evidence about the supply route", _ => a.ToString()
        };
        return new(intent, revision, intent.StopAfter ?? minutes, cost, effect, true);
    }
}
