using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using Strata.Simulation;

// Only projected observations, local geometry and presentation choices enter this control.
public partial class DistrictMap : Control
{
    public Action<DistrictAction>? MoveRequested;
    public Action<string>? Report;
    public Key[] Keys = [Key.W, Key.D, Key.S, Key.A];
    private ResidentFrame? frame;
    private LifeSettings rules = new();
    private DistrictPlan plan = new(0);
    private bool highContrast, fullHd;
    private readonly List<double> intervals = [];
    private readonly Stopwatch recording = new();
    private double last;
    private int initialSteps, initialCrossings, interactions;
    private float Unit => Math.Min(Size.X / DistrictPlan.Width, Size.Y / DistrictPlan.Height);
    private Vector2 Corner => (Size - new Vector2(DistrictPlan.Width, DistrictPlan.Height) * Unit) / 2;
    private Vector2 Centre(Street p) => Corner + new Vector2(p.X + .5f, p.Y + .5f) * Unit;
    private DistrictScenery scenery;
    private ImageTexture? painting;
    private Street previous;
    private Street? destination;
    private DistrictAction? held, queued;
    private Street approach;
    private DistrictAction facing = DistrictAction.South;
    private double remaining;
    private const double StepSeconds = .25;
    public bool ReducedMotion { get; set; }
    public Action<string>? TravelNotice;
    internal bool Walking => destination != null || held != null || queued != null;
    internal void StopWalking()
    {
        roomDirection = Vector2.Zero;
        roomTarget = roomFeet;
        pace = 0;
        speakOnArrival = false;
        destination = null;
        held = queued = null;
        QueueRedraw();
    }
    internal void ResetWalk()
    {
        StopWalking();
        frame = null;
        remaining = 0;
        facing = DistrictAction.South;
        painting?.Dispose();
        painting = null;
    }
    public override void _ExitTree() => ResetWalk();
    internal void ShowDistrict(ResidentFrame current, LifeSettings settings, bool contrast, DistrictScenery scene)
    {
        bool repaint = frame == null || rules != settings || scenery != scene ||
            frame.KnowsSite != current.KnowsSite || frame.SeesRuins != current.SeesRuins ||
            frame.Inside != current.Inside || current.Inside && frame.LocalStock != current.LocalStock;
        if (frame != null && current.Position != frame.Position)
        {
            previous = frame.Position;
            facing = current.Position.X > previous.X ? DistrictAction.East : current.Position.X < previous.X ?
                DistrictAction.West : current.Position.Y > previous.Y ? DistrictAction.South : DistrictAction.North;
            remaining = StepSeconds;
        }
        if (frame?.Inside != current.Inside)
        {
            roomFeet = roomTarget = new(260, 160);
            remaining = 0;
        }
        if (current.Position == destination || current.Inside || current.Ending != LifeEnding.Playing) StopWalking();
        frame = current;
        rules = settings;
        scenery = scene;
        plan = new(settings.Layout);
        highContrast = contrast;
        if (repaint)
        {
            using var image = new BankArt(settings, scene).Paint(current);
            if (painting == null) painting = ImageTexture.CreateFromImage(image);
            else painting.Update(image);
        }
        AccessibilityDescription = $"{frame.Place} · {frame.Position.X},{frame.Position.Y} · {frame.Description}";
        QueueRedraw();
    }
    public void CountInteraction() { if (recording.IsRunning) interactions++; }
    internal bool Recording => recording.IsRunning;
    public void ToggleRecording()
    {
        if (frame == null) return;
        if (recording.IsRunning) { StopRecording(); return; }
        initialSteps = frame.Steps; initialCrossings = frame.Crossings;
        interactions = 0; last = 0; intervals.Clear(); fullHd = true;
        recording.Restart();
        Report?.Invoke("Recording 10 minutes. Walk across the bridge and interact repeatedly at 1920 × 1080.");
    }
    public void StopRecording()
    {
        if (!recording.IsRunning || frame == null) return;
        recording.Stop();
        if (intervals.Count == 0) { Report?.Invoke("No frames recorded."); return; }
        intervals.Sort();
        double p95 = intervals[(int)Math.Ceiling(intervals.Count * .95) - 1], fps = intervals.Count * 1000 / last;
        int steps = frame.Steps - initialSteps, crossings = frame.Crossings - initialCrossings;
        bool valid = fullHd && last >= 600000 && crossings > 0 && interactions > 1 && steps > 1;
        Report?.Invoke($"{(valid ? fps >= 60 && p95 <= 16.7 ? "Met target" : "Below target" : "Incomplete trial")} · " +
            $"{last / 1000:F1} s · {fps:F2} fps · p95 {p95:F2} ms · 1080p throughout {fullHd} · {steps} steps · {crossings} crossings · {interactions} interactions");
    }
    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        AdvanceWalk(delta);
        if (!recording.IsRunning) return;
        double ms = recording.Elapsed.TotalMilliseconds;
        if (ms <= last) return;
        intervals.Add(ms - last); last = ms;
        fullHd &= GetWindow().Size == new Vector2I(1920, 1080) && DisplayServer.GetName() != "headless";
        if (ms >= 600000) StopRecording();
    }
    // Only the public street plan is used for directions. The simulation approves each leg.
    internal void WalkTo(Street target, bool speak = false)
    {
        StopWalking();
        if (frame == null || frame.Inside || frame.Ending != LifeEnding.Playing) return;
        if (!plan.Open(target))
        {
            if (target.X == 6) TravelNotice?.Invoke("Water blocks that point. Choose the bridge or a place on the far bank.");
            return;
        }
        if (target == frame.Position) return;
        speakOnArrival = speak;
        approach = frame.Position;
        destination = target;
        if (remaining <= 0) WalkLeg();
    }

    private void WalkLeg()
    {
        if (frame == null) return;
        Street p = frame.Position;
        DistrictAction? next = queued ?? held;
        queued = null;
        if (destination is Street target)
        {
            // The plank bridge is the sole crossing. Approach on the current bank.
            bool across = p.X < 6 && target.X >= 6 || p.X > 6 && target.X <= 6;
            int x = across ? (p.X < 6 ? 5 : 7) : target.X;
            int y = across ? plan.Landing.Y : target.Y;
            // Interleave north/south and east/west travel to follow the bearing on land.
            if (p.X == 6 || p == new Street(x, y))
            {
                next = target.X > p.X ? DistrictAction.East : DistrictAction.West;
                approach = p.Step(next.Value);
            }
            else
            {
                int dx = Math.Abs(x - approach.X), dy = Math.Abs(y - approach.Y);
                bool horizontal = p.X != x && (p.Y == y ||
                    (2 * Math.Abs(p.X - approach.X) + 1) * dy <= (2 * Math.Abs(p.Y - approach.Y) + 1) * dx);
                next = horizontal ? (p.X < x ? DistrictAction.East : DistrictAction.West)
                    : (p.Y < y ? DistrictAction.South : DistrictAction.North);
            }
        }
        if (next == null) return;
        bool greet = speakOnArrival && p.Step(next.Value) == destination;
        MoveRequested?.Invoke(next.Value);
        if (greet && frame.Position != p) Talk?.Invoke();
        if (frame.Position == p) StopWalking();
    }

    internal void AdvanceWalk(double delta)
    {
        if (frame is { Inside: true })
        {
            if (roomDirection != Vector2.Zero) roomTarget = FloorPoint(roomFeet + roomDirection * 22);
            if (roomFeet == roomTarget) return;
            var before = roomFeet;
            roomFeet = ReducedMotion && roomDirection == Vector2.Zero ? roomTarget : roomFeet.MoveToward(roomTarget, 125 * (float)delta);
            var diff = roomFeet - before;
            facing = Math.Abs(diff.X) > Math.Abs(diff.Y) ?
                diff.X > 0 ? DistrictAction.East : DistrictAction.West :
                diff.Y > 0 ? DistrictAction.South : DistrictAction.North;
            pace = roomFeet == roomTarget || ReducedMotion ? 0 : (pace + diff.Length() / 32) % 1;
            QueueRedraw();
            return;
        }
        if (remaining > 0)
        {
            remaining = Math.Max(0, remaining - delta);
            QueueRedraw();
        }
        if (remaining <= 0 && Walking) WalkLeg();
    }

    internal Action<string>? InteriorHit;
    internal Action<Street>? LookAt;
    internal Action? Talk;
    private bool speakOnArrival;
    // Room distances are visual only. A trip across the rug is not a 200 m street leg.
    private Vector2 roomFeet = new(260, 160), roomTarget = new(260, 160);
    private Vector2 roomDirection;
    private float pace;
    internal Vector2 RoomFeet => roomFeet;
    private Vector2 FloorPoint(Vector2 target)
    {
        // Keep the actor on the open floor between the furnishings.
        if (frame?.Position == plan.Chamber) return target.Clamp(new Vector2(128, 140), new(392, 223));
        if (frame?.Position == plan.Shop) return target.Clamp(new Vector2(237, 113), new(294, 226));
        return target.Clamp(new Vector2(229, 117), new(301, 226));
    }
    private (Street point, string label) Hit(Vector2 cursor)
    {
        Vector2 pos = (cursor - Corner) / Unit * BankArt.Unit;
        bool In(int x, int y, int w, int h) => new Rect2(x,y,w,h).HasPoint(pos);
        bool Around(Street place, int x, int y, int w, int h) => In(place.X * 40 + 20 + x, place.Y * 40 + 20 + y, w,h);
        var p = new Street(Mathf.FloorToInt(pos.X / 40), Mathf.FloorToInt(pos.Y / 40));
        if (frame == null) return (p, "");
        if (frame.Inside)
        {
            Street here = frame.Position;
            if (In(224, 228, 72, 40)) return (here, "Exit");
            if (here == plan.Chamber) return (here, pos.Y < 115 ? "Stone shelves" : "Cracked floor");
            if (In(299, 90, 35, 56)) return (here, "Talk");
            if (here == plan.Home)
                return (here, In(80, 80, 78, 95) ? "Bed" : In(215, 16, 90, 68) ? "Hearth" :
                    In(140, 150, 90, 65) ? "Table" : In(330, 163, 83, 56) ? "Cedar chest" : "Look around");
            return (here, In(115, 110, 114, 62) ? "Writing desk" : In(70, 15, 380, 72) ? "Shelves" :
                In(350, 163, 77, 52) || In(123, 174, 62, 45) ? "Crates" : In(306, 120, 106, 51) ? "Counter" : "Look around");
        }
        if (Around(plan.Shop,-26,-37,21,49)) return (plan.Shop,"Talk");
        if (Around(plan.Landing,2,-38,21,49)) return (plan.Landing,"Talk");
        if (Around(plan.Orchard,5,-35,21,49)) return (plan.Orchard,"Talk");
        if (Around(plan.Home,-22,-43,44,42)) return (plan.Home,"Home");
        if (Around(plan.Shop,-22,-43,44,42)) return (plan.Shop,"Shop");
        if (frame.KnowsSite && Around(plan.Chamber,-22,-40,44,44)) return (plan.Chamber,"Sanctuary");
        if (Around(plan.Garden,-28,-20,78,49)) return (plan.Garden,"Kitchen garden");
        if (Around(plan.Lookout,-19,-55,41,62)) return (plan.Lookout,"Flood lookout");
        if (In(389, 0, 131, 99)) return (plan.Orchard, "Pear orchard");
        return (p, "");
    }

    public override string _GetTooltip(Vector2 atPosition)
    {
        if (frame == null || Unit <= 0) return "";
        var hit = Hit(atPosition);
        return frame.Inside ? hit.label == "Exit" ? "Leave · 5 min" : hit.label : hit.label == "" ? "Right-click to look" :
            $"{hit.label}  ·  Right-click to look";
    }

    internal void PointAt(Vector2 cursor, bool inspect)
    {
        if (frame == null || Unit <= 0) return;
        var (target, label) = Hit(cursor);
        StopWalking();
        if (frame.Inside)
        {
            if (label == "Talk") Talk?.Invoke();
            else InteriorHit?.Invoke(inspect && label == "Exit" ? "Door" : label);
            if (!inspect && label != "Exit" && frame is { Inside: true, Ending: LifeEnding.Playing })
                roomTarget = FloorPoint((cursor - Corner) / Unit * BankArt.Unit);
            return;
        }
        if (inspect) { LookAt?.Invoke(target); return; }
        if (target == frame.Position)
        {
            if (label == "Talk") Talk?.Invoke();
            else LookAt?.Invoke(target);
            return;
        }
        WalkTo(target, label == "Talk");
    }

    public override void _GuiInput(InputEvent input)
    {
        if (frame == null || Unit <= 0) return;
        if (input is InputEventKey key)
        {
            if (key.Keycode == Key.Escape && key.Pressed) { StopWalking(); AcceptEvent(); return; }
            int index = Array.IndexOf(Keys, key.Keycode);
            if (index < 0) return;
            AcceptEvent();
            if (key.Echo) return;
            if (frame.Inside)
            {
                if (frame.Ending != LifeEnding.Playing) return;
                var vector = index switch { 0 => Vector2.Up, 1 => Vector2.Right, 2 => Vector2.Down, _ => Vector2.Left };
                if (key.Pressed)
                {
                    roomDirection = vector;
                    roomTarget = FloorPoint(roomFeet + vector * 14);
                }
                else if (roomDirection == vector) roomDirection = Vector2.Zero;
                return;
            }
            var direction = (DistrictAction)index;
            if (!key.Pressed) { if (held == direction) held = null; return; }
            StopWalking();
            held = direction;
            if (remaining <= 0) WalkLeg();
            else queued = direction;
        }
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } click)
        {
            GrabFocus();
            AcceptEvent();
            PointAt(click.Position, click.ButtonIndex == MouseButton.Right);
        }
    }
    public override void _Notification(int what)
    {
        if (what == NotificationWMWindowFocusOut || what == NotificationFocusExit) StopWalking();
    }

    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero, Size), new("0C131B"));
        if (frame == null || painting == null || Unit <= 0) return;
        DrawTextureRect(painting, new(Corner, new Vector2(DistrictPlan.Width, DistrictPlan.Height) * Unit), false);
        if (destination is Street target)
        {
            DrawCircle(Centre(target), Unit * .23f, Colors.Black, false, 5);
            DrawCircle(Centre(target), Unit * .23f, new Color("FFDC71"), false, 3);
        }
        float progress = ReducedMotion ? 1 : 1 - (float)(remaining / StepSeconds);
        Vector2 player = frame.Inside ? Corner + roomFeet * (Unit / BankArt.Unit) : Centre(previous).Lerp(Centre(frame.Position), progress);
        if (!frame.Inside) player.Y = Math.Max(Corner.Y + Unit * .96f, player.Y + Unit * .21f);
        DrawWalker(player, frame.Inside ? pace : progress);
        if (HasFocus()) DrawRect(new Rect2(Vector2.Zero, Size).Grow(-2), Colors.White, false, 2);
    }

    private void DrawWalker(Vector2 feet, float progress)
    {
        float scale = Unit / BankArt.Unit;
        int stride = (int)Math.Round(2 * Math.Sin(progress * Math.Tau));
        float face = facing == DistrictAction.West ? -1 : 1;
        var ink = new Color("182334");
        var coat = new Color(highContrast ? "FFFFFF" : "42F0DD");
        var scarf = new Color("FF6846");
        var skin = new Color("FFCC86");
        bool back = facing == DistrictAction.North;
        void Pixel(int x, int y, int w, int h, Color color)
        {
            var pos = feet + new Vector2(face < 0 ? -x - w : x, y - Math.Abs(stride) / 2) * scale;
            DrawRect(new Rect2(pos, new Vector2(w, h) * scale + Vector2.One * .4f), color);
        }
        DrawCircle(feet + Vector2.Up * scale * 3, scale * 7, ink);
        DrawCircle(feet + Vector2.Up * scale * 3, scale * 7, Colors.White, false, 2);
        Pixel(-5 - stride, -7, 4, 7, ink); Pixel(1 + stride, -7, 4, 7, ink);
        Pixel(-7, -16, 14, 11, ink); Pixel(-5, -15, 10, 8, coat);
        Pixel(-6, -10, 11, 2, new Color("136278"));
        Pixel(-7, -19, 14, 5, ink); Pixel(-6, -18, 12, 3, scarf);
        Pixel(-7, -26, 14, 9, ink); Pixel(-5, -28, 10, 3, ink);
        Pixel(-5, -24, 10, 6, back ? new Color("663D32") : skin);
        Pixel(-5, -26, 10, 3, new Color("994D36"));
        if (!back) {
            if (facing == DistrictAction.South) Pixel(-3, -22, 2, 2, ink);
            Pixel(3, -22, 2, 2, ink);
        }
        Pixel(-7, -13 + stride, 3, 4, skin); Pixel(4, -13 - stride, 3, 4, skin);
        Pixel(-4, -36, 8, 2, ink); Pixel(-3, -34, 6, 2, ink);
        Pixel(-3, -36, 6, 1, GoldColor); Pixel(-1, -35, 2, 2, GoldColor);
    }
    private static readonly Color GoldColor = new("FFEC8D");
}
