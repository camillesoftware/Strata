using System;
using System.Collections.Generic;
using Godot;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    private readonly Dictionary<Key,float> held=[];
    private Key padKey;
    private float padTime;
    private static readonly Key[] padKeys=[Key.W,Key.A,Key.S,Key.D];
    private static Rect2 PadRect(Vector2 size,Key key)
    {
        var offset=key switch {Key.W=>Vector2.Up,Key.A=>Vector2.Left,Key.D=>Vector2.Right,_=>Vector2.Zero};
        return new Rect2(size-new Vector2(139,128)+offset*60,new Vector2(54,54));
    }
    private bool Active(Key k)=>held.ContainsKey(k) || padKey==k;
    private bool Lit(Key k)=>Active(k) || k==Key.W && Active(Key.Up) || k==Key.S && Active(Key.Down);
    private MouseButton dragButton;
    private Vector2 pressAt;
    private bool rotating,leaving,unfocused;
    private int priorFps;
    private Lot? inspected;
    private Button inspectButton=null!,mapButton=null!,locateButton=null!,hourButton=null!,rainButton=null!;
    private Action<Entrance>? locate;
    private void Controls(Action<Entrance> onMap)
    {
        locate=onMap;
        Button ButtonAt(string label,int x,int width,Action click)
        {
            var button=new Button{Text=label,FocusMode=Control.FocusModeEnum.None,
                MouseDefaultCursorShape=Control.CursorShape.PointingHand};
            hud.AddChild(button);
            button.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
            button.Position=new(x,99);
            button.CustomMinimumSize=new(width,37);
            var style=new StyleBoxFlat{BgColor=new Color("10272FEC"),BorderColor=new Color("7ED0C2")};
            style.SetBorderWidthAll(1);style.SetCornerRadiusAll(5);
            button.AddThemeStyleboxOverride("normal",style);
            button.AddThemeColorOverride("font_color",new Color("FFF2D7"));
            button.Pressed+=click;
            return button;
        }
        mapButton=ButtonAt(ReturnToMap?"Map  ·  Tab":"Back  ·  Tab",22,117,()=>Leave(false));
        inspectButton=ButtonAt("Inspect  ·  E",147,140,InspectNearest);
        locateButton=ButtonAt("Locate on map",295,157,()=>Leave(true));
        locateButton.Visible=false;
        doorButton=ButtonAt("Enter  ·  F",460,130,DoorAction);
        nextButton=ButtonAt("Next home  ·  N",147,165,NextHousehold);
        journalButton=ButtonAt("Deeds  ·  J",318,134,Journal);
        journalButton.Visible=false;
        visitButton=ButtonAt("Visit home  ·  0",295,157,VisitWorkshop);
        doorButton.Visible=nextButton.Visible=false;
        hourButton=ButtonAt("Dusk  ·  T",22,117,TimeOfDay);
        rainButton=ButtonAt("Rain  ·  R",147,140,Weather);
        hourButton.Position=new(22,146);
        rainButton.Position=new(147,146);
        if(observed!=null)
        {
            peopleButton=ButtonAt("People  ·  I",295,157,TogglePeople);
            peopleButton.Position=new(600,99);
            InstallResidentButtons();
        }
        upstairs=ButtonAt("Upstairs  ·  U",22,143,()=>TakeStairs(true));
        downstairs=ButtonAt("Downstairs  ·  L",172,158,()=>TakeStairs(false));
        upstairs.Position=new(22,310);downstairs.Position=new(172,310);
        upstairs.Visible=downstairs.Visible=false;
        if(ArtEnabled)
        {
            artButton=ButtonAt("Art  ·  G",599,112,OpenNearestArt);
            tourButton=ButtonAt("Next site  ·  K",719,154,NextArtSite);
            if(housesEnabled)housesButton=ButtonAt("Houses  ·  B",881,131,NextFacade);
        }
        GetWindow().FocusExited+=FocusLost;
        GetWindow().FocusEntered+=FocusReturned;
    }
    private void ResetControls()
    {
        stairWalk.Clear();
        held.Clear();padKey=Key.None;dragButton=MouseButton.None;rotating=false;
        hud.QueueRedraw();
    }
    private void FocusLost(){unfocused=true;ResetControls();}
    private void FocusReturned(){unfocused=false;ResetControls();}
    internal bool WildlifeRequested {get;private set;}
    private void Leave(bool showEntrance)
    {
        if(leaving)return;
        leaving=true;ResetControls();
        Input.MouseMode=Input.MouseModeEnum.Visible;
        GetViewport().Msaa3D=oldAa;
        close?.Invoke();
        if(showEntrance && inspected is {} lot)locate?.Invoke(lot.Door);
        QueueFree();
    }
    public override void _ExitTree()
    {
        CancelReply();
        GetWindow().FocusExited-=FocusLost;
        GetWindow().FocusEntered-=FocusReturned;
        Engine.MaxFps=priorFps;
    }
    private void ShowDetails(Lot? lot)
    {
        if(inside!=null)return;
        inspected=lot;
        visitButton.Visible=lot==null;
        doorButton.Text="Enter  ·  F";
        doorButton.Visible=lot is {} entry && layouts.ContainsKey(entry.Door);
        if(lot!=null)hud.Visible=true;
        locateButton.Visible=hud.Visible && lot!=null;
        hourButton.Visible=rainButton.Visible=lot==null;
        inspectButton.Text=lot!=null?"Close  ·  E":"Inspect  ·  E";
        hud.QueueRedraw();
    }
    private void InspectNearest()
    {
        if(inspected!=null){ShowDetails(null);return;}
        Lot? nearest=null;
        float best=float.MaxValue;
        var facing=Vector2.Up.Rotated(-yaw);
        foreach(var lot in lots)
        {
            var diff=lot.Threshold-position;
            float score=diff.Length()*(1.3f-.8f*diff.Normalized().Dot(facing));
            if(score<best){best=score;nearest=lot;}
        }
        ShowDetails(nearest);
    }
    private void InspectAt(Vector2 pixel)
    {
        if(inside!=null)return;
        var origin=eye.ProjectRayOrigin(pixel);
        var ray=eye.ProjectRayNormal(pixel);
        var closest=120f;
        Lot? found=null;
        foreach(var lot in lots)
        {
            if(lot.At.DistanceSquaredTo(position)>140*140)continue;
            var relative=origin-Ground(lot.At);
            var right=Flat(lot.Right);var front=Flat(lot.Front);
            Vector3 Local(Vector3 v)=>new(v.Dot(right),v.Y,v.Dot(front));
            float height=lot.Yard?2.1f:lot.Height+lot.Rise;
            var start=Local(relative);var direction=Local(ray);
            // Clip the ray to the same tapering walls used by rendering and walking.
            float distance=0,far=closest;
            void Clip(float gap,float rate)
            {
                if(Math.Abs(rate)<.00001f){if(gap<0)far=-1;return;}
                if(rate<0)distance=Math.Max(distance,gap/rate);
                else far=Math.Min(far,gap/rate);
            }
            void BoxHit(float x,float w,float near,float back,float top)
            {
                Clip(start.Y+.4f,-direction.Y);Clip(top-start.Y,direction.Y);
                Clip(start.Z-back,-direction.Z);Clip(near-start.Z,direction.Z);
                Clip(start.X-x+w,-direction.X);Clip(x+w-start.X,direction.X);
                if(distance<=far && distance<closest){closest=distance;found=lot;}
                distance=0;far=closest;
            }
            if(lot.Rear.Length>0)BoxHit(lot.Rear.Centre,lot.Rear.HalfWidth,-lot.Depth,-lot.Depth-lot.Rear.Length,lot.Floor);
            if(lot.Stall)BoxHit(0,lot.Span,lot.Depth+1.29f,lot.Depth,2.86f);
            if(lot.Garden>0)
            {
                float gate=lot.Depth+lot.Garden;
                for(int side=-1;side<=1;side+=2)
                {
                    BoxHit(side*lot.Width,.11f,gate,lot.Depth,1.5f);
                    BoxHit(side*(lot.Width+.78f)*.5f,(lot.Width-.78f)*.5f,gate,gate-.22f,1.5f);
                }
            }
            Clip(start.Y+.4f,-direction.Y);Clip(height-start.Y,direction.Y);
            Clip(lot.Depth+start.Z,-direction.Z);
            Clip(lot.Depth-start.Z,direction.Z);
            for(int side=-1;side<=1;side+=2)
            {
                float slope=(lot.Width-(side<0?lot.BackLeft:lot.BackRight))/(2*lot.Depth);
                Clip(lot.Width+slope*(start.Z-lot.Depth)-side*start.X,side*direction.X-slope*direction.Z);
            }
            if(distance>far || distance>=closest)continue;
            closest=distance;found=lot;
        }
        ShowDetails(found);
    }
    private static bool Movement(Key key)=>key is Key.W or Key.S or Key.D or Key.A or Key.Up or Key.Down
        or Key.Left or Key.Right or Key.Pageup or Key.Pagedown or Key.Shift;
    private static Key Letter(long value)=>value switch
    {
        'w' or 'W' or 'z' or 'Z'=>Key.W, 'a' or 'A' or 'q' or 'Q'=>Key.A,
        's' or 'S'=>Key.S, 'd' or 'D'=>Key.D, _=>Key.None
    };
    // A remote client may deliver the entire tap between successive frames.
    // Complete a short step on release, without leaving a direction held.
    private void FinishTap(Key key,float elapsed)
    {
        if(key!=Key.Shift && elapsed<.16f)Drive(.16f-elapsed,key);
        hud.QueueRedraw();
    }
    private void Advance(float dt)
    {
        if(stairWalk.Count!=0 && held.Count==0 && padKey==Key.None){FollowStairs(dt);return;}
        if(padKey!=Key.None)padTime+=dt;
        foreach(var key in held.Keys)held[key]+=dt;
        Drive(dt);
    }
    private void Drive(float dt,Key tap=Key.None)
    {
        float K(Key key)=>(tap==Key.None?Active(key):tap==key)?1:0;
        yaw+=(K(Key.Left)-K(Key.Right))*dt*1.8f;
        pitch=Math.Clamp(pitch+(K(Key.Pageup)-K(Key.Pagedown))*dt,-1.38f,1.38f);
        var move=new Vector2(K(Key.D)-K(Key.A),Math.Max(K(Key.S),K(Key.Down))-Math.Max(K(Key.W),K(Key.Up)));
        if(move==Vector2.Zero && K(Key.Left)+K(Key.Right)+K(Key.Pageup)+K(Key.Pagedown)==0)return;
        stairWalk.Clear();
        var old=position;
        Move(move.Normalized().Rotated(-yaw)*(Active(Key.Shift)?5.4f:2.55f)*dt);
        stride+=old.DistanceTo(position)*3.5f;SetEye();
    }
    public override void _Process(double delta)
    {
        if(talkPanel!=null){ReceiveReply();return;}
        if(eye==null || preview || leaving || unfocused || arranging)return;
        var dt=Math.Min(.08f,(float)delta);
        Advance(dt);
        if(below==null){Stream(false);TickPeople(dt);}
    }
    public override void _Input(InputEvent ev)
    {
        if(preview || eye==null || leaving || unfocused)return;
        if(HandleStreetInput(ev))GetViewport().SetInputAsHandled();
    }
    private bool HandleStreetInput(InputEvent ev)
    {
        if(talkPanel!=null)
        {
            if(ev is InputEventKey {Pressed:true,Echo:false,Keycode:Key.Escape})
            {CloseConversation();return true;}
            return false;
        }
        if(ev is InputEventKey {Pressed:true,Echo:false,Keycode:Key.Tab,AltPressed:false,CtrlPressed:false,MetaPressed:false})
        {Leave(false);return true;}
        if(arranging)return ArrangementInput(ev);
        if(below==null && ArtInput(ev,out var handled))return handled;
        if(ev is InputEventMouseButton b && b.ButtonIndex is MouseButton.Left or MouseButton.Right)
        {
            if(b.ButtonIndex==MouseButton.Left && !b.Pressed && padKey!=Key.None)
            {
                FinishTap(padKey,padTime);padKey=Key.None;return true;
            }
            if(b.Pressed)
            {
                if(b.ButtonIndex==MouseButton.Left && hud.Visible)
                    foreach(var k in padKeys)
                        if(PadRect(hud.Size,k).HasPoint(b.Position))
                        {
                            padKey=k;padTime=0;hud.QueueRedraw();return true;
                        }
                bool Over(Button btn)=>btn.IsVisibleInTree() && btn.GetGlobalRect().HasPoint(b.Position);
                if(peopleButton!=null && (Over(peopleButton) || Array.Exists(peopleActions,Over)))return false;
                if(artButton!=null && Over(artButton) || tourButton!=null && Over(tourButton) ||
                    housesButton!=null && Over(housesButton))return false;
                if(Over(upstairs) || Over(downstairs) || Over(mapButton) || Over(inspectButton) || Over(locateButton) || Over(hourButton) || Over(rainButton) ||
                    Over(doorButton) || Over(nextButton) || Over(journalButton) || Over(visitButton))return false;
                dragButton=b.ButtonIndex;pressAt=b.Position;rotating=false;
            }
            else if(dragButton==b.ButtonIndex)
            {
                dragButton=MouseButton.None;
                if(below==null && !rotating && b.ButtonIndex==MouseButton.Left && pressAt.DistanceTo(b.Position)<5 &&
                   !ClickPerson(b.Position) && !ClickArt(b.Position) && !PickBelonging(b.Position))InspectAt(b.Position);
                rotating=false;
            }
            else return false;
            return true;
        }
        if(ev is InputEventMouseMotion motion && padKey!=Key.None &&
           ((motion.ButtonMask&MouseButtonMask.Left)==0 || !PadRect(hud.Size,padKey).Grow(8).HasPoint(motion.Position)))
        {
            padKey=Key.None;hud.QueueRedraw();
        }
        if(ev is InputEventMouseMotion m && dragButton!=MouseButton.None)
        {
            var mask=dragButton==MouseButton.Left?MouseButtonMask.Left:MouseButtonMask.Right;
            if((m.ButtonMask&mask)==0){dragButton=MouseButton.None;return false;}
            if(!rotating && m.Position.DistanceTo(pressAt)<4)return true;
            stairWalk.Clear();
            rotating=true;
            yaw-=m.Relative.X*.005f;pitch=Math.Clamp(pitch-m.Relative.Y*.005f,-1.38f,1.38f);
            SetEye();return true;
        }
        if(ev is not InputEventKey key)return false;
        var code=Movement(key.Keycode)?key.Keycode:Movement(key.PhysicalKeycode)?key.PhysicalKeycode:
            Letter((uint)key.Keycode);
        if(!key.Pressed)
        {
            if(!held.Remove(code,out float elapsed))return false;
            FinishTap(code,elapsed);
            return true;
        }
        if(key.AltPressed || key.CtrlPressed || key.MetaPressed)return false;
        if(code!=Key.None)
        {
            if(!key.Echo && held.TryAdd(code,0))hud.QueueRedraw();
            return true;
        }
        // Text-only input has no dependable matching key-up event.
        var letter=Letter(key.Unicode);
        if(letter!=Key.None)
        {
            FinishTap(letter,0);
            return true;
        }
        if(key.Echo)return false;
        if(below!=null)
        {
            if(key.Keycode==Key.Escape || key.Keycode==Key.F && -tunnelFeet.Y<=4)ExitGallery();
            else if(key.Keycode==Key.E)Haul();
            return true;
        }
        if(inside==null && key.Keycode is Key.F1 or Key.F2 or Key.F3)
        {
            noMine=false;
            if(key.Keycode==Key.F1)VisitWoods();
            else VisitPortal(key.Keycode==Key.F3);
            return true;
        }
        if(key.Keycode==Key.F && AtMouth() is {} portal){EnterGallery(portal);return true;}
        if(life!=null && ResidentKey(key.Keycode))return true;
        switch(key.Keycode)
        {
            case Key.U when inside!=null:TakeStairs(true);break;
            case Key.L when inside!=null:TakeStairs(false);break;
            case Key.Escape when stairWalk.Count!=0:ResetControls();break;
            case Key.F:DoorAction();break;
            case Key.C when inside==null:CountryRoad();break;
            case Key.Key0:VisitWorkshop();break;
            case Key.J:Journal();break;
            case Key.M when inventory!=null:OpenArrangement();break;
            case Key.N when inside!=null:NextHousehold();break;
            case Key.Escape when inside!=null && showJournal:showJournal=false;FloorButtons();hud.QueueRedraw();break;
            case Key.Escape when inside!=null:ExitHouse();break;
            case Key.Escape when inspected!=null:ShowDetails(null);break;
            case Key.V:WildlifeRequested=true;Leave(false);break;
            case Key.R when observed!=null:Weather();break;
            case Key.P when inside==null:showPlants=!showPlants;hud.QueueRedraw();break;
            case Key.B when directions!=null:directions=null;hud.QueueRedraw();break;
            case Key.Escape:Leave(false);break;
            case Key.E:InspectNearest();break;
            case Key.Space:ResetControls();ShowDetails(null);break;
            case Key.H:padKey=Key.None;hud.Visible=!hud.Visible;locateButton.Visible=hud.Visible && inspected!=null;break;
            case Key.T:TimeOfDay();break;
            case Key.R when inside==null:Weather();break;
            case Key.Key1:case Key.Key2:case Key.Key3:case Key.Key4:case Key.Key5:case Key.Key6:case Key.Key7:
            case Key.Key8:case Key.Key9:
                ShowDetails(null);ResetControls();Jump(1+(int)key.Keycode-(int)Key.Key1);break;
            default:return false;
        }
        return true;
    }
}
