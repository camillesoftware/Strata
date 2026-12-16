using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Strata.Contracts;
using Strata.Simulation;
using Strata.Storage;

public partial class SurveyView
{
    private sealed record EarthDraft(ValleyPlan Plan, ValleyResult Result);
    private readonly EarthDraft?[] variants = new EarthDraft?[2];
    private readonly VBoxContainer valleyBox = new(), earthPanel = new(), previewPanel = new();
    private readonly SurveyMap valleyMap = new();
    private LineEdit earthCell = null!, earthRadius = null!, earthValue = null!;
    private Label earthInfo = null!, earthNotice = null!, earthFacts = null!, changeSummary = null!, earthHelp = null!, valleyScope = null!;
    private OptionButton earthSlot = null!, operation = null!, impactLayer = null!, editHistory = null!;
    private Button acceptEarth = null!, saveEarth = null!, abortEarth = null!;
    private ValleyCopy? pendingValley;
    private EarthDraft? trial;
    private int? valleyLock;
    private int probe, valleyRevision;
    private bool calculating, publishing;
    private int[] changed = [];
    private EarthDraft? CurrentDraft => variants[earthSlot.Selected];
    private EarthDraft? Displayed => trial ?? CurrentDraft;
    private Survey? ValleyLand => Mode == SurveyMode.WorldBuilder ? Displayed?.Result.Land ?? survey : null;

    private void BuildValley()
    {
        Add(atlas, valleyBox);
        valleyBox.Visible = false;
        Text(valleyBox, "Valley workshop", true);
        valleyScope = Text(valleyBox);
        BuildPlainSearch(valleyBox);
        ActionButton(valleyBox, "Shape a watershed", () => earthPanel.Visible = !earthPanel.Visible);
        Add(valleyBox, earthPanel);
        earthPanel.Visible = false;
        Text(earthPanel, "Choose a plain above and lock it for both drafts. Compare two independent versions of the same surveyed ground. Save each before changing survey or view.");
        ActionButton(earthPanel, "Lock parent selection", LockSelected);
        ActionButton(earthPanel, "Release unused lock", () =>
        {
            if (calculating || trial != null || variants.Any(d => d != null))
            {
                earthNotice.Text = "Both drafts share the lock. Save your variants, cancel the preview and undo all edits in A and B first.";
                return;
            }
            valleyLock = null;
            earthInfo.Text = "";
            earthNotice.Text = "Lock released. Select a new dry plain on the parent map.";
        });
        earthSlot = Choose(earthPanel, "Active draft", ["A", "B"], _ =>
        {
            if (trial != null || calculating)
            {
                earthSlot.Select(1 - earthSlot.Selected);
                earthNotice.Text = "Keep or cancel this preview before switching drafts.";
                return;
            }
            ShowEarth("Switched drafts. Both share the same parent.");
        });
        earthInfo = Text(earthPanel);
        operation = Choose(earthPanel, "Edit", ["Shape ground", "Regenerate ring", "Require drainage", "Initial stock limit", "Extract stock", "Maintain stock floor"], _ => EarthHelp());
        earthHelp = Text(earthPanel);
        earthCell = Input(earthPanel, "Cell number · click the draft map or enter a number", "");
        ActionButton(earthPanel, "Use parent selection", () => Probe(selected));
        earthRadius = Input(earthPanel, "Brush radius in metres", "500");
        var radii = Add(earthPanel, new HFlowContainer());
        foreach (int m in new[] { 100, 500, 2000 })
            ActionButton(radii, $"{m} m", () => earthRadius.Text = m.ToString(Inv));
        earthValue = Input(earthPanel, "Value · whole number", "-40");
        EarthHelp();
        ActionButton(earthPanel, "Preview change", () => _ = PreviewEarth());
        earthNotice = Text(earthPanel);
        earthNotice.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        var actions = Add(earthPanel, new HFlowContainer());
        acceptEarth = ActionButton(actions, "Keep edit", KeepEarth);
        abortEarth = ActionButton(actions, "Cancel preview", CancelEarth);
        ActionButton(actions, "Undo · Ctrl+Z", () => _ = UndoEarth());
        Add(earthPanel, previewPanel);
        previewPanel.Visible = false;
        editHistory = Choose(previewPanel, "Edits in order · choose to inspect", [], i =>
        {
            if (Displayed is { } item && (uint)i < item.Plan.Edits.Length) Probe(item.Plan.Edits[i].Cell);
        });
        impactLayer = Choose(previewPanel, "Changed since parent", ["Ground and stock", "Drainage", "Soil", "Floodplain", "Habitat", "Downstream uses"], _ => PaintValley());
        changeSummary = Text(previewPanel);
        valleyMap.CustomMinimumSize = new(0, 260);
        valleyMap.FocusMode = FocusModeEnum.All;
        valleyMap.TextureFilter = TextureFilterEnum.Nearest;
        valleyMap.AccessibilityName = "Valley draft · arrow keys move, Shift moves ten";
        valleyMap.Inspect = (i, _) => Probe(i);
        Add(previewPanel, valleyMap);
        var nav = Add(previewPanel, new HFlowContainer());
        ActionButton(nav, "Zoom in", () => valleyMap.Magnify(valleyMap.Zoom * 2));
        ActionButton(nav, "Zoom out", () => valleyMap.Magnify(valleyMap.Zoom / 2));
        ActionButton(nav, "Next change", () =>
        {
            if (changed.Length > 0) Probe(changed.FirstOrDefault(c => c > probe, changed[0]));
            else earthNotice.Text = "No changes on this layer. Select another layer.";
        });
        ActionButton(nav, "Inspect number", () =>
        {
            if (ReadCell(earthCell, out int i)) Probe(i);
            else earthNotice.Text = "Enter an in-range cell number.";
        });
        earthFacts = Text(previewPanel);
        earthFacts.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite;
        saveEarth = ActionButton(earthPanel, "Save new variant", () => _ = PublishEarth());
        Text(earthPanel, "Uses the Save folder in Saved surveys. Reopen .valley there in World builder. Save new copy in Saved surveys keeps the parent only.");
        BuildBoat(valleyBox);
    }

    private void EarthHelp()
    {
        var op = (Earthwork)operation.Selected;
        earthRadius.Editable = op == Earthwork.Brush;
        earthCell.Editable = op != Earthwork.Regenerate;
        earthHelp.Text = op switch
        {
            Earthwork.Brush => "Value · change −500 to +500 m. Negative lowers a saddle. Estimated disc coverage is averaged into surveyed 1 km cells. No surveyed subcell heights.",
            Earthwork.Regenerate => "Value · seed. Vary inland heights by up to 20 m in a 2–6 km ring around the lock. Cell and brush radius are ignored.",
            Earthwork.RequireDrain => "Value · required neighbouring outlet cell. A ridge blocks the request until terrain permits this flow.",
            Earthwork.InitialLimit => "Value · initial maximum units at an existing deposit. A limit cannot restore extracted stock.",
            Earthwork.Extract => "Value · units to remove from an existing deposit.",
            _ => "Continuing intervention · minimum units after each edit. Replenishes stock up to this floor. Enter 0 to stop."
        };
    }

    private void ClearValley()
    {
        valleyRevision++;
        calculating = publishing = false;
        valleyLock = null;
        trial = variants[0] = variants[1] = null;
        earthSlot.Select(0);
        earthCell.Text = earthNotice.Text = earthInfo.Text = earthFacts.Text = changeSummary.Text = "";
        earthValue.Text = "-40"; earthRadius.Text = "500";
        operation.Select(0); EarthHelp();
        editHistory.Clear(); impactLayer.Select(0);
        valleyMap.ClearTerrain();
        changed = []; probe = 0;
        valleyBox.Visible = earthPanel.Visible = previewPanel.Visible = false;
        acceptEarth.Disabled = saveEarth.Disabled = abortEarth.Disabled = true;
        valleyScope.Text = "Search and boat checks use the parent survey.";
        ClearPlainSearch();
        savedRoutes.Clear();
        ClearBoat();
    }

    private void LockSelected()
    {
        if (survey == null) return;
        try
        {
            ValleyEditor.ValidateLock(survey.Data, selected, valleyLock);
            valleyLock = selected;
            Probe(selected);
            ShowEarth($"Locked cell {selected}. Choose regeneration or move the brush to another cell.");
        }
        catch (InvalidDataException e) { earthNotice.Text = e.Message; }
    }

    private async Task PreviewEarth()
    {
        if (calculating || trial != null) { earthNotice.Text = "Keep or cancel the current preview first."; return; }
        if (valleyLock is not int anchor) { earthNotice.Text = "Select dry ground and use Lock parent selection first."; return; }
        var kind = (Earthwork)operation.Selected;
        int at = anchor, radius = 0;
        if (kind != Earthwork.Regenerate && !ReadCell(earthCell, out at))
        { earthNotice.Text = "Choose a cell inside the survey or use the parent selection."; return; }
        if (!int.TryParse(earthValue.Text, out int value) || kind == Earthwork.Brush && !int.TryParse(earthRadius.Text, out radius))
        { earthNotice.Text = "Use whole numbers for the value and brush radius."; return; }
        ValleyEdit edit = new(kind, at, value, radius);
        await ComputeEarth(new(anchor, [.. CurrentDraft?.Plan.Edits ?? [], edit]), false);
    }

    private async Task ComputeEarth(ValleyPlan plan, bool undoing)
    {
        if (Mode != SurveyMode.WorldBuilder || document?.EditableDraft() is not { } setup || survey is not { } source) return;
        int ticket = ++valleyRevision;
        calculating = true;
        abortEarth.Disabled = undoing;
        saveEarth.Disabled = true;
        earthNotice.Text = "Routing water and checking downstream effects…";
        try
        {
            var rules = setup.Snapshot();
            var next = await Task.Run(() => ValleyEditor.Solve(source, rules, plan));
            if (ticket != valleyRevision) return;
            calculating = false;
            probe = plan.Edits[^1].Cell;
            if (undoing) variants[earthSlot.Selected] = new(plan, next);
            else trial = new(plan, next);
            ShowEarth(undoing ? "Undone. Earlier draft restored." : "Estimated preview. Keep or cancel this edit.");
        }
        catch (Exception ex)
        {
            if (ticket != valleyRevision) return;
            calculating = false;
            UpdateEarthActions();
            earthNotice.Text = ex.Message + " Draft unchanged.";
        }
    }

    private void UpdateEarthActions()
    {
        abortEarth.Disabled = !calculating && trial == null;
        acceptEarth.Disabled = trial == null;
        saveEarth.Disabled = calculating || publishing || trial != null || CurrentDraft == null;
    }
    private void KeepEarth()
    {
        if (trial == null) return;
        variants[earthSlot.Selected] = trial;
        trial = null;
        ShowEarth("Kept in this draft only. Save a new variant to keep it on disk.");
    }
    private void CancelEarth()
    {
        valleyRevision++;
        calculating = false;
        trial = null;
        ShowEarth("Preview cancelled. Earlier draft retained.");
    }
    private async Task UndoEarth()
    {
        if (calculating || trial != null) { CancelEarth(); return; }
        if (CurrentDraft is not { } item) { earthNotice.Text = "No edits to undo in this draft."; return; }
        if (item.Plan.Edits.Length == 1)
        {
            variants[earthSlot.Selected] = null;
            ShowEarth("Last edit undone. The lock remains on the parent.");
        }
        else await ComputeEarth(item.Plan with { Edits = item.Plan.Edits[..^1] }, true);
    }

    private void RestoreValley(ValleyCopy copy)
    {
        variants[0] = new(copy.Plan, copy.Result);
        valleyLock = copy.Plan.Anchor;
        probe = copy.Plan.Edits[^1].Cell;
        earthPanel.Visible = true;
        ShowEarth("Reopened as draft A. The parent remains available above.");
        earthSlot.GrabFocus();
    }

    private async Task PublishEarth()
    {
        if (document is not { } parent || CurrentDraft is not { } item || saveEarth.Disabled) return;
        var slot = earthSlot.Text;
        int index = earthSlot.Selected;
        string folder = destination.Text.Trim();
        if (folder.Length == 0) { earthNotice.Text = "Choose a Save folder in Saved surveys."; return; }
        publishing = true;
        UpdateEarthActions();
        earthNotice.Text = $"Verifying draft {slot} for a new file…";
        try
        {
            string path = Path.Combine(folder, $"valley-{slot}-{Guid.NewGuid():N}.valley");
            await Task.Run(() => ValleyFile.Save(path, parent, item.Plan, ValleyEditor.Solve));
            if (document != parent || !IsInsideTree()) return;
            bool same = ReferenceEquals(item, variants[index]);
            status.Text = same ? $"Saved draft {slot} · {path}" :
                $"Saved earlier version of {slot} · {path}. Later edits or undo are outside this copy.";
            if (earthSlot.Selected == index && !calculating && trial == null) earthNotice.Text = status.Text;
        }
        catch (Exception)
        {
            if (document == parent && IsInsideTree()) earthNotice.Text = "Save failed. Check the folder and free space. Existing files remain unchanged.";
        }
        finally
        {
            if (document == parent && IsInsideTree()) { publishing = false; UpdateEarthActions(); }
        }
    }

    private void ShowEarth(string message)
    {
        UpdateEarthActions();
        earthNotice.Text = message;
        var item = Displayed;
        if (!ReferenceEquals(plainSource, ValleyLand)) ClearPlainSearch();
        SwitchBoatSource();
        SyncHistory();
        earthInfo.Text = $"Locked cell {valleyLock} · A {variants[0]?.Plan.Edits.Length ?? 0} edits · B {variants[1]?.Plan.Edits.Length ?? 0} edits";
        editHistory.Clear();
        previewPanel.Visible = item != null;
        valleyScope.Text = item == null ? "Search and boat checks use the parent survey." :
            $"Search and boat checks use draft {earthSlot.Text}{(trial == null ? "" : " preview")}. The atlas, walking routes and main inspector show the parent.";
        if (item == null)
        {
            valleyMap.ClearTerrain();
            earthFacts.Text = changeSummary.Text = "";
            changed = [];
            return;
        }
        earthInfo.Text += $"\n{ValleyFile.FirstEffect} · {item.Result.Balances.Length:N0} balanced outlets";
        foreach (var e in item.Plan.Edits)
            editHistory.AddItem($"{e.Kind} · {e.Cell} · {e.Value}" + (e.Radius > 0 ? $" · {e.Radius} m" : ""));
        editHistory.Select(item.Plan.Edits.Length - 1);
        if (item.Plan.Edits[^1] is { Kind: Earthwork.Brush } brush)
        {
            var cells = ValleyEditor.Footprint(item.Result.Land.Data, brush.Cell, brush.Radius, brush.Value);
            earthInfo.Text += $"\nEstimated footprint · {cells.Length} cells · {cells.Sum(c => c.Samples) / 400d:0.###} km²\n" +
                string.Join(" · ", cells.Select(c => $"{c.Cell} ({c.Change:+0;-0;0} m)"));
        }
        PaintValley();
    }

    private static bool ImpactAt(Grid a, Grid b, int i, int layer) => layer switch
    {
        0 => a.Height[i] != b.Height[i] || a.Stock[i] != b.Stock[i],
        1 => a.Down[i] != b.Down[i] || a.Flow[i] != b.Flow[i] || a.Surface[i] != b.Surface[i] || a.Water[i] != b.Water[i],
        2 => a.Soil[i] != b.Soil[i] || a.SoilDepth[i] != b.SoilDepth[i],
        3 => a.Flood[i] != b.Flood[i],
        4 => a.Biome[i] != b.Biome[i] || a.Game[i] != b.Game[i] || a.Timber[i] != b.Timber[i],
        _ => a.Food[i] != b.Food[i] || a.Fish[i] != b.Fish[i] || a.Pasture[i] != b.Pasture[i] ||
            a.Cost[i] != b.Cost[i] || a.Fresh[i] != b.Fresh[i] || a.Flow[i] != b.Flow[i]
    };

    private void PaintValley()
    {
        if (Displayed is not { } item || survey == null) return;
        var result = item.Result.Land;
        var flags = new bool[result.Data.Length];
        int layer = impactLayer.Selected;
        changed = Enumerable.Range(0, flags.Length).Where(i => flags[i] = ImpactAt(survey.Data, result.Data, i, layer)).ToArray();
        valleyMap.LoadTerrain(result.Data, contrast, flags);
        changeSummary.Text = $"{impactLayer.Text} · {changed.Length:N0} cells highlighted. Circle marks selection, square marks lock. Use Next change for the list.";
        if (layer == 5)
        {
            var affected = survey.Sites.Where(s => flags[s.Cell] || s.Catchment.Land.Any(i => flags[i]) ||
                s.Catchment.Shoreline.Any(i => flags[i])).Select(s => s.Cell).ToArray();
            changeSummary.Text += "\nChanged water supply, food, fish, grazing or travel. Parent candidate catchments touched · " +
                (affected.Length == 0 ? "none" : string.Join(", ", affected)) + ". No settlements exist yet.";
        }
        Probe(probe);
    }

    private void Probe(int i)
    {
        probe = i;
        earthCell.Text = i.ToString(Inv);
        if (Displayed is not { } item || survey == null) return;
        valleyMap.Mark(i, valleyLock);
        var result = item.Result;
        var legend = survey.Legend;
        var basin = result.Balances.First(b => b.Outlet == result.OutletByCell[i]);
        string Describe(Grid d)
        {
            string outlet = d.Down[i] switch { -1 => "sea", -2 => "outside survey", int j => j.ToString(Inv) };
            return $"{d.Height[i]} m · {legend.Water[d.Water[i]]} → {outlet} · flow {d.Flow[i]}\n" +
                $"{legend.Soils[d.Soil[i]]} {d.SoilDepth[i]} cm · flood {d.Flood[i]}/100 · {legend.Biomes[d.Biome[i]]} · game {d.Game[i]} · timber {d.Timber[i]}\n" +
                $"Food {d.Food[i]} · fish {d.Fish[i]} · grazing {d.Pasture[i]} · fresh water {d.Fresh[i]} cells · walk {(d.Cost[i] == 0 ? "blocked" : d.Cost[i] + " min")} · {legend.Minerals[d.Mineral[i]]} {d.Stock[i]} units";
        }
        earthFacts.Text = $"Cell {i} · surveyed at 1 km\n{Describe(survey.Data)}\nEstimated draft {earthSlot.Text}\n{Describe(result.Land.Data)}\n" +
            $"Outlet {basin.Outlet} · {basin.Cells} cells · thousand m³/year\n{basin.Inflow} incoming + {basin.Runoff} runoff = {basin.Outflow} out + {basin.StorageChange} stored at equilibrium.";
        if (variants[1 - earthSlot.Selected] is { } sibling)
            earthFacts.Text += $"\nOther draft · {Describe(sibling.Result.Land.Data)}";
    }
}
