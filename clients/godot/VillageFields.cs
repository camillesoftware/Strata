using Godot;
using System;
using System.Linq;

internal sealed record VillageFarm(string Source, int Demand, int Food, int Harvest, int Imports, int Exports,
    int Worked, int Resting, int Needed, VillagePlot[] Plots);
internal sealed record VillagePlot(int Cell, string Crop, string House, int Workers, int Area, int Harvest)
{
    public string Label => Crop switch { "Dairy" => "Pasture", "Fruit" => "Orchard", "Untended" => "Untended orchard", _ => Crop };
}

// Equal-area diagram in metres. Surveyed cell IDs remain the location of record.
// Allocate the village first. Leave a headland between the crops and the lanes.
internal sealed partial class VillageFields
{
    internal readonly Rect2[] Plots, Districts;
    internal readonly Rect2 Bounds;
    internal const float Fill = .966f;
    public VillageFields(VillageTown town, int surveyWidth=0, Strata.Contracts.Survey? survey=null)
    {
        var plots = town.Farm.Plots;
        Plots = new Rect2[plots.Length];
        Districts = new Rect2[town.Districts.Length];
        int across = (int)Math.Ceiling(Math.Sqrt(Districts.Length));
        int down = (Districts.Length + across - 1) / across;
        float width = across * 152, height = down * 80;
        for (int i = 0; i < Districts.Length; i++)
            Districts[i] = new(4 + 152 * (i % across), 4 + 80 * (i / across), 144, 72);

        if (surveyWidth > 0 && plots.All(p => p.Cell >= 0))
        {
            Recorded = new RecordedFarmland(town, surveyWidth, survey, Districts, Plots);
            Bounds = Recorded.Extents;
            return;
        }

        // Recursive bisection conserves worked area even for the last narrow strip.
        float Area(int i) => plots[i].Area / (Fill * Fill);
        void Parcel(int[] ids, Rect2 box)
        {
            if (ids.Length == 1)
            {
                Plots[ids[0]] = new(box.Position + box.Size * ((1-Fill)/2), box.Size * Fill);
                return;
            }
            bool vertical = box.Size.X > box.Size.Y;
            float total = ids.Sum(Area), part = Area(ids[0]);
            int n = 1;
            while (n < ids.Length - 1 && part + Area(ids[n]) * .5f < total * .5f) part += Area(ids[n++]);
            var a = vertical ? new Vector2(box.Size.X * part/total, box.Size.Y) :
                               new Vector2(box.Size.X, box.Size.Y * part/total);
            var shift = vertical ? new Vector2(a.X, 0) : new Vector2(0, a.Y);
            Parcel(ids[..n], new(box.Position, a));
            Parcel(ids[n..], new(box.Position + shift, box.Size - shift));
        }

        var ids = Enumerable.Range(0, plots.Length).OrderBy(i => plots[i].Cell).ToArray();
        float ideal = MathF.Sqrt((width * height + ids.Sum(Area)) * 1.96f);
        float left = 0, right = width;
        int first = 0;
        while (first < ids.Length)
        {
            // Avoid a last pair of strips that pushes a small village far off centre.
            if (first >= 2)
            {
                float next = right-left + (Area(ids[first]) +
                    (first+1 < ids.Length ? Area(ids[first+1]) : 0))/height;
                if (Math.Abs(ideal - (right-left)) < Math.Abs(ideal-next)) break;
            }
            int i = ids[first++];
            float w = Area(i) / height;
            bool west = -left <= right - width;
            Parcel([i], new(west ? left-w : right, 0, w, height));
            if (west) left -= w; else right += w;
        }
        float top = 0, bottom = height;
        if (first < ids.Length)
        {
            int[] rest = ids[first..];
            float sum = rest.Sum(Area), north = 0;
            int n = 0;
            while (n < rest.Length && (n == 0 || north + Area(rest[n]) * .5f < sum/2))
                north += Area(rest[n++]);
            top = -north / (right-left);
            Parcel(rest[..n], new(left, top, right-left, -top));
            if (n < rest.Length)
            {
                float h = rest[n..].Sum(Area) / (right-left);
                bottom += h;
                Parcel(rest[n..], new(left, height, right-left, h));
            }
        }
        Bounds = new Rect2(left, top, right-left, bottom-top).Grow(Math.Max(6, (right-left) * .025f));
    }
}

public partial class VillagePlan
{
    internal VillageTown? Settlement;
    internal VillageFields? Fields;
    internal int District, SelectedPlot = -1;
    internal static Color CropColour(string crop) => new(crop switch
    {
        "Wheat" => "DDB660", "Barley" => "CA914F", "Millet" => "C28744",
        "Oats" => "C8BC76", "Rye" => "C2A758", "Beans" => "7EAB5E",
        "Fruit" => "719049", "Untended" => "68744A", "Dairy" => "91AE65",
        "Fallow" => "967453", _ => "C49A58"
    });

    private void DrawCountryside()
    {
        var area = ViewArea;
        DrawSetTransform(-area.Position * ScaleMetres, 0, Vector2.One * ScaleMetres);
        DrawFarmland(Settlement!,Fields!,area,ScaleMetres,Mode == VillageMode.Fields ? SelectedPlot : -1,false);
    }

    private void DrawFarmland(VillageTown town, VillageFields fields, Rect2 area, float pixelsPerMetre,
        int selectedPlot, bool explorer)
    {
        bool distant = explorer && pixelsPerMetre < .65f;
        var land = explorer ? fields.Bounds : area;
        DrawRect(land,new("819051"));
        var rng = new Random(town.Cell);
        float R() => (float)rng.NextDouble();
        var woods = fields.Bounds.Grow(125);
        var visible = area.Grow(11);
        for (int i = 0; !distant && i < 1150; i++)
        {
            var p = woods.Position + woods.Size * new Vector2(R(),R());
            float r = 2 + 5 * R();
            if (!visible.HasPoint(p) || explorer && !land.Grow(-1.5f*r).HasPoint(p)) continue;
            if (fields.Districts.Any(d=>d.Grow(1.5f*r).HasPoint(p))) continue;
            DrawCircle(p, r*1.5f, new("485D303D"));
            if (i % 2 == 0)
            {
                DrawCircle(p, r*.9f, new("385D39"));
                DrawCircle(p-new Vector2(.14f,.14f)*r, r*.7f, new("50814B"));
            }
        }
        // Dirt access tracks run between plots. They do not change the food account.
        foreach (var plot in fields.Plots)
        {
            if (!area.Intersects(plot.Grow(6))) continue;
            var margin = plot.Size * (.5f/VillageFields.Fill - .5f);
            var route = new Rect2(plot.Position-margin,plot.Size+2*margin);
            DrawRect(route, new("AE985F"), false, 2.4f);
            DrawRect(route, new("CCAF75"), false, 1.35f);
        }
        for (int i = 0; i < fields.Plots.Length; i++)
        {
            var box = fields.Plots[i];
            if (!area.Intersects(box)) continue;
            var plot = town.Farm.Plots[i];
            DrawRect(box.Grow(.65f), new("424B2B"));
            rng = new Random(town.Cell + 317*i);
            DrawRect(box, CropColour(plot.Crop).Darkened(.12f*R()));
            bool vertical = box.Size.Y > box.Size.X;
            if (R()<.25f) vertical = !vertical;
            float w = vertical ? box.Size.X : box.Size.Y, h = vertical ? box.Size.Y : box.Size.X;
            Vector2 At(float x,float y) => box.Position + (vertical ? new Vector2(x,y) : new Vector2(y,x));
            bool orchard = plot.Crop is "Fruit" or "Untended";
            float spacing = Math.Max(orchard ? 6 : 1.8f, (orchard ? 6 : 3.6f) / pixelsPerMetre);
            if (plot.Crop != "Dairy")
            {
                float minX = vertical ? visible.Position.X - box.Position.X : visible.Position.Y - box.Position.Y;
                float maxX = minX + (vertical ? visible.Size.X : visible.Size.Y);
                for (float x = spacing*.5f; x < w; x+=spacing)
                {
                    if (x < minX || x > maxX) continue;
                    DrawLine(At(x,0), At(x,h), new("573C224A"), spacing*.34f);
                    if (!orchard || distant) continue;
                    float r = Math.Min(2.3f, spacing*.34f);
                    for (float y = spacing*.5f; y < h; y += spacing)
                    {
                        if (!visible.HasPoint(At(x,y))) continue;
                        DrawCircle(At(x,y),r,new("304E30"));
                        DrawCircle(At(x,y)-Vector2.One*r*.18f,r*.76f,new("648C43"));
                    }
                }
            }
            if (distant) continue;
            for (int k = 0; k < 28; k++)
                DrawCircle(At(R()*w,R()*h), Math.Min(w*.04f, .3f + R()*1.9f), new("EEE49042"));
            DrawRect(box, new("4D522F"), false, Math.Max(.3f,1/pixelsPerMetre));
            for (float x = 1; x < w; x += 3+R()*9)
            {
                if (R() < .45f) continue;
                float y = R() < .5f ? 0 : h;
                var point = At(x,y);
                float radius = 1 + R()*2.4f;
                if (!visible.HasPoint(point)) continue;
                DrawCircle(point,radius,new("324F31"));
                DrawCircle(point-Vector2.One*radius*.18f,radius*.79f,new("688440"));
            }
        }
        if ((uint)selectedPlot < fields.Plots.Length)
        {
            var selected = fields.Plots[selectedPlot];
            DrawRect(selected, new("222820"), false, 5/pixelsPerMetre);
            DrawRect(selected, Contrast ? Colors.White : new("FFF3B6"), false, 2.4f/pixelsPerMetre);
        }
    }

    private void DrawScale()
    {
        float metres = Mode == VillageMode.Inside ? 1 : Mode == VillageMode.Fields && ScaleMetres < 1.6f ? 100 : 10;
        float length = metres * ScaleMetres;
        while (length > Size.X * .27f) { length *= .5f; metres *= .5f; }
        var p = new Vector2(18, Size.Y - 17);
        DrawRect(new(p - new Vector2(9,16), new Vector2(length+80,26)), new("122222E6"));
        DrawLine(p,p+new Vector2(length,0),Colors.White,2);
        foreach (float x in new[]{0f,length})
            DrawLine(p+new Vector2(x,-6),p+new Vector2(x,2),Colors.White,2);
        DrawString(GetThemeDefaultFont(),p+new Vector2(length+8,2),$"{metres:g} m",fontSize:14);
    }
}
