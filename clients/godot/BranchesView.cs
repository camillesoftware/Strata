using System;
using System.IO;
using System.Linq;
using Godot;
using Strata.Simulation;
using Strata.Storage;
using static SurveyChecks;

public partial class SurveyView
{
    private PresentPackage? dawn;
    private HistoryRun? writable, pinnedRun;
    private Label branchNotice = null!, branchReadout = null!;
    private LineEdit branchName = null!, branchDay = null!, branchAdvance = null!, branchPath = null!;
    private Button freezePresent = null!, startBranch = null!, advanceBranch = null!, activateBranch = null!;
    private Button pinBranch = null!, forkBranch = null!, inspectDay = null!;
    private OptionButton branchRole = null!;
    private bool reversed;
    private HistoryRun Editing => writable ?? throw new InvalidOperationException("Start or restore a playthrough first.");
    private PresentPackage Opening => dawn ?? throw new InvalidOperationException("Freeze or open a present first.");

    private void ClearBranches()
    {
        dawn = null;
        pinnedRun = writable = null;
        reversed = false;
        if (branchNotice == null) return;
        branchNotice.Text = "";
        branchReadout.Text = "Freeze the current settlement, then start independent histories.";
    }

    private void BranchAction(Func<string> action)
    {
        try
        {
            string message = action();
            string header = dawn == null ? "No present" :
                $"Present {dawn.Manifest.Digest[..10]} · H{dawn.Manifest.HumanYear} · market D{dawn.Manifest.MarketDay} · {dawn.Manifest.Rules}";
            branchReadout.Text = header + (writable == null ? "" :
                $"\nWriting {writable.Label} {writable.Identity[..8]} · D{writable.Now.Tick} · {writable.Now.Place} · {writable.Now.Mode}" +
                $"\nPaid {writable.Now.Paid} · receipts {writable.Now.Receipts} · debt request {writable.Now.DebtRequest} · entry request {writable.Now.EntryRequest}");
            branchNotice.Text = message;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException or
            InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException or NotSupportedException)
        {
            branchNotice.Text = $"{ex.Message} Last verified day {writable?.Now.Tick.ToString() ?? "unknown"}.";
        }
    }

    private void BuildBranches(VBoxContainer parent)
    {
        Text(parent, "A clean present and private histories", true);
        branchReadout = Text(parent);
        branchNotice = Text(parent, "", true);
        Button Do(Control box, string text, Func<string> click) => ActionButton(box, text, () => BranchAction(click));
        static int ReadDay(LineEdit field, int min = 0, int max = 360)
        {
            if (!int.TryParse(field.Text, out int n) || n < min || n > max)
                throw new ArgumentException($"{field.AccessibilityName} must be {min}–{max}.");
            return n;
        }
        var tabs = new[] { new VBoxContainer(), new VBoxContainer(), new VBoxContainer(), new VBoxContainer() };
        Choose(parent, "Branch tools", ["Present and files", "Run and approvals", "Evidence", "Fork and compare"], i =>
        {
            for (int j = 0; j < tabs.Length; j++) tabs[j].Visible = j == i;
            branchNotice.Text = "";
        });
        branchName = Input(parent, "New branch name", "First crossing");
        branchDay = Input(parent, "Day since present · inspect or edit", "0");
        branchAdvance = Input(parent, "Days to run or forecast", "10");
        foreach (var tab in tabs) { Add(parent, tab); tab.Visible = tab == tabs[0]; }
        var files = tabs[0];
        var play = tabs[1];
        var claims = tabs[2];
        var compare = tabs[3];
        void Install(PresentPackage next)
        {
            Branches.Verify(next);
            if (next.Manifest.Land != ValleyLand?.Id) throw new InvalidDataException("Select the matching land first.");
            ClearBranches();
            dawn = next;
        }
        freezePresent = Do(files, "Freeze current present", () =>
        {
            Install(Branches.Freeze(CurrentPresent));
            return $"{Opening.State.Residents.Length} household memories · {Opening.State.ReservedGrain} grain reserved · {Opening.State.Lease.Tenant} holds the store.";
        });
        var challenge = Target(files, new CheckBox { Text = "Single-save challenge" }, "Single-save challenge");
        startBranch = Do(files, "Start clean experiment", () =>
        {
            if (writable?.Label == branchName.Text || pinnedRun?.Label == branchName.Text)
                throw new ArgumentException("Choose a new name for an independent run.");
            var next = Branches.Start(Opening, branchName.Text, challenge.ButtonPressed);
            if (writable != null) pinnedRun = writable;
            writable = next;
            return "Independent playthrough. Any preceding run is pinned.";
        });
        Text(files, "Files are written once. Choose a new path before each save. Opening a present clears in-memory trials.");
        branchPath = Input(files, "Local file", ProjectSettings.GlobalizePath("user://first.present"));
        string FileName() => Path.GetFullPath(branchPath.Text.Trim());
        Do(files, "Save author present", () =>
        {
            HistoryFile.Save(FileName(), Branches.PresentKind, Opening);
            return "Saved clean present with source histories.";
        });
        Do(files, "Export player present", () =>
        {
            var player = Branches.ExportPlayer(Opening);
            HistoryFile.Save(FileName(), Branches.PresentKind, player);
            return $"Player copy {player.Manifest.Digest[..10]} · author histories excluded.";
        });
        Do(files, "Open present", () =>
        {
            Install(HistoryFile.Read<PresentPackage>(FileName(), Branches.PresentKind));
            return Opening.Manifest.PlayableOnly ? "Verified player package." : "Verified author package.";
        });
        Do(files, "Save playthrough", () =>
        {
            Branches.Verify(Editing);
            HistoryFile.Save(FileName(), Branches.RunKind, Editing);
            return $"Verified through D{Editing.Now.Tick}.";
        });
        Do(files, "Recover playthrough", () =>
        {
            var recovered = Branches.Restore(writable, HistoryFile.Read<HistoryRun>(FileName(), Branches.RunKind));
            if (recovered.Present.Manifest.Land != ValleyLand?.Id) throw new InvalidDataException("Select the matching land first.");
            dawn = recovered.Present;
            writable = recovered;
            return $"Recovered through D{Editing.Now.Tick}.";
        });
        advanceBranch = Do(play, "Run days", () =>
        {
            writable = Branches.Advance(Editing, ReadDay(branchAdvance, 1));
            return Shipment.Open(Editing.Now.Freight).Report;
        });
        var controller = Choose(play, "Freight controller", Enum.GetNames<FreightMode>(), _ => { });
        string Order(BranchOrder kind, int value = 0)
        {
            writable = Branches.Submit(Editing, kind, value);
            return $"{kind} recorded at D{Editing.Now.Tick}.";
        }
        Do(play, "Hand over cargo", () => Order(BranchOrder.Handover, controller.Selected));
        Do(play, "Resume freight", () => Order(BranchOrder.Resume));
        Do(play, "Redirect to Quay", () => Order(BranchOrder.Redirect));
        Do(play, "Request store entry", () => Order(BranchOrder.AskEntry));
        var requestId = Input(play, "Approval number", "1");
        Do(play, "Approve entry", () => Order(BranchOrder.GrantEntry, ReadDay(requestId, 1, 1024)));
        Do(play, "Approve freight debt", () => Order(BranchOrder.AcceptDebt, ReadDay(requestId, 1, 1024)));
        activateBranch = Do(play, "Use this playthrough", () =>
        {
            AcceptBranch(Branches.Life(Editing));
            return $"Adopted {Editing.Label}.";
        });
        branchRole = Choose(claims, "Read evidence as", Enum.GetNames<ArchiveRole>(), _ => branchNotice.Text = "");
        var place = Choose(claims, "Map selection", ["Sanctuary", "Hall", "Store", "Landing"], _ => { });
        var reading = Target(claims, new CheckBox { Text = "Read register", ButtonPressed = true }, "Read register");
        var trust = Target(claims, new CheckBox { Text = "Trust courier", ButtonPressed = true }, "Trust courier");
        var query = Input(claims, "Search accessible actors and facts", "");
        Do(claims, "Preview date", () => Branches.PreviewDate(Editing, ReadDay(branchDay)));
        string Investigate(int tick)
        {
            var view = Branches.Inspect(Editing, tick, (ArchiveRole)branchRole.Selected,
                place.GetItemText(place.Selected), reading.ButtonPressed, trust.ButtonPressed);
            var facts = query.Text.Length > 0 ? view.Find(query.Text) :
                string.Join("\n", view.Claims.Select(c =>
                    $"D{c.Tick} {c.Actor} at {c.Place} · {c.Detail} · {c.Condition} · {c.Id} ← {c.Cause} · source {c.Origin}"));
            return $"{view.MapBasis} · {view.CensusBasis} · {view.Selection} · occupant {view.Occupant}\n{view.Entrance} · {view.Store}\n{facts}";
        }
        inspectDay = Do(claims, "Inspect dated evidence", () => Investigate(ReadDay(branchDay)));
        Do(claims, "Return to live", () => Investigate(Editing.Now.Tick));
        Do(claims, "Record register loss", () => Order(BranchOrder.DestroyRegister));
        Do(compare, "Pin separate forecast", () =>
        {
            pinnedRun = Branches.Forecast(Opening, ReadDay(branchAdvance, 1));
            return $"Pinned reference through D{pinnedRun.Now.Tick}.";
        });
        pinBranch = Do(compare, "Pin current snapshot", () =>
        {
            pinnedRun = Editing;
            return $"Pinned {pinnedRun.Label} D{pinnedRun.Now.Tick}.";
        });
        var release = Input(compare, "Spillway release in mm · wall fails at 60", "60");
        Do(compare, "Review edit", () =>
        {
            var review = Branches.Review(Editing, ReadDay(branchDay, -360));
            return $"First affected D{review.FirstTick}. {review.Explanation}";
        });
        forkBranch = Do(compare, "Fork with release", () =>
        {
            var previous = Editing;
            writable = Branches.Fork(previous, branchName.Text, ReadDay(branchDay, -360), ReadDay(release, 0, 100), pinnedRun);
            pinnedRun = previous;
            return $"Pinned parent {previous.Label}. Now writing {writable.Label}.";
        });
        var filter = Input(compare, "Filter metric names", "");
        var sort = Choose(compare, "Row order", ["Default", "Name", "Difference"], _ => { });
        string CompareRuns()
        {
            var pinned = pinnedRun ?? throw new InvalidOperationException("Pin another history first.");
            var (a, b) = reversed ? (Editing, pinned) : (pinned, Editing);
            var rows = Branches.Compare(a, b).Where(r => r.A.Name.Contains(filter.Text, StringComparison.OrdinalIgnoreCase));
            if (sort.Selected == 1) rows = rows.OrderBy(r => r.A.Name, StringComparer.Ordinal);
            if (sort.Selected == 2) rows = rows.OrderBy(r => r.Difference);
            var first = Branches.FirstDifference(a, b);
            return $"A {a.Label} {a.Identity[..8]} · B {b.Label} {b.Identity[..8]} · D{Math.Min(a.Now.Tick, b.Now.Tick)}\n" +
                (first == null ? "Shared prefix agrees." : $"First difference D{first}.") + "\n" +
                string.Join("\n", rows.Select(r => $"{r.A.Name} ({r.A.Unit}) · A {r.A.Value} · B {r.B.Value} · B − A {r.Difference?.ToString() ?? "different basis"}"));
        }
        Do(compare, "Compare pinned and live", CompareRuns);
        Do(compare, "Swap comparison sides", () => { reversed = !reversed; return CompareRuns(); });
        ClearBranches();
    }

    private void CheckBranches()
    {
        static void Press(Button button) => button.EmitSignal(Button.SignalName.Pressed);
        Press(freezePresent);
        Require(dawn != null, branchNotice.Text);
        Press(startBranch);
        Press(advanceBranch);
        Require(writable?.Now.Tick == 10, branchNotice.Text);
        Press(pinBranch);
        branchName.Text = "High water";
        branchDay.Text = "3";
        Press(forkBranch);
        Require(pinnedRun != null && Branches.FirstDifference(pinnedRun, Editing) == 3, branchNotice.Text);
        Press(inspectDay);
        Require(branchNotice.Text.Contains("wall failure"), branchNotice.Text);
        Press(activateBranch);
        GD.Print($"BRANCHES {Editing.Now.Tick} D3 fork · {Editing.Now.Receipts} receipts");
    }
}
