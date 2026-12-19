using System;
using System.Linq;
using Godot;

public partial class SurveyView
{
    private HFlowContainer villageBar=null!;
    private OptionButton firstLaw=null!,laterLaw=null!,foodTarget=null!,vacantLaw=null!;
    private SpinBox lawDate=null!;
    private bool syncingLaw;
    internal static readonly string[] LawNames=["Equal shares","Eldest child","Youngest child","Village reversion"];
    internal static readonly string[] VacantNames=["Family claims","First use","Lord’s charter"];
    private async System.Threading.Tasks.Task OpenReturns()
    {
        await OpenValley(9,1,report:13);
        NextReturn();
    }
    private void NextReturn()
    {
        var m=explorerMap;
        if(m.Report!=13 || m.Valley is not {} v)return;
        PlayHistory(0);
        for(int i=1;i<=v.Returns.Length;i++)
        {
            int t=(m.SeasonIndex+i)%v.Returns.Length;
            if(v.Returns[t].Settled){scrollInfo.ScrollVertical=0;SeekHistory(t+1);return;}
        }
        int vacant=Array.FindIndex(v.History,r=>r.Count==0);
        if(vacant>=0)SeekHistory(vacant+1);
        pickedPlace.Text=vacant>=0?"Abandoned · no return":"Never abandoned in this replay";
    }
    private void SyncLaw(FarmValley v)
    {
        syncingLaw=true;
        firstLaw.Select((int)v.Rules.First);
        laterLaw.Select((int)v.Rules.Later);
        // Preserve a late reform date when leaving the longer country scenario.
        lawDate.MaxValue=Math.Max(v.Rules.From,v.History.Length);
        lawDate.SetValueNoSignal(v.Rules.From);
        foodTarget.Select(v.Rules.ReserveMonths/2);
        vacantLaw.Select((int)v.Rules.Vacant);
        syncingLaw=false;
    }
    private void ChangeLaw()
    {
        var m=explorerMap;
        if(syncingLaw || m.Report!=13 || m.Valley is not {} current)return;
        var rules=new FarmValley.Customs((FarmValley.Succession)firstLaw.Selected,(int)lawDate.Value,
            (FarmValley.Succession)laterLaw.Selected,2*foodTarget.Selected,(FarmValley.LandRight)vacantLaw.Selected);
        if(rules==current.Rules)return;
        PlayHistory(0,false);
        scrollInfo.ScrollVertical=0;
        m.Valley=new FarmValley(current.Seed,current.Trade,current.Country,rules);
        DescribeLocal();
    }
    private void NextShortage()
    {
        var m=explorerMap;
        if(m.Report!=13 || m.Valley is not {} v)return;
        PlayHistory(0);
        for(int i=1;i<=v.Food.Length;i++)
        {
            int t=(m.SeasonIndex+i)%v.Food.Length;
            if(v.Food[t].Short==0)continue;
            SeekHistory(t+1);return;
        }
        pickedPlace.Text="No shortage in this replay";
    }
    private void DescribeFood(FarmValley v,int y)
    {
        var f=v.Food[y];var city=v.Exchange(y);
        var rule=v.Rules.At(y+1);
        pickedKind.Text=$"{v.Name.ToUpperInvariant()}   /   YEAR {y+1}";
        pickedName.Text=v.Returns[y].Settled?"Land settlement":"Village stores";
        pickedPlace.Text=city.Blocked?"Market blockaded":city.Link?"Market route open":
            v.Trade==Strata.Simulation.MarketCase.IsolatedValley?"Valley isolated":"Route closed by weather";
        string constraint=f.Need==0?"The settlement is empty.":!city.Link?"No grain can cross a closed route.":
            f.Loaded<f.Ordered && city.Shortage>0?"The city cannot meet its own demand.":
            f.Loaded<f.Ordered && city.Stock<=city.People*3?"The city is protecting three months of food.":
            f.Loaded<f.Ordered?"The return carts are full.":
            f.Short>0 && f.Credit<2?"The village ran out of trade credit.":
            f.Short>0?"The village has too few haulers.":"";
        var trip=v.Passage[y];
        var entry=v.Returns[y];
        string land=entry.Decision==null?"":entry.Decision+"\n";
        if(entry.Settled)
        {
            land+=$"{entry.Claims} eligible family claims · {entry.Homes} homes\nSettlers brought {f.Carried} rations.\n";
            if(entry.Example>=0)
            {
                focusPick.Visible=true;
                focusPick.Text=focusPick.AccessibilityName=$"Visit disputed parcel {entry.Example+1}";
                land+=$"{entry.Disputed} disputed plots\n{entry.Hearings![entry.Example]}\n";
            }
            if(entry.Restored?.Count>0)
                foreach(var group in entry.Restored.GroupBy(p=>p.Value))
                {
                    var heir=v.History[y].Members.Single(m=>m.Id==group.Key);
                    land+=$"{heir.Name} · home {heir.Site+1}\nPlots {string.Join(", ",group.Select(g=>g.Key+1))}\n";
                }
        }
        else if(v.History[y].UnderCharter)land+="Estate service takes ⅛ of farm labour.\n";
        if(trip.In+trip.Out>0)
            land+=$"\n{trip.Name} · {trip.Km} km by road\n{trip.In} came from there, {trip.Out} moved there\nResidents there   {trip.Opening} → {trip.Closing}\n";
        pickedBody.Text=(land==""?"":land+"\n")+(constraint==""?"":constraint+"\n\n")+
            $"Monthly rations\nOpening stock   {f.Opening:N0}\nStorage losses   −{f.Spoiled:N0}\n"+
            (f.Carried>0?$"Brought by settlers   +{f.Carried}\n":"")+
            $"Harvest and flour   +{f.Harvest-v.Fish[y].Catch:N0}\nFish   +{v.Fish[y].Catch:N0}\nImports received   +{f.Imported:N0}\nSold to market   −{f.Sent:N0}\n"+
            $"Eaten   −{f.Eaten:N0}\nOverflow   −{f.Overflow:N0}\nClosing stock   {f.Stock:N0} / {f.Capacity:N0}\n\n"+
            $"Market orders   {f.Ordered:N0}\nLoaded   {f.Loaded:N0}   ·   Lost   {f.Lost:N0}\n"+
            $"Trade credit   {f.CreditIn:N0} brought forward\nArrivals   +{f.Purse:N0}\nEarned   +{f.Earnings+f.Sent:N0}   ·   Spent   −{f.Paid:N0}\n{(f.ClosedAccount>0?$"Account closed   −{f.ClosedAccount:N0}\n":"")}Remaining   {f.Credit:N0}\n\n"+
            $"River stock · {v.Fish[y].Remaining} / {v.Fish[y].Limit}\nRegrowth · {v.Fish[y].Growth} rations\n\n"+
            $"Inheritance · {LawNames[(int)rule]}\nSurviving spouses inherit first. "+
            (rule switch {
                FarmValley.Succession.Shares=>"Children share whole plots by area.",
                FarmValley.Succession.Eldest=>"The oldest resident child takes all plots.",
                FarmValley.Succession.Youngest=>"The youngest resident child takes all plots.",
                _=>"Remaining plots return to the village for reassignment."})+
            " A reform applies to future deaths. Existing owners keep their land.";
        pickedBody.Text+="\n\nVacant land · "+VacantNames[(int)v.Rules.Vacant]+"\n"+(v.Rules.Vacant switch {
            FarmValley.LandRight.Heirs=>"For 25 years, descendants of former holders have first claim. Then the land opens to settlers.",
            FarmValley.LandRight.FirstUse=>"Incoming households acquire plots by cultivating them.",
            _=>"A lord may grant holdings after a survey, subject to city stores and a clerk. Tenants owe labour."
        });
        yearSummary.Text=$"The village targets {f.Target:N0} stored rations before selling grain. "+
            "Purchases depend on credit, carts and the city's own reserves. This year's shortage affects the next census. Choose Village to inspect homes.";
    }
}

public partial class ExploreMap
{
    private void DrawFood(FarmValley v)
    {
        int y=SeasonIndex;
        var f=v.Food[y];var r=v.History[y];
        var font=GetThemeDefaultFont();
        Color paper=new("F1F3E5"),mint=new("78E3C4"),gold=new("F5CC79"),blue=new("6BC2EA"),
            dim=new("A0B8C3"),coral=new("FF9C83"),rule=new("36505C");
        float scale=Math.Min(Size.X/980,Size.Y/615);
        DrawSetTransform((Size-new Vector2(980,615)*scale)/2,0,Vector2.One*scale);
        void TextAt(float x,float at,string text,int size,Color ink,bool right=false)
        {
            if(right)x-=font.GetStringSize(text,fontSize:size).X;
            DrawString(font,new(x,at),text,fontSize:size,modulate:ink);
        }
        void Line(float x,float a,float x2,float b,Color ink,float width=1)=>DrawLine(new(x,a),new(x2,b),ink,width,true);
        TextAt(24,25,$"YEAR {y+1}   /   {v.Name.ToUpperInvariant()}   /   SEED {v.Seed}",15,mint);
        TextAt(24,63,"Village food supply",30,paper);
        TextAt(954,29,$"{r.Homes} occupied homes",17,dim,true);
        TextAt(954,61,$"{r.Count} residents",24,paper,true);
        void Metric(int i,string label,string value,string note,Color c)
        {
            float x=24+235*i;
            DrawRect(new(x,84,225,105),new("142E3B"));
            DrawRect(new(x,84,225,3),c);
            TextAt(x+13,111,label,16,c);
            TextAt(x+13,147,value,27,paper);
            TextAt(x+13,176,note,15,dim);
        }
        Metric(0,"Local food",$"{f.Harvest:N0}",$"{v.Weather[y]:N0} mm of rain",gold);
        Metric(1,"Trade",$"{f.Imported:N0}  /  {f.Sent:N0}","Received  /  sold",blue);
        Metric(2,"Food consumed",$"{f.Eaten:N0} / {f.Need:N0}",r.Count==0?"Abandoned":f.Short==0?"Demand met":$"{f.Short:N0} rations short",f.Short==0?mint:coral);
        Metric(3,"Winter reserve",f.Need==0?"—":$"{12f*f.Stock/f.Need:0.0} months",$"{f.Stock:N0} rations in store",mint);
        TextAt(24,226,"Village food and demand",21,paper);
        TextAt(467,225,"Local food",16,gold);TextAt(579,225,"Need",16,blue);
        TextAt(667,225,"Shortfall",16,coral);TextAt(954,225,"Monthly rations",15,dim,true);
        int left=Math.Max(0,y-59),right=Math.Min(v.Food.Length-1,left+59);
        int peak=Math.Max(300,v.Food.Skip(left).Take(y-left+1).Max(t=>Math.Max(t.Harvest,t.Need)));
        int max=300*((peak+299)/300);
        float X(int t)=>95+848f*(t-left)/(right-left);
        float Y(int n)=>408-154f*n/max;
        for(int j=0;j<=3;j++)
        {
            int value=j*max/3;
            Line(84,Y(value),954,Y(value),rule);
            TextAt(74,Y(value)+5,value.ToString("N0"),14,dim,true);
        }
        for(int t=left;t<=y;t++)
        {
            var cell=v.Food[t];
            if(cell.Short>0)DrawRect(new(X(t)-5.5f,Y(cell.Short),11,408-Y(cell.Short)),coral);
            if(v.Returns[t].Settled)Line(X(t),254,X(t),408,mint,1.6f);
            if(t==left)continue;
            var old=v.Food[t-1];
            Line(X(t-1),Y(old.Harvest),X(t),Y(cell.Harvest),gold,2);
            Line(X(t-1),Y(old.Need),X(t),Y(cell.Need),blue,2.8f);
        }
        for(int j=0;j<=5;j++)
        {
            int date=left+(right-left)*j/5;
            TextAt(X(date)-10,431,(date+1).ToString(),14,dim);
        }
        DrawCircle(new(X(y),Y(f.Harvest)),4,gold);DrawCircle(new(X(y),Y(f.Need)),4,blue);
        Line(24,450,954,450,rule);
        var entry=v.Returns[y];
        TextAt(24,482,entry.Settled?$"Resettled after {y+1-entry.VacantSince} vacant years":
            r.Count==0?$"Abandoned in year {entry.VacantSince}":"Change since last census",20,entry.Settled?mint:paper);
        TextAt(24,516,$"{r.Born} born   ·   {r.Arrived} arrived   ·   {r.Died} died   ·   {r.Left} left",17,dim);
        TextAt(24,550,entry.Settled?$"{entry.Homes} households   ·   {f.Carried} rations brought":
            r.Count==0?"Waiting for settlers":$"After hunger   {r.HungerDeaths} deaths   ·   {r.HungerDepartures} departures",16,
            r.HungerDeaths+r.HungerDepartures>0?coral:mint);
        TextAt(24,587,entry.Decision!=null || r.UnderCharter?$"Vacant land   ·   {SurveyView.VacantNames[(int)v.Rules.Vacant]}":y==0?"Founders brought eight months of food.":v.Food[y-1].Need==0?"No residents last year":$"Last year   {v.Food[y-1].Fed:P0} of demand met",16,dim);
        Line(487,467,487,594,rule);
        if(entry.Settled)
        {
            TextAt(510,482,"Land settlement",20,paper);
            TextAt(510,516,$"{entry.Claims} claimants   ·   {entry.Disputed} disputed plots",18,mint);
            TextAt(510,550,r.UnderCharter?"Estate service   ·   ⅛ of farm labour":
                entry.Restored?.Count>0?$"{entry.Restored.Count} family titles restored":"Title follows first cultivation",16,dim);
        }
        else
        {
            TextAt(510,482,"Land inheritance",20,paper);
            TextAt(510,516,SurveyView.LawNames[(int)v.Rules.At(y+1)],19,mint);
            int transfers=v.Parcels.Count(p=>p.Register[y].Since==y+1 && p.Register[y].Change is FarmValley.Transfer.Child or FarmValley.Transfer.Spouse);
            TextAt(510,550,$"{transfers} plots inherited   ·   {v.Parcels.Count(p=>p.Register[y].Borrowed)} on loan",16,dim);
        }
        TextAt(510,587,$"{v.Parcels.Count(p=>p.Register[y].Worker>=0)} worked   ·   {v.Parcels.Count(p=>p.Register[y].Owner!=null && p.Register[y].Worker<0)} held idle",16,dim);
        DrawSetTransform(Vector2.Zero);
    }
}
