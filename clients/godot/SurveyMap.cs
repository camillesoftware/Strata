using Godot;
using System;
using Strata.Contracts;
using Strata.Simulation;

// Local projected coordinates are always measured in cells. Zoom crops the
// texture and never resamples a planet or changes the selected survey.
public partial class SurveyMap : Control
{
    private ImageTexture? terrain;
    private int columns = Grid.Width, rows = Grid.Rows;
    private int? routeStart, routeEnd;
    private WalkResult? route;
    public Footprint? Area { get; set; }
    public void ShowRoute(int? a, int? b, WalkResult? result)
    {
        routeStart = a; routeEnd = b; route = result; QueueRedraw();
    }
    public bool HasTerrain => terrain != null;
    public void ClearTerrain()
    {
        terrain?.Dispose();
        terrain = null;
        Area = null;
        ShowRoute(null, null, null);
        selected = 0;
        comparison = null;
        Zoom = 1;
        QueueRedraw();
    }
    private int selected;
    private int? comparison;
    public int Zoom { get; private set; } = 1;
    public Key CompareKey { get; set; } = Key.C;
    public Action<int, bool>? Inspect;
    private Rect2 box, source;

    public void LoadTerrain(Grid d, bool contrast, bool[]? changes = null)
    {
        if (columns != d.Columns || rows != d.RowCount)
        {
            terrain?.Dispose();
            terrain = null;
            columns = d.Columns; rows = d.RowCount;
        }
        byte[] rgb = new byte[d.Length * 3];
        for (int i = 0; i < d.Length; i++)
        {
            int x = i % columns, y = i / columns;
            float slope = Math.Clamp((d.Height[i] - d.Height[x == 0 ? i : i - 1]) / 130f, -.3f, .3f);
            float h = Math.Clamp(d.Height[i] / 1900f + slope, 0, 1);
            Color low = contrast ? new("9FA588") : new("586747");
            var c = low.Lerp(new Color("D7C3A9"), h);
            if (d.Water[i] is 1 or 2)
                c = (y % 6 == 0 && (x + y) % 11 < 7) ? new("427492") : new("183C53");
            else if (d.Water[i] >= 3) c = new("86CEFF");
            else if (d.Cost[i] == 0 && (x + y) % 4 < 2) c = new("282724");
            if (Area != null && !Area.Contains(i))
                c = (x + y) % 6 < 2 ? new("293445") : new("111C29");
            if (changes != null)
                c = changes[i] ? new Color("FFD572") : c.Darkened(.62f);
            rgb[i * 3] = (byte)c.R8;
            rgb[i * 3 + 1] = (byte)c.G8;
            rgb[i * 3 + 2] = (byte)c.B8;
        }
        using var image = Image.CreateFromData(columns, rows, false, Image.Format.Rgb8, rgb);
        if (terrain == null) terrain = ImageTexture.CreateFromImage(image);
        else terrain.Update(image);
        QueueRedraw();
    }

    public void Mark(int cell, int? pin)
    {
        selected = cell; comparison = pin;
        QueueRedraw();
    }

    public void Magnify(int factor)
    {
        Zoom = Math.Clamp(factor, 1, 8);
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("0C131B"));
        if (terrain == null) return;
        float aspect = columns / (float)rows;
        float w = Mathf.Min(Size.X - 8, aspect * (Size.Y - 8));
        if (w < 1) return;
        var size = new Vector2(w, w / aspect);
        box = new Rect2((Size - size) / 2, size);
        var full = new Vector2(columns, rows);
        var extent = full / Zoom;
        var center = new Vector2(selected % columns + .5f, selected / columns + .5f);
        source = new Rect2((center - extent / 2).Clamp(Vector2.Zero, full - extent), extent);
        DrawTextureRectRegion(terrain, box, source);
        DrawEvidence();
        void Marker(int cell, bool pin)
        {
            var p = new Vector2(cell % columns + .5f, cell / columns + .5f);
            if (!source.HasPoint(p)) return;
            p = box.Position + (p - source.Position) / extent * size;
            if (pin)
            {
                var mark = new Rect2(p - Vector2.One * 10, Vector2.One * 20);
                DrawRect(mark, Colors.Black, false, 5);
                DrawRect(mark, new Color("7EE3C7"), false, 3);
            }
            else
            {
                DrawCircle(p, 6, Colors.Black, false, 5, true);
                DrawCircle(p, 6, new Color("FFD072"), false, 3, true);
            }
        }
        if (comparison is int other) Marker(other, true);
        Marker(selected, false);
        if (HasFocus()) DrawRect(new Rect2(Vector2.Zero, Size).Grow(-2), Colors.White, false, 3);
    }

    internal Vector2 CellPoint(int cell)
    {
        var p = new Vector2(cell % columns + .5f, cell / columns + .5f);
        return box.Position + (p - source.Position) / source.Size * box.Size;
    }

    // Clip long sight lines at the viewport. A zoom crop has no authority
    // over path legality or the underlying endpoint coordinates.
    private bool ClipSegment(ref Vector2 a, ref Vector2 b)
    {
        var delta = b - a;
        float lo = 0, hi = 1;
        bool Edge(float p, float q)
        {
            if (p == 0) return q >= 0;
            if (p < 0) lo = Mathf.Max(lo, q / p);
            else hi = Mathf.Min(hi, q / p);
            return lo <= hi;
        }
        if (!Edge(-delta.X, a.X - box.Position.X) || !Edge(delta.X, box.End.X - a.X) ||
           !Edge(-delta.Y, a.Y - box.Position.Y) || !Edge(delta.Y, box.End.Y - a.Y)) return false;
        b = a + delta * hi; a += delta * lo;
        return true;
    }

    private void DrawEvidence()
    {
        if (routeStart is not int start || routeEnd is not int end) return;
        if (route is { State: Passage.Passable })
        {
            for (int pass = 0; pass < 2; pass++)
                for (int i = 1; i < route.Path.Length; i++)
                {
                    var a = CellPoint(route.Path[i - 1]); var b = CellPoint(route.Path[i]);
                    if (ClipSegment(ref a, ref b))
                        DrawLine(a, b, pass == 0 ? Colors.Black : new Color("7EE3C7"), pass == 0 ? 6 : 3, true);
                }
        }
        else if (start != end)
        {
            var a = CellPoint(start); var b = CellPoint(end);
            if (ClipSegment(ref a, ref b) && (b - a).LengthSquared() > .01f)
            {
                DrawDashedLine(a, b, Colors.Black, 5, 8);
                DrawDashedLine(a, b, new Color("FFD072"), 2, 8);
            }
        }
        void Tag(int i, string name, Color color)
        {
            var p = CellPoint(i);
            if (!box.HasPoint(p)) return;
            var anchor = p + new Vector2(name == "A" ? -15 : 15, name == "×" ? 18 : -18);
            anchor = anchor.Clamp(box.Position + new Vector2(12, 12), box.End - new Vector2(12, 12));
            DrawLine(p, anchor, Colors.Black, 4);
            DrawLine(p, anchor, color, 2);
            DrawCircle(anchor, 11, new Color("0C131B"));
            DrawCircle(anchor, 11, color, false, 1.5f, true);
            DrawString(GetThemeDefaultFont(), anchor + new Vector2(-10, 5), name, HorizontalAlignment.Center, 20, 15, color);
        }
        Tag(start, "A", Colors.White);
        Tag(end, "B", Colors.White);
        if (route?.Barrier is int obstruction) Tag(obstruction, "×", new Color("FFAA96"));
    }

    public override void _GuiInput(InputEvent input)
    {
        if (terrain == null) return;
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mouse && box.HasPoint(mouse.Position))
        {
            GrabFocus();
            var point = source.Position + (mouse.Position - box.Position) / box.Size * source.Size;
            Inspect?.Invoke(Math.Clamp((int)point.Y, 0, rows - 1) * columns + Math.Clamp((int)point.X, 0, columns - 1), mouse.ShiftPressed);
            AcceptEvent();
        }
        if (input is not InputEventKey { Pressed: true } key) return;
        int step = key.ShiftPressed ? 10 : 1, x = selected % columns, y = selected / columns;
        switch (key.Keycode)
        {
            case Key.Left: x -= step; break;
            case Key.Right: x += step; break;
            case Key.Up: y -= step; break;
            case Key.Down: y += step; break;
            case Key.Enter: case Key.KpEnter: break;
            default: if (key.Keycode != CompareKey) return; break;
        }
        Inspect?.Invoke(Math.Clamp(y, 0, rows - 1) * columns + Math.Clamp(x, 0, columns - 1), key.Keycode == CompareKey || key.ShiftPressed && key.Keycode == Key.Enter);
        AcceptEvent();
    }
}
