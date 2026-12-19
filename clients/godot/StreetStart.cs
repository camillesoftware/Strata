using Godot;
using System;
using System.Linq;
using System.IO;
using Strata.Simulation.Millennium;
using static SurveyChecks;

public partial class SurveyView
{
    private EmpireHistory? archivedHistory;
    private string? surveyFolder;
    private string? artFolder;
    private Button streetButton=null!;
    private void StreetShortcut(Control bar)
    {
        ActionButton(bar,"3D view",OpenStreet).TooltipText="Visit the current Millennium settlement in 3D. Tab returns here.";
    }
    private void OpenStreet()
    {
        if(explorerScreen.Visible)PlayHistory(0,false);
        if(millennium==null){StartStreet(climate:true,shortcut:true);return;}
        if(!em.History.WalkingEnabled)
        {
            useCustoms=useTransport=useBuildings=useWalking=true;
            // A seed typed into the generator is a draft until Generate is pressed.
            var h=em.History;
            DisplayEmpire(new EmpireHistory(h.Seed,h.Policy,h.Society??SettingsForRun(),
                walking:true,climate:h.ClimateEnabled),false);
        }
        EnterStreet(true);
    }
    private StreetWorld EnterStreet(bool fromMap,bool preview=false,bool routeStart=false)
    {
        emClock.Stop();
        var focus=GetViewport().GuiGetFocusOwner();
        var scene=new StreetWorld{ArtFolder=artFolder,SurveyDay=em.WeatherDate,SurveyHour=em.WeatherTime,
            Arrival=fromMap && !routeStart?em.Location:null,ReturnToMap=millennium!.Visible};
        var plan=em.SurveyWalk();
        bool walking=fromMap && em.Layer==8;
        GetTree().Root.AddChild(scene);
        Visible=false;
        scene.Begin(plan,walking?em.Trip:null,walking?em.Start:null,()=>
        {
            Visible=true;
            em.MarkLocation(scene.Location,true);
            if(plan.History.ClimateEnabled)
            {
                em.WeatherDate=scene.SurveyDay;
                em.WeatherTime=scene.CurrentHour;
            }
            if(!millennium.Visible && (scene.ClimateRequested || scene.WildlifeRequested))ShowEmpire();
            if(scene.ClimateRequested)SwitchMap(10);
            else if(scene.WildlifeRequested)SwitchMap(9);
            else if(em.Layer==10)RefreshEmpire();
            if(millennium.Visible)em.GrabFocus();
            else if(IsInstanceValid(focus))focus!.GrabFocus();
        },door=>
        {
            if(!millennium.Visible)ShowEmpire();
            if(em.Layer!=8)SwitchMap(8);
            em.ClearWalk();em.Start=door;em.FocusWard(door.Plot,10);Report(15);
        },preview,ReferenceEquals(archivedHistory,em.History)?surveyFolder:null);
        return scene;
    }
    private async void StartStreet(string? folder=null,string? world=null,string? collection=null,bool houses=false,bool interiors=false,bool wildlife=false,bool objects=false,bool climate=false,bool atField=false,bool people=false,bool shortcut=false,bool production=false)
    {
        try
        {
            if(folder!=null && DisplayServer.GetName()=="headless")
            {
                // The dummy display is 64 x 64. Give GUI events the game's logical canvas.
                GetWindow().ContentScaleSize=new Vector2I(1440,900);
                GetWindow().ContentScaleMode=Window.ContentScaleModeEnum.CanvasItems;
            }
            useCustoms=useTransport=useBuildings=useWalking=true;
            BuildEmpire();emSeed.Value=7;
            var loading=Add(this,new ColorRect{Color=new("0E2026")});
            loading.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            var message=Add(loading,new Label{Text="S T R A T A\n\nOpening the country and its history…",
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
            message.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            message.AddThemeFontSizeOverride("font_size",22);
            message.AddThemeColorOverride("font_color",new("EEDDC0"));
            var customs=SettingsForRun();
            var root=world==null?WorldJobs.DefaultFolder+(climate?"-climate":""):Path.GetFullPath(world);
            var history=await System.Threading.Tasks.Task.Run(()=>world!=null?WorldJobs.Read(root):
                WorldJobs.Open(root,7,customs,1000,500,climate));
            archivedHistory=history;surveyFolder=WorldJobs.Surveys(root);
            if(!IsInsideTree())return;
            emSeed.Value=history.Seed;
            DisplayEmpire(history,true);
            socialBar.Visible=false;SeekEmpire(100);
            if(shortcut)
            {
                PickTown(6);loading.QueueFree();
                EnterStreet(false);
                return;
            }
            ShowEmpire();
            if(production)
            {
                PickTown(11);Report(18);loading.QueueFree();
                if(people)
                {
                    SelectWeather(145,12);
                    var street=EnterStreet(false);
                    if(OS.GetCmdlineUserArgs() is ["--knowledge-smoke"])
                    {
                        street.CheckDirections();
                        GetTree().Quit();
                    }
                    else street.MeetPeople();
                    return;
                }
                GD.Print($"PRODUCTION_READY {history.Sites[em.City].Name} Y{em.Date}");
                return;
            }
            if(climate || history.ClimateEnabled && folder!=null)
            {
                PickTown(6);SwitchMap(people || atField?1:10);loading.QueueFree();
                GD.Print($"CLIMATE_READY {history.Sites[em.City].Name} {history.CompletedYears} years");
                if(people)
                {
                    SelectWeather(156,8);
                    EnterStreet(false).MeetPeople();
                }
                else if(atField)
                {
                    SelectWeather(155,12);
                    EnterStreet(false).CountryRoad();
                }
                if(folder!=null){await CheckClimate(folder);GetTree().Quit();}
                return;
            }
            SwitchMap(8);
            loading.MoveToFront();
            if(collection!=null){artFolder=Path.GetFullPath(collection);PickTown(6);}
            message.Text=$"S T R A T A     /     {history.Sites[em.City].Name.ToUpperInvariant()}\n\nPreparing the streets of year 100…";
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            loading.QueueFree();
            if(wildlife)
            {
                SwitchMap(9);
                SelectGroup((int)SpeciesGroup.Trees);
                GD.Print($"WILDLIFE_READY {history.Sites[em.City].Name} Y{em.Date} {WildlifeYear.Species.Count} species");
                return;
            }
            if(collection!=null && folder!=null)await CheckWildlife(folder);
            var scene=EnterStreet(false,folder!=null);
            if(collection!=null)
            {
                scene.StartArtVisit();
                if(houses)scene.NextFacade();
                if(interiors)scene.OpenWorkshop();
                if(objects)scene.OpenFurnishedHome();
                if(folder!=null){await scene.CheckArt(folder);GetTree().Quit();}
                return;
            }
            if(folder==null)return;
            await scene.Probe(folder);
            scene.BackToMapTest();
            Require(Visible && em.Layer==8,"Map did not reopen");
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await CheckStreetReturn();
            SeekEmpire(210);AcrossTown();
            var second=EnterStreet(true,true,routeStart:true);
            await second.Probe(folder,true);
            second.QueueFree();Visible=true;
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            SeekEmpire(360);FirstWalk();
            var capital=EnterStreet(false,true);
            await capital.Probe(folder,large:true);
            GD.Print("STREET_PREVIEW_OK");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PrintErr(ex);GetTree().Quit(1);}
    }
}
internal partial class StreetWorld
{
    private void CheckCraft()
    {
        Require(Irregularity(.9f,95)<Irregularity(.2f,95) && Irregularity(.2f,5)<Irregularity(.2f,95),
            "Workmanship no longer reflects investment and age");
        // Compare actual finished homes. Use the same reference buildings for
        // both distances and keep this diagnostic bounded in large cities.
        static float Difference(Craft a,Craft b)
        {
            static float Tint(Color x,Color y)=>Math.Abs(x.R-y.R)+Math.Abs(x.G-y.G)+Math.Abs(x.B-y.B);
            return Tint(a.Paint,b.Paint)+Tint(a.Trim,b.Trim)+Tint(a.Roof,b.Roof)+Math.Abs(a.Pitch-b.Pitch);
        }
        double near=0,far=0;
        int pairs=0;
        foreach(var lot in homeLots.Take(250))
        {
            var close=homeLots.FirstOrDefault(l=>l.At.DistanceSquaredTo(lot.At) is >1 and <144);
            var distant=homeLots.FirstOrDefault(l=>l.At.DistanceSquaredTo(lot.At)>22500);
            if(!close.Door.Home || !distant.Door.Home || close.Width==0 || distant.Width==0)continue;
            near+=Difference(lot.Style,close.Style);far+=Difference(lot.Style,distant.Style);pairs++;
        }
        int walls=homeLots.Select(l=>l.Style.WallType).Distinct().Count();
        GD.Print($"CRAFT Y{plan.Year} paired {pairs} near {near/pairs:F3} far {far/pairs:F3} finishes {walls}");
        Require(pairs>=20 && near>0 && near<far*.8 && walls>=3,"Neighbourhood contrast lost");
        var forms=cells.Values.SelectMany(c=>c.Trunks).Select(TreeHabit).Distinct().Count();
        Require(forms>=3,"Uniform tree stands");
        GD.Print($"GROVES Y{plan.Year} local tree forms {forms}");
        foreach(var l in homeLots)
        {
            for(int face=0;face<4;face++)
            for(int level=0;level<l.Floors;level++)
            {
                float run=face<2?l.Width:l.Depth;
                bool door=face==0 && level==0;
                foreach(var opening in Windows(l,level,face))
                {
                    var pane=opening.Pane;
                    float extent=pane.HalfWidth+Math.Max(.12f,.095f+2*pane.Shutter);
                    Require(Math.Abs(pane.Centre)+extent<run && (!door || Math.Abs(pane.Centre)-extent>=.89f),
                        "Window overlaps a corner or entrance");
                    Require(pane.SillCentre-pane.HalfHeight>.48f && pane.SillCentre+pane.HalfHeight<l.Floor-.18f,
                        "Window crosses floor beam");
                }
            }
        }
    }

    private static void CheckJunctions()
    {
        var road=new Path(new(0,0),new(20,0),4,AccessKind.Street,0);
        var branch=new Path(new(10,0),new(10,8),6,AccessKind.Main,1);
        void Check(int side,float start,float end,params Path[] roads)
        {
            var gaps=KerbOpenings(road,side,roads);
            Require(gaps.Length==1 && Math.Abs(gaps[0].Start-start)<.001f &&
                Math.Abs(gaps[0].End-end)<.001f,"Wrong kerb opening at junction");
        }
        Check(-1,7,13,branch);
        Require(KerbOpenings(road,1,[branch]).Length==0,"T junction broke the far kerb");
        var crossing=branch with {A=new(10,-8)};
        Check(1,7,13,crossing);
        Check(-1,7,13,crossing);
        var skew=branch with {A=new(0,-10),B=new(20,10),Width=MathF.Sqrt(2)};
        Check(-1,11,13,skew);
        Check(1,7,9,skew);
        Check(-1,7,17,branch with {A=new(14,0),B=new(14,8)},branch);
        var next=road with {A=road.B,B=new(30,0)};
        Require(KerbOpenings(road,1,[next,road]).Length==0,"Straight kerb lost at address split");
        Check(-1,9,11,branch with {A=new(10,2),Width=2,Kind=AccessKind.Forecourt});
        GD.Print("JUNCTIONS_OK T crossing skew overlap continuation forecourt");
    }
    internal void BackToMapTest()
    {
        FocusReturned();preview=false;
        GetViewport().PushInput(new InputEventKey{Keycode=Key.Tab,PhysicalKeycode=Key.Tab,Pressed=true},true);
        Require(leaving && Input.MouseMode==Input.MouseModeEnum.Visible,"Tab did not exit with a free pointer");
    }
    internal async System.Threading.Tasks.Task Probe(string folder,bool later=false,bool large=false)
    {
        async System.Threading.Tasks.Task Save(string name)
        {
            Require(inside!=null || Clear(position),"Blocked starting point");
            GD.Print($"{name} {CityName} Y{plan.Year} | {lots.Count}/{plan.Doors.Count} lots | {bridges.Count} bridges | eye {eye.Position}");
            if(DisplayServer.GetName()=="headless")return;
            for(int i=0;i<5;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var screenshot=GetViewport().GetTexture().GetImage();
            using var file=new FileStream(System.IO.Path.Combine(folder,name+".png"),FileMode.CreateNew,System.IO.FileAccess.Write);
            file.Write(screenshot.SavePngToBuffer());
        }
        if(!later && !large)CheckJunctions();
        CheckCraft();
        Require(NearbyLandmark(new Vector2(-5000,-5000)).Site==null,"Landmark outside range");
        Require(NearbyLandmark(market.At).Site!=null,"Missing market label");
        var grounds=sites.Values.Where(l=>l.Site?.Kind==Facility.Cemetery).ToArray();
        var streetHomes=homeLots.Where(l=>l.Direct || l.Garden>0).ToArray();
        var intended=homeLots.Count(l=>l.Door.Frontage!=StreetFront.Open);
        int blocked=streetHomes.Count(l=>!Clear(V(l.Door.Gate)));
        int blockedGardens=streetHomes.Count(l=>l.Garden>0 && !Clear(l.StreetLine));
        GD.Print($"WALLS {cells.Values.Sum(c=>c.Boundaries.Count)} blocked gates {blocked}, blocked gardens {blockedGardens}");
        Require(blocked==0 && blockedGardens==0,"Street or garden access obstructed");
        Require(streetHomes.Length>=intended*.96f && streetHomes.Length>0,"Missing urban frontages");
        GD.Print($"STREET_EDGE Y{plan.Year} houses {streetHomes.Count(l=>l.Direct)}, garden walls {streetHomes.Count(l=>l.Garden>0)}, planned {intended}, other {homeLots.Count-intended}");
        foreach(var l in streetHomes)
        {
            var line=l.Threshold+l.Front*l.Garden;
            Require(Math.Abs(line.DistanceTo(V(l.Door.Gate))-ScaleMetres*l.Door.RoadHalfWidth)<.01f,"Street frontage drift");
            if(l.Garden>0)
                Require(!Clear(line+l.Right*(l.Width-.19f)),"Garden wall missing collision");
        }
        int hips=homeLots.Count(l=>l.Hip);
        int tapered=homeLots.Count(l=>Math.Abs(l.BackLeft-l.Width)+Math.Abs(l.BackRight-l.Width)>.24f);
        int stalls=lots.Count(l=>l.Stall);
        GD.Print($"LOTS Y{plan.Year} homes {homeLots.Count}, hipped {hips}, tapered {tapered}, narrow {homeLots.Count(l=>l.Width<1.35f)}, heights {string.Join(",",homeLots.GroupBy(l=>l.Floors).Select(g=>$"{g.Key}x{g.Count()}"))}, cemeteries {grounds.Length}, stalls {stalls}, market {market.Width:F2} x {market.Depth:F2} x {market.Floors} stall={market.Stall}");
        Require(hips>0 && hips<homeLots.Count && tapered>homeLots.Count/3,"Uniform residential forms");
        GD.Print($"REAR_WINGS {homeLots.Count(l=>l.Rear.Length>0)}");
        foreach(var l in homeLots)
        {
            float span=Math.Min(l.Width*2,Math.Min(l.BackWidth*2,l.Depth*2));
            Require(l.Floors==1 || l.Height+.45f*l.Rise<=1.671f*span,"Slender tower on small plot");
            Require(!Clear(l.At),"Passable house");
            if(l.Rear.Length>0)
                Require(!Clear(l.At+l.Right*l.Rear.Centre-l.Front*(l.Depth+l.Rear.Length*.5f)),"Passable rear wing");
        }
        foreach(var ground in grounds)
        {
            Require(!Clear(ground.GroundPoint(ground.Width,0)),"Cemetery wall can be crossed");
            Require(Clear(ground.Threshold) && Clear(ground.At),$"Cemetery {ground.Door.Site} gate or aisle blocked");
            foreach(var l in lots.Where(l=>l.Site?.Kind==Facility.Shop || l.Stall))
            {
                float distance=l.At.DistanceTo(ground.At);
                if(distance>l.Radius+ground.Radius+5)continue;
                var axis=(ground.At-l.At).Normalized();
                float wall=Math.Abs(ground.Right.Dot(axis))*ground.Width+Math.Abs(ground.Front.Dot(axis))*ground.Depth;
                float reach=0;
                foreach(int side in new[]{-1,1})
                {
                    reach=Math.Max(reach,(l.GroundPoint(side*l.Width,-l.Depth)-l.At).Dot(axis));
                    reach=Math.Max(reach,(l.GroundPoint(side*l.Width,l.Depth)-l.At).Dot(axis));
                    if(l.Stall)reach=Math.Max(reach,(l.GroundPoint(side*(l.Span+.23f),l.Depth+2.12f)-l.At).Dot(axis));
                }
                Require(distance-wall-reach>1.3f,$"Shop {l.Door.Site} inside cemetery {ground.Door.Site} margin {distance-wall-reach:F2}");
            }
        }
        foreach(var lot in homeLots)
        {
            var house=properties[lot.Door];var rooms=layouts[lot.Door];
            Require(house.Deeds.Length>0 && house.Deeds[0].Year==house.Built && house.Deeds[^1].Year<=plan.Year &&
                house.Residents.Length is >=1 and <=4 && house.Owner==house.Residents[0].Name,"Missing history");
            Require(rooms.Rooms.Length==lot.Floors && rooms.Stairs.Length+1==lot.Floors &&
                rooms.Contents.Length>0,"Empty home or missing stairs");
            for(int n=0;n<lot.Floors;n++)
                for(float z=.3f;z<rooms.Depth-.24f;z+=.23f)Require(rooms.Free(0,z,n),"Blocked central aisle");
        }
        GD.Print($"PARCEL_OK Y{plan.Year}");
        if(large)
        {
            Require(lots.Count==plan.Doors.Count && lots.Count>3000,"Capital incomplete");
            await Save("Capital");return;
        }
        if(later)
        {
            Require(lots.Count==plan.Doors.Count,"Lost doors");
            await Save("Home");
            foreach(bool garden in new[]{false,true})
            {
                Jump(garden?7:6);
                Require(streetHomes.Any(l=>l.Direct!=garden && position==V(l.Door.Gate)),"Street shortcut missed its target");
                await Save(garden?"Garden":"Street");
            }
            Jump(8);await Save("Handbuilt");
            var uneven=position;
            Jump(9);await Save("Regular");
            Require(position.DistanceTo(uneven)>1,"Workmanship shortcuts coincide");
            VisitWorkshop();
            var sampleHome=inside!.Value;
            Require(inside.HasValue && household.Count>0 && !rain.Visible,"Home visit failed");
            Move(-sampleHome.Front*(layout.Depth*.39f-.56f));
            yaw+=MathF.PI*.74f;pitch=-.23f;SetEye();TickPeople(.1f);
            await Save("Workshop");
            Journal();await Save("Deeds");Journal();
            showJournal=false;
            yaw-=MathF.PI*.74f;
            Move(sampleHome.Front*(layout.Depth*.39f-.56f));
            var flight=layout.Stairs[0];
            Move(sampleHome.Right*flight.X);
            Move(-sampleHome.Front*(flight.End-.3f));
            Require(storey==1 && altitude==layout.Floor,"Could not climb flight");
            Move(-sampleHome.Right*flight.X);
            yaw+=MathF.PI;SetEye();TickPeople(.1f);
            await Save("Upstairs");
            var upstairsSpot=Location;
            ExitHouse();Arrive(upstairsSpot);
            Require(Location==upstairsSpot && altitude==layout.Floor,"Upstairs return lost the room or floor");
            Move(sampleHome.Right*flight.X);
            Move(sampleHome.Front*(flight.End-.3f));
            Require(storey==0 && altitude==0,"Could not descend flight");
            NextHousehold();
            Require(visitAddress==sampleHome.Door.First+1 && occupants!.Number==visitAddress,"Shared entrance failed");
            Move(sampleHome.Front);
            Require(inside==null && Clear(position),"Door exit failed");
            GD.Print("INTERIOR_OK journal household furniture stairs exit");
            Jump(4);
            hud.Visible=false;
            eye.Position+=Vector3.Up*22;
            eye.Rotation=new(-.91f,yaw,0);
            await Save("Roofs");
            var crossing=plan.Ways.Where(w=>w.Kind is AccessKind.Main or AccessKind.Street)
                .SelectMany(w=>new[]{V(w.A),V(w.B)}).GroupBy(p=>p)
                .Where(g=>g.Count()>=3 && Clear(g.Key)).OrderByDescending(g=>g.Count())
                .ThenBy(g=>g.Key.DistanceSquaredTo(market.At)).First();
            position=crossing.Key;Stream(true);
            eye.Position=Ground(position)+Vector3.Up*19;
            eye.Rotation=new(-MathF.PI*.5f,0,0);
            await Save("Junction");
            hud.Visible=true;
            Jump(3);await Save("Bridge");
            var span=bridges[0];
            position=span.A;Move(span.B-span.A);
            Require(position.DistanceTo(span.B)<.15f,"Bridge passage obstructed");
            return;
        }
        Require(lots.Count==plan.Doors.Count,"Lost doors");
        await Save("Market");
        // Send input into the viewport, exercising the same callbacks as a
        // player without moving the Windows pointer or injecting OS keys.
        var initial=position;
        var initialYaw=yaw;
        void Send(InputEvent ev)=>GetViewport().PushInput(ev,true);
        void KeyEvent(Key key,bool down)=>Send(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down});
        void Mouse(Vector2 p,bool down)=>Send(new InputEventMouseButton{Position=p,GlobalPosition=p,
            ButtonIndex=MouseButton.Left,ButtonMask=down?MouseButtonMask.Left:0,Pressed=down});
        FocusReturned();preview=false;
        KeyEvent(Key.W,true);Advance(.06f);KeyEvent(Key.W,false);
        Require(position.DistanceTo(initial)>.08f,"Keyboard blocked without mouse capture");
        var stopped=position;Advance(.06f);
        Require(position==stopped,"Key release did not stop movement");
        KeyEvent(Key.Up,true);Advance(.05f);FocusLost();FocusReturned();
        var reset=position;Advance(.05f);
        Require(reset!=stopped && reset==position && held.Count==0,"Focus change did not release movement");
        var forward=Vector2.Up.Rotated(-initialYaw);
        void VerifyStep(string name)
        {
            Require((position-initial).Dot(forward)>.3f && held.Count==0 && padKey==Key.None,name);
            var end=position;Advance(.05f);
            Require(position==end,"Movement continued after "+name);
            position=initial;SetEye();
        }
        position=initial;
        KeyEvent(Key.W,true);KeyEvent(Key.W,false);
        VerifyStep("same-frame W tap");
        foreach(bool down in new[]{true,false})
            Send(new InputEventKey{Keycode=Key.W,PhysicalKeycode=Key.X,Pressed=down});
        VerifyStep("logical W with unrelated scan code");
        Send(new InputEventKey{Unicode='w',Pressed=true});
        VerifyStep("text-only w");
        var pad=PadRect(hud.Size,Key.W).GetCenter();
        Mouse(pad,true);Mouse(pad,false);
        VerifyStep("mouse pad click");
        Require(inspected==null,"Walking selected a building");
        Mouse(pad,true);Advance(.08f);Advance(.08f);Advance(.08f);
        Require(position.DistanceTo(initial)>.5f && Lit(Key.W),"Mouse hold did not walk");
        Mouse(pad,false);VerifyStep("pad release");
        Mouse(pad,true);FocusLost();FocusReturned();Advance(.08f);
        Require(position==initial && !Lit(Key.W),"Pad kept moving on focus loss");
        KeyEvent(Key.W,true);
        for(int frame=0;frame<6;frame++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        Require(position!=initial && Lit(Key.W),"W did not move in the running scene");
        KeyEvent(Key.W,false);
        position=initial;SetEye();
        GD.Print("STREET_REMOTE_OK tap logical unicode pad click hold release focus frames");
        var centre=GetViewport().GetVisibleRect().Size*.5f;
        Mouse(centre,true);
        Send(new InputEventMouseMotion{ButtonMask=MouseButtonMask.Left,Position=centre+Vector2.Right*33,Relative=Vector2.Right*33});
        Mouse(centre+Vector2.Right*33,false);
        Require(yaw!=initialYaw && dragButton==MouseButton.None,"Drag did not turn and release");
        Require(Input.MouseMode==Input.MouseModeEnum.Visible,"Mouse captured");
        KeyEvent(Key.E,true);KeyEvent(Key.E,false);
        Require(inspected!=null && locateButton.Visible,"Inspect action failed");
        KeyEvent(Key.Escape,true);KeyEvent(Key.Escape,false);
        Require(inspected==null && !leaving,"Escape should close building information");
        yaw=initialYaw;position=initial;SetEye();
        var pixel=eye.UnprojectPosition(Ground(market.Threshold)+Vector3.Up*1.5f);
        Mouse(pixel,true);Mouse(pixel,false);
        Require(inspected?.Door==market.Door,"Shop click did not select the correct entrance");
        preview=true;
        await Save("Inspect");
        Require(doorButton.Visible,"Missing enter button");
        preview=false;
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        var buttonPoint=doorButton.GetGlobalRect().GetCenter();
        Send(new InputEventMouseMotion{Position=buttonPoint,GlobalPosition=buttonPoint});
        Mouse(buttonPoint,true);Mouse(buttonPoint,false);
        Require(inside?.Door==market.Door,"Enter button failed");
        KeyEvent(Key.F,true);KeyEvent(Key.F,false);
        Require(inside==null && Clear(position),"F exit failed");
        position=initial;yaw=initialYaw;pitch=.18f;SetEye();preview=true;
        ShowDetails(null);
        GD.Print("STREET_INPUT_OK move release focus drag inspect click");

        var old=position;
        var choices=Enumerable.Range(0,24).Select(i=>Vector2.FromAngle(i*MathF.Tau/24));
        foreach(var dir in choices)
        {
            Move(dir*4);
            if(position.DistanceTo(old)>2)break;
            position=old;
        }
        Require(position.DistanceTo(old)>2,"Cannot leave market");
        Require(!Clear(market.At),"Entered solid wall");
        position=market.Threshold+market.Front*1.1f;
        Require(Clear(position),"Blocked market exit");
        Move(-market.Front*5);
        Require((position-market.At).Dot(market.Front)>=market.Depth,"Passed through market wall");
        Require(walkers.Count>0,"No pedestrians");
        var pedestrian=walkers[0].Distance;
        TickPeople(.55f);Require(walkers[0].Distance!=pedestrian,"Frozen pedestrians");
        var x=position.X;
        var water=new Vector2(x,valley.River(x/ScaleMetres)*ScaleMetres);
        Require(!Clear(water) || Deck(water),"Walked on water");
        var bank=NearestOpen(water);
        Require(Clear(bank) && bank.DistanceTo(water)<60,"River click missed both banks");
        Jump(2);await Save("Church");
        if(grounds.Length>0)
        {
            Jump(5);await Save("Cemetery");
        }
        Jump(3);await Save("River");
        foreach(var finish in new[]{Finish.Lime,Finish.Oak,Finish.Stone,Finish.Slate,Finish.Setts,Finish.Turf,Finish.Earth})
        {
            var surface=(StandardMaterial3D)paints[(int)finish];
            Require(surface.AlbedoTexture!=null && surface.NormalEnabled && surface.NormalTexture!=null,"Missing surface "+finish);
        }
        Jump(1);
        // Allow GUI layout and visibility changes to settle even when screenshots are skipped.
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        FocusReturned();
        preview=false;
        var weatherPoint=rainButton.GetGlobalRect().GetCenter();
        Send(new InputEventMouseMotion{Position=weatherPoint,GlobalPosition=weatherPoint});
        Mouse(weatherPoint,true);Mouse(weatherPoint,false);
        Require(raining && inspected==null && !leaving,
            $"Weather button {rainButton.GetGlobalRect()} visible={rainButton.IsVisibleInTree()} in {GetViewport().GetVisibleRect()} missed");
        Mouse(weatherPoint,true);Mouse(weatherPoint,false);
        Require(!raining,"Clear click did not end rain");
        KeyEvent(Key.H,true);KeyEvent(Key.H,false);
        Require(!hud.Visible && !mapButton.IsVisibleInTree(),"Hidden interface still has buttons");
        KeyEvent(Key.T,true);KeyEvent(Key.T,false);
        Require(sunset && lamps.Any(l=>l.Visible),"Market lanterns did not switch on");
        preview=true;
        for(int i=0;i<30 && walkers.Any(w=>w.Body.Visible && w.Body.Position.DistanceTo(eye.Position)<3.5f);i++)
            TickPeople(.28f);
        await Save("Evening");
        preview=false;
        KeyEvent(Key.R,true);KeyEvent(Key.R,false);
        Require(rain.Visible && raining,"Rain disabled");
        preview=true;await Save("Rain");
        Weather();TimeOfDay();
        Require(!rain.Visible && !sunset && lamps.All(l=>!l.Visible),"Daylight did not reset");
        GD.Print("STREET_ART_OK surfaces dusk lamps rain daylight");
    }
}
