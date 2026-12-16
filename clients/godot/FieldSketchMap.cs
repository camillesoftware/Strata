using System;
using Godot;
using Strata.Simulation;

// Draw only the same visited points used by the numbered text and citation list.
internal partial class FieldSketchMap : Control
{
    private FieldSketch? view;

    public override void _Ready()
    {
        Resized += QueueRedraw;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void ShowSketch(FieldSketch? sketch)
    {
        view = sketch;
        Visible = sketch != null;
        AccessibilityName = sketch?.MapLabel ?? "";
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (view == null || Size.X <= 0) return;
        var ink = new Color("10252b");
        var water = new Color("78d9eb");
        var soil = new Color("dfb780");
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("223b34"));
        var font = GetThemeDefaultFont();
        int height = GetThemeDefaultFontSize();
        float radius = Math.Max(14, height * .68f);
        var previous = Vector2.Zero;
        for (int i = 0; i < view.Points.Length; i++)
        {
            var p = view.Points[i];
            var at = new Vector2(Size.X * p.X / 100, Size.Y * p.Y / 100);
            if (view.FollowsWater)
            {
                if (i == 0) DrawCircle(at, radius + 6, water);
                else
                {
                    var bend = new Vector2(at.X * .42f + previous.X * .58f, at.Y);
                    DrawPolyline([previous, bend, at], water, 9, true);
                    DrawPolyline([previous, bend, at], new Color("307a8d"), 3, true);
                }
            }
            else if (i < 2)
            {
                for (int row = -3; row <= 3; row++)
                {
                    var offset = at + new Vector2(row * 8, 0);
                    DrawLine(offset + new Vector2(-9, 35), offset + new Vector2(9, -35),
                        i == 0 ? soil : ink, i == 0 ? 3 : 6, true);
                }
            }
            else
            {
                for (int stone = -3; stone <= 3; stone++)
                    DrawCircle(at + new Vector2(stone % 2 * 4, stone * 12), 6, new Color("c7c8b2"));
            }
            previous = at;
        }
        for (int i = 0; i < view.Points.Length; i++)
        {
            var p = view.Points[i];
            var at = new Vector2(Size.X * p.X / 100, Size.Y * p.Y / 100);
            DrawCircle(at, radius, new Color("ffe5a6"));
            DrawString(font, at + new Vector2(-radius, height * .33f), (i + 1).ToString(),
                HorizontalAlignment.Center, radius * 2, height, ink);
        }
    }
}
