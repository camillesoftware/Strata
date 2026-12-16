using Godot;

public partial class VillagePlan
{
    // Explorer passes screen coordinates relative to the map, not planet coordinates.
    // This keeps the final 2 m tile and furniture transforms close to the origin.
    private static Vector2 DetailOrigin(VillageFields layout, Vector2 centreOnScreen, float pixelsPerMetre)
        => centreOnScreen - layout.Bounds.GetCenter() * pixelsPerMetre;

    internal (int district, int building, int plot, int fixture, int garden) HitDetail(
        VillageTown town, VillageFields layout, Vector2 centreOnScreen, float pixelsPerMetre,
        Vector2 cursor, bool roofOff)
    {
        if (!(pixelsPerMetre > 0)) return (-1,-1,-1,-1,-1);
        Vector2 point = (cursor - DetailOrigin(layout,centreOnScreen,pixelsPerMetre)) / pixelsPerMetre;
        if (!layout.Bounds.HasPoint(point)) return (-1,-1,-1,-1,-1);
        for (int d = 0; d < layout.Districts.Length; d++)
        {
            var district = layout.Districts[d];
            if (!district.HasPoint(point)) continue;
            var local = (point - district.Position) / 2;
            var ward = town.Districts[d];
            for (int n = 0; n < ward.Buildings.Length; n++)
            {
                var b = ward.Buildings[n];
                if (!b.Area.HasPoint(local)) continue;
                int fixture = roofOff ? HitInterior(b,b.Area,local) : -1;
                return (d,n,-1,fixture,-1);
            }
            for (int n = 0; n < ward.Gardens.Length; n++)
            {
                var g = ward.Gardens[n];
                if (new Rect2(g[0],g[1],g[2],g[3]).HasPoint(local)) return (d,-1,-1,-1,n);
            }
            return (d,-1,-1,-1,-1);
        }
        for (int n = 0; n < layout.Plots.Length; n++)
            if (layout.Plots[n].HasPoint(point) &&
                (layout.Recorded == null || Geometry2D.IsPointInPolygon(point,layout.Recorded.Shapes[n])))
                return (-1,-1,n,-1,-1);
        return (-1,-1,-1,-1,-1);
    }

    internal void DrawDetail(VillageTown town, VillageFields layout, Vector2 centreOnScreen, float pixelsPerMetre,
        int selectedDistrict, int selectedBuilding, int selectedPlot, int selectedFixture, bool roofOff,
        int selectedGarden = -1)
    {
        if (!(pixelsPerMetre > 0)) return;
        var origin = DetailOrigin(layout,centreOnScreen,pixelsPerMetre);
        var view = new Rect2(-origin / pixelsPerMetre, Size / pixelsPerMetre);
        if (!layout.RenderBounds.Intersects(view)) return;
        int savedFixture = InteriorSelection;
        try
        {
            DrawSetTransform(origin, 0, Vector2.One * pixelsPerMetre);
            if (layout.Recorded is { } farm)
                DrawRecorded(town,layout,farm,view,pixelsPerMetre,selectedPlot);
            else DrawFarmland(town,layout,view,pixelsPerMetre,selectedPlot,true);
            for (int i = 0; i < layout.Districts.Length; i++)
            {
                var district = layout.Districts[i];
                if (!district.Grow(4).Intersects(view)) continue;
                DrawSetTransform(origin + district.Position * pixelsPerMetre, 0, Vector2.One * (2*pixelsPerMetre));
                var tiles = new Rect2((view.Position-district.Position)/2, view.Size/2);
                bool selected = i == selectedDistrict;
                DrawWard(town.Districts[i], selected ? selectedBuilding : -1, roofOff, pixelsPerMetre < 2.5f,
                    tiles, pixelsPerMetre, selected ? selectedFixture : -1);
                if (selected && (uint)selectedGarden < town.Districts[i].Gardens.Length)
                {
                    var g = town.Districts[i].Gardens[selectedGarden];
                    HighlightDetail(new Rect2(g[0], g[1], g[2], g[3]),pixelsPerMetre);
                }
            }
        }
        finally
        {
            InteriorSelection = savedFixture;
            DrawSetTransform(Vector2.Zero);
        }
    }

    private void HighlightDetail(Rect2 box, float pixelsPerMetre)
    {
        // The active transform is in 2 m tiles. Keep both strokes legible at every zoom.
        float pixel = .5f/pixelsPerMetre;
        var margin = box.Grow(2*pixel);
        DrawRect(margin,new("15252A"),false,4*pixel);
        DrawRect(margin,Contrast ? Colors.White : new("FFEF93"),false,2*pixel);
    }
}
