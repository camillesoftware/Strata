using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Strata.Contracts;
using Strata.Core;
using Strata.Storage;
using Strata.Simulation;

public partial class SurveyView
{
    private readonly ExploreMap explorerMap = new();
    private readonly MarginContainer explorerScreen = new();
    private EdrinHistory? chronicle;
    private Button explorerEntry=null!, explorerExit=null!, hideDetails=null!, travelIn=null!, recordPrev=null!, recordNext=null!,
        reverseTime=null!, advanceTime=null!, backYear=null!, aheadYear=null!, focusPick=null!, pauseTime=null!;
    private Label pickedKind=null!,pickedName=null!,pickedBody=null!,pickedPlace=null!,clockYear=null!, spanLabel=null!,
        explorerStatus=null!,recordBody=null!,yearSummary=null!;
    private OptionButton townsMenu=null!,roofMenu=null!,speedMenu=null!;
    private HSlider yearsBar=null!;
    private PanelContainer information=null!;
    private ScrollContainer scrollInfo=null!;
    private Control clockStrip=null!, travelStrip=null!,mapRow=null!,bookRow=null!;
    private int timeDirection, recordIndex;
    private bool explorerLoading;
    private double accumulated;
    private int[] townsOrder=[];
    private VillageYear CurrentPage => explorerMap.Page!;
    private VillageTown ActiveTown => CurrentPage.Towns[explorerMap.HighlightTown];

    private void BuildExplorer(Control bar)
    {
        explorerEntry=ActionButton(bar,"Explore Edrin",()=>_ = OpenExplorer());
        Add(this,explorerScreen);
        explorerScreen.Visible=false;
        explorerScreen.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach(var edge in new[]{"top","bottom","left","right"}) explorerScreen.AddThemeConstantOverride("margin_"+edge,14);
        var root=Add(explorerScreen,new VBoxContainer());
        var top=Add(root,new HFlowContainer());
        Label Line(Control group,string title, int size=0)
        {
            var l=Add(group,new Label {Text=title, SizeFlagsVertical=SizeFlags.ShrinkCenter});
            if(size>0) l.AddThemeFontSizeOverride("font_size",size);
            l.AddThemeColorOverride("font_color",Accent);
            return l;
        }
        OptionButton Menu(Control parent,string label,int width,string[] choices,Action<int> select)
        {
            var menu=Target(parent,new OptionButton {ClipText=true,FitToLongestItem=false},label);
            menu.CustomMinimumSize=new(width,height);
            foreach (string entry in choices) menu.AddItem(entry);
            menu.ItemSelected+=i=>select((int)i);
            return menu;
        }
        placeHeader=Line(top,"STRATA   /   EDRIN    ",21);
        valleyToggle=ActionButton(top,"Random village",SwitchVillage);
        localStrip=Add(top,new HBoxContainer {Visible=false});
        ActionButton(localStrip,"New land",()=>NewValley(Random.Shared.Next(1,1000000)));
        seedBox=Add(localStrip,new SpinBox{MinValue=1,MaxValue=999999,Value=1,CustomMinimumSize=new(132,height),AccessibilityName="Land seed"});
        ActionButton(localStrip,"Generate",()=>NewValley((int)seedBox.Value));
        ActionButton(localStrip,"Fields",()=>Navigate(2));
        ActionButton(localStrip,"Village",()=>Navigate(3));
        ActionButton(localStrip,"House",()=>Navigate(4));
        explorerMap.VisitLocal=VisitLocal;
        travelStrip=Add(top,new HBoxContainer());
        ActionButton(travelStrip,"Planet",()=>Navigate(0));
        ActionButton(travelStrip,"Region",()=>Navigate(1));
        ActionButton(travelStrip,"Fields",()=>Navigate(2));
        ActionButton(travelStrip,"Village",()=>Navigate(3));
        travelIn=ActionButton(travelStrip,"House",()=>Navigate(4));
        townsMenu=Menu(top,"Go to settlement",195,[],i=>
        {
            if(explorerMap.Page==null) return;
            InspectPoint(new(townsOrder[i]),false);
            Navigate(3);
        });
        roofMenu=Menu(top,"Roof visibility",163,["Auto roofs","Hide roofs","Show roofs"],i=>
        {
            explorerMap.RoofMode=i;
            if(explorerMap.Valley!=null) { explorerMap.LocalFixture=-1;DescribeLocal(); }
            else if(explorerMap.Selection.Fixture>=0 && !explorerMap.RoofsOff)
                InspectPoint(explorerMap.Selection with { Fixture=-1 },false);
            explorerMap.QueueRedraw(); explorerMap.GrabFocus();
        });
        hideDetails=ActionButton(top,"Hide info",ToggleDetails);
        explorerExit=ActionButton(top,"World atlas",()=>_ = LeaveExplorer());
        explorerStatus=Text(root,"Preparing Edrin…",true);
        explorerStatus.AccessibilityLive=AccessibilityServer.AccessibilityLiveMode.Polite;

        var row=Add(root,new HBoxContainer { SizeFlagsVertical=SizeFlags.ExpandFill });
        mapRow=row;
        explorerMap.CustomMinimumSize=new(260,180);
        explorerMap.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        explorerMap.SizeFlagsVertical=SizeFlags.ExpandFill;
        explorerMap.ClipContents=true;
        explorerMap.FocusMode=FocusModeEnum.All;
        explorerMap.MouseFilter=MouseFilterEnum.Stop;
        explorerMap.AccessibilityName="Edrin map. Pan with WASD or arrows. Plus or minus zoom. Enter inspects the centre, Shift Enter goes closer.";
        explorerMap.Inspected=InspectPoint;
        explorerMap.Changed=UpdateSpan;
        explorerMap.StepYear=StepHistory;
        explorerMap.TogglePlay=()=>PlayHistory(timeDirection==0 ? 1 : 0);
        explorerMap.Tick=TickHistory;
        explorerMap.FocusEntered+=explorerMap.QueueRedraw;
        explorerMap.FocusExited+=explorerMap.QueueRedraw;
        explorerMap.Resized+=explorerMap.Refit;
        Add(row,explorerMap);
        information=Add(row,new PanelContainer());
        information.AddThemeStyleboxOverride("panel",Surface("12222D","365360"));
        scrollInfo=Add(information,new ScrollContainer {FollowFocus=true,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled});
        var side=Add(scrollInfo,new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill});
        familyMenu=Menu(side,"Follow a family",160,[],SelectFamily);
        stockMenu=Menu(side,"Find livestock",160,["Find livestock","Cattle","Sheep","Goats","Chickens","Rabbits"],FindStock);
        stockMenu.Visible=familyMenu.Visible=false;
        pickedKind=Text(side,"",true);
        pickedName=Text(side);
        pickedName.AddThemeFontSizeOverride("font_size",23);
        pickedName.AccessibilityLive=AccessibilityServer.AccessibilityLiveMode.Polite;
        pickedPlace=Text(side,"",true);
        focusPick=ActionButton(side,"Focus selection",()=>FocusOn(explorerMap.Selection));
        Add(side,new HSeparator());
        pickedBody=Text(side);
        bookRow=Add(side,new HFlowContainer());
        recordPrev=ActionButton(bookRow,"Previous record",()=>ReadExplorerRecord(recordIndex-1));
        recordNext=ActionButton(bookRow,"Next record",()=>ReadExplorerRecord(recordIndex+1));
        recordBody=Text(side,"",true);
        Add(side,new HSeparator());
        yearSummary=Text(side,"",true);

        var nav=Add(root,new HFlowContainer());
        void Magnify(float factor) { explorerMap.ZoomAt(factor,explorerMap.Size/2); explorerMap.GrabFocus(); }
        ActionButton(nav," − ",()=>Magnify(1/1.6f)).AccessibilityName="Zoom out";
        ActionButton(nav," + ",()=>Magnify(1.6f)).AccessibilityName="Zoom in";
        spanLabel=Line(nav,"");
        var hint=Line(nav,"    Drag or WASD to pan    ·    Wheel to zoom    ·    Click to inspect    ·    Double-click to focus");
        var foot=Add(root,new HFlowContainer());
        clockStrip=foot;
        clockYear=Line(foot,"Year 26   ",21);
        clockYear.CustomMinimumSize=new(107,0);
        backYear=ActionButton(foot,"−1",()=>StepHistory(-1));
        backYear.AccessibilityName="Previous year";
        reverseTime=ActionButton(foot,"Reverse",()=>PlayHistory(-1));
        pauseTime=ActionButton(foot,"Pause",()=>PlayHistory(0));
        advanceTime=ActionButton(foot,"Play",()=>PlayHistory(1));
        aheadYear=ActionButton(foot,"+1",()=>StepHistory(1));
        aheadYear.AccessibilityName="Next year";
        // Keep each replay control in place when reaching either end of the record.
        foreach(var button in new[] {backYear,reverseTime,pauseTime,advanceTime,aheadYear,travelIn})
            button.AddThemeStyleboxOverride("disabled",Surface("101C26","394C59"));
        speedMenu=Menu(foot,"Years per second",122,["1 yr/s","2 yr/s","5 yr/s"],_=>explorerMap.GrabFocus());
        speedMenu.Select(1);
        var scale=Add(foot,new HBoxContainer { SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new(230,0) });
        startLabel=Line(scale,"  26");
        yearsBar=Add(scale,new HSlider { SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ShrinkCenter,
            Step=1,MinValue=26,MaxValue=185,TickCount=17,AccessibilityName="Replay year" });
        yearsBar.ValueChanged+=year=>{ if(!switchingLand){PlayHistory(0,false); SeekHistory((int)year);} };
        endLabel=Line(scale,"185");
        void Arrange()
        {
            var size=explorerScreen.Size;
            hint.Visible=size.X*100/percent>=990;
            information.CustomMinimumSize=new(Math.Min(size.X*.42f,Math.Clamp(size.X*.25f,300,410)*percent/100f),0);
            townsMenu.CustomMinimumSize=new(195*percent/100f,height);
            roofMenu.CustomMinimumSize=new(163*percent/100f,height);
            speedMenu.CustomMinimumSize=new(122*percent/100f,height);
        }
        explorerScreen.Resized+=Arrange;
        explorerScreen.VisibilityChanged+=Arrange;
        Arrange();
    }

    private void ToggleDetails()
    {
        information.Visible=!information.Visible;
        hideDetails.Text=hideDetails.AccessibilityName=information.Visible?"Hide info":"Show info";
        explorerMap.GrabFocus();
    }

    private void UpdateSpan()
    {
        float width=explorerMap.Across;
        spanLabel.Text=(width>=1000 ? $"{width/1000:N1} km" : $"{width:N1} m")+" across";
    }
    private async Task OpenExplorer()
    {
        if (explorerLoading || atlasBusy || Mode!=SurveyMode.WorldBuilder) return;
        explorerScreen.Visible=true;
        workshopScreen.Visible=atlasScreen.Visible=villageScreen.Visible=false;
        explorerMap.Contrast=contrast;
        if (explorerMap.Page!=null) { explorerMap.GrabFocus(); return; }
        explorerLoading=true;
        explorerExit.Disabled=true;
        mapRow.Visible=travelStrip.Visible=clockStrip.Visible=townsMenu.Visible=roofMenu.Visible=hideDetails.Visible=false;
        explorerStatus.Text="Drawing the planet and loading the Edrin history…";
        try
        {
            var token=atlasLifetime.Token;
            var plan=new SurveyDraft().Capture(5062,new(-16.33250803,-139.69979153));
            var loaded=await Task.Run(()=>
            {
                var world=new WorldRelief(plan,token);
                var land=SurveyPackage.Create(plan,SurveyMode.WorldBuilder,Territory.Preview).VisibleLand!;
                if (land.Id!="1/5062/-16.33250803/-139.69979153" || land.Width!=400 || land.Rows!=200)
                    throw new InvalidOperationException("The terrain does not match the Edrin record.");
                return (world,land);
            },token);
            if(token.IsCancellationRequested || Mode!=SurveyMode.WorldBuilder) return;
            chronicle=new EdrinHistory();
            explorerMap.LoadLand(loaded.world,loaded.land);
            explorerMap.LoadYear(chronicle.Read(chronicle.First));
            yearsBar.MinValue=chronicle.First; yearsBar.MaxValue=chronicle.Last;
            mapRow.Visible=travelStrip.Visible=clockStrip.Visible=townsMenu.Visible=roofMenu.Visible=hideDetails.Visible=true;
            townsMenu.Clear();
            townsOrder=Enumerable.Range(0,CurrentPage.Towns.Length).OrderBy(i=>CurrentPage.Towns[i].Name).ToArray();
            foreach(int i in townsOrder) townsMenu.AddItem(CurrentPage.Towns[i].Name);
            int t=Array.FindIndex(CurrentPage.Towns,v=>v.Name=="Heatherwood");
            InspectPoint(new(t,0,0),false);
            RefreshClock();
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            if (explorerMap.Page!=null) Navigate(3);
        }
        catch (OperationCanceledException) { }
        catch (Exception e)
        {
            explorerStatus.Text="Could not open Edrin. "+e.Message;
            GD.PrintErr(e);
            chronicle?.Dispose(); chronicle=null;
            explorerMap.ClearExplorer();
        }
        finally { if(!atlasLifetime.IsCancellationRequested) {explorerLoading=false; explorerExit.Disabled=false;} }
    }
    private async Task LeaveExplorer()
    {
        if (explorerLoading) return;
        PlayHistory(0,false);
        if(explorerMap.Valley!=null) SwitchVillage();
        explorerScreen.Visible=false;
        await ReturnToAtlas();
    }
    private void ClearExplorer()
    {
        timeDirection=0;
        chronicle?.Dispose(); chronicle=null;
        observedTown=null;
        explorerScreen.Visible=false;
        explorerMap.ClearExplorer(); townsMenu.Clear();
        pickedKind.Text=pickedName.Text=pickedBody.Text=pickedPlace.Text=recordBody.Text=yearSummary.Text=explorerStatus.Text="";
        townsOrder=[];
        rollNames=[];familyMenu.Clear();stockMenu.Visible=familyMenu.Visible=false;
    }
}
