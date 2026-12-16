using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

internal sealed record VillageBook(int Seed, VillageYear[] Years);
internal sealed record VillageYear(int Year, VillageTown[] Towns);
internal sealed record VillageTown(string Name, int Cell, int Population, VillageWard[] Districts, VillageFarm Farm);
internal enum VillageMode { Village, Fields, Inside }
internal sealed record VillageWard(string Name, string Form, VillageHouse[] Buildings, int[][] Paths, int[][] Gardens);
internal sealed record VillageHouse(string Id, string Name, string Kind, string Material,
    int X, int Y, int W, int H, int Door, int Built, int Condition, bool Occupied, string[] Residents, string[] Records, int Demand)
{
    public Rect2 Area => new(X, Y, W, H);
    public string Label => Name == Kind || Name.Length == 0 ? Kind : $"{Name} · {Kind}";
}

// A district uses the recorded local grid. No simulated roads, houses or
// residents are added by this renderer. The foliage is illustrative.
public partial class VillagePlan : Control
{
    internal VillageWard? Ward;
    internal int Chosen;
    internal Action<int>? Pick;
    internal bool Contrast;
    internal VillageMode Mode;
    internal bool Cutaway;
    internal Action<int>? PickPlot, PickWard, PickItem;
    internal Action? OpenHouse;
    private Rect2 FocusArea
    {
        get
        {
            if (Mode == VillageMode.Fields) return Fields!.Bounds;
            var d = Fields!.Districts[District];
            if (Mode != VillageMode.Inside) return d.Grow(9);
            var b = Ward!.Buildings[Chosen].Area;
            return new Rect2(d.Position+b.Position*2,b.Size*2).Grow(1.15f);
        }
    }
    private float ScaleMetres
    {
        get
        {
            var target = FocusArea.Size;
            return Math.Min(Size.X/target.X, Size.Y/target.Y);
        }
    }
    private Rect2 ViewArea => new(FocusArea.GetCenter()-Size/(2*ScaleMetres),Size/ScaleMetres);
    private float Unit => ScaleMetres*2;
    private Vector2 Origin => (Fields!.Districts[District].Position-ViewArea.Position)*ScaleMetres;
    private Vector2 Metres(Vector2 p) => ViewArea.Position + p / ScaleMetres;
    internal Vector2 PlotCentre(int i) => (Fields!.Plots[i].GetCenter()-ViewArea.Position)*ScaleMetres;
    internal Vector2 Centre(int i) => Origin + Ward!.Buildings[i].Area.GetCenter() * Unit;
    private static Vector2 Tile(int n) => new(n % 72 + .5f, n / 72 + .5f);
    private int Hit(Vector2 p) => Ward == null || Unit <= 0 ? -1 :
        Array.FindIndex(Ward.Buildings, b => b.Area.HasPoint((p - Origin) / Unit));
    public override string _GetTooltip(Vector2 p)
    {
        if (Ward == null || Fields == null || Unit <= 0) return "";
        if (Mode == VillageMode.Inside)
        {
            var b = Ward.Buildings[Chosen];
            int i = HitInterior(b,b.Area,(p-Origin)/Unit);
            return i < 0 ? "" : InteriorItems(b)[i];
        }
        int plot = Array.FindIndex(Fields.Plots, a => a.HasPoint(Metres(p)));
        if (plot >= 0)
        {
            var f = Settlement!.Farm.Plots[plot];
            return $"{f.Label} · {f.Area/10000.0:0.##} ha · {f.Harvest} rations";
        }
        if (Mode == VillageMode.Fields)
        {
            int d = Array.FindIndex(Fields.Districts, a => a.HasPoint(Metres(p)));
            return d < 0 ? "" : Settlement!.Districts[d].Name;
        }
        int house = Hit(p);
        if (house >= 0) return Ward.Buildings[house].Label;
        foreach (var g in Ward.Gardens)
            if (new Rect2(g[0],g[1],g[2],g[3]).HasPoint((p-Origin)/Unit))
                return $"Kitchen garden · {4*g[2]*g[3]} m² · excluded from field harvest";
        return "";
    }
    public override void _GuiInput(InputEvent input)
    {
        if (Ward == null || Fields == null || Unit <= 0) return;
        int i;
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
        {
            GrabFocus();
            if (Mode == VillageMode.Inside)
            {
                var b = Ward.Buildings[Chosen];
                i = HitInterior(b, b.Area, (click.Position-Origin)/Unit);
                if (i >= 0) PickItem?.Invoke(i);
                AcceptEvent(); return;
            }
            int field = Array.FindIndex(Fields.Plots, a => a.HasPoint(Metres(click.Position)));
            if (field >= 0) { PickPlot?.Invoke(field); AcceptEvent(); return; }
            if (Mode == VillageMode.Fields)
            {
                int d = Array.FindIndex(Fields.Districts, a => a.HasPoint(Metres(click.Position)));
                if (d >= 0) PickWard?.Invoke(d);
                AcceptEvent(); return;
            }
            i = Hit(click.Position);
            if (i < 0) return;
            Pick?.Invoke(i);
            if (click.DoubleClick && CanOpen(Ward.Buildings[i])) OpenHouse?.Invoke();
            AcceptEvent(); return;
        }
        else if (input is InputEventKey { Pressed: true } key)
        {
            if (key.Keycode is Key.Enter or Key.KpEnter && Mode == VillageMode.Village)
            { OpenHouse?.Invoke(); AcceptEvent(); return; }
            var (n, current) = Mode switch
            {
                VillageMode.Fields => (Fields.Plots.Length, SelectedPlot),
                VillageMode.Inside => (InteriorItems(Ward.Buildings[Chosen]).Length, InteriorSelection),
                _ => (Ward.Buildings.Length, Chosen)
            };
            if (n == 0) return;
            i = key.Keycode switch
            {
                Key.Home => 0, Key.End => n - 1,
                Key.Right or Key.Down => (current + 1) % n, Key.Left or Key.Up => (current + n - 1) % n,
                _ => -1
            };
            if (i < 0) return;
        }
        else return;
        AcceptEvent();
        if (Mode == VillageMode.Fields) PickPlot?.Invoke(i);
        else if (Mode == VillageMode.Inside) PickItem?.Invoke(i);
        else Pick?.Invoke(i);
    }

    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero, Size), new("0E211F"));
        if (Ward == null || Fields == null || Unit <= 0) return;
        DrawCountryside();
        for (int d = 0; d < Fields.Districts.Length; d++)
        {
            if (d != District && Mode != VillageMode.Fields) continue;
            var start = (Fields.Districts[d].Position-ViewArea.Position)*ScaleMetres;
            DrawSetTransform(start, 0, Vector2.One*Unit);
            DrawWard(Settlement!.Districts[d], Mode == VillageMode.Village ? Chosen : -1,
                Cutaway && Mode == VillageMode.Village, Mode == VillageMode.Fields);
        }
        DrawSetTransform(Vector2.Zero);
        if (Mode == VillageMode.Inside)
        {
            DrawRect(new(Vector2.Zero, Size),new("1120209C"));
            DrawSetTransform(Origin, 0, Vector2.One*Unit);
            var b = Ward.Buildings[Chosen];
            if (b.Door >= 0) DrawLine(Tile(b.Door).Clamp(b.Area.Position,b.Area.End),Tile(b.Door),new("D6B37C"),.54f);
            DrawInterior(b,b.Area,true);
            DrawSetTransform(Vector2.Zero);
        }
        DrawScale();
        DrawRect(new Rect2(Vector2.Zero, Size).Grow(-1), HasFocus()?Colors.White:new("182D2D"),false,2);
    }

    private void DrawWard(VillageWard ward, int selected, bool cutaway, bool overview,
        Rect2? view = null, float pixelsPerMetre = 0, int selectedFixture = -1)
    {
        bool explorer = view.HasValue;
        bool small = explorer && pixelsPerMetre < 1.2f;
        var bounds = new Rect2(0,0,72,36);
        var visible = view?.Grow(1.5f) ?? bounds.Grow(4);
        DrawRect(bounds, new("8B9756"));
        var lanes = new HashSet<int>(ward.Paths.SelectMany(path => path));
        if (!small) DrawWardFoliage(ward, lanes, visible, overview);
        foreach (var g in ward.Gardens)
        {
            var plot = new Rect2(g[0],g[1],g[2],g[3]);
            if (!visible.Intersects(plot)) continue;
            if (small)
            {
                DrawRect(plot,new("62723B"));
                continue;
            }
            DrawRect(plot, new("704C31"));
            for (float x = g[0]+.4f; x < g[0]+g[2]-.1f; x += .62f)
            for (float y = g[1]+.4f; y < g[1]+g[3]-.1f; y += .58f)
            {
                var p = new Vector2(x,y);
                DrawCircle(p, .24f, new("435C2F"));
                DrawCircle(p-Vector2.One*.055f,.175f, x<plot.GetCenter().X ? new("93B154") : new("B6C274"));
            }
            DrawRect(plot,new("523C24"),false,.09f);
        }
        foreach (var n in lanes)
        {
            Vector2 end = Tile(n);
            if (!visible.Grow(2.5f).HasPoint(end)) continue;
            Vector2 offset = n%72 == 0 ? Vector2.Left : n%72 == 71 ? Vector2.Right :
                n/72 == 0 ? Vector2.Up : n/72 == 35 ? Vector2.Down : Vector2.Zero;
            if (offset != Vector2.Zero) DrawLine(end,end+offset*2.5f,new("D6B37C"),.57f);
        }
        foreach (var path in ward.Paths)
            if (visible.HasPoint(Tile(path[0]))) DrawLine(Tile(path[0]), Tile(path[1]), new("D6B37C"), .57f);
        for (int n = 0; n < ward.Buildings.Length; n++)
        {
            var b = ward.Buildings[n];
            if (!visible.Intersects(b.Area)) continue;
            bool open = cutaway && CanOpen(b);
            if (small && !open)
            {
                Color tone = b.Condition <= 0 || !b.Occupied ? new("877D64") :
                    b.Kind == "Home" ? new("AE673E") : new("3C6469");
                DrawRect(b.Area,tone);
                if (pixelsPerMetre >= .5f)
                    DrawRect(new Rect2(b.Area.Position,b.Area.Size * new Vector2(1,.42f)),tone.Lightened(.3f));
                continue;
            }
            if (!open || !explorer) Roof(b);
            if (!open) continue;
            if (explorer)
            {
                var door = Tile(b.Door);
                DrawLine(door.Clamp(b.Area.Position,b.Area.End),door,new("D6B37C"),.54f);
                DrawRect(new Rect2(b.Area.Position + new Vector2(.14f,.17f),b.Area.Size),new("282B2080"));
            }
            if (explorer) InteriorSelection = n == selected ? selectedFixture : -1;
            DrawInterior(b,b.Area,explorer && (pixelsPerMetre >= 8 || InteriorSelection >= 0));
        }
        if ((uint)selected < ward.Buildings.Length)
        {
            var box = ward.Buildings[selected].Area;
            if (explorer) { HighlightDetail(box,pixelsPerMetre); return; }
            box = box.Grow(.2f);
            DrawRect(box,new("15252A"),false,.4f);
            DrawRect(box,Contrast?Colors.White:new("FFEF93"),false,.21f);
        }
    }

    private void DrawWardFoliage(VillageWard ward, HashSet<int> lanes, Rect2 visible, bool overview)
    {
        var rng = new Random(105);
        float R() => (float)rng.NextDouble();
        var reserved = new List<Rect2>();
        foreach (var b in ward.Buildings) reserved.Add(b.Area.Grow(.55f));
        foreach (var plot in ward.Gardens) reserved.Add(new Rect2(plot[0],plot[1],plot[2],plot[3]).Grow(.35f));
        for (int i = 0; i < (overview ? 100 : 1100); i++)
        {
            Vector2 p = new(.7f + R()*70.6f, .7f + R()*34.6f);
            // Consume the same draws even for hidden trees so the canopy stays fixed while panning.
            float spot = .05f + R()*.47f;
            if (visible.HasPoint(p)) DrawCircle(p, spot, i%2==0 ? new("CBC46540") : new("48683535"));
            if (i >= 380 || p.X > 6 && p.X < 66 && p.Y > 4 && p.Y < 32) continue;
            if (reserved.Any(a => a.HasPoint(p)) || lanes.Contains((int)p.Y*72+(int)p.X)) continue;
            float r = .3f + R()*.39f;
            if (!visible.HasPoint(p)) continue;
            DrawCircle(p+new Vector2(.14f,.16f), r, new("283E2F90"));
            DrawCircle(p,r,new("355B3D"));
            DrawCircle(p-new Vector2(.08f,.1f),r*.82f,new("567C41"));
            DrawCircle(p-new Vector2(.17f,.18f),r*.48f,new("81A14C"));
        }
    }

    private void Roof(VillageHouse b)
    {
        var area = b.Area.Grow(-.08f);
        Color ink = new("493526");
        if (b.Door >= 0) DrawLine(area.GetCenter(),Tile(b.Door),new("D6B37C"),.45f);
        DrawRect(new(area.Position+new Vector2(.17f,.22f),area.Size),new("282B2080"));
        DrawRect(area,ink);
        if (b.Condition <= 0 || !b.Occupied)
        {
            DrawRect(area.Grow(-.18f),new("877D64"));
            DrawLine(area.Position,area.End,ink,.13f);
            DrawLine(new(area.End.X,area.Position.Y),new(area.Position.X,area.End.Y),ink,.13f);
            return;
        }
        bool home = b.Kind == "Home", store = b.Kind is "Barn" or "Storehouse" or "Granary";
        var roof = area.Grow(-.12f);
        Color sun = home ? new("E3B574") : store ? new("DA8761") : new("7DABA4");
        Color shade = home ? new("995433") : store ? new("903D2D") : new("3C6469");
        var c = roof.GetCenter();
        var ridge = b.W >= b.H ? new Vector2(roof.Size.X*.32f,0) : new Vector2(0,roof.Size.Y*.32f);
        DrawRect(roof,shade);
        var a = roof.Position;
        var z = b.W >= b.H ? new Vector2(roof.End.X,a.Y) : new Vector2(a.X,roof.End.Y);
        DrawColoredPolygon([a,z,c+ridge,c-ridge],sun);
        for (int j = 1; j < 12; j++)
            DrawLine(a.Lerp(z,j/12f),(c-ridge).Lerp(c+ridge,j/12f),new("77412475"),.055f);
        DrawLine(c-ridge,c+ridge,new("F9D18B"),.14f);
        if (b.Door >= 0)
        {
            var p = Tile(b.Door);
            DrawCircle(p,.27f,ink);DrawCircle(p,.16f,new("F2CC91"));
        }
        if (b.Records.Length > 0)
        {
            DrawRect(new(c-new Vector2(.58f,.41f),new Vector2(1.16f,.82f)),new("142531"));
            DrawRect(new(c-new Vector2(.47f,.3f),new Vector2(.94f,.6f)),new("FFF1BE"));
            DrawLine(c-new Vector2(0,.31f),c+new Vector2(0,.31f),ink,.09f);
        }
    }
}
