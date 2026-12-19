using Godot;
using Strata.Simulation;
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
    private async System.Threading.Tasks.Task OpenInheritance()
    {
        await OpenValley(1);
        if(explorerMap.Valley is {} village)ShowInheritance(village);
    }
    private void ShowInheritance(FarmValley v)
    {
        // Pick an actual succession with a visible change of route. Keep the
        // camera fixed around both walks when the player steps back one year.
        var example=(from f in v.Parcels
            from y in Enumerable.Range(1,v.History.Length-1)
            let h=f.Register[y]
            let old=f.Register[y-1]
            where h.Since==y+1 && h.Change==FarmValley.Transfer.Child &&
                h.Worker>=0 && old.Worker>=0 && h.Worker!=old.Worker && !h.Borrowed
            orderby old.Borrowed, Math.Abs(f.JourneyAt(y).Walk-f.JourneyAt(y-1).Walk) descending
            select new {f,y}).FirstOrDefault();
        if(example==null){LocalFrame(2);return;}
        var plot=example.f;
        int t=example.y;
        SeekHistory(t+1);
        VisitLocal(plot.Centre,false);
        var area=FarmValley.Extent(plot.Edge.Concat(plot.JourneyAt(t).Path).Concat(plot.JourneyAt(t-1).Path).ToArray()).Grow(70);
        explorerMap.Frame(area.GetCenter(),area.Size,.9f);
    }
    private async System.Threading.Tasks.Task OpenFieldWalk()
    {
        await OpenValley(9,26);
        if(explorerMap.Valley is not {} v)return;
        LocalFrame(2);
        var crossing=(from p in v.Parcels where p.Y>v.River
            from y in Enumerable.Range(0,v.History.Length) where p.Register[y].Worker>=0
            orderby Math.Abs(y-25),p.Centre.Length()
            select new {p,y}).FirstOrDefault();
        if(crossing!=null){SeekHistory(crossing.y+1);VisitLocal(crossing.p.Centre,false);}
    }
    private async System.Threading.Tasks.Task OpenValley(int seed,int year=26,int address=0,int report=0,bool society=false,bool growth=false,bool quarters=false,bool realm=false,bool country=false)
    {
        await OpenExplorer();
        if(explorerMap.Page==null)return;
        SwitchVillage(seed);
        LocalFrame(3);
        SeekHistory(year);
        if(report>0)SelectWorks(report);
        if(country){roleMenu.Select((int)CityRole.Capital);ChangeTrade((int)MarketCase.Country);SeekHistory(year);}
        if(realm){ChangeTrade((int)MarketCase.TradeHub);ChangeHousing(2);}
        if(society)ChangeHousing(3);
        if(growth)ChangeHousing(4);
        if(quarters)ChangeHousing(5);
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
        localStrip.Visible=worksMenu.Visible=stockMenu.Visible=familyMenu.Visible=local;
        worksChart.Visible=false;
        marketDay.Visible=policyMenu.Visible=realmMenu.Visible=roleMenu.Visible=tradeMenu.Visible=false;mapControls.Visible=focusPick.Visible=true;
        groundMenu.Visible=supplyMenu.Visible=windMenu.Visible=housingMenu.Visible=false;
        freightBar.Visible=tradesBar.Visible=false;
        ShowCultureControls(false);
        villageBar.Visible=false;
        roofMenu.Visible=true;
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
            var occupied=m.Valley!.History[m.SeasonIndex].Sites.OfType<FarmValley.Lot>();
            var bounds=FarmValley.Extent(occupied.Select(l=>l.At).DefaultIfEmpty(Vector2.Zero).ToArray()).Grow(48);
            m.Frame(bounds.GetCenter(),bounds.Size,.95f);
        }
        else
        {
            if(m.CityVisible)VisitLocal(Vector2.Zero,false);
            m.Frame(m.Valley!.Warp(0,42),new(1120,795),.94f);
        }
        m.GrabFocus();
    }
    private void VisitLocal(Vector2 p,bool focus)
    {
        var m=explorerMap;
        var v=m.Valley!;
        m.Following="";
        m.LocalTarget=p;m.LocalLot=m.LocalHouseAt(p,out m.SelectedPart);m.LocalFixture=-1;
        m.LocalField=v.Parcels.FindIndex(f=>f.Contains(p));
        m.Report=v.ReportAt(p,m.LocalField);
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
        if(m.Report>0) FrameWorks();
        else if(m.Following!="")
        {
            var points=v.History[m.SeasonIndex].Members.Where(a=>a.Family==m.Following).Select(a=>v.Lots[a.Site].At)
                .Concat(v.Parcels.Where(p=>p.Register[m.SeasonIndex].Owner?.Family==m.Following).SelectMany(p=>p.Edge)).ToArray();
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
            var trip=f.JourneyAt(m.SeasonIndex);
            var bounds=FarmValley.Extent(f.Edge.Concat(trip.Path).ToArray()).Grow(46);
            m.Frame(bounds.GetCenter(),bounds.Size,.91f);
        }
        else m.Frame(m.LocalTarget,new(230,170));
        m.GrabFocus();
    }
    private static string Tenure(FarmValley v,FarmValley.Parcel f,int y)
    {
        var h=f.Register[y];
        if(h.Owner==null && v.History[y].Count==0 && f.Opened>0 && f.Opened<=y+1)
        {
            var last=f.Register.Take(y).LastOrDefault(t=>t.Owner!=null).Owner;
            return $"Abandoned · {VacantNames[(int)v.Rules.Vacant]}\nLast held by {last?.Name}\n";
        }
        if(h.Owner is not {} owner)return f.Opened>0 && f.Opened<=y+1?"Returned to the village\n":"Unclaimed ground\n";
        string work=h.Worker<0?"Idle this year":h.Borrowed?$"Worked by home {h.Worker+1} this year":"Worked by owner’s household";
        string summary=$"{owner.Name} · home {owner.Site+1}\nYear {h.Since} · {h.Reason}\n";
        if(h.Change==FarmValley.Transfer.Restored && v.Returns[h.Since-1].Evidence?.TryGetValue(f.Id,out var parent)==true)
            summary+=$"Family claim through {parent.Name}\n";
        if(h.Since>1 && f.Register[h.Since-2].Owner is {} former)
            summary+=$"Previously {former.Name} · home {former.Site+1}\n";
        return summary+work+"\n";
    }
    private void DescribeLocal()
    {
        var m=explorerMap;
        var v=m.Valley!;
        if(yearsBar.MaxValue!=v.Market.Length)
        {
            switchingLand=true;
            yearsBar.MaxValue=changeDate.MaxValue=v.Market.Length;
            endLabel.Text=v.Market.Length.ToString();
            switchingLand=false;
        }
        int y=m.SeasonIndex;
        var works=v.Works[y];
        var land=v.Parcels.Where(f=>f.Years[y].Crop!="Wild").ToArray();
        bookRow.Visible=recordBody.Visible=false;
        focusPick.Text=focusPick.AccessibilityName="Focus selection";
        var roll=v.History[y];
        UpdateStock(roll);
        int annexes=roll.Sites.Sum(l=>l?.Stock.Buildings??0);
        yearSummary.Text=$"{v.Name}   /   Year {y+1}\n{roll.Buildings} main buildings · {annexes} shelters\n{roll.Count} residents\n{roll.Families} family names · {roll.Empty} homes vacant\n{land.Sum(f=>f.Area):N1} ha managed · {land.Length} parcels\n{land.Sum(f=>f.Years[y].Yield)+works.Flour:N0} rations · {land.Sum(f=>f.Years[y].Stored)/1000:N1} t hay\n{v.Withdrawn[y]:N0} of {v.Supply[y]:N0} m³ diverted\n{works.Cut.Total} timber cut · {works.Stock.Total} in store";
        RefreshFamilies(roll);
        worksMenu.Select(m.Report);
        villageBar.Visible=m.Report==13;
        if(villageBar.Visible)SyncLaw(v);
        tradeMenu.Visible=m.CityVisible;
        realmMenu.Visible=roleMenu.Visible=m.CityVisible && v.InRealm;
        groundMenu.Visible=supplyMenu.Visible=windMenu.Visible=housingMenu.Visible=m.PlanVisible;
        marketDay.Visible=m.PlanVisible && v.Country.Shared && m.HousingLayer is 2 or 7;
        policyMenu.Visible=m.CityVisible && v.Country.Shared && m.Report!=13;
        if(v.Country.Shared)policyMenu.Select((int)v.Country.Policy);
        groundMenu.Visible&=!v.Country.Shared;
        groundMenu.Disabled=v.Country.Shared || v.InRealm && v.Country.Role==CityRole.MerchantPort;
        freightBar.Visible=m.FreightVisible;
        tradesBar.Visible=m.TradesVisible;
        if(v.Country.Shared)toolMenu.Select((int)v.Country.Supply);
        if(v.Country.Shared)freightLaw.Select((int)v.Country.Freight);
        if(m.SocietyVisible || m.FreightVisible || m.TradesVisible)groundMenu.Visible=supplyMenu.Visible=windMenu.Visible=false;
        ShowCultureControls(m.SocietyVisible);
        roofMenu.Visible=!m.CityVisible;
        tradeMenu.Select((int)v.Trade);
        familyMenu.Visible=stockMenu.Visible=mapControls.Visible=focusPick.Visible=!m.CityVisible;
        RefreshClock();
        worksChart.Visible=m.Report is >=2 and <=5;
        if(m.Report==13)DescribeFood(v,y);
        else if(m.CityVisible) DescribeCity(v,y);
        else if(m.Report!=0) DescribeWorks(v,y);
        else if(m.Following!="") DescribeFamily(v,roll,y);
        else if(m.LocalLot>=0)
        {
            int i=m.LocalLot;
            pickedKind.Text=$"{v.Name.ToUpperInvariant()}   /   ADDRESS {i+1}";
            if(roll.Sites[i] is {} lot)
            {
                var b=lot.House;
                DescribeYard(m.SelectedPart,lot);
                if(b.Kind=="Home" && b.Occupied && m.SelectedPart==FarmValley.Part.Hall && m.LocalFixture<0)
                {
                    var owned=v.Parcels.Where(p=>p.Register[y].Owner?.Site==i).ToArray();
                    var worked=v.Parcels.Where(p=>p.Register[y].Worker==i).ToArray();
                    int hands=roll.Members.Count(a=>a.Site==i && a.Worker);
                    int borrowed=worked.Count(p=>p.Register[y].Borrowed);
                    string Plots(int n)=>n==1?"1 plot":$"{n} plots";
                    pickedBody.Text=$"Household land · {hands} "+(hands==1?"worker":"workers")+"\n"+
                        $"Owned · {Plots(owned.Length)}, {owned.Sum(p=>p.Area):N2} ha\n"+
                        $"Worked · {Plots(worked.Length)}, {worked.Sum(p=>p.Area):N2} ha\n"+
                        $"Borrowed · {borrowed}   Lent · {owned.Count(p=>p.Register[y].Borrowed)}\n"+
                        $"Harvest · {worked.Sum(p=>p.Years[y].Yield):N0} rations\nNeed · {b.Demand} from village stores\n"+
                        "Turquoise marks owned land. Gold marks borrowed plots.\n\n"+pickedBody.Text;
                }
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
            var trip=f.JourneyAt(y);
            var holding=f.Register[y];
            pickedPlace.Text=$"{f.Area:N2} ha · {trip.Walk:N0} m from home {holding.Worker+1}";
            pickedBody.Text=Tenure(v,f,y)+
                $"\nGold line · home {holding.Worker+1}"+(f.Y>v.River?" via bridge":"")+
                $"\nWalking effort · {trip.Effort:N0} m on level road\n"+
                $"Work · {FarmValley.Labour(f,y):N2} ha of level farmland\n\n"+
                (FarmValley.Grazing(a.Crop)?$"{a.Animals} head for 150 days\n{a.Sheltered} in yards · {a.Animals-a.Sheltered} at pasture\n{f.Reach:N0} m effective walk to water\n":
                a.Crop=="Orchard"?$"Trees · year {a.Age}\n":a.Crop=="Hay"?$"{a.Stored:N0} kg dry hay\n":"")+
                $"{a.Yield:N0} rations · {a.Yield/f.Area:N1} per ha\n\nMaximum grade  {s.Grade:N1}%\nRooting depth  {s.Depth-a.Loss:N0} cm\nRock  {s.Stone:P0} · Sun  {s.Sun:P0}\nWetness  {s.Wet:P0}\nSoil lost  {a.Loss:N2} cm\n\n"+
                (f.Canal?works.Watered?$"Gravity supply · {f.WaterHead:N1} m head\n{a.Irrigation:N0} m³ diverted · {works.Efficiency:P0} delivered":
                    works.Stage==0?"Rain-fed · awaiting ditches":"Rain-fed · ditch repairs needed":"Rain-fed · no gravity supply")+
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
            var food=v.Food[y];
            pickedKind.Text=origin?"GENERATED VILLAGE":"LOCAL SURVEY";
            pickedName.Text=origin?v.Name:Math.Abs(q.Y-v.Channel(q.X))<v.Width/2?"River":s.Stone>.55f?"Rocky ground":s.Wood>.48f?"Woodland":"Open ground";
            pickedPlace.Text=$"Seed {v.Seed} · {s.Height:N0} m elevation";
            pickedBody.Text=origin?
                $"{roll.Homes} occupied homes · {roll.Empty} vacant\n{roll.Born} born · {roll.Died} died\n{roll.Arrived} arrived · {roll.Left} departed\n{roll.Built} built · {roll.Extensions} extended\n\n"+
                $"Meals · {food.Eaten:N0} of {food.Need:N0} rations\nStored · {food.Stock:N0}   Imported · {food.Imported:N0}\n"+
                $"Inheritance · {LawNames[(int)v.Rules.At(y+1)]}\n\n"+
                (works.News!=""?works.News+"\n":"")+
                $"Land & timber · {works.Stage} improvements\n{works.Cut.Total} loads cut · {works.Used.Total} used\n\n"+
                (roll.Events.Length>0?string.Join("\n",roll.Events):"No household changes this year.")+
                "\n\nSelect a house for its residents and history. Gold outlines mark new buildings. Crossed roofs are vacant.":
                $"Slope  {s.Grade:N1}%\nSoil  {s.Depth:N0} cm\nRock  {s.Stone:P0}\nSun  {s.Sun:P0}\nWetness  {s.Wet:P0}";
        }
        if(m.LocalField>=0 && v.Parcels[m.LocalField] is {} unused && unused.Years[y].Crop=="Wild")
        {
            var access=unused.JourneyAt(y);
            string reason=unused==v.MineSite || unused==v.MillSite || v.Woods.Contains(unused)?"Reserved for village works":
                !float.IsFinite(access.Effort)?"No passable route":
                unused.Use=="Wild"?"Unsuitable for farming or grazing":
                $"Potential use · {unused.Use}\nWork · {FarmValley.Labour(unused,y):N2} ha of level farmland";
            if(m.Report==0)
            {
                string origin=unused.Register[y].Owner is {} owner?$"Home {owner.Site+1}":"Granary estimate";
                pickedKind.Text=$"{v.Name.ToUpperInvariant()}   /   PARCEL {unused.Id+1}";
                pickedBody.Text=Tenure(v,unused,y)+"\n"+reason+
                    (access.Path.Length==0?"":$"\n{origin} · {access.Walk:N0} m\nWalking effort · {access.Effort:N0} m on level road")+"\n\n"+pickedBody.Text;
            }
        }
        if(m.Report==0 && m.LocalField>=0 && v.Returns[y].Hearings?.TryGetValue(m.LocalField,out var hearing)==true)
            pickedBody.Text=hearing+"\n\n"+pickedBody.Text;
        m.AccessibilityDescription=pickedName.Text+". "+pickedPlace.Text+". "+pickedBody.Text+". "+yearSummary.Text;
        m.QueueRedraw();
    }
}
