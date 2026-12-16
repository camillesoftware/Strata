using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Strata.Contracts;
using Strata.Core;
using Strata.Simulation;
using Strata.Storage;

public partial class SurveyView
{
    private readonly VBoxContainer location = new(), transfer = new(), review = new();
    private OptionButton access = null!, protection = null!, presets = null!;
    private Button terrainButton = null!, worldButton = null!, addDraw = null!, saveCopy = null!, cancelImport = null!, openButton = null!;
    private LineEdit destination = null!, rangeMin = null!, rangeMax = null!, drawSeed = null!, drawOrder = null!;
    private Label accessNote = null!, importNote = null!;
    private SurveyPackage? document, pending;
    private SurveyMode Mode = SurveyMode.Selection;
    private SurveyDraft? parkedBuilder;
    private bool saving, draftChanged, protectedImport;

    private void BuildAccess()
    {
        access = Choose(setup, "Creation view", ["Discovery", "Selection", "World builder"], i => PickMode((SurveyMode)i));
        access.Select((int)Mode);
        accessNote = Text(setup);
        protection = Choose(setup, "Preset", ["Open terrain", "Protected shoreline"], i => PickProtection(i == 1));
        Add(setup, location);
    }

    private void BuildDraws()
    {
        var panel = new VBoxContainer { Visible = false };
        ActionButton(advanced, "Seeded ranges", () => panel.Visible = !panel.Visible);
        Add(advanced, panel);
        Text(panel, "Use the field units above. Highest order wins. A fixed region pin or Inherit world replaces the whole list. Undo restores it.");
        rangeMin = Input(panel, "Minimum", "90");
        rangeMax = Input(panel, "Maximum", "110");
        drawSeed = Input(panel, "Draw seed", "0");
        drawOrder = Input(panel, "Order", "1");
        addDraw = ActionButton(panel, "Add range", AppendDraw);
    }

    private void AppendDraw()
    {
        if (!int.TryParse(rangeMin.Text, NumberStyles.Integer, Inv, out int min) ||
           !int.TryParse(rangeMax.Text, NumberStyles.Integer, Inv, out int max) ||
           !uint.TryParse(drawSeed.Text, NumberStyles.None, Inv, out uint rng) ||
           !int.TryParse(drawOrder.Text, NumberStyles.None, Inv, out int order))
        { Error("Use whole numbers, an unsigned seed and a positive order."); return; }
        Change(() => draft.AddRange(Field, min, max, rng, order));
    }

    private void BuildTransfers()
    {
        ActionButton(setup, "Saved surveys", () => transfer.Visible = !transfer.Visible);
        Add(setup, transfer);
        transfer.Visible = false;
        Text(transfer, "Physical package · v1 · built-in base content. Verify a copy before opening. No history or private progress is included.");
        file = Input(transfer, "Open .strata, .valley or original .json", "");
        file.TextChanged += _ => { request++; CancelPending(); status.Text = "Choose Verify file to preview the import."; };
        openButton = ActionButton(transfer, "Verify file", () => Run(true));
        Add(transfer, review);
        review.Visible = false;
        importNote = Text(review);
        cancelImport = ActionButton(review, "Keep current", CancelImport);
        ActionButton(review, "Open verified copy", CommitImport);
        destination = Input(transfer, "Save folder", System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments));
        saveCopy = ActionButton(transfer, "Save new copy", () => _ = SaveCopy());
        saveCopy.Disabled = true;
        Text(transfer, "Generate or open land before saving. Each save gets a new name. A package retains the current visibility limit.");
    }

    private void ApplyVisibility()
    {
        bool blind = Mode == SurveyMode.Discovery;
        access.Select((int)Mode);
        explore.Visible = !worldOnly && !blind && document == null;
        atlasEntry.Visible = Mode == SurveyMode.WorldBuilder;
        if (Mode != SurveyMode.WorldBuilder) ClearAtlas();
        location.Visible = workspace.Visible = !blind;
        file.Secret = blind;
        protection.Disabled = protectedImport;
        protection.Select(draft.ProtectCoast ? 1 : 0);
        terrainButton.Visible = Mode == SurveyMode.WorldBuilder;
        if (!terrainButton.Visible) advanced.Visible = false;
        accessNote.Text = Mode switch
        {
            SurveyMode.Discovery => "Land stays concealed. You can save the unseen result.",
            SurveyMode.Selection => "Review local geography. Choose World builder for rule edits.",
            _ => "Set world rules and regional exceptions. A protected shoreline fixes sea level and continent separation."
        };
        if (protectedImport) accessNote.Text += " This copy requires the protected shoreline preset.";
    }

    private void ClearResult()
    {
        survey = null; document = null; comparison = null; selected = 0;
        draftChanged = false;
        ClearEvidence();
        cellRange.Text = "";
        map.ClearTerrain();
        summary.Text = facts.Text = cell.Text = "";
        features.Clear();
        EnableInspector(false);
        saveCopy.Disabled = true;
        failures.Clear(); errors.Text = "";
        file.Text = "";
        Zoom(1);
    }

    private void PickMode(SurveyMode chosen)
    {
        if (chosen == Mode) return;
        ++request;
        CancelPending();
        if (Mode == SurveyMode.WorldBuilder) parkedBuilder = draft;
        draft = chosen == SurveyMode.WorldBuilder && parkedBuilder != null ? parkedBuilder : new SurveyDraft(draft.ProtectCoast);
        Mode = chosen;
        ClearResult();
        if (Mode == SurveyMode.Discovery)
        {
            seed.Text = "5062";
            latitude.Text = "-16.33250803";
            longitude.Text = "-139.69979153";
            presets.Select(0);
        }
        ApplyVisibility();
        Refresh();
        status.Text = "View changed. Generate new land or verify a saved file.";
    }

    private void PickProtection(bool protect)
    {
        if (protect == draft.ProtectCoast) return;
        if (protectedImport)
        {
            protection.Select(1);
            Error("This copy requires the protected shoreline preset.");
            return;
        }
        try
        {
            var current = draft.Capture(0, default);
            draft = SurveyDraft.Restore(current with { ProtectCoast = protect });
            Refresh();
            Invalidate();
        }
        catch (InvalidDataException)
        {
            Error("Restore the default sea level and continent separation, then remove their pins before protecting the shoreline.");
        }
        protection.Select(draft.ProtectCoast ? 1 : 0);
    }

    private void CancelPending()
    {
        pendingValley = null;
        pending = null;
        review.Visible = false;
        importNote.Text = "";
    }
    private void CancelImport()
    {
        CancelPending();
        status.Text = "Import cancelled. Current survey and draft retained.";
        openButton.GrabFocus();
    }

    private void CommitImport()
    {
        if (pending == null) return;
        var next = pending;
        var variant = pendingValley;
        var restored = next.EditableDraft() ?? new SurveyDraft(next.ProtectCoast);
        CancelPending();
        ++request;
        ClearResult();
        Mode = next.Mode;
        protectedImport = next.ProtectCoast;
        draft = restored;
        parkedBuilder = null;
        if (next.VisibleLand is Survey land)
        {
            extentChoice.Select(land.Width switch { 200 => 1, 600 => 2, _ => 0 });
            seed.Text = land.Seed.ToString(Inv);
            latitude.Text = Geography.Coordinate(land.Center.Lat);
            longitude.Text = Geography.Coordinate(land.Center.Lon);
            presets.Select(3);
        }
        else
        {
            seed.Text = "5062";
            latitude.Text = "-16.33250803";
            longitude.Text = "-139.69979153";
            presets.Select(0);
        }
        ApplyVisibility();
        Refresh();
        Present(next);
        if (variant != null) RestoreValley(variant);
        if (Mode == SurveyMode.Selection) status.Text += " New generation uses the preset. This copy keeps its saved rules.";
        apply.GrabFocus();
    }

    private void Present(SurveyPackage next)
    {
        if (next.VisibleLand is Survey land) ShowSurvey(land);
        else
        {
            ClearResult();
            status.Text = "Survey ready. Its results are concealed. Save a new copy to keep it.";
        }
        document = next;
        explore.Visible = false;
        draftChanged = false;
        saveCopy.Disabled = saving;
    }
    private async Task RequestSurvey(bool open, bool immediate = false)
    {
        long ticket = ++request;
        CancelPending();
        var viewer = Mode;
        var (width, rows) = extentChoice.Selected switch { 1 => (200, 140), 2 => (600, 400), _ => (400, 200) };
        bool blind = viewer == SurveyMode.Discovery;
        try
        {
            SurveyPlan? plan = null;
            string path = file.Text.Trim();
            if (!open)
            {
                if (!uint.TryParse(seed.Text, NumberStyles.None, Inv, out uint world))
                    throw new FormatException("Use an integer seed from 0 to 4294967295.");
                var center = blind ? new Position(-16.33250803, -139.69979153) :
                    new Position(double.Parse(latitude.Text, NumberStyles.Float, Inv), double.Parse(longitude.Text, NumberStyles.Float, Inv));
                plan = draft.Capture(world, center);
            }
            status.Text = open ? "Checking file and rules…" : "Generating survey…";
            SurveyPackage next;
            ValleyCopy? verified = null;
            await workers.WaitAsync();
            try
            {
                if (ticket != request) return;
                next = await Task.Run(() =>
                {
                    if (plan != null) return SurveyPackage.Create(plan, viewer, (seed, position, rules) => Territory.PreviewSized(seed, position, rules, width, rows));
                    if (path.EndsWith(".valley", StringComparison.OrdinalIgnoreCase))
                    {
                        verified = ValleyFile.Open(path, viewer, Territory.Preview, Territory.PreviewSized, ValleyEditor.Solve);
                        return verified.Parent;
                    }
                    return path.EndsWith(".strata", StringComparison.OrdinalIgnoreCase) ?
                        SurveyPackage.Open(path, viewer, Territory.Preview, Territory.PreviewSized) :
                        SurveyPackage.FromOriginal(path, viewer, Territory.Generate);
                });
            }
            finally { workers.Release(); }
            if (ticket != request) return;
            if (!open) { Present(next); return; }
            pending = next;
            pendingValley = verified;
            if (immediate) { CommitImport(); return; }
            string kind = path.EndsWith(".strata", StringComparison.OrdinalIgnoreCase) ? "Package v1" : "Original v1";
            string date = kind == "Package v1" ? $" · {next.Created:yyyy-MM-dd} UTC" : " · creation date unavailable";
            importNote.Text = $"{kind}{date}\nPhysical land · built-in base v1 · compatible\nOpen in this session · {next.Mode}. Opening replaces the current draft.";
            if (next.VisibleLand is Survey shown) importNote.Text += $"\n{shown.Id} · {shown.Width} × {shown.Rows} km · {shown.Sites.Length} sites · {shown.Routes.Length} corridors";
            if (verified != null)
                importNote.Text = $"Valley variant · verified parent {verified.Parent.VisibleLand!.Id}\nLock {verified.Plan.Anchor} · {verified.Plan.Edits.Length} edits · {ValleyFile.FirstEffect}\nOpen replaces both unsaved valley drafts. Save them first to keep them.";
            review.Visible = true;
            status.Text = "Verified. Review before opening.";
            cancelImport.GrabFocus();
        }
        catch (Exception ex)
        {
            if (ticket != request) return;
            string reason = open ? ex switch
            {
                FileNotFoundException or DirectoryNotFoundException => "File unavailable.",
                InvalidDataException when file.Text.Trim().EndsWith(".valley", StringComparison.OrdinalIgnoreCase)
                    && viewer != SurveyMode.WorldBuilder => "Choose World builder for valley files.",
                InvalidDataException => "Incompatible, incomplete or damaged survey.",
                _ => "Check the file format, access and required base content."
            } : blind ? "Check seed and preset." : ex.Message;
            Error(open ? $"Open failed. {reason} Keep the current survey and try a verified copy." : $"Generation failed. {reason}");
        }
    }

    private async Task SaveCopy()
    {
        if (saving || document == null || draftChanged || saveCopy.Disabled) return;
        var source = document;
        string folder = destination.Text.Trim(), name = SurveyPackage.SuggestName();
        long ticket = request;
        saving = true;
        saveCopy.Disabled = true;
        status.Text = "Saving a new copy…";
        try
        {
            if (!Path.IsPathFullyQualified(folder) || !Directory.Exists(folder)) throw new DirectoryNotFoundException();
            string path = Path.Combine(folder, name);
            await Task.Run(() => source.Save(path));
            if (ticket != request) return;
            file.Text = path;
            CancelPending();
            status.Text = $"Saved {name} in the selected folder." +
                (source.VisibleLand is { Start: null } ? " No connected start. Physical land is valid." : "");
        }
        catch (Exception)
        {
            if (ticket == request) Error("Save failed. Choose an existing writable folder with free space. The previous file is unchanged.");
        }
        finally
        {
            saving = false;
            if (GodotObject.IsInstanceValid(this) && IsInsideTree() && document != null && !draftChanged) saveCopy.Disabled = false;
        }
    }
}
