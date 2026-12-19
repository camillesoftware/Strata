using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class ExploreMap
{
    private readonly Color parchment = new("FFDF93"), mint = new("83F2D8"), backing = new("0D1B23EC");
    private void DrawLayer(ImageTexture texture, Rect2 bounds)
    {
        var visible = new Rect2(Vector2.Zero,Size).Intersection(new Rect2(ScreenPoint(bounds.Position),bounds.Size*Density));
        if (!visible.HasArea()) return;
        var ratio = texture.GetSize()/bounds.Size;
        var source = new Rect2((MapPoint(visible.Position)-bounds.Position)*ratio,visible.Size/Density*ratio);
        DrawTextureRectRegion(texture,visible,source);
    }
    private void Ring(Vector2 p,Color c,float r)
    {
        DrawCircle(p,r,Colors.Black,false,4,true);
        DrawCircle(p,r,c,false,2,true);
    }
    private readonly List<(Rect2 box, MapPick target)> labels = [];
    private readonly List<Vector2> pins = [];
    private void Caption(Vector2 p,string text,Color ink,MapPick target,bool force=false)
    {
        var font=GetThemeDefaultFont();
        int px=Math.Clamp(GetThemeDefaultFontSize()-2,13,24);
        var size=font.GetStringSize(text,fontSize:px)+new Vector2(16,5);
        var box=new Rect2(p-size*new Vector2(.5f,1)-new Vector2(0,13),size);
        bool Clear(Rect2 r) => new Rect2(Vector2.Zero,Size).Encloses(r) &&
            !labels.Any(l=>l.box.Intersects(r.Grow(3))) && !pins.Any(q=>r.Grow(8).HasPoint(q));
        if(!Clear(box))
        {
            bool placed=false;
            foreach(var offset in new Vector2[] {new(-size.X/2,13),new(14,-size.Y/2),new(-size.X-14,-size.Y/2),
                new(13,-size.Y-8),new(-size.X-13,-size.Y-8),new(13,8),new(-size.X-13,8)})
            {
                box.Position=p+offset;
                if(Clear(box)) { placed=true; break; }
            }
            if(!placed && (!force || pins.Count>0)) return;
            if(!placed) box.Position=(p-new Vector2(size.X/2,size.Y+13)).Clamp(Vector2.Zero,(Size-size).Max(Vector2.Zero));
        }
        labels.Add((box,target));
        DrawRect(box,backing);
        DrawString(font,box.Position+new Vector2(8,2+font.GetAscent(px)),text,fontSize:px,modulate:ink);
    }
    internal int HighlightTown;
    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero,Size),new("0C1D28"));
        if (Page==null || World==null || Land==null || landTexture==null || planetTexture==null) return;
        labels.Clear(); pins.Clear();
        var viewport = new Rect2(Vector2.Zero,Size);
        if(PlanVisible){DrawPlan();return;}
        if(CityVisible){DrawCity(Valley!);return;}
        if(Valley!=null) DrawValley(Valley);
        else
        {
        var coverage = new Rect2(ScreenPoint(regionBox.Position),regionBox.Size*Density);
        if (!coverage.Encloses(viewport))
        {
            DrawLayer(planetTexture,planet);
            if (coverage.Intersects(viewport) && Density>.00065f) DrawRect(viewport,new("091F30A8"));
        }
        if (coverage.Size.X>12) DrawLayer(landTexture,regionBox);
        if (coverage.Size.X>12 && !coverage.Encloses(viewport))
            DrawRect(coverage, mint,false,1.4f);
        if (Density<.00065f)
        {
            var centre=ScreenPoint(Vector2.Zero);
            if (viewport.HasPoint(centre))
            {
                Ring(centre,parchment,10);
                DrawCircle(centre,3,parchment);
                Caption(centre,"EDRIN   /   "+Page.Year,parchment,new(Cell:(Land.Rows/2)*Land.Width+Land.Width/2),true);
            }
        }
        else if (Density<.022f)
        {
            for(int i=0;i<Layouts.Length;i++) pins.Add(ScreenPoint(TownCentre(i)));
            // Label the active town first, then large settlements where there is room.
            foreach(int t in Enumerable.Range(0,Layouts.Length).OrderByDescending(i=>i==HighlightTown?int.MaxValue:Page.Towns[i].Population))
            {
                var p=ScreenPoint(TownCentre(t));
                if (!viewport.HasPoint(p)) continue;
                var town=Page.Towns[t];
                bool active = t==HighlightTown;
                float r = active ? 7 : Math.Clamp(2+MathF.Sqrt(town.Population)/3,3,7);
                var color = active ? parchment : town.Population==0 ? new Color("CEB49B") : new Color("FFF5D9");
                DrawCircle(p,r+1.6f,new("11232C"),true,-1,true);
                DrawCircle(p,r,color,true,-1,true);
                if (active) Ring(p,parchment,r+3);
                if (active || Density>.003f || town.Population>=50)
                    Caption(p,town.Name+(Density>=.006f?$"   ·   {town.Population}":""),color,new(t),active);
            }
        }
        else
        {
            for (int t=0;t<Layouts.Length;t++)
            {
                var layout=Layouts[t];
                var box=new Rect2(ScreenPoint(TownOrigin(t)+layout.RenderBounds.Position),layout.RenderBounds.Size*Density);
                if (!box.Intersects(viewport)) continue;
                var pick=Selection.Town==t ? Selection : new MapPick(Town:-1);
                DrawDetail(Page.Towns[t],layout,DetailCentre(t),Density,pick.District,pick.Building,pick.Plot,
                    pick.Fixture,RoofsOff,pick.Garden);
                if (Density<1.5f) Caption(ScreenPoint(TownCentre(t))+Vector2.Up*(50*Density),Page.Towns[t].Name,parchment,new(t));
            }
        }
        if (Selection.Cell>=0) Ring(ScreenPoint(CellCentre(Selection.Cell)),mint,9);
        if (Selection.Planet>=0)
        {
            int n=Selection.Planet;
            var uv=new Vector2(n%WorldRelief.Width+.5f,n/WorldRelief.Width+.5f)/new Vector2(WorldRelief.Width,WorldRelief.Height);
            Ring(ScreenPoint(planet.Position+planet.Size*uv),mint,8);
        }
        }
        var mid=Size/2;
        foreach (var v in new[] { Vector2.Right,Vector2.Down,Vector2.Left,Vector2.Up })
        {
            DrawLine(mid+v*4,mid+v*10,new("10222190"),3);
            DrawLine(mid+v*4,mid+v*10,new("FFFFFFC0"),1);
        }
        // Read the local metre scale from the same transform as all picking.
        float limit=Math.Min(136,Size.X*.3f)/Density;
        float unit=MathF.Pow(10,MathF.Floor(MathF.Log10(limit)));
        float metres=unit*(limit/unit>=5?5:limit/unit>=2?2:1);
        float width=metres*Density;
        Vector2 start=new(24,Size.Y-27);
        DrawRect(new(start-new Vector2(11,19),new Vector2(width+114,34)),backing);
        DrawLine(start,start+new Vector2(width,0),Colors.White,2);
        foreach(float x in new[]{0f,width}) DrawLine(start+new Vector2(x,0),start+new Vector2(x,-7),Colors.White,2);
        string distance=metres>=1000 ? $"{metres/1000:N0} km" : $"{metres:0.##} m";
        DrawString(GetThemeDefaultFont(),start+new Vector2(width+10,3),distance,fontSize:14);
        if(HasFocus()) DrawRect(viewport.Grow(-1),mint,false,2);
    }
}
