using Godot;
using System;
using System.Linq;
using Strata.Simulation;
using static Strata.Simulation.DistrictAction;

public partial class SurveyView
{
    private Label placeTitle = null!, localText = null!, localReply = null!, bellGoal = null!;
    private Button nearbyToggle = null!;
    private VBoxContainer advancedLife = null!;
    private HFlowContainer nearby = null!, movement = null!;
    private bool conversing;
    private readonly (Button button, Action? click)[] choices = new (Button, Action?)[12], destinations = new (Button, Action?)[9];

    private void BuildInteraction(Control pane)
    {
        streets.Talk = BeginTalk;
        streets.LookAt = LookAtPoint;
        streets.InteriorHit = InspectObject;
        placeTitle = Text(pane, "", true);
        localText = Text(pane);
        localReply = Text(pane);
        localReply.AddThemeColorOverride("font_color", new Color("FFE1A0"));
        localReply.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        var actions = Add(pane, new HFlowContainer());
        void Pool(Control parent, (Button button, Action? click)[] pool)
        {
            for (int j = 0; j < pool.Length; j++)
            {
                int i = j;
                pool[i].button = ActionButton(parent, "", () => pool[i].click?.Invoke());
                pool[i].button.Visible = false;
            }
        }
        Pool(actions, choices);
        bellGoal = Text(pane, "", true);
        nearbyToggle = ActionButton(pane, "Explore", () => nearby.Visible = !nearby.Visible);
        nearby = Add(pane, new HFlowContainer { Visible = false });
        Pool(nearby, destinations);
        ActionButton(pane, "More actions and costs", () => advancedLife.Visible = !advancedLife.Visible);
        advancedLife = Add(pane, new VBoxContainer { Visible = false });
    }

    private static void SetChoice((Button button, Action? click)[] pool, int index, string label, Action click)
    {
        var b = pool[index].button;
        b.Text = b.AccessibilityName = label;
        b.Visible = true;
        pool[index].click = click;
    }

    private void BeginTalk()
    {
        if (district == null || !district.View.Actions.Contains(AskLocal)) return;
        streets.StopWalking();
        conversing = true;
        var scene = district.Scene;
        RefreshInteraction(district.View, scene);
        localReply.Text = $"{scene.Speaker}   “{scene.Greeting}”";
    }

    private void LookAtPoint(Street point)
    {
        if (district == null) return;
        streets.StopWalking();
        var scene = district.Scene;
        if (district.View.Position == point)
        {
            localReply.Text = scene.Look;
            return;
        }
        var place = scene.Places.FirstOrDefault(p => p.Point == point);
        if (place != null) localReply.Text = $"{place.Name}   /   {place.Sight}" + (place.Visited ? " You’ve been here." : "");
        else if (!district.Plan.Open(point)) localReply.Text = point.X == 6 ? "Swift water. The plank bridge is the only crossing." : "Beyond the district boundary.";
        else localReply.Text = point.X switch
        {
            5 or 7 => "Water laps at a narrow strip of gravel between the reeds.",
            < 5 => "The fields on this side of the river are divided by paths and low fences.",
            _ => "A footpath runs through open ground on the orchard bank."
        };
    }

    private void InspectObject(string name)
    {
        if (district == null || !district.View.Inside) return;
        if (name == "Exit") { QuickAct(Leave); return; }
        localReply.Text = name switch
        {
            "Bed" => "A thick quilt smells faintly of lavender. Rest here for four hours to ease fatigue.",
            "Hearth" => "Soot outlines a bell above the fire. A piece of frayed red cord is still tied to the nail.",
            "Table" => "Mira has set out bowls for three households. A wooden spoon lies across the smallest one.",
            "Cedar chest" => "The lid bears a carving of three waves. Search the chest to read the folded paper inside.",
            "Writing desk" => "Dried ink stains the wood. Order records are kept here when available. Try reading the register.",
            "Shelves" => "The jars are arranged by colour. Small tally marks count the measures sold.",
            "Crates" => "Pear leaves cling to the slats. The orchard stamp is still wet.",
            "Counter" => "Tavi has laid out brass weights on the counter. Ask about the order or the bell.",
            "Stone shelves" => district.View.LocalStock.Length == 0 ? "An empty patch interrupts the dust." : $"On the shelf · {district.View.LocalStock}",
            "Cracked floor" => "The crack runs beneath an arch packed with stone. The doorway behind you remains open.",
            "Door" => "The way back outside. Choose Leave when you’re ready.",
            _ => district.Scene.Look
        };
    }

    private void QuickAct(DistrictAction action)
    {
        if (district == null) return;
        streets.StopWalking();
        var quote = district.Quote(new(action));
        if (!district.Commit(quote)) { localReply.Text = quote.Effect; return; }
        if (action is Enter or Leave) { conversing = false; nearby.Visible = false; }
        streets.CountInteraction();
        PlayLocalCue();
        ShowLife();
        if (!choices.Any(c => c.button.HasFocus() && c.button.Visible)) streets.GrabFocus();
    }

    private void RefreshInteraction(ResidentFrame v, LocalScene scene)
    {
        if (district == null) return;
        var plan = district.Plan;
        var at = v.Position;
        if (!v.Actions.Contains(AskLocal)) conversing = false;
        placeTitle.Text = conversing ? $"Speaking with {scene.Speaker}" : v.Place;
        localText.Text = v.Description + (v.LocalStock.Length > 0 ? $"  On view · {v.LocalStock}" : "");
        localReply.Text = v.Notice == v.Place ? "" : v.Notice;
        movement.Visible = !v.Inside;
        bool ended = v.Ending != LifeEnding.Playing;
        bool claim = v.Actions.Contains(Pay);
        bellGoal.Text = ended ? $"Life closed · {v.Ending}" : claim ? "Resolve the claim below to continue." :
            (scene.Bell == BellStage.Unknown ? "At dawn" : "The missing bell") + "   /   " + scene.Goal;
        if (claim) advancedLife.Visible = true;
        int index = 0;
        void AddLocal(string label, Action click) => SetChoice(choices, index++, label, click);
        void Offer(DistrictAction action, string title)
        {
            if (!v.Actions.Contains(action)) return;
            var q = district.Quote(new(action));
            var price = q.Coins == 0 ? "" : $" · {-q.Coins:+0;-0} coins";
            AddLocal(q.Allowed ? $"{title} · {q.Minutes} min{price}" : title, () => QuickAct(action));
        }
        if (!ended && !claim)
        {
            AddLocal("Look around", () => LookAtPoint(at));
            if (conversing)
            {
                Offer(AskBell, "Ask about the bell");
                Offer(AskLocal, "Ask about this place");
                Offer(Ask, "Ask about the order");
                Offer(OrderBell, "Buy a spare bell");
                Offer(TakeBell, scene.SpareBell ? "Exchange bells" : "Take the bell home");
                Offer(KeepBell, "Leave it with Ivo (+6 standing)");
                Offer(ReturnBell, "Give Mira her bell");
                AddLocal("End conversation", () => { conversing = false; ShowLife(); });
                Offer(Leave, "Leave");
            }
            else
            {
                Offer(Enter, at == plan.Home ? "Enter house" : at == plan.Shop ? "Enter shop" : "Enter sanctuary");
                if (scene.Speaker.Length != 0) AddLocal($"Talk to {scene.Speaker}", BeginTalk);
                Offer(Examine, at == plan.Garden ? "Search the garden" : at == plan.Lookout ? "Climb lookout" :
                    at == plan.Landing ? "Inspect the carving" : at == plan.Home && v.Inside ? "Search chest" : "Examine");
                Offer(Read, "Read register");
                Offer(Recover, "Recover item");
                if (at == plan.Home && v.Inside) Offer(Rest, "Rest in bed");
                Offer(Leave, "Leave");
            }
        }
        for (int n = index; n < choices.Length; n++) choices[n].button.Visible = false;
        nearbyToggle.Visible = !ended && !claim;
        if (ended || claim) nearby.Visible = false;
        nearbyToggle.Text = nearbyToggle.AccessibilityName = v.Inside ? "Inspect the room" :
            $"Walk to a landmark   ·   {scene.Places.Count(p => p.Visited)} of {scene.Places.Length} visited";
        int slot = 0;
        if (v.Inside)
        {
            string[] props = at == plan.Home ? ["Hearth", "Bed", "Table", "Cedar chest"] :
                at == plan.Shop ? ["Writing desk", "Shelves", "Counter", "Crates"] : ["Stone shelves", "Cracked floor"];
            foreach (var name in props) SetChoice(destinations, slot++, name, () => InspectObject(name));
        }
        else foreach (var place in scene.Places.Where(p => p.Point != at))
            SetChoice(destinations, slot++, place.Name, () =>
            {
                nearby.Visible = false;
                streets.GrabFocus();
                streets.WalkTo(place.Point);
            });
        for (int n = slot; n < destinations.Length; n++) destinations[n].button.Visible = false;
    }
}
