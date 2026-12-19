using System;
using System.Linq;
using Godot;

internal sealed partial class FarmValley
{
    internal int ReportAt(Vector2 point,int field)
    {
        if(point.DistanceTo(Intake)<20)return 8;
        if(field<0)return 0;
        var p=Parcels[field];
        if(p==MillSite)return 7;
        if(p==MineSite)return 6;
        int i=Array.IndexOf(Woods,p);
        return i<0?0:i+3;
    }
}

public partial class SurveyView
{
    private OptionButton worksMenu=null!;
    private Control worksChart=null!;
    private void SelectWorks(int item)
    {
        var m=explorerMap;
        if(m.Valley==null)return;
        if(item==0){LocalFrame(3);return;}
        PlayHistory(0);
        m.LocalLot=m.LocalField=m.LocalFixture=-1;
        m.Following="";m.Report=item;
        scrollInfo.ScrollVertical=0;
        DescribeLocal();FrameWorks();
    }

    private void FrameWorks()
    {
        var m=explorerMap;
        var v=m.Valley!;
        int item=m.Report;
        if(m.CityVisible){m.GrabFocus();m.QueueRedraw();return;}
        if(item<=2)
        {
            var points=v.Woods.Select(p=>p.Centre).Append(v.Intake).Append(v.MineSite.Centre)
                .Append(v.MillSite.Centre).Append(Vector2.Zero);
            var r=FarmValley.Extent(points.ToArray()).Grow(120);
            m.Frame(r.GetCenter(),r.Size,.94f);
        }
        else if(item<=5)
        {
            var parcel=v.Woods[item-3];
            m.Frame(parcel.Centre,parcel.Bounds.Size,.83f);
        }
        else m.Frame(item==6?v.MineSite.Centre:item==7?v.MillSite.Centre:v.Intake,
            item==8?new(188,136):new(90,68));
        m.GrabFocus();
    }

    private void DescribeWorks(FarmValley v,int y)
    {
        var w=v.Works[y];
        int item=explorerMap.Report;
        pickedKind.Text=$"{v.Name.ToUpperInvariant()}   /   YEAR {y+1}";
        pickedName.Text=worksMenu.GetItemText(item);
        pickedPlace.Text=$"Seed {v.Seed} · {w.Stage} of {FarmValley.Plans.Length} works built";
        var past=v.Works.Take(y+1).ToArray();
        string Built(int stage)
        {
            int when=Array.FindIndex(past,a=>a.Stage==stage);
            return when<0?"Planned":$"Year {when+1}";
        }
        if(item==1)
        {
            pickedBody.Text=string.Join("\n",FarmValley.Plans.Select((p,i)=>$"{Built(i+1)}   ·   {p.Name}"));
            if(w.Stage<FarmValley.Plans.Length)
            {
                var plan=FarmValley.Plans[w.Stage];
                pickedBody.Text+=$"\n\nNext   /   {plan.Name}\nCity research {v.Market[y].Research} / {plan.Research}\n"+
                    (w.Knowledge>=plan.Research?"Design received":v.Market[y].Research>=plan.Research?"Waiting for a teacher":"Waiting for city scholars")+
                    $"\nNeeds {plan.Cost}\nIron {w.Iron} / {plan.Iron} required"+
                    (v.History[y].Budget<8?"\nToo few workers":"")+
                    (!w.Stock.Covers(plan.Cost)?"\nWaiting for timber":"");
            }
            pickedBody.Text+=$"\n\nTimber in store\n{w.Stock}\n\nMill · {w.Flour:N1} extra rations\nReservoir · {w.Stored:N0} m³\n\nChoose a work or woodland above to visit it. Drag the year slider to see what changes.";
        }
        else if(item<=5)
        {
            int tree=item-3;
            int Loads(FarmValley.Wood wood)=>tree<0?wood.Total:wood[tree];
            int capacity=Loads(v.Forest);
            int opening=y==0?0:Loads(v.Works[y-1].Stock);
            pickedPlace.Text=$"{Loads(w.Mature)} of {capacity} loads ready to cut";
            pickedBody.Text=$"Year {y+1}   /   loads\n{Loads(w.Regrown)} matured · {Loads(w.Cut)} felled\n{capacity-Loads(w.Mature)} growing back\n\nStore · {opening} opening + {Loads(w.Cut)} cut\nHomes & buildings    {Loads(w.Housing)}\nAnimal shelters    {Loads(w.Yards)}\nNew works    {Loads(w.Construction)}\nMine supports    {Loads(w.Props)}\nUpkeep    {Loads(w.Repairs)}\n{Loads(w.Used)} used · {Loads(w.Stock)} left";
            if(tree<0)
                pickedBody.Text+=$"\n\nStored by species\n{w.Stock}\n\nCut since founding\n{past.Sum(a=>a.Cut.Pine)} pine · {past.Sum(a=>a.Cut.Oak)} oak · {past.Sum(a=>a.Cut.Willow)} willow";
            else
            {
                int years=FarmValley.Rotation[tree];
                int next=Array.FindIndex(past,Math.Max(0,y-years+1),a=>a.Cut[tree]>0);
                pickedBody.Text+=$"\n\n{years} years to regrow\n"+
                    (next<0?"All trees mature":$"Next · {past[next].Cut[tree]} loads in year {next+years+1}")+
                    $"\n{w.Harvested[tree]} cut since founding";
            }
            if(w.Deferred>0)pickedBody.Text+=$"\n\nVillage-wide · {w.Deferred} requests lacked timber.";
            worksChart.QueueRedraw();
        }
        else if(item==6)
        {
            pickedPlace.Text=Built(2);
            pickedBody.Text=$"Rock exposure {v.MineSite.Soil.Stone:P0}\n\n{w.Props.Pine} pine loads for props\n{w.Ore} iron produced\n{w.Iron} iron in store\n\n"+
                (w.Stage<2?"The site is not yet worked.":w.Ore>0?"A crew extended the workings.":w.Iron>=14?"The iron store is full.":"Waiting for labour or pine.")+
                "\n\nTwo pine loads support one year of mining. Iron goes into the mill, dam and channel lining.";
        }
        else if(item==7)
        {
            pickedPlace.Text=Built(3);
            pickedBody.Text=(w.Stage<3?"The ridge is reserved for a windmill.":w.Grinding?"Mill operating":"Mill idle · needs pine")+
                $"\n\n{w.Flour:N1} extra rations this year\n{past.Sum(a=>a.Flour):N0} since founding\n\nOne load of pine maintains the mill each year. Milling recovers 12% more food from wheat, barley, oats and millet.";
        }
        else
        {
            pickedPlace.Text=$"Dam · {Built(4)}";
            pickedBody.Text=(w.Stage<1?"No ditches yet":!w.Watered?"Dry ditches · needs willow":$"{w.Efficiency:P0} reaches the roots")+
                $"\n\nWater   /   m³\nOpening reserve   {(y==0?0:v.Works[y-1].Stored):N0}\nRiver allowance   {w.Inflow:N0}\nDiverted   {v.Withdrawn[y]:N0}\n   from reserve   {w.Released:N0}\nPassed downstream   {w.Spill:N0}\nClosing reserve   {w.Stored:N0}"+
                "\n\nA dam holds up to 6,000 m³ of surplus for later years. Lining the ditches cuts delivery losses from 40% to 18%.";
        }
    }

    private void DrawWorksChart()
    {
        if(explorerMap.Valley is not {} v || explorerMap.Report is <2 or >5)return;
        int tree=explorerMap.Report-3,y=explorerMap.SeasonIndex;
        float Ratio(FarmValley.Wood amount)=>tree<0?(float)amount.Total/v.Forest.Total:(float)amount[tree]/v.Forest[tree];
        var c=worksChart;float width=c.Size.X;
        c.DrawRect(new(0,0,width,91),new("0B1921"));
        var font=c.GetThemeDefaultFont();
        c.DrawString(font,new(8,17),"Mature woodland",fontSize:13,modulate:new Color("A2DABE"));
        c.DrawString(font,new(width-56,17),$"{Ratio(v.Works[y].Mature):P0}",fontSize:13,modulate:new Color("FFDA84"));
        int left=Math.Max(0,y-39);
        for(int i=left;i<=y;i++)
        {
            float x=8+(width-16)*(i-left)/40,h=44*Ratio(v.Works[i].Mature);
            c.DrawRect(new(x,68-h,(width-16)/40-1,Math.Max(1,h)),new(i==y?"FFDA84":"67B79B"));
        }
        c.DrawString(font,new(8,84),$"Year {left+1} – {y+1}",fontSize:12,modulate:new Color("A3B9C6"));
    }
}
