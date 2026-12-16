using Godot;
using Strata.Simulation;
using System;
using System.Diagnostics;
using static SurveyChecks;

public partial class SurveyView
{
    // Dedicated process with fresh, generated terrain and no player save.
    private async void RenderTrial()
    {
        try
        {
            Require(DisplayServer.GetName() != "headless", "A rendered window is required.");
            GetWindow().Borderless = true;
            GetWindow().Size = new Vector2I(1920, 1080);
            GD.Print($"RENDER_DEVICE {RenderingServer.GetVideoAdapterName()} {OS.GetProcessorName()}");
            await ExploreLand();
            Require(ValleyLand != null && residentSetup.Visible, "No trial survey.");
            residentSetup.Visible = false;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            Require(map.IsVisibleInTree(), "Survey hidden.");
            var times = new double[100];
            for (int i = 0; i < times.Length; i++)
            {
                long start = Stopwatch.GetTimestamp();
                Inspect(i * 787 % ValleyLand!.Data.Length, false);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
            Array.Sort(times);
            GD.Print($"RENDER_INSPECT100 post_draw_p95_ms={times[94]:F3} median_ms={(times[49]+times[50])/2:F3}");
            StartDistrict(null);
            var run = district!;
            var p = run.Plan;
            Require(streets.IsVisibleInTree(), "Hidden district.");
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GD.Print($"RENDER_START {GetWindow().Size} {streets.Size}");
            Require(GetWindow().Size == new Vector2I(1920, 1080), "Expected a 1920 × 1080 render surface.");
            streets.ToggleRecording();
            int phase = 0, frames = 0;
            var clock = Stopwatch.StartNew();
            double next = 0;
            while (streets.Recording)
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                frames++;
                double time = clock.Elapsed.TotalSeconds;
                Require(time < 630, "Recorder timed out.");
                if (time < next || streets.Walking || !streets.Recording) continue;
                next = time + .45;
                switch (phase++ % 10)
                {
                    case 0: streets.WalkTo(p.Shop); break;
                    case 1: QuickAct(DistrictAction.Read); break;
                    case 2: streets.WalkTo(p.Landing); break;
                    case 3: QuickAct(DistrictAction.Examine); break;
                    case 4: streets.WalkTo(p.Chamber); break;
                    case 5: QuickAct(DistrictAction.Enter); break;
                    case 6: QuickAct(DistrictAction.Examine); break;
                    case 7: QuickAct(DistrictAction.Leave); break;
                    case 8: streets.WalkTo(p.Home); break;
                    case 9: QuickAct(DistrictAction.Examine); break;
                }
                if (phase % 50 == 0) GD.Print($"RENDER_PROGRESS seconds={time:F1} phases={phase} frames={frames}");
            }
            GD.Print($"RENDER_END frames={frames} · {lifeRate.Text}");
            Require(run.View.Crossings >= 2 && !lifeRate.Text.StartsWith("Incomplete") && frames > 0, "Incomplete trial.");
            GetTree().Quit();
        }
        catch (Exception e) { GD.PrintErr(e); GetTree().Quit(1); }
    }
}
