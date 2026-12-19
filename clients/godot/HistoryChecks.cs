using System;
using System.IO;
using System.Linq;
using Godot;
using Strata.Contracts;
using Strata.Simulation;
using static SurveyChecks;

public partial class SurveyView
{
    private async System.Threading.Tasks.Task CheckExplorer(string folder)
    {
        Require(residentSetup.Visible && originMap.HasTerrain && !dawnButton.Disabled, "Starting map unavailable.");
        var land = ValleyLand!;
        int i = land.Sites.Last(site => land.Data.Cost[site.Cell] > 0).Cell;
        ChooseOrigin(i);
        Require(chosenOrigin == i && originText.Text.Contains($"cell {i} "), "Start marker did not move.");
        for (int layout = 0; layout < 3; layout++)
        {
            lifeLayout.Select(layout);
            lifeSeason.Select(layout == 0 ? 0 : layout + 1);
            StartDistrict(null);
            Require(acceptedNature?.Plan.Cell == i && residentActive, "Wrong home region.");
            var run = district!;
            using var art = new BankArt(districtSetup, localScene).Paint(run.View);
            Require(art.SavePng(Path.Combine(folder, $"bank-{layout}.png")) == Godot.Error.Ok, "Landscape export failed.");
            var p = run.Plan;
            streets.WalkTo(new(6, 0));
            Require(run.View.Steps == 0 && !streets.Walking, "Walked onto water.");
            streets.WalkTo(new(10, 0));
            Require(streets.Walking && run.View.Steps == 1, "Distant walk did not start.");
            streets.StopWalking();
            streets.AdvanceWalk(.3);
            Require(run.View.Steps == 1 && !streets.Walking, "Interrupted walk continued.");
            streets.WalkTo(new(10, 0));
            for (int j = 0; j < 24; j++) streets.AdvanceWalk(.3);
            int count = 9 + Math.Abs(p.Home.Y - p.Landing.Y) + p.Landing.Y;
            Require(run.View.Position == new Street(10, 0) && run.View.Steps == count && run.View.Minute == count * 3 &&
                run.View.Crossings == 1 && !run.View.KnowsSite && !streets.Walking, "Route, time or discovery changed.");
            streets.WalkTo(p.Home);
            for (int j = 0; j < 24; j++) streets.AdvanceWalk(.3);
            Require(run.View.Position == p.Home && run.View.Crossings == 2, "Could not walk back over the bridge.");
            LeaveDistrict();
            StartDistrict(lifeArchive[^1]);
            Require(district!.View.Steps == count * 2 && !streets.Walking, "Walk did not resume cleanly.");
            LeaveDistrict();
        }
        lifeLayout.Select(0);
        lifeSeason.Select(0);
        CheckLocalStory(folder);
        await CheckResidentAccess();
        ClearHistory();
        SyncHistory();
        GD.Print("EXPLORER starting region, all three walks, stop, return and resume");
    }

    private async System.Threading.Tasks.Task CheckResidentAccess()
    {
        percent = 200; contrast = true; Style();
        streets.ReducedMotion = true;
        lifeSound.Select(0);
        StartDistrict(null);
        lifeKeys.Text = "ILKJ"; SetLifeKeys();
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        streets.GrabFocus();
        var run = district!;
        Require(streets.Size.X > 0 && streets.Size.Y > 0 && streets.IsVisibleInTree() &&
            lifeLegend.Text.Contains("I L K J") && !lifeLegend.Text.Contains("sanctuary"), "Starting legend or map failed.");
        void East(string caption)
        {
            using var key = new InputEventKey { Pressed = true, Keycode = Key.L };
            streets._GuiInput(key); key.Pressed = false; streets._GuiInput(key);
            streets.AdvanceWalk(.30);
            Require(lifeHere.Text.Contains("Footsteps") && lifeHere.Text.Contains(caption) && !districtAudio.Playing,
                $"Expected {caption} at {run.View.Position}, got {lifeHere.Text}");
        }
        East("wind"); East("wind"); East("hammer");
        QuickAct(DistrictAction.Enter);
        Require(run.View.Inside && streets.HasFocus() && lifeHere.Text.Contains("chime"), "Shop focus or caption failed.");
        QuickAct(DistrictAction.Read);
        QuickAct(DistrictAction.Leave);
        Require(!run.View.Inside && streets.HasFocus(), "Street focus lost.");
        QuickAct(DistrictAction.Work);
        Require(lifeHere.Text.Contains("Tools") && !districtAudio.Playing, "Work cue failed.");
        QuickAct(DistrictAction.WaitHour);
        Require(lifeHere.Text.Contains("Weather") && !districtAudio.Playing, "Weather cue failed.");
        East("quiet mooring");
        QuickAct(DistrictAction.Examine);
        East("water");
        for (int i = 0; i < 5; i++) East("wind");
        Require(run.View.Position == run.Plan.Chamber && lifeLegend.Text.Contains("sanctuary"), "Chamber location missing.");
        var journal = targets.OfType<Button>().Single(b => b.Text == "Journal and attributes");
        journal.EmitSignal(Button.SignalName.Pressed);
        Require(lifeJournal.IsVisibleInTree() && lifeJournal.Text.Contains("Day 1 order") &&
            lifeJournal.Text.Contains("Foundation marked"), "Dated evidence missing from journal.");
        journal.EmitSignal(Button.SignalName.Pressed);
        lifeKeys.Text = "WDSA"; SetLifeKeys();
        LeaveDistrict();
        percent = 100; contrast = false; streets.ReducedMotion = false; Style();
        GD.Print("RESIDENT_ACCESS 200% remapped keyboard, high contrast, muted captions, reduced motion, focus and journal");
    }

    private void CheckLocalStory(string folder)
    {
        StartDistrict(null);
        var run = district!;
        streets.Size = new Vector2(520, 280);
        void Press(string label)
        {
            var button = choices.FirstOrDefault(c => c.button.Visible && c.button.Text.StartsWith(label, StringComparison.Ordinal)).button;
            Require(button != null, $"Missing {label} at {run.View.Place} · {localReply.Text}");
            button!.EmitSignal(Button.SignalName.Pressed);
        }
        void Point(int x, int y, bool look = false)
        {
            float scale = Math.Min(streets.Size.X / 520, streets.Size.Y / 280);
            streets.PointAt(streets.Size / 2 + new Vector2(x - 260, y - 140) * scale, look);
            for (int j = 0; j < 24; j++) streets.AdvanceWalk(.3);
        }
        void Room(string name)
        {
            using var art = new BankArt(districtSetup, localScene).Paint(run.View);
            Require(art.SavePng(Path.Combine(folder, name + ".png")) == Godot.Error.Ok, "Could not capture room.");
        }
        Press("Look around");
        Require(localReply.Text.Contains("garden") && run.View.Minute == 0, "Free look failed");
        Point(180, 120, true);
        Require(localReply.Text.Contains("shop") && run.View.Steps == 0, "Look moved resident");
        Press("Enter house");
        Room("kitchen");
        int before = run.View.Minute;
        Point(283, 197);
        Require(streets.RoomFeet.DistanceTo(new(283, 197)) < 1 && run.View.Minute == before, "Indoor walk charged street time.");
        Point(260, 242, true);
        Require(run.View.Inside && run.View.Minute == before, "Looking at exit forced travel.");
        Point(371, 192);
        Require(run.View.Inside && localReply.Text.Contains("lid"), "Chest inspection failed");
        Point(316, 123);
        Require(conversing && localReply.Text.Contains("Mira"), "Mira missing");
        Press("Ask about the bell");
        Point(260, 242);
        Require(!run.View.Inside && run.Scene.Bell == BellStage.Missing, "Door or bell failed");
        Point(100, 205); Press("Search the garden");
        Point(232, 134); Press("Ask about the bell");
        Point(435, 56); Press("Ask about the bell");
        Require(run.Scene.Bell == BellStage.Found, "Speech bubbles or clues failed");
        Point(180, 115); Press("Enter shop");
        Room("shop");
        Point(201, 138);
        Require(localReply.Text.Contains("ink"), "Shop desk unavailable");
        Press("Talk to Tavi"); Press("Buy a spare"); Press("End conversation"); Press("Leave");
        Point(435, 56); Press("Exchange bells");
        Point(60, 118); Press("Enter house"); Press("Talk to Mira"); Press("Give Mira");
        Require(run.Scene.Bell == BellStage.Replaced && run.View.Coins == 9 && lifeJournal.Text.Contains("Returned the brass bell"), "Lost ending");
        LeaveDistrict();
        GD.Print("LOCAL_STORY map inspection, kitchen, garden, four conversations, shop and reunion");
    }

    private async System.Threading.Tasks.Task CheckWorldAtlas(string folder)
    {
        worldOnly = true;
        PickMode(SurveyMode.WorldBuilder);
        await ReturnToAtlas();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Require(relief != null && atlasScreen.Visible && !workshopScreen.Visible && !explore.Visible && !lifeHome.Visible, atlasStatus.Text);
        var world = relief!;
        Require(world.Points[globalIndex] == world.Planet.Sample(WorldRelief.At(globalIndex)) &&
            world.Points[world.Summit].Height > 0 && world.Points[world.Trench].Height < 0, "Wrong global samples");
        using (var image = world.Render(null, "Relief"))
            Require(image.SavePng(Path.Combine(folder, "planet.png")) == Godot.Error.Ok, "Map export failed");
        Require(!localScale && globe.Size.X > 0 && globe.Size.Y > 0, "Global map not visible");
        int initial = globalIndex;
        OpenVillages();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Require(villageScreen.Visible && !atlasScreen.Visible && Town.Name == "Heatherwood" &&
            villageTitle.Text.Contains("14 occupied homes") && Town.Population == 56, "Wrong Edrin snapshot.");
        CheckFarmAndHome();
        using (var roof = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = villagePlan.Centre(1) })
            villagePlan._GuiInput(roof);
        Require(villagePlan.Chosen == 1 && dwelling.Selected == 1, "Roof hit and building list disagree.");
        using (var nextHouse = new InputEventKey { Pressed = true, Keycode = Key.Right })
            villagePlan._GuiInput(nextHouse);
        Require(villagePlan.Chosen == 2 && houseInfo.Text.Contains("Built", StringComparison.OrdinalIgnoreCase), "Keyboard house selection failed.");
        SetVillageYear(1,Town.Name);
        Require(Town.Name == "Heatherwood" && Page.Year == 185, "Lost the village between examples.");
        NextRepository();
        Require(holding.Visible && shelfText.Text.Length > 0, "Repository unavailable.");
        CloseVillages();
        Require(atlasScreen.Visible && globalIndex == initial && !villageScreen.Visible, "Village inspection moved the planet.");
        GD.Print("VILLAGES_OK Edrin, three examples, roof selection, keyboard, archive, return");
        void ClickCell(int i, bool pin = false)
        {
            using var click = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = globe.Screen(i), ShiftPressed = pin };
            globe._GuiInput(click);
        }
        ClickCell(world.Trench);
        Require(globalIndex == world.Trench && featureText.Text.Contains("Ocean"), "Ocean click failed");
        ClickCell(world.Summit, true);
        Require(globe.Pin == world.Summit && comparisonText.Text.Contains("Elevation"), "Comparison failed");
        ClickCell(initial);
        globe.ScaleTo(4);
        Require(globe.Hit(globe.Screen(initial)) == initial && globalIndex == initial, "Zoom lost selection");
        atlasSeed.Text = "invalid";
        ApplyWorldSettings();
        Require(relief == world && atlasStatus.Text.Contains("seed"), "Invalid seed changed world");
        atlasSeed.Text = "5062";
        await SurveySelection();
        Require(localScale && region?.Center == Strata.Core.Geography.Normalize(WorldRelief.At(initial)) && globe.Pin == null, atlasStatus.Text);
        var s = region!;
        using (var image = world.Render(s, "Biome"))
            Require(image.SavePng(Path.Combine(folder, "region.png")) == Godot.Error.Ok, "Region export failed");
        foreach (var layer in RegionLayers) { lens = layer; RefreshAtlasImage(false); }
        Require(s.Data.Geology != null && landscapePicker.Visible, "Missing regional landforms.");
        int swamp = landscapePicker.GetItemIndex(100 + (int)Wetland.Swamp);
        Require(swamp > 0, "Missing swamp in the reference rift.");
        FindLandscape(swamp);
        Require(lens == "Wetlands" && s.Data.Geology!.Wet[regionIndex] == Wetland.Swamp &&
            measurements.Text.Contains("Forested swamp"), "Wetland lookup failed.");
        int valley = landscapePicker.GetItemIndex(1 + (int)Landform.RiftValley);
        FindLandscape(valley);
        Require(lens == "Landforms" && s.Data.Geology!.Form[regionIndex] == Landform.RiftValley, "Valley lookup failed.");
        globe.ScaleTo(1);
        using (var image = world.Render(s, "Landforms"))
            Require(image.SavePng(Path.Combine(folder, "landforms.png")) == Godot.Error.Ok, "Landform export failed.");
        using (var image = world.Render(s, "Wetlands"))
            Require(image.SavePng(Path.Combine(folder, "wetlands.png")) == Godot.Error.Ok, "Wetlands export failed.");
        CheckPlantAtlas(folder);
        lens = "Relief";
        RefreshAtlasImage(false);
        Require(s.Sites.Length > 0, "Expected a populated site list in the reference rift");
        ClickCell(s.Sites[0].Cell);
        Require(regionIndex == s.Sites[0].Cell && featureText.Text.Contains("Score"), "Site selection failed");
        siteToggle.EmitSignal(Button.SignalName.Pressed);
        int channel = Array.FindIndex(s.Data.Water, v => v == 4);
        Require(channel >= 0, "Reference rift has no rivers");
        ClickCell(channel);
        Require(regionIndex == channel && placeName.Text == "River", "Hydrology click failed");
        if (s.Data.Down[channel] >= 0)
        {
            downstream.EmitSignal(Button.SignalName.Pressed);
            Require(regionIndex == s.Data.Down[channel], "Downstream went to wrong cell");
        }
        FindFeature(true);
        Require(globe.Zoom == 4 && s.Data.Water[regionIndex] == 4 && lens == "Water", "River focus failed");
        if (!findDeposit.Disabled)
        {
            FindFeature(false);
            Require(s.Data.Mineral[regionIndex] > 0 && lens == "Deposits", "Deposit lookup failed");
        }
        GoWorkshop();
        Require(ValleyLand == s && selected == regionIndex && !lifeHome.Visible && !explore.Visible && district == null, "Workshop handoff or observer lock failed");
        await ReturnToAtlas();
        ShowAtlasScale(false);
        InspectAtlas(world.Trench, false);
        await SurveySelection();
        Require(region != s && reviewPreview.Visible, "New preview did not stay separate");
        ReviewPreview();
        Require(pending == preview && review.Visible && ValleyLand == s, "Preview replaced existing land");
        CancelImport();
        await ReturnToAtlas();
        Require(localScale && region != s && ValleyLand == s && reviewPreview.Visible, "Lost preview or active land on return");
        GoWorkshop();
        PickMode(SurveyMode.Discovery);
        Require(relief == null && region == null && !atlasEntry.Visible && measurements.Text == "" &&
            stand == null && trials.Count == 0 && plantNames.Text == "" && plantLocal.Text == "" &&
            villageBook == null && villagePlan.Ward == null && shelfText.Text == "", "Concealed map retained");
        GD.Print("STRATA_ATLAS_OK planet, regional layers, sites, river, zoom, pin, workshop and concealment");
    }

    private async void HistorySmoke(string folder)
    {
        try
        {
            await ExploreLand();
            await CheckExplorer(folder);
            Require(historyHome.Visible && ValleyLand != null, "History did not open.");
            historyContent.Visible = naturePanel.Visible = true;
            naturalFolder.Text = folder;
            climate["shift"].Text = "180";
            StartNature();
            Require(nature != null, natureMessage.Text);
            nature!.Advance(203);
            nature.Play(360,16);
            var timedSave = SaveNatural(false);
            await SaveNatural(true);
            await timedSave;
            Require(!nature.Playing && nature.State.Day == 203, "Manual pause ignored during timed save.");
            Require(lastSaved == 203, natureRecovery.Text);
            File.WriteAllText(Path.Combine(folder, "interrupted.natural"), "partial");
            nature.Advance(360);
            DrawNature();
            Require(nature.State.Shifted && natureReadout.Text.Contains("Former outlet"), "Missing former bank.");
            Require(natureLedger.Text.Contains("Wild plants through day 360"), "Missing annual plant account.");
            monthRow.Select(1); InspectLife();
            Require(natureLedger.Text.Contains("begins after 90 days"), "Future plant measurements in month two.");
            monthRow.Select(11); InspectLife();
            string expected = nature.HistoryHash();
            await ScanNatural();
            Require(naturalList.Count == 1 && natureRecovery.Text.Contains("157 days"), natureRecovery.Text);
            ResumeNatural();
            Require(nature.State.Day == 203, "Failed to resume prior season.");
            nature.Advance(360);
            Require(nature.HistoryHash() == expected, "Season diverged.");
            climate["shift"].Text = "0"; natureSource.Select(2);
            StartNature();
            Require(natureLedger.Text == "" && monthRow.ItemCount == 0, "New trial retained earlier ledger.");
            nature!.Advance(18000, 16); AdoptNature(nature);
            Require(CurrentWorld.NaturalYears == 50, "Lost natural years.");
            ShowHistoryPage(1);
            CheckFounders();
            founderPerson.Select(1);
            PreviewFounders(false);
            founderAdopt.EmitSignal(Button.SignalName.Pressed);
            Require(CurrentCommunity.Potters == 1, "Potter did not carry into trade.");
            ShowHistoryPage(2); CheckSettlements();
            ShowHistoryPage(3); CheckTeaching();
            ShowHistoryPage(4); CheckBranches();
            ShowHistoryPage(6); CheckExperiments();
            CheckDetail();
            CheckLives();
            var present = CurrentPresent;
            Require(present.NaturalDays == 18000 && present.HumanYear == 21 && present.CraftSave.Length > 10, "Lost history context.");
            GD.Print($"HISTORY {present.NaturalDays} H{present.HumanYear} · {present.Residents} residents · {present.Maker}");
            await CheckReuse(folder);
            PickMode(SurveyMode.Discovery);
            Require(!historyHome.Visible && !lifeHome.Visible && acceptedNature == null && acceptedCraft == null &&
                naturalList.Count == 0 && historyLine.Text == "", "History survived concealment.");
            await CheckWorldAtlas(folder);
            await CheckExplorerMap();
            GD.Print("STRATA_HISTORY_OK");
            GetTree().Quit();
        }
        catch (Exception ex) { GD.PushError(ex.ToString()); GetTree().Quit(1); }
    }
}
