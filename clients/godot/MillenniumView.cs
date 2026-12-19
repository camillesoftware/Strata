using System;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

public partial class SurveyView
{
    private PanelContainer? millennium;
    private EmpireCanvas em=null!;
    private OptionButton emCity=null!,emPolicy=null!,emLayer=null!,emReport=null!,emLine=null!,emJump=null!;
    private Label emTitle=null!,emStat=null!,emRank=null!,emMessage=null!,emYear=null!,emGuide=null!,emText=null!;
    private SpinBox emSeed=null!,emDoor=null!;
    private Control emGraph=null!;
    private HSlider emTime=null!;
    private ScrollContainer emScroll=null!;
    private Godot.Timer emClock=null!;
    private int emDirection;
    private (int City,int Plot,int Door) selectionKey;
    private Hearth[]? familyLine;
    private bool fromAtlas;
    private static readonly string[] Policies=["Royal court","Free cities · Y420","Rent reform · Y420","Invasion · Y700"];
    private void ShowEmpire()
    {
        if(millennium==null)BuildEmpire();
        fromAtlas=!explorerScreen.Visible;
        if(!fromAtlas)PlayHistory(0,false);
        millennium!.Visible=true;
        millennium.MoveToFront();
        if(em.History==null)GenerateEmpire(true);
        em.GrabFocus();
    }
    private void CloseEmpire()
    {
        emClock.Stop();
        millennium!.Visible=false;
        if(fromAtlas && !atlasScreen.Visible)_=OpenExplorer();
    }
    private void BuildEmpire()
    {
        var outer=millennium=Add(this,new PanelContainer{Visible=false});
        outer.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        outer.AddThemeStyleboxOverride("panel",Surface("0C1921","0C1921",0));
        var root=Add(outer,new VBoxContainer());
        var top=Add(root,new HFlowContainer());
        Label Caption(Control parent,string s,int px,Color colour)
        {
            var l=Add(parent,new Label{Text=s,SizeFlagsVertical=SizeFlags.ShrinkCenter});
            l.AddThemeColorOverride("font_color",colour);
            l.AddThemeFontSizeOverride("font_size",px);
            return l;
        }
        OptionButton Menu(Control parent,string title,int w,string[] entries,Action<int> select)
        {
            var button=Add(parent,new OptionButton{FitToLongestItem=false,ClipText=true,CustomMinimumSize=new(w,39),AccessibilityName=title});
            foreach(var item in entries)button.AddItem(item);
            button.ItemSelected+=i=>select((int)i);
            return button;
        }
        Caption(top,"STRATA   /   CITIES  ",18,Accent);
        ActionButton(top,"Country",()=>SwitchMap(0));
        ActionButton(top,"City",()=>SwitchMap(1));
        streetButton=ActionButton(top,"3D view",OpenStreet);
        streetButton.TooltipText="Click anywhere on a city map to choose your 3D position. Tab returns here.";
        emCity=Menu(top,"Settlement",134,[],PickTown);
        emLayer=Menu(top,"Map",143,["Trade routes","Streets","Districts","Growth","Patrons","Congregations","Transport","Buildings","Walking","Wildlife","Climate"],SwitchMap);
        emPolicy=Menu(top,"Government",191,Policies,_=>GenerateEmpire(false));
        emSeed=Add(top,new SpinBox{MinValue=1,MaxValue=999999,Value=6,CustomMinimumSize=new(104,40),AccessibilityName="Country seed"});
        ActionButton(top,"Generate",()=>GenerateEmpire(true));
        ActionButton(top,"Cultures",ChangeCustoms);
        ActionButton(top,"Transport",OpenTransport);
        ActionButton(top,"Buildings",OpenBuildings);
        ActionButton(top,"Walk",OpenWalks);
        ActionButton(top,"Back",CloseEmpire);
        SocialControls(root);
        emMessage=Caption(root,"",16,new("AAC6CC"));
        var body=Add(root,new HBoxContainer{SizeFlagsVertical=SizeFlags.ExpandFill});
        em=Add(body,new EmpireCanvas{ClipContents=true,SizeFlagsHorizontal=SizeFlags.ExpandFill,FocusMode=FocusModeEnum.All});
        em.PickCity=i=>{PickTown(i);SwitchMap(1);};
        em.OnWalkPoint=()=>emClock.Stop();
        em.PickDistrict=i=>{emClock.Stop();em.Plot=i;emDoor.Value=1;Report(em.Layer==10?17:em.Layer==9?16:em.Layer==8?15:em.Layer==7?14:em.Layer==6?13:i<0?0:3);};
        var panel=Add(body,new PanelContainer{CustomMinimumSize=new(353,0)});
        panel.AddThemeStyleboxOverride("panel",Surface("132731","365360"));
        var side=Add(panel,new VBoxContainer());
        emRank=Caption(side,"",14,Accent);
        emTitle=Caption(side,"",28,new("F5E8C7"));
        emStat=Caption(side,"",18,new("A4DFCE"));
        emGraph=Add(side,new Control{CustomMinimumSize=new(300,103),MouseFilter=MouseFilterEnum.Stop,TooltipText="Click to visit a year"});
        emGraph.Draw+=DrawEmpireHistory;
        emGraph.GuiInput+=e=>{if(e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} b)SeekEmpire((int)(1000*b.Position.X/emGraph.Size.X)+1);};
        emReport=Menu(side,"Inspect",270,["Population and supply","Land and credit","Merchant dynasties","District and household","Country accounts","Crises and public works","Grain suppliers","Family and succession","Faith and government","Knowledge and adoption","District founders","Compare histories","Local congregations","Streets and stables","Building register","Walking and gatherings","Wildlife survey","Climate and hazards","Regional kitchens","Herds and dairy","Mines and foundries"],Report);
        emReport.AddItem("River basin");
        riverChoice=Menu(side,"River scenario",270,RiverNames,i=>OpenRiver(i));
        riverChoice.SetItemDisabled(0,true);
        ClimateControls(side);
        wildlifeGroup=Menu(side,"Species group",270,Enum.GetNames<SpeciesGroup>(),SelectGroup);
        wildlifeSpecies=Menu(side,"Species",270,[],i=>SelectSpecies(wildlifeSpecies.GetItemId(i)));
        FillSpecies(SpeciesGroup.Birds);
        BuildingControls(side);
        WalkControls(side);
        visitCourt=ActionButton(side,"Visit a home with stables",VisitCourt);
        visitCourt.Visible=false;
        emLine=Menu(side,"Trading house",270,EmpireHistory.Houses.Select((s,j)=>s+"  ·  "+EmpireHistory.Businesses[j]).ToArray(),_=>RefreshEmpire());
        emDoor=Add(side,new SpinBox{MinValue=1,MaxValue=1,Value=1,TooltipText="Household number",AccessibilityName="Household at this address"});
        emDoor.ValueChanged+=_=>RefreshEmpire();
        emScroll=Add(side,new ScrollContainer{HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,SizeFlagsVertical=SizeFlags.ExpandFill});
        emText=Text(emScroll,"");
        emText.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        emText.AddThemeFontSizeOverride("font_size",16);
        emGuide=Text(root,"",true);
        var actions=Add(root,new HFlowContainer());
        emYear=Caption(actions,"Year 1000",20,new("F8D494"));
        emYear.CustomMinimumSize=new(114,0);
        ActionButton(actions,"−1",()=>SeekEmpire(em.Date-1));
        ActionButton(actions,"Reverse",()=>RunEmpire(-1));
        ActionButton(actions,"Pause",()=>emClock.Stop());
        ActionButton(actions,"Play",()=>RunEmpire(1));
        ActionButton(actions,"+1",()=>SeekEmpire(em.Date+1));
        ActionButton(actions,"1 million",()=>JumpEmpire(4));
        ActionButton(actions,"Peak",()=>JumpEmpire(5));
        emJump=Menu(actions,"Milestone or event",190,["Jump to…","100,000","250,000","500,000","1 million","Peak","Biggest decline","Next fire","Next outbreak","Next war","Next revolt","Next default"],JumpEmpire);
        ActionButton(actions,"Reset map",()=>{em.ResetLens();Report(em.Layer==10?17:em.Layer==9?16:em.Layer==8?15:em.Layer==7?14:em.Layer==6?13:0);});
        emTime=Add(root,new HSlider{MinValue=1,MaxValue=1000,Step=1,TickCount=21,AccessibilityName="Year from 1 to 1000"});
        emTime.ValueChanged+=v=>SeekEmpire((int)v);
        emClock=new Godot.Timer{WaitTime=.15};
        outer.AddChild(emClock);
        emClock.Timeout+=()=>{int next=em.Date+emDirection;if(next<1 || next>1000)emClock.Stop();else{em.Date=next;RefreshEmpire();}};
    }
    private void RunEmpire(int direction)
    {
        emDirection=direction;emClock.Start();
    }
    private void GenerateEmpire(bool initial)
    {
        emClock.Stop();
        var data=new EmpireHistory((int)emSeed.Value,(ImperialPolicy)emPolicy.Selected,SettingsForRun(),useTransport,useBuildings,useWalking,climate:em.History?.ClimateEnabled??true,watershed:em.History?.Watershed);
        DisplayEmpire(data,initial);
    }
    private void DisplayEmpire(EmpireHistory data,bool initial)
    {
        lastSociety=em.History is {Society:not null} previous && previous.Seed==data.Seed && previous.Policy==data.Policy?previous:null;
        applySociety.Text="Run history";
        if(initial || em.History?.Seed!=data.Seed)em.ResetLocations();
        em.History=data;
        em.Chosen=-1;
        familyLine=null;
        emCity.Clear();
        foreach(var s in data.Sites)emCity.AddItem(s.Name);
        if(initial)
        {
            em.City=data.Seat;
            em.Date=data.First(em.City,1000000);
            if(em.Date==0)em.Date=data.Peak(em.City);
            em.Layer=1;
            em.ResetLens();
            emReport.Select(0);
        }
        emCity.Select(em.City);emLayer.Select(em.Layer);
        RefreshEmpire();
    }
    private void SwitchMap(int mode)
    {
        if(mode==10 && !em.History.ClimateEnabled)
        {
            emLayer.Select(em.Layer);
            emReport.Select(em.Layer==8?15:em.Layer==9?16:0);
            emGuide.Text="This archive uses the original harvest model. Open Climate.cmd to explore a weather-driven history.";
            return;
        }
        if(mode==8 && !useWalking){OpenWalks();return;}
        if(mode==7 && !useBuildings){OpenBuildings();return;}
        if(mode==6 && !useTransport){OpenTransport();return;}
        if(mode is 4 or 5 && !useCustoms)OpenCustoms();
        em.Layer=mode;emLayer.Select(mode);
        if(mode==8){FirstWalk();return;}
        if(mode==7){ChooseVillage();ShowLocal(-1);return;}
        em.ResetLens();Report(mode==10?17:mode==9?16:mode==0?4:mode==4?10:mode==5?12:mode==6?13:0);
    }
    private void PickTown(int city)
    {
        emCity.Select(city);em.City=city;em.ResetLens();
        if(em.Layer==8){FirstWalk();return;}
        if(em.Layer==7){ChooseVillage();ShowLocal(-1);return;}
        Report(emReport.Selected>=18?emReport.Selected:em.Layer==10?17:em.Layer==9?16:em.Layer==6?13:0);
    }
    private void Report(int report)
    {
        if(report==17 && em.Layer!=10){SwitchMap(10);return;}
        if(report!=17 && em.Layer==10){em.Layer=1;emLayer.Select(1);em.ResetLens();}
        if(report==16 && em.Layer!=9){SwitchMap(9);return;}
        if(report!=16 && em.Layer==9){em.Layer=1;emLayer.Select(1);em.ResetLens();}
        if(report==15 && em.Layer!=8){SwitchMap(8);return;}
        if(report!=15 && em.Layer==8){em.Layer=1;emLayer.Select(1);em.ResetLens();}
        if(report==14 && em.Layer!=7){SwitchMap(7);return;}
        if(report!=14 && em.Layer==7)
        {
            em.Layer=1;emLayer.Select(1);em.ResetLens();
        }
        if(report==13 && !useTransport){OpenTransport();return;}
        if(report is >=7 and <=12 && !useCustoms)OpenCustoms();
        if(report==3 && em.Layer==0){em.Layer=1;emLayer.Select(1);em.ResetLens();}
        if(report==3 && em.Plot<0)em.Plot=EmpireHistory.Centre;
        emReport.Select(report);
        emScroll.ScrollVertical=0;
        RefreshEmpire();
    }
    private void SeekEmpire(int year)
    {
        emClock.Stop();
        em.Date=Math.Clamp(year,1,1000);
        RefreshEmpire();
    }
    private void JumpEmpire(int which)
    {
        emJump.Select(0);emClock.Stop();
        if(which==0)return;
        var h=em.History;
        int date=which switch {
            <=4=>h.First(em.City,new[]{0,100000,250000,500000,1000000}[which]),
            5=>em.Layer==9?Enumerable.Range(1,1000).MaxBy(WildPopulation):h.Peak(em.City),6=>h.Decline(em.City),_=>0};
        if(which>=7)
        {
            Crisis flag=new[]{Crisis.Fire,Crisis.Epidemic,Crisis.War,Crisis.Revolt,Crisis.Failure}[which-7];
            for(int step=1;step<=1000;step++)
            {
                int i=(em.Date-1+step)%1000;
                if(h.Years[i].Cities[em.City].Events.HasFlag(flag)){date=i+1;break;}
            }
        }
        if(date==0){emGuide.Text="This settlement never reached that milestone in this history.";return;}
        SeekEmpire(date);Report(em.Layer==10?17:em.Layer==9?16:em.Layer==8?15:em.Layer==7?14:which>=6?5:0);
    }
    private void DrawEmpireHistory()
    {
        if(em.History==null)return;
        var h=em.History;
        var chart=emGraph;
        var font=chart.GetThemeDefaultFont();
        float w=chart.Size.X;
        bool ruralGraph=em.Layer==7 && em.VillageId>=0 && h.Village(em.City,em.VillageId,em.Date).PartOfCity==0;
        int Population(int year)=>em.Layer==9?WildPopulation(year):ruralGraph?h.Village(em.City,em.VillageId,year).People:h.Years[year-1].Cities[em.City].Next;
        int peak=Enumerable.Range(1,1000).MaxBy(Population);
        int largest=Math.Max(1,Population(peak));
        Vector2 Point(int i)=>new(w*i/999,79-50f*Population(i+1)/(float)largest);
        chart.DrawRect(new(Vector2.Zero,chart.Size),new Color("0D1F28"));
        chart.DrawString(font,new(10,18),$"{(em.Layer==9?"Species":"Population")} peak    {Population(peak):N0}   ·   Y{peak}",fontSize:14,modulate:new Color("EFDBA9"));
        for(int y=30;y<=80;y+=25)chart.DrawLine(new(0,y),new(w,y),new("26424C"));
        chart.DrawPolyline(Enumerable.Range(0,1000).Select(Point).ToArray(),new("65C5AC"),1.5f,true);
        var at=Point(em.Date-1);
        chart.DrawLine(new(at.X,24),new(at.X,82),new("F7CA75"),1.5f);
        chart.DrawCircle(at,3,new Color("FFDB87"));
        chart.DrawString(font,new(5,97),"1",fontSize:12,modulate:Accent);
        chart.DrawString(font,new(w-39,97),"1,000",fontSize:12,modulate:Accent);
    }
}
