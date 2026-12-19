using System;
using System.Linq;
using Godot;
using Strata.Core;
using Strata.Contracts;

internal readonly record struct MapPick(int Town = -1, int District = -1, int Building = -1, int Plot = -1,
    int Fixture = -1, int Garden = -1, int Cell = -1, int Planet = -1);

// Coordinates are metres relative to the Edrin survey centre. Subtract the camera before
// scaling to screen pixels, so a tabletop remains selectable even at high magnification.
public partial class ExploreMap : VillagePlan
{
    internal VillageYear? Page;
    internal WorldRelief? World;
    internal Survey? Land;
    internal MapPick Selection = new(Town:-1);
    internal VillageFields[] Layouts = [];
    internal Action<MapPick,bool>? Inspected;
    internal Action? Changed;
    internal FarmValley? Valley;
    internal bool CityVisible=>Valley!=null && Report>=9;
    internal int SeasonIndex, LocalLot=-1, LocalField=-1,LocalFixture=-1;
    internal Vector2 LocalTarget;
    internal Action<Vector2,bool>? VisitLocal;
    internal Action<int>? StepYear;
    internal Action? TogglePlay;
    internal Action<double>? Tick;
    internal int RoofMode;
    internal bool RoofsOff => RoofMode == 2 || RoofMode==0 && Density >= 9;
    private ImageTexture? planetTexture, landTexture;
    private Rect2 planet, regionBox;
    private Vector2 camera, press, dragStart;
    private MouseButton drag;
    private bool moved;
    internal float Density { get; private set; } = 1;
    internal Vector2 Eye => camera;
    internal float Across => Size.X/Density;
    private const float Degree = (float)(6371000 * Geography.Rad);
    private float MinDensity => Valley!=null ? Math.Max(Size.X,Size.Y)/2400 : Math.Max(.000001f,Math.Min(Size.X/planet.Size.X, Size.Y/planet.Size.Y));
    internal Vector2 ScreenPoint(Vector2 metres) => Size/2 + (metres-camera)*Density;
    internal Vector2 MapPoint(Vector2 pixels) => camera + (pixels-Size/2)/Density;
    internal Vector2 CellCentre(int cell) => regionBox.Position + new Vector2(cell%Land!.Width+.5f,cell/Land.Width+.5f)*1000;
    internal Vector2 TownCentre(int t) => CellCentre(Page!.Towns[t].Cell);
    internal Vector2 TownOrigin(int t) => TownCentre(t) - Layouts[t].Districts[0].GetCenter();
    private Vector2 DetailCentre(int t) => ScreenPoint(TownOrigin(t)+Layouts[t].Bounds.GetCenter());
    internal Vector2 BuildingCentre(int t,int d,int h) => TownOrigin(t)+Layouts[t].Districts[d].Position+
        Page!.Towns[t].Districts[d].Buildings[h].Area.GetCenter()*2;

    internal void LoadLand(WorldRelief world, Survey land)
    {
        World = world; Land = land;
        float lon = Degree * (float)Math.Cos(land.Center.Lat * Geography.Rad);
        planet = new((float)(-180-land.Center.Lon)*lon, (float)(land.Center.Lat-90)*Degree, 360*lon,180*Degree);
        regionBox = new(-land.Width*500,-land.Rows*500,land.Width*1000,land.Rows*1000);
        using var global = world.Render(null,"Relief");
        using var local = world.Render(land,"Relief");
        planetTexture = ImageTexture.CreateFromImage(global);
        landTexture = ImageTexture.CreateFromImage(local);
    }
    internal void LoadYear(VillageYear page)
    {
        Layouts = page.Towns.Select(t=>new VillageFields(t,Land!.Width,Land)).ToArray();
        Page = page;
        QueueRedraw();
    }
    internal void ClearExplorer()
    {
        planetTexture?.Dispose(); landTexture?.Dispose(); planetTexture = landTexture = null;
        ResetValley();
        Page = null; Land = null; World = null; Layouts = []; drag = MouseButton.None;
        Selection = new(Town:-1); AccessibilityDescription = "";
        QueueRedraw();
    }
    public override void _ExitTree() => ClearExplorer();
    private void Constrain()
    {
        labels.Clear();
        var limit=Valley==null?planet:new Rect2(-1200,-1200,2400,2400);
        var half = (Size/(2*Density)).Min(limit.Size/2);
        camera = camera.Clamp(limit.Position+half,limit.End-half);
        Changed?.Invoke(); QueueRedraw();
    }
    internal void Frame(Vector2 point, Vector2 size, float margin = .87f)
    {
        camera = point;
        Density = Math.Clamp(margin*Math.Min(Size.X/size.X,Size.Y/size.Y),MinDensity,180);
        Constrain();
    }
    internal void PlanetView() { if(Valley!=null) Frame(Vector2.Zero,new(1250,1050)); else Frame(planet.GetCenter(),planet.Size,1); }
    internal void FocusPlanetSample(int n)
    {
        var uv=new Vector2(n%WorldRelief.Width+.5f,n/WorldRelief.Width+.5f)/new Vector2(WorldRelief.Width,WorldRelief.Height);
        Frame(planet.Position+planet.Size*uv,planet.Size/16);
    }
    internal void RegionView() => Frame(Vector2.Zero,regionBox.Size,.94f);
    internal void ZoomAt(float factor,Vector2 point)
    {
        if (Page==null) return;
        var anchor = MapPoint(point);
        Density = Math.Clamp(Density*factor,MinDensity,180);
        camera = anchor-(point-Size/2)/Density;
        Constrain();
    }
    internal void Pan(Vector2 pixels)
    {
        camera += pixels/Density;
        Constrain();
    }
    internal void Refit()
    {
        if (Page == null) return;
        Density = Math.Max(MinDensity,Density);
        Constrain();
    }

    internal MapPick PickAt(Vector2 cursor)
    {
        if (Page==null || Land==null) return new(Town:-1);
        foreach(var caption in labels) if (caption.box.HasPoint(cursor)) return caption.target;
        Vector2 point = MapPoint(cursor);
        if (Density >= .022f)
        {
            for(int i=0;i<Layouts.Length;i++)
            {
                var layout = Layouts[i];
                if (!layout.Bounds.HasPoint(point-TownOrigin(i))) continue;
                var hit = HitDetail(Page.Towns[i], layout, DetailCentre(i), Density, cursor, RoofsOff);
                if(hit.district<0 && hit.plot<0) continue;
                return new(i,hit.district,hit.building,hit.plot,hit.fixture,hit.garden);
            }
        }
        else if (Density >= .00065f)
        {
            float best = 13*13; int closest = -1;
            for(int i=0;i<Layouts.Length;i++)
            {
                float dist = ScreenPoint(TownCentre(i)).DistanceSquaredTo(cursor);
                if (dist<best) { best=dist; closest=i; }
            }
            if (closest>=0) return new(closest);
        }
        if ((Density < .00065f && ScreenPoint(Vector2.Zero).DistanceTo(cursor)<17) || regionBox.HasPoint(point))
        {
            if (!regionBox.HasPoint(point)) return new(Cell:(Land.Rows/2)*Land.Width + Land.Width/2);
            var xy = (point-regionBox.Position)/1000;
            return new(Cell:Math.Clamp((int)xy.Y,0,Land.Rows-1)*Land.Width+Math.Clamp((int)xy.X,0,Land.Width-1));
        }
        if (!planet.HasPoint(point)) return new(Town:-1);
        var uv = (point-planet.Position)/planet.Size;
        return new(Planet:Math.Clamp((int)(uv.Y*WorldRelief.Height),0,WorldRelief.Height-1)*WorldRelief.Width+
            Math.Clamp((int)(uv.X*WorldRelief.Width),0,WorldRelief.Width-1));
    }

    public override string _GetTooltip(Vector2 at)
    {
        if (Page==null || drag!=MouseButton.None) return "";
        if(SocietyVisible && PlanAt(at) is {Home:true} home && home.Id<MoneyByPlot.Length)
            return home.Residents==0?"Vacant":$"Plot {home.Id+1} · Mean balance {MoneyByPlot[home.Id]:N0} coins";
        if(PlanVisible)return PlanAt(at) is {} p?p.Home?$"{p.Value.Title} · Land value {p.Value.Score}/100":$"{p.Use} · {p.Fabric} · {p.Soil}":WardAt(at)?.Name??"";
        if(CityVisible)return "Use the year slider to follow trade and study. Select Village to return to the map.";
        if(Valley!=null)
        {
            var target=WorksPoint(at);
            int lot=LocalHouseAt(target,out var part);
            if(lot>=0) return FarmValley.Label(Valley.History[SeasonIndex].Sites[lot]!.Value,part);
            var plot=Valley.Parcels.Find(f=>f.Contains(target));
            return Valley.ReportAt(target,plot?.Id??-1) switch {
                3=>"Pine wood",4=>"Oak wood",5=>"Willow wood",
                6=>Valley.Works[SeasonIndex].Stage>=2?"Iron mine":"Mine site",
                7=>Valley.Works[SeasonIndex].Stage>=3?"Windmill":"Mill site",
                8=>"Dam & irrigation",_=>plot?.Years[SeasonIndex].Crop??"Inspect ground"};
        }
        var pick = PickAt(at);
        if (pick.Town<0) return pick.Cell>=0 ? $"Edrin · cell {pick.Cell}" : "";
        var t = Page.Towns[pick.Town];
        if (pick.Plot>=0) return t.Farm.Plots[pick.Plot].Label;
        if (pick.Garden>=0) return "Kitchen garden";
        if (pick.Building<0) return $"{t.Name} · {t.Population} residents";
        var h=t.Districts[pick.District].Buildings[pick.Building];
        return pick.Fixture>=0 ? InteriorItems(h)[pick.Fixture] : h.Label;
    }

    private void SelectAt(Vector2 cursor,bool focus)
    {
        if(Valley!=null) VisitLocal?.Invoke(WorksPoint(cursor),focus);
        else Inspected?.Invoke(PickAt(cursor),focus);
    }
    public override void _GuiInput(InputEvent input)
    {
        if (Page==null) return;
        if(PlanVisible && input is InputEventMouseButton {Pressed:true} planClick)
        {
            PlanInput(planClick);AcceptEvent();return;
        }
        if(CityVisible && input is not InputEventKey {Keycode:Key.Space or Key.Bracketleft or Key.Bracketright})
        {
            if(input is InputEventMouseButton {Pressed:true})GrabFocus();
            return;
        }
        if (input is InputEventMouseButton b)
        {
            if (b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                if (b.Pressed)
                {
                    if (Valley==null && b.ButtonIndex==MouseButton.WheelUp && Density<.022f)
                    {
                        var marker=PickAt(b.Position);
                        if(marker.Town>=0) camera=TownCentre(marker.Town)-(b.Position-Size/2)/Density;
                        else if(marker.Cell>=0 && Density<.00065f && !regionBox.HasPoint(MapPoint(b.Position)))
                            camera=-(b.Position-Size/2)/Density;
                    }
                    ZoomAt(MathF.Pow(1.46f,(b.ButtonIndex==MouseButton.WheelUp?1:-1) *
                        (b.Factor>0 ? b.Factor : 1)),b.Position);
                }
                AcceptEvent(); return;
            }
            if (b.ButtonIndex is not (MouseButton.Left or MouseButton.Middle or MouseButton.Right)) return;
            if (b.Pressed)
            {
                GrabFocus(); press=b.Position; dragStart=camera; drag=b.ButtonIndex; moved=false;
                if (b.DoubleClick && drag==MouseButton.Left)
                {
                    drag=MouseButton.None; SelectAt(b.Position,true);
                }
            }
            else if (drag==b.ButtonIndex)
            {
                drag=MouseButton.None; MouseDefaultCursorShape=CursorShape.Arrow;
                if (!moved && b.ButtonIndex==MouseButton.Left && press.DistanceTo(b.Position)<=4)
                    SelectAt(b.Position,false);
            }
            AcceptEvent(); return;
        }
        if (input is InputEventMouseMotion motion && drag!=MouseButton.None)
        {
            if (motion.ButtonMask==0) { StopDrag(); return; }
            if (!moved && motion.Position.DistanceTo(press)<4) return;
            moved=true; MouseDefaultCursorShape=CursorShape.Drag;
            camera=dragStart-(motion.Position-press)/Density;
            Constrain(); AcceptEvent(); return;
        }
        if (input is not InputEventKey {Pressed:true} key) return;
        switch (key.Keycode)
        {
            case Key.Plus: case Key.Equal: case Key.KpAdd: ZoomAt(1.55f, Size/2); break;
            case Key.Minus: case Key.KpSubtract: ZoomAt(1/1.55f, Size/2); break;
            case Key.Up: case Key.Down: case Key.Left: case Key.Right:
            case Key.W: case Key.A: case Key.S: case Key.D: break;
            case Key.Home: PlanetView(); break;
            case Key.Enter: case Key.KpEnter: SelectAt(Size/2,key.ShiftPressed); break;
            case Key.Bracketleft: StepYear?.Invoke(-1); break;
            case Key.Bracketright: StepYear?.Invoke(1); break;
            case Key.Space: if (!key.Echo) TogglePlay?.Invoke(); break;
            default: return;
        }
        AcceptEvent();
    }
    private void StopDrag() { drag=MouseButton.None; MouseDefaultCursorShape=CursorShape.Arrow; }
    public override void _Notification(int what)
    {
        if (what == NotificationFocusExit || what == NotificationWMWindowFocusOut) StopDrag();
    }
    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || Page==null) return;
        Tick?.Invoke(delta);
        TickStreetLife(delta);
        if(CityVisible)return;
        if (!HasFocus() || !GetWindow().HasFocus() || drag!=MouseButton.None) return;
        static int Held(Key a,Key b) => Input.IsKeyPressed(a)||Input.IsKeyPressed(b) ? 1 : 0;
        var v = new Vector2(Held(Key.D,Key.Right)-Held(Key.A,Key.Left),Held(Key.S,Key.Down)-Held(Key.W,Key.Up));
        if (v!=Vector2.Zero) Pan(v.Normalized()*(float)Math.Min(delta,.08)*Math.Min(Size.X,Size.Y)*(Input.IsKeyPressed(Key.Shift)?1.6f:.57f));
    }
}
