using System;
using System.Linq;
using Godot;

internal partial class StreetWorld
{
    private Button? artButton,tourButton;
    private int selectedWork;
    private PanelContainer guide=null!;
    private OptionButton venuePicker=null!;
    private TextureRect artView=null!;
    private Label artTitle=null!,artLine=null!,artInfo=null!,artPage=null!;
    private int[] venueIds=[];
    private void CreateArtGuide()
    {
        guide=new PanelContainer{Visible=false,MouseFilter=Control.MouseFilterEnum.Stop};
        hud.AddChild(guide);
        guide.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var style=new StyleBoxFlat{BgColor=new Color("10231FFB")};
        style.SetContentMarginAll(28);guide.AddThemeStyleboxOverride("panel",style);
        var row=new HBoxContainer();row.AddThemeConstantOverride("separation",28);guide.AddChild(row);
        artView=new TextureRect{StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
            ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,
            SizeFlagsStretchRatio=1.45f};
        row.AddChild(artView);
        var side=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        side.AddThemeConstantOverride("separation",13);row.AddChild(side);
        Label Text(int size,string ink)
        {
            var label=new Label{AutowrapMode=TextServer.AutowrapMode.WordSmart};
            label.AddThemeColorOverride("font_color",new Color(ink));
            label.AddThemeFontSizeOverride("font_size",size);
            side.AddChild(label);return label;
        }
        Button ActionButton(BoxContainer box,string text,Action click)
        {
            var button=new Button{Text=text,CustomMinimumSize=new(0,42),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,
                FocusMode=Control.FocusModeEnum.None,MouseDefaultCursorShape=Control.CursorShape.PointingHand};
            button.Pressed+=click;box.AddChild(button);return button;
        }
        artPage=Text(15,"F0C780");
        venueIds=works.Select(w=>w.site).Distinct().ToArray();
        venuePicker=new OptionButton{FitToLongestItem=false,CustomMinimumSize=new(0,42)};
        foreach(var id in venueIds)
        {
            var w=works.First(r=>r.site==id);
            venuePicker.AddItem($"{w.venue} · Ward {w.ward}  /  Site {id}  ·  {works.Count(r=>r.site==id)} works");
        }
        venuePicker.ItemSelected+=i=>ShowWork(Array.FindIndex(works,w=>w.site==venueIds[i]));
        side.AddChild(venuePicker);
        artTitle=Text(31,"FFF0D6");artLine=Text(18,"8FD9CA");artInfo=Text(17,"F0E8D9");
        side.AddChild(new Control{SizeFlagsVertical=Control.SizeFlags.ExpandFill});
        var arrows=new HBoxContainer();side.AddChild(arrows);
        ActionButton(arrows,"‹   Previous",()=>ShowWork(selectedWork-1));
        ActionButton(arrows,"Next   ›",()=>ShowWork(selectedWork+1));
        ActionButton(side,"Visit this work   ·   Enter",()=>VisitArt(works[selectedWork]));
        ActionButton(side,"Back to walking   ·   Esc",CloseArt);
        ActionButton(side,ReturnToMap?"Map   ·   Tab":"Back   ·   Tab",()=>Leave(false));
    }
    private void ShowWork(int index)
    {
        selectedWork=(index+works.Length)%works.Length;
        var r=works[selectedWork];
        ResetControls();hud.Visible=true;guide.Visible=true;
        venuePicker.Select(Array.IndexOf(venueIds,r.site));
        artView.Texture=Plate(r);
        artPage.Text=$"SKELWICK    /    YEAR 100        {selectedWork+1:D2}  OF  {works.Length}";
        artTitle.Text=r.title;
        artLine.Text=$"{r.medium}   ·   Year {r.year}   ·   {r.condition}% condition";
        string at=r.venue=="Cemetery"?"Burial ground wall":Outside(r)?"Street frontage":"Ground floor";
        artInfo.Text=$"Made by {r.maker}\nCommissioned by {r.patronName}\n{r.days} workdays   ·   {r.cost} coins\n\n{at}   ·   {r.venue}, ward {r.ward}"+
            (String.IsNullOrEmpty(r.passage)?"":"\n\n"+r.passage);
    }
    private void CloseArt()
    {
        if(!ArtEnabled)return;
        guide.Visible=false;ResetControls();
    }
    private bool ClickArt(Vector2 pixel)
    {
        if(!ArtEnabled)return false;
        var ray=eye.ProjectRayNormal(pixel);
        float best=9f;
        ArtRecord? hit=null;
        foreach(var p in mounted.Values)
        {
            if(Outside(p.Work)!=(inside==null))continue;
            float dot=ray.Dot(p.Normal);
            if(dot>=-.02f)continue;
            float distance=(p.Centre-eye.Position).Dot(p.Normal)/dot;
            if(distance<=0 || distance>=best)continue;
            var offset=eye.Position+distance*ray-p.Centre;
            if(Math.Abs(offset.Y)>p.Size.Y/2+.05f ||
                Math.Abs(offset.Dot(Vector3.Up.Cross(p.Normal)))>p.Size.X/2+.05f)continue;
            best=distance;hit=p.Work;
        }
        if(hit==null)return false;
        ShowWork(Array.IndexOf(works,hit));return true;
    }
    private void OpenNearestArt()
    {
        if(ClickArt(GetViewport().GetVisibleRect().Size*.5f))return;
        int? site=inside?.Door.Site??inspected?.Door.Site;
        if(site==null || !works.Any(w=>w.site==site))
            site=sites.Values.Where(l=>works.Any(w=>w.site==l.Door.Site))
                .MinBy(l=>l.Threshold.DistanceSquaredTo(position)).Door.Site;
        ShowWork(Array.FindIndex(works,r=>r.site==site));
    }
    private void NextArtSite()
    {
        int site=inside?.Door.Site??works[selectedWork].site;
        int next=(Array.IndexOf(venueIds,site)+1)%venueIds.Length;
        VisitArt(works.First(r=>r.site==venueIds[next]));
    }
    // Let Godot deliver pointer events to the guide itself. Do not let a drag,
    // a remote key repeat or a released movement key reach the street below.
    private bool ArtInput(InputEvent ev,out bool handled)
    {
        handled=false;
        if(!ArtEnabled)return false;
        if(guide.Visible)
        {
            if(ev is InputEventKey key && key.Pressed && !venuePicker.GetPopup().Visible)
            {
                if(key.Echo)return true;
                switch(key.Keycode)
                {
                    case Key.Escape:case Key.G:CloseArt();break;
                    case Key.Left:ShowWork(selectedWork-1);break;
                    case Key.Right:ShowWork(selectedWork+1);break;
                    case Key.Enter:case Key.KpEnter:VisitArt(works[selectedWork]);break;
                    default:return true;
                }
                handled=true;
            }
            return true;
        }
        if(ev is not InputEventKey {Pressed:true,Echo:false} k || k.CtrlPressed || k.AltPressed || k.MetaPressed)return false;
        if(k.Keycode==Key.G)OpenNearestArt();
        else if(k.Keycode==Key.K)NextArtSite();
        else if(k.Keycode==Key.B && housesEnabled)NextFacade();
        else return false;
        handled=true;return true;
    }
}
