using System;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Strata.Contracts;
using Strata.Simulation;
using Strata.Storage;
using static SurveyChecks;

public partial class SurveyView
{
    private OptionButton cardChoice = null!, kitLayer = null!, kitGame = null!, cardMagic = null!;
    private LineEdit cardTitle = null!, cardSeed = null!, cardRain = null!, cardYears = null!, kitLocation = null!, kitDestination = null!;
    private Label cardSummary = null!, kitMessage = null!;
    private Button kitAdopt = null!;
    private ScenarioCard? selectedCard;
    private (WorldKit Kit, OpenWorld World, SurveyPackage Parent)? inspectedKit;
    private int kitTicket;
    private GameKind currentGame;

    private void BuildReuse(VBoxContainer parent)
    {
        Text(parent, "Portable worlds   /   Local data only", true);
        Text(parent, "Use a blank World builder survey as a starting point to import another world. Each .world file carries a recipe for the verified land. Reopening regenerates it with the matching rules.");
        kitGame = Choose(parent, "Destination game", ["Resident", "Settlement · magic off"], _ => ResetKitReview());
        kitLayer = Choose(parent, "Export layer", Enum.GetNames<StartingLayer>(), _ => ResetKitReview());
        cardChoice = Choose(parent, "Scenario preset", ScenarioCard.Choices, _ => RestoreCard());
        cardTitle = Input(parent, "Copy name", "");
        cardSeed = Input(parent, "Weather seed", "");
        cardRain = Input(parent, "Rain · %", "");
        cardYears = Input(parent, "Natural years", "");
        cardMagic = Choose(parent, "Magic", ["Off", "On"], _ => CardDirty());
        foreach (var field in new[] { cardTitle, cardSeed, cardRain, cardYears })
            field.TextChanged += _ => CardDirty();
        var editCard = Add(parent, new HFlowContainer());
        ActionButton(editCard, "Compare copy", CopyCard);
        ActionButton(editCard, "Restore preset", RestoreCard);
        cardSummary = Text(parent);
        Text(parent, "Scenario defaults describe target sizes. A copy runs on your loaded land. Valley survey selects a 25 × 20 km window. Human and reference durations are planning horizons.");
        kitDestination = Input(parent, "New file folder", ProjectSettings.GlobalizePath("user://worlds"));
        ActionButton(parent, "Export new world", () => _ = WriteKit());
        kitLocation = Input(parent, "Open .world file", "");
        kitLocation.TextChanged += _ => ResetKitReview();
        ActionButton(parent, "Inspect world", () => _ = InspectKit());
        kitMessage = Text(parent);
        kitMessage.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        kitAdopt = ActionButton(parent, "Use verified world", ApplyKit);
        RestoreCard();
    }

    private void ResetKitReview()
    {
        kitTicket++; inspectedKit = null;
        if (kitAdopt != null) kitAdopt.Disabled = true;
        if (kitMessage != null) kitMessage.Text = "";
    }
    private void ClearReuse()
    {
        ResetKitReview();
        if (kitLocation == null) return;
        kitLocation.Text = ""; cardChoice.Select(0); kitLayer.Select(0); kitGame.Select(0);
        currentGame = GameKind.Resident; RestoreCard();
    }
    private void CardDirty()
    {
        selectedCard = null;
        cardSummary.Text = "Compare this copy before exporting it.";
        ResetKitReview();
    }
    private void RestoreCard() => FillCard(ScenarioCard.Default(cardChoice.Selected, ValleyLand?.Seed ?? 5062));
    private void FillCard(ScenarioCard c)
    {
        selectedCard = c;
        cardChoice.Select(Array.IndexOf(ScenarioCard.Choices, c.Base));
        cardTitle.Text = c.Name; cardSeed.Text = c.Weather.ToString(Inv);
        cardRain.Text = c.Rain.ToString(Inv); cardYears.Text = c.NaturalYears.ToString(Inv);
        cardMagic.Select(c.Magic ? 1 : 0);
        cardSummary.Text = c.Describe();
    }
    private void CopyCard()
    {
        try
        {
            var source = ScenarioCard.Default(cardChoice.Selected, ValleyLand?.Seed ?? 5062);
            var copy = source.Edit(cardTitle.Text, uint.Parse(cardSeed.Text, Inv), int.Parse(cardRain.Text, Inv),
                int.Parse(cardYears.Text, Inv), cardMagic.Selected == 1);
            FillCard(copy);
            cardSummary.Text = "Original · " + source.Describe() + "\nCopy · " + copy.Describe();
        }
        catch (Exception ex) { CardDirty(); cardSummary.Text = ex.Message + " Check name, seed, years and rain."; }
    }

    private async Task WriteKit()
    {
        if (document?.EditableDraft() is not { } parent || ValleyLand is not { } source || trial != null) return;
        int ticket = ++kitTicket;
        try
        {
            var layer = (StartingLayer)kitLayer.Selected;
            var setup = parent.Capture(source.Seed, source.Center);
            var plan = CurrentDraft?.Plan;
            if (layer == StartingLayer.Scenario && selectedCard == null) throw new InvalidOperationException("Compare the edited preset before exporting.");
            if (layer is StartingLayer.Natural or StartingLayer.Civilized && acceptedNature == null)
                throw new InvalidOperationException("Run natural history and choose Use for arrivals first.");
            var present = layer == StartingLayer.Playable ? dawn ?? Branches.Freeze(CurrentPresent) : null;
            var people = layer == StartingLayer.Civilized ? CurrentFounders : null;
            var trade = layer == StartingLayer.Civilized ? CurrentMarket : null;
            var landscape = acceptedNature;
            var card = selectedCard;
            string folder = kitDestination.Text.Trim();
            kitMessage.Text = "Verifying starting state…";
            kitAdopt.Disabled = true;
            string path = await Task.Run(() =>
            {
                var recipe = new LandRecipe(setup, source.Width, source.Rows, plan, Branches.Hash(source));
                var kit = WorldKit.Pack(layer, recipe, landscape, people, trade, present, card);
                _ = kit.Open(GameKind.Resident);
                Directory.CreateDirectory(folder);
                var path = Path.Combine(folder, $"{layer}-{Guid.NewGuid():N}.world");
                HistoryFile.Save(path, WorldKit.Kind, kit);
                return path;
            });
            if (kitTicket != ticket || ValleyLand != source) return;
            kitLocation.Text = path;
            kitMessage.Text = $"Created {layer} · {path}";
        }
        catch (Exception ex) { if (ticket == kitTicket) kitMessage.Text = ex.Message + " Existing files remain intact."; }
    }

    private async Task InspectKit()
    {
        ResetKitReview();
        int ticket = kitTicket;
        var game = (GameKind)kitGame.Selected;
        string path = kitLocation.Text.Trim();
        kitMessage.Text = "Replaying this package in isolation…";
        try
        {
            var verified = await Task.Run(() =>
            {
                var kit = HistoryFile.Read<WorldKit>(path, WorldKit.Kind);
                var world = kit.Open(game);
                var land = kit.Land;
                var parent = SurveyPackage.Create(land.Setup, SurveyMode.WorldBuilder,
                    (seed, center, rules) => Territory.PreviewSized(seed, center, rules, land.Width, land.Rows));
                return (kit, world, parent);
            });
            if (kitTicket != ticket) return;
            inspectedKit = verified;
            var k = verified.kit;
            kitAdopt.Disabled = false;
            kitMessage.Text = $"{k.Layer} · {k.Content} · {k.Dependencies}\n{k.Land.Width} × {k.Land.Rows} km · {k.Land.Edits?.Edits.Length ?? 0} terrain edits · {game} · magic {(verified.world.Magic ? "on" : "off")}\n" +
                $"Physical digest {k.Land.Hash}\n{(k.Preset == null ? "" : k.Preset.Describe())}\nUsing this copy replaces active unsaved trials. Save them first.";
        }
        catch (Exception ex) { if (kitTicket == ticket) kitMessage.Text = "Cannot activate this file. " + ex.Message + " Keep your current world or choose another copy."; }
    }

    private void ApplyKit()
    {
        if (inspectedKit is not { } verified || Mode != SurveyMode.WorldBuilder || kitAdopt.Disabled) return;
        var (kit, world, parent) = verified;
        CancelPending(); pending = parent;
        if (world.Variant != null) pendingValley = new(parent, kit.Land.Edits!, world.Variant);
        CommitImport();
        currentGame = world.Game;
        if (world.Natural != null)
        {
            nature = world.Natural;
            AdoptNature(nature); DrawNature();
        }
        if (world.Founders != null) AcceptFounders(world.Founders);
        if (world.Market != null) AcceptMarket(world.Market);
        if (kit.Preset is { } preset)
        {
            FillCard(preset);
            if (preset.Base == "Valley survey") SetArea(1);
            if (world.Magic)
            {
                var craft = Teaching.Begin(CurrentCraft);
                AcceptCraft(craft with { Resources = Teaching.Configure(craft.Resources, new(SupplyMode.Variable, Creatures: 50, Decline: preset.DeclineYears > 0)) });
            }
        }
        if (kit.Play != null)
        {
            dawn = kit.Play;
            AcceptBranch(Branches.Life(Branches.Start(dawn, "Imported dawn")));
        }
        lifeHome.Visible = !worldOnly && currentGame == GameKind.Resident;
        historyContent.Visible = true; ShowHistoryPage(5);
        kitGame.Select((int)world.Game);
        kitMessage.Text = $"Opened {kit.Layer} · {world.Game} · {kit.Land.Hash[..12]}. Independent in-memory world.";
        UpdateHistoryLine();
    }

    private async Task CheckReuse(string folder)
    {
        kitDestination.Text = folder;
        kitLayer.Select((int)StartingLayer.Civilized);
        var original = CurrentMarket.Save();
        await WriteKit();
        Require(File.Exists(kitLocation.Text), kitMessage.Text);
        kitGame.Select((int)GameKind.Settlement);
        await InspectKit();
        Require(inspectedKit?.World.Market?.Save() == original, kitMessage.Text);
        ApplyKit();
        Require(!lifeHome.Visible && currentGame == GameKind.Settlement && CurrentMarket.Save() == original, "Lost independent settlement");
    }
}
