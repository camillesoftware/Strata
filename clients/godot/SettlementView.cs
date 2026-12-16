using System;
using System.IO;
using System.Linq;
using Godot;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private MarketState? marketTrial;
    private TransferPreview? transferDraft;
    private Label tradeSummary = null!, tradeNotice = null!;
    private Button beginMarket = null!, moveMarket = null!, adoptMarket = null!;
    private LineEdit marketDays = null!;

    private void ClearSettlements()
    {
        marketTrial = null;
        transferDraft = null;
        if (tradeSummary == null) return;
        tradeSummary.Text = "Start with a community and compare the Mill grain trade on a separate trial.";
        tradeNotice.Text = "";
        StartFieldSurvey(null);
        adoptMarket.Disabled = true;
    }

    private void BuildSettlements(VBoxContainer parent)
    {
        Text(parent, "Mill to Ridge   /   Food and freight", true);
        beginMarket = ActionButton(parent, "New market trial", () =>
        {
            ClearSettlements();
            Run(() =>
            {
                marketTrial = Settlements.Begin(CurrentCommunity);
                StartFieldSurvey(marketTrial.Input.Seed);
                return "Trial ready. Advance one day to dispatch.";
            });
        });
        tradeSummary = Text(parent);
        tradeNotice = Text(parent, "", true);
        tradeNotice.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        adoptMarket = ActionButton(parent, "Adopt market for crafts", () => Run(() =>
        {
            var m = Market();
            AcceptMarket(Settlements.Open(m.Save()));
            return "Market adopted. New changes remain separate.";
        }));

        MarketState Market() => marketTrial != null && marketTrial.Input == CurrentCommunity ?
            marketTrial : throw new ArgumentException("Start a trial for the current community.");
        Shipment Lot() => Market().Freight;
        void Run(Func<string> action)
        {
            try
            {
                tradeNotice.Text = action();
                if (marketTrial is not { } m) return;
                adoptMarket.Disabled = false;
                tradeSummary.Text = $"{m.Input.Origin} · {m.Input.Residents} residents, {m.Farmers} farmers. " +
                    $"{m.Input.Food} portions + {m.Harvest} local harvest, {m.Surplus} spare after 30 days. " +
                    m.Freight.Report;
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or InvalidDataException or
                UnauthorizedAccessException or InvalidOperationException)
            {
                tradeNotice.Text = ex.Message;
            }
        }
        static int Number(LineEdit line) => int.TryParse(line.Text, out int n) && n is >= 0 and <= 1000000 ?
            n : throw new ArgumentException("Enter whole numbers from 0 to 1,000,000.");
        OptionButton Pick<T>(Control box, string label) where T : struct, Enum =>
            Choose(box, label, Enum.GetNames<T>(), _ => { });
        CheckBox Toggle(Control box, string label, bool pressed = false) =>
            Target(box, new CheckBox { Text = label, ButtonPressed = pressed }, label);
        Button Act(Control box, string label, Func<string> action) =>
            ActionButton(box, label, () => Run(action));
        Button ChangeLot(Control box, string label, Func<Shipment, bool> action) =>
            Act(box, label, () =>
            {
                var s = Lot();
                return action(s) ? s.Sale : s.Error;
            });

        var panels = Enumerable.Range(0, 6).Select(_ => new VBoxContainer()).ToArray();
        settlementPanel = Choose(parent, "Inspect a trial", ["Dispatch and monthly close", "Control and approvals", "Household and plots",
            "Workshop doors", "Habitat and stream", "Save and reopen"],
            i => { for (int j = 0; j < panels.Length; j++) panels[j].Visible = i == j; });
        foreach (var panel in panels) { Add(parent, panel); panel.Visible = panel == panels[0]; }

        var route = panels[0];
        marketDays = Input(route, "Step days · 360 total", "1");
        moveMarket = ChangeLot(route, "Advance freight", s => s.Advance(Number(marketDays)));
        var terms = Pick<TradeTerms>(route, "Terms for new trade");
        var diversion = Input(route, "Divert water to Mill · 0–20", "0");
        Act(route, "Restart trade with these terms", () =>
        {
            marketTrial = Market().WithTrade(Number(diversion), (TradeTerms)terms.Selected);
            transferDraft = null;
            return Lot().Water;
        });
        ChangeLot(route, "Update diversion before dispatch", s => s.SetDiversion(Number(diversion)));
        Act(route, "Compare water and offers", () =>
        {
            var match = Shipment.Start(0, Lot().Terms);
            return $"Baseline · {match.Water}\nTrial · {Lot().Water}\n" + string.Join("\n", Lot().Offers());
        });
        var itinerary = Pick<FreightRoute>(route, "Direct routing");
        ChangeLot(route, "Order next dispatch", s => s.ChooseRoute((FreightRoute)itinerary.Selected));
        ChangeLot(route, "Redirect moving lot to Quay", s => s.Redirect());
        ChangeLot(route, "Block passage in trial", s => s.Strand());
        ChangeLot(route, "Record failed delivery", s => s.FailDelivery());
        var month = Input(route, "Ledger month · 1–12", "1");
        Act(route, "Reconcile this month", () =>
        {
            int n = Number(month);
            var rows = Lot().Balances().Where(b => b.Month == n).ToArray();
            return rows.Length == 0 ? "Advance to this month first." : string.Join("\n", rows.Select(b => b.ToString()));
        });
        Act(route, "Inspect transfers and events", () => string.Join("\n", Lot().Events.Concat(
            Lot().Journal.Select(e => $"D{e.Day} {e.From} → {e.To} · {e.Units} {e.Good} ({e.Reason})"))));

        var hand = panels[1];
        var scope = Pick<FreightScope>(hand, "Scope · Mill");
        var mode = Pick<FreightMode>(hand, "Next controller");
        var exceptions = Toggle(hand, "Include narrower exceptions");
        var cancel = Toggle(hand, "Cancel current leg for 3 coin");
        var speed = Input(hand, "Resume speed · 1–100", "1");
        Act(hand, "Preview handover", () =>
        {
            transferDraft = Lot().Preview((FreightScope)scope.Selected, (FreightMode)mode.Selected,
                exceptions.ButtonPressed, cancel.ButtonPressed, speed: Number(speed));
            return transferDraft.Review;
        });
        Act(hand, "Cancel preview", () =>
        {
            if (transferDraft != null) Lot().CancelPreview(transferDraft);
            transferDraft = null;
            return "Preview cleared.";
        });
        Act(hand, "Commit preview", () =>
        {
            var p = transferDraft;
            transferDraft = null;
            return p == null ? "Preview the transfer first." : Lot().Commit(p) ? Lot().Receipt : Lot().Error;
        });
        ChangeLot(hand, "Resume", s => s.Resume());
        ChangeLot(hand, "Advance at resumed speed", s => s.Speed > 0 ? s.Advance(s.Speed) :
            throw new ArgumentException("Resume first."));
        var reserve = Input(hand, "Mill reserve days · household Policy", "30");
        ChangeLot(hand, "Apply reserve", s => s.SetReserve(Number(reserve)));
        var expiry = Pick<ApprovalExpiry>(hand, "Assisted credit expiry after two days");
        ChangeLot(hand, "Set expiry", s => s.SetFallback((ApprovalExpiry)expiry.Selected));
        ChangeLot(hand, "Approve current debt once", s => s.Approve(s.Pending?.Id ?? -1));
        ChangeLot(hand, "Step one day", s => s.Advance(1));

        var home = panels[2];
        var fields = new[] { "Adults", "Children 6–12", "Under six", "Days", "Portions", "Specialists",
            "Reserve", "Seed", "Fodder", "Wages", "Tax %", "Loss %", "Work days needed" };
        int[] defaults = [80, 20, 0, 30, 3300, 1, 300, 0, 0, 0, 0, 0, 2400];
        var entries = fields.Select((name, i) => Input(home, name, defaults[i].ToString(Inv))).ToArray();
        var pool = Toggle(home, "Pool wages", true);
        var tools = Toggle(home, "Tools available", true);
        var access = Toggle(home, "Tenant has access", true);
        Act(home, "Budget food and work", () =>
        {
            int[] n = entries.Select(Number).ToArray();
            var budget = new RationPlan(n[0], n[1], n[2], n[3], n[4], n[5], n[6], n[7], n[8], n[9],
                pool.ButtonPressed, n[10], n[11], n[12]).Validate();
            return $"{budget.Report} One legacy adult-month compares to {budget.CompareLegacy(1)} portions.";
        });
        Act(home, "Compare four growing seasons", () =>
        {
            string report = "Same yearly inputs per plot · 2 seed and 1 fodder supplied.";
            foreach (var ground in Enum.GetValues<Ground>())
            {
                var plot = new Plot(ground, "Mill");
                for (int i = 0; i < 4; i++)
                {
                    var result = Settlements.Grow(plot, Math.Max(0, Number(entries[0]) - Number(entries[5])) * 30,
                        2, 1, tools.ButtonPressed, access.ButtonPressed);
                    report += "\n" + result.Report;
                    plot = result.Next;
                }
            }
            return report;
        });

        var place = panels[3];
        var form = Pick<VillageForm>(place, "Layout · 2 m squares");
        Act(place, "Start layout from opening stock", () =>
        {
            marketTrial = Market().WithForm((VillageForm)form.Selected);
            return Market().Shop.Report;
        });
        var work = Pick<ShopOrder>(place, "Workshop action");
        Act(place, "Perform work", () =>
        {
            Market().Shop.Try((ShopOrder)work.Selected);
            return Market().Shop.Report;
        });
        Act(place, "Trace path and remains", () => Market().Shop.Report + "\n" +
            string.Join(" → ", Market().Shop.Route()) + "\n" + string.Join("\n", Market().Shop.Remains));

        var fieldwork = panels[4];
        Act(fieldwork, "Compare four habitat histories", () =>
        {
            string rows = "Four years of intervention, eight years without.";
            foreach (bool hunt in new[] { false, true })
            foreach (bool clear in new[] { false, true })
            {
                var trial = HabitatTrial.Run(Market().Input.Seed, hunt, clear);
                rows += $"\nHunt {hunt} · clear {clear}\n" + string.Join("\n", trial.Years.Select(y => y.ToString()));
            }
            return rows;
        });
        BuildFieldSurvey(fieldwork);
        settlementPanel.ItemSelected += _ => surveyResult.Text = "";

        var files = panels[5];
        Text(files, "Local market files include the workshop, freight and pending decisions. Use the same community to reopen.");
        var code = Input(files, "Save ID", "");
        static string PathFor(Guid id) => ProjectSettings.GlobalizePath($"user://market-{id:N}.txt");
        Act(files, "Save a fresh copy", () =>
        {
            string data = Market().Save();
            var id = Guid.NewGuid();
            using var file = new FileStream(PathFor(id), FileMode.CreateNew, System.IO.FileAccess.Write);
            using var writer = new StreamWriter(file);
            writer.Write(data);
            code.Text = id.ToString("N");
            return $"Saved {code.Text}.";
        });
        Act(files, "Open copy", () =>
        {
            if (!Guid.TryParseExact(code.Text.Trim(), "N", out var id)) return "Enter a saved ID.";
            string path = PathFor(id);
            if (new FileInfo(path).Length > 4000000) return "File too large.";
            var next = Settlements.Open(File.ReadAllText(path));
            if (next.Input != CurrentCommunity) return "This trial belongs to another community.";
            marketTrial = next;
            StartFieldSurvey(next.Input.Seed);
            transferDraft = null;
            return Lot().Receipt;
        });
        ClearSettlements();
    }

    private void CheckSettlements()
    {
        beginMarket.EmitSignal(Button.SignalName.Pressed);
        marketDays.Text = "2";
        moveMarket.EmitSignal(Button.SignalName.Pressed);
        Require(marketTrial?.Freight.InTransit == true, "Failed to start grain delivery.");
        var copy = Settlements.Open(marketTrial!.Save());
        Require(copy.Freight.Advance(58) && copy.Freight.Receipts == 1, "Reloaded delivery failed.");
        CheckFieldSurvey();
        adoptMarket.EmitSignal(Button.SignalName.Pressed);
    }
}
