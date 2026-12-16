using Godot;
using System;
using System.Linq;

public partial class SurveyView
{
    private OptionButton familyMenu=null!;
    private Label placeHeader=null!,startLabel=null!,endLabel=null!;
    private Button valleyToggle=null!;
    private Control localStrip=null!;
    private SpinBox seedBox=null!;
    private Vector2 recordedEye;
    private float recordedDensity;
    private bool switchingLand;
    private async System.Threading.Tasks.Task OpenValley(int seed,int year=26,int address=0)
    {
        await OpenExplorer();
        if(explorerMap.Page==null)return;
        SwitchVillage(seed);
        LocalFrame(3);
        SeekHistory(year);
        if(explorerMap.Valley is {} valley && address>0 && address<=valley.Lots.Count &&
            valley.History[explorerMap.SeasonIndex].Sites[address-1] is {} lot)
            VisitLocal(lot.At,true);
    }
    private void SwitchVillage()=>SwitchVillage(Random.Shared.Next(1,1000000));
    private void SwitchVillage(int seed)
    {
        var m=explorerMap;
        if(explorerLoading||m.Page==null) return;
        PlayHistory(0,false);
        bool local=m.Valley==null;
        travelStrip.Visible=townsMenu.Visible=!local;
        localStrip.Visible=stockMenu.Visible=familyMenu.Visible=local;
        placeHeader.Text=local?"STRATA":"STRATA   /   EDRIN    ";
        valleyToggle.Text=valleyToggle.AccessibilityName=local?"Back to Edrin":"Random village";
        switchingLand=true;
        startLabel.Text=local?"   1":"  26";
        endLabel.Text=local?"160":"185";
        yearsBar.MinValue=local?1:26;yearsBar.MaxValue=local?160:185;
        switchingLand=false;
        if(local)
        {
            recordedEye=m.Eye;recordedDensity=m.Density;
            NewValley(seed);
        }
        else
        {
            m.ResetValley(); m.Frame(recordedEye,m.Size/recordedDensity,1);
            Describe(m.Selection,true);RefreshClock();
        }
        m.GrabFocus();
    }
    private void NewValley(int seed)
    {
        var m=explorerMap;
        timeDirection=0;seedBox.Value=seed;
        m.ResetValley();m.Valley=new FarmValley(seed);m.SeasonIndex=25;
        m.LocalTarget=Vector2.Zero;
        DescribeLocal();RefreshClock();LocalFrame(2);
    }
    private void LocalFrame(int level)
    {
        var m=explorerMap;
        if(level==4)
        {
            int i=m.LocalLot;
            var sites=m.Valley!.History[m.SeasonIndex].Sites;
            if(i<0||sites[i] is not {House.Kind:"Home",House.Occupied:true})
                i=Array.FindIndex(sites,l=>l is {House.Kind:"Home",House.Occupied:true});
            if(i>=0) VisitLocal(m.Valley.Lots[i].At,true);
        }
        else if(level==3)
        {
            VisitLocal(Vector2.Zero,false);
            var bounds=FarmValley.Extent(m.Valley!.Lots.Select(l=>l.At).ToArray()).Grow(35);
            m.Frame(bounds.GetCenter(),bounds.Size,.95f);
        }
        else m.Frame(m.Valley!.Warp(0,42),new(1120,795),.94f);
        m.GrabFocus();
    }
    private void VisitLocal(Vector2 p,bool focus)
    {
        var m=explorerMap;
        var v=m.Valley!;
        m.Following="";
        m.LocalTarget=p;m.LocalLot=m.LocalHouseAt(p,out m.SelectedPart);m.LocalFixture=-1;
        m.LocalField=v.Parcels.FindIndex(f=>f.Contains(p));
        if(m.LocalLot>=0 && m.SelectedPart==FarmValley.Part.Hall && m.RoofsOff)
        {
            var b=v.History[m.SeasonIndex].Sites[m.LocalLot]!.Value;
            if(VillagePlan.CanOpen(b.House))
                m.LocalFixture=m.HitInterior(b.House,b.House.Area,ExploreMap.InHouse(b,p));
        }
        if(!information.Visible) ToggleDetails();
        scrollInfo.ScrollVertical=0;DescribeLocal();
        if(focus) FocusLocal();
    }
    private void FocusLocal()
    {
        var m=explorerMap;
        var v=m.Valley!;
        if(m.Following!="")
        {
            var points=v.History[m.SeasonIndex].Members.Where(a=>a.Family==m.Following).Select(a=>v.Lots[a.Site].At).ToArray();
            if(points.Length>0)
            {
                var rect=FarmValley.Extent(points).Grow(29);
                m.Frame(rect.GetCenter(),rect.Size);
            }
        }
        else if(m.LocalLot>=0)
        {
            var lot=v.History[m.SeasonIndex].Sites[m.LocalLot]??v.Lots[m.LocalLot];
            var rect=FarmValley.Shape(lot,m.SelectedPart);
            if(m.SelectedPart==FarmValley.Part.Hall||!rect.HasArea())
                m.Frame(lot.World(new(0,4.8f)),new(28,27),.97f);
            else m.Frame(lot.World(rect.GetCenter()),Vector2.One*(rect.Size.Length()+4));
        }
        else if(m.LocalField>=0)
        {
            var f=v.Parcels[m.LocalField];
            m.Frame(f.Centre,f.Bounds.Size,.71f);
        }
        else m.Frame(m.LocalTarget,new(230,170));
        m.GrabFocus();
    }
    private void DescribeLocal()
    {
        var m=explorerMap;
        var v=m.Valley!;
        int y=m.SeasonIndex;
        var land=v.Parcels.Where(f=>f.Years[y].Crop!="Wild").ToArray();
        bookRow.Visible=recordBody.Visible=false;
        focusPick.Text=focusPick.AccessibilityName="Focus selection";
        var roll=v.History[y];
        UpdateStock(roll);
        int annexes=roll.Sites.Sum(l=>l?.Stock.Buildings??0);
        yearSummary.Text=$"{v.Name}   /   Year {y+1}\n{roll.Buildings} main buildings · {annexes} shelters\n{roll.Count} residents\n{roll.Families} family names · {roll.Empty} homes vacant\n{land.Sum(f=>f.Area):N1} ha managed · {land.Length} parcels\n{land.Sum(f=>f.Years[y].Yield):N0} rations · {land.Sum(f=>f.Years[y].Stored)/1000:N1} t hay\n{v.Withdrawn[y]:N0} of {v.Supply[y]:N0} m³ diverted";
        RefreshFamilies(roll);
        if(m.Following!="") DescribeFamily(v,roll,y);
        else if(m.LocalLot>=0)
        {
            int i=m.LocalLot;
            pickedKind.Text=$"{v.Name.ToUpperInvariant()}   /   ADDRESS {i+1}";
            if(roll.Sites[i] is {} lot)
            {
                var b=lot.House;
                DescribeYard(m.SelectedPart,lot);
                if(m.LocalFixture>=0&&m.RoofsOff&&VillagePlan.CanOpen(b))
                {
                    var items=VillagePlan.InteriorItems(b);
                    if(m.LocalFixture<items.Length) pickedBody.Text=items[m.LocalFixture]+"\n\n"+pickedBody.Text;
                }
            }
            else
            {
                pickedName.Text="Open ground";
                pickedPlace.Text=$"Year {y+1}";
                pickedBody.Text="No building stands on this plot in the selected year.";
            }
            var entries=v.Chronicle.Where(e=>e.Site==i&&e.Year<=y+1).Reverse().Take(12).ToArray();
            if(entries.Length>0) pickedBody.Text+="\n\nAt this address\n"+string.Join("\n",entries.Select(e=>$"{e.Year} · {e.News}"));
        }
        else if(m.LocalField>=0 && v.Parcels[m.LocalField] is {} f && f.Years[y].Crop!="Wild")
        {
            var a=f.Years[y];var s=f.Soil;
            pickedKind.Text=$"{v.Name.ToUpperInvariant()}   /   PARCEL {f.Id+1}";
            pickedName.Text=a.Crop;
            pickedPlace.Text=$"{f.Area:N2} ha · {f.Centre.Length():N0} m from centre";
            pickedBody.Text=(FarmValley.Grazing(a.Crop)?$"{a.Animals} head for 150 days\n{a.Sheltered} in yards · {a.Animals-a.Sheltered} at pasture\n{f.Reach:N0} m effective walk to water\n":
                a.Crop=="Orchard"?$"Trees · year {a.Age}\n":a.Crop=="Hay"?$"{a.Stored:N0} kg dry hay\n":"")+
                $"{a.Yield:N0} rations · {a.Yield/f.Area:N1} per ha\n\nMaximum grade  {s.Grade:N1}%\nRooting depth  {s.Depth-a.Loss:N0} cm\nRock  {s.Stone:P0} · Sun  {s.Sun:P0}\nWetness  {s.Wet:P0}\nSoil lost  {a.Loss:N2} cm\n\n"+
                (f.Canal?$"Gravity supply · {f.WaterHead:N1} m head\n{a.Irrigation:N0} m³ diverted":"Rain-fed · no gravity supply")+
                (f.Use=="Arable"||f.Use=="Orchard"?$"\nUnmet demand  {a.Deficit:N0} mm":"")+
                (a.Terrace?"\nContour banks · 6% land cost":"")+
                (y>0?$"\nLast year  {f.Years[y-1].Crop}":"");
            var options=FarmValley.Crops.Where(c=>FarmValley.Eligible(s with {Depth=s.Depth-a.Loss},c))
                .Select(c=>c.Name).ToArray();
            pickedBody.Text+="\n\n"+(options.Length==0?"No tilled crop meets the soil, light and grade limits.":
                "Soil, light and grade permit "+string.Join(", ",options)+".");
            if(f.Use=="Arable" && a.Crop=="Fallow") pickedBody.Text+=" The plot is resting.";
            if(FarmValley.Grazing(a.Crop)&&a.Animals==0)
                pickedBody.Text+=" Too little usable feed for a full grazing season.";
        }
        else
        {
            var q=v.Unwarp(m.LocalTarget);var s=v.Ground(q.X,q.Y);
            bool origin=m.LocalTarget==Vector2.Zero;
            pickedKind.Text=origin?"GENERATED VILLAGE":"LOCAL SURVEY";
            pickedName.Text=origin?v.Name:Math.Abs(q.Y-v.Channel(q.X))<v.Width/2?"River":s.Stone>.55f?"Rocky ground":s.Wood>.48f?"Woodland":"Open ground";
            pickedPlace.Text=$"Seed {v.Seed} · {s.Height:N0} m elevation";
            pickedBody.Text=origin?
                $"{roll.Homes} occupied homes · {roll.Empty} vacant\n{roll.Born} born · {roll.Died} died\n{roll.Arrived} arrived · {roll.Left} departed\n{roll.Built} built · {roll.Extensions} extended\n\n"+
                (roll.Events.Length>0?string.Join("\n",roll.Events):"No household changes this year.")+
                "\n\nSelect a house for its residents and history. Gold outlines mark new buildings. Crossed roofs are vacant.":
                $"Slope  {s.Grade:N1}%\nSoil  {s.Depth:N0} cm\nRock  {s.Stone:P0}\nSun  {s.Sun:P0}\nWetness  {s.Wet:P0}";
        }
        m.AccessibilityDescription=pickedName.Text+". "+pickedPlace.Text+". "+pickedBody.Text+". "+yearSummary.Text;
        m.QueueRedraw();
    }
}
