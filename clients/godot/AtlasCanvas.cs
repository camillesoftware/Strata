using Godot;
using Strata.Contracts;
using System;

public partial class AtlasCanvas : Control
{
    internal Action<int, bool>? Pick;
    internal Action? ScaleChanged;
    internal Func<int, string>? Hint;
    internal int Zoom { get; private set; } = 1;
    internal int Selected { get; private set; }
    internal int? Pin { get; private set; }
    internal bool Sites = true;
    private Survey? region;
    private Vector2 extent, start;
    private ImageTexture? texture;
    private bool panning;
    private Vector2 Crop => extent / Zoom;
    private Rect2 Box
    {
        get
        {
            var size = extent * Math.Min(Size.X / extent.X, Size.Y / extent.Y);
            return new((Size - size) / 2, size);
        }
    }
    private Vector2 Centre(int i) => new(i % (int)extent.X + .5f, i / (int)extent.X + .5f);
    internal Vector2 Screen(int i) => Box.Position + (Centre(i) - start) / Crop * Box.Size;
    private void CentreAt(Vector2 p) => start = (p - Crop / 2).Clamp(Vector2.Zero, extent - Crop);
    internal void ShowImage(Image image, Survey? land, bool reset)
    {
        if (reset || texture == null)
        {
            ClearImage();
            texture = ImageTexture.CreateFromImage(image);
            extent = image.GetSize();
            region = land;
        }
        else texture.Update(image);
        QueueRedraw();
    }
    internal void ClearImage()
    {
        texture?.Dispose();
        texture = null; region = null; panning = false;
        Selected = 0; Pin = null; Zoom = 1; start = Vector2.Zero;
        QueueRedraw();
    }
    public override void _ExitTree() => ClearImage();
    internal void Select(int i, bool pin)
    {
        if (texture == null) return;
        if (pin) Pin = Pin == i ? null : i;
        else Selected = i;
        if (!new Rect2(start, Crop).HasPoint(Centre(i))) CentreAt(Centre(i));
        QueueRedraw();
    }
    internal void ScaleTo(int value, Vector2? cursor = null)
    {
        if (texture == null) return;
        Vector2 ratio = cursor is Vector2 at ? (at - Box.Position) / Box.Size : Vector2.One / 2;
        Vector2 anchor = cursor == null ? Centre(Selected) : start + ratio * Crop;
        Zoom = Math.Clamp(value, 1, 16);
        start = (anchor - ratio * Crop).Clamp(Vector2.Zero, extent - Crop);
        ScaleChanged?.Invoke();
        QueueRedraw();
    }
    internal int Hit(Vector2 at)
    {
        if (texture == null || !Box.HasPoint(at)) return -1;
        var pos = start + (at - Box.Position) / Box.Size * Crop;
        int i = Math.Clamp((int)pos.Y, 0, (int)extent.Y - 1) * (int)extent.X + Math.Clamp((int)pos.X, 0, (int)extent.X - 1);
        if (Sites && region != null)
        {
            float best = 49;
            foreach (var site in region.Sites)
            {
                var p = Screen(site.Cell);
                float dist = p.DistanceSquaredTo(at);
                if (Box.HasPoint(p) && dist < best) { i = site.Cell; best = dist; }
            }
        }
        return i;
    }
    public override string _GetTooltip(Vector2 atPosition)
    {
        int i = Hit(atPosition);
        return i < 0 ? "" : Hint?.Invoke(i) ?? "";
    }
    public override void _GuiInput(InputEvent input)
    {
        if (texture == null) return;
        if (input is InputEventMouseMotion motion && panning)
        {
            if ((motion.ButtonMask & MouseButtonMask.Right) == 0) { panning = false; return; }
            start = (start - motion.Relative / Box.Size * Crop).Clamp(Vector2.Zero, extent - Crop);
            QueueRedraw(); AcceptEvent(); return;
        }
        if (input is InputEventMouseButton mouse)
        {
            if (mouse.ButtonIndex == MouseButton.Right) { panning = mouse.Pressed; AcceptEvent(); return; }
            int i = Hit(mouse.Position);
            if (!mouse.Pressed || i < 0) return;
            if (mouse.ButtonIndex == MouseButton.Left)
            {
                GrabFocus(); Pick?.Invoke(i, mouse.ShiftPressed);
            }
            else if (mouse.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
                ScaleTo(mouse.ButtonIndex == MouseButton.WheelUp ? Zoom * 2 : Zoom / 2, mouse.Position);
            else return;
            AcceptEvent();
        }
        if (input is not InputEventKey { Pressed: true } key) return;
        int step = key.ShiftPressed ? 10 : 1;
        Vector2 p = Centre(Selected);
        switch (key.Keycode)
        {
            case Key.Up: p.Y -= step; break;
            case Key.Down: p.Y += step; break;
            case Key.Left: p.X -= step; break;
            case Key.Right: p.X += step; break;
            case Key.C: Pick?.Invoke(Selected, true); AcceptEvent(); return;
            case Key.Equal: case Key.Plus: ScaleTo(Zoom * 2); AcceptEvent(); return;
            case Key.Minus: ScaleTo(Zoom / 2); AcceptEvent(); return;
            default: return;
        }
        p = p.Clamp(Vector2.Zero, extent - Vector2.One * .5f);
        Pick?.Invoke((int)p.X + (int)p.Y * (int)extent.X, false);
        AcceptEvent();
    }

    public override void _Draw()
    {
        if (texture == null || Size.X < 1 || Size.Y < 1) return;
        var box = Box;
        DrawTextureRectRegion(texture, box, new(start, Crop));
        if (region == null)
        {
            var tint = new Color(1, 1, 1, .13f);
            for (int n = 1; n < 12; n++)
            {
                float x = box.Position.X + (n * extent.X / 12 - start.X) / Crop.X * box.Size.X;
                if (x > box.Position.X && x < box.End.X) DrawLine(new(x, box.Position.Y), new(x, box.End.Y), tint);
                if (n > 5) continue;
                float y = box.Position.Y + (n * extent.Y / 6 - start.Y) / Crop.Y * box.Size.Y;
                if (y > box.Position.Y && y < box.End.Y) DrawLine(new(box.Position.X, y), new(box.End.X, y), tint, n == 3 ? 2 : 1);
            }
        }
        else if (Sites)
        {
            foreach (var site in region.Sites)
            {
                var p = Screen(site.Cell);
                if (!box.HasPoint(p)) continue;
                DrawCircle(p, 6, new("142331"));
                DrawCircle(p, 4, new("FFF4CF"));
                DrawCircle(p, 2, new("384C40"));
            }
        }
        if (Pin is int other && box.HasPoint(Screen(other)))
        {
            var r = new Rect2(Screen(other) - Vector2.One * 9, Vector2.One * 18);
            DrawRect(r, Colors.Black, false, 5); DrawRect(r, new("88FFE8"), false, 3);
        }
        var point = Screen(Selected);
        if (box.HasPoint(point))
        {
            DrawCircle(point, 10, Colors.Black, false, 5, true);
            DrawCircle(point, 10, new("FFD26E"), false, 3, true);
            DrawCircle(point, 2, Colors.White);
        }
        if (HasFocus()) DrawRect(box.Grow(-1), new("7EE3C7"), false, 2);
    }
}
