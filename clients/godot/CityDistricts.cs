using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Strata.Simulation;

internal sealed partial class CityPlan
{
    // Farm depots follow the two approaches. Firms use the founding market
    // until the relevant workshop or trading district has opened.
    private Ward?[]? tradeSites;
    internal (string Name,Vector2 At) Workplace(int date,int firm)
    {
        if(firm<=2)
        {
            int side=firm==1?-1:1;
            return (side<0?"West farm road":"East farm road",Site==Ground.Delta?Bank(215*side,side,1):Centre+new Vector2(220*side,0));
        }
        tradeSites??=[null,null,null,Wards.Find(w=>w.Role==Function.Industry),
            Wards.Find(w=>w.Role==Function.Mills)??Wards.Find(w=>w.Role==Function.Industry),
            Wards.Find(w=>w.Role==Function.Industry),Wards.Find(w=>w.Role==Function.Grain),
            Wards.Find(w=>w.Role==Function.Grain),Wards.Find(w=>w.Role==Function.Market)];
        var w=tradeSites[firm];
        return w!=null && w.Opened>0 && w.Opened<=date?(w.Name,w.Bounds.GetCenter()):("Founding square",Centre);
    }
    internal int JobDistance(int year,int plot,int firm)
    {
        var a=Plots[plot].At;
        var b=Workplace(year,firm).At;
        float d=a.DistanceTo(b);
        if(Site==Ground.Delta && Math.Sign(a.Y)!=Math.Sign(b.Y))
        {
            // Allow for the detour to the founding crossing.
            d=Math.Max(d,a.DistanceTo(Centre)+b.DistanceTo(Centre));
        }
        return (int)d;
    }

    internal CityYear SupplyYear;
    internal enum Function { Market, Grain, Common, Industry, Mills, Tannery, EastGreen, Harbour, Court }
    internal sealed record Ward(Function Role,string Name,Rect2 Bounds)
    {
        internal int Opened,Expanded,Stage,Exchange;
        internal float Scale=>Stage==1?.62f:1;
        internal Rect2 Footprint=>new(Bounds.GetCenter()-Bounds.Size*(Scale/2),Bounds.Size*Scale);
    }
    internal readonly List<Ward> Wards=[];
    internal string Neighbourhood(Plot p)=>!p.Built?"Undeveloped":p.Fringe?
        (p.At.Y>0?"South outskirts":"North outskirts"):p.Borough>0?Boroughs[p.Borough-1].Name:QuarterName(p.Quarter);
    internal string WardDetails(Ward w)
    {
        var c=SupplyYear;
        if(w.Stage==0)return "This district has not been built yet.";
        if(w.Exchange>0)
        {
            var area=Boroughs[w.Exchange-1];
            return $"Opened in year {w.Opened}"+(w.Stage==2?$" · expanded Y{w.Expanded}":"")+
                $"\n{area.Name} district\n{area.Residents:N0} residents · {area.Buildings} courts\n\n"+
                (w.Role==Function.Harbour?"Barges transfer cargo to the district road.":
                 w.Role==Function.Grain?"Warehouses hold grain near the incoming road.":
                 w.Role==Function.Court?"Provincial taxes pay for officials and their staff.":
                 "Merchants meet here to buy the surplus of the connected provinces.")+
                $"\n\nCity accounts\n{Overview()}";
        }
        return $"Founded in year {w.Opened}"+(w.Stage==2?$" · enlarged in year {w.Expanded}":"")+"\n\n"+(w.Role switch
        {
            Function.Harbour=>"A second landing serves the north bank. Cargo can now reach the west road without crossing the island bridges.",
            Function.Tannery=>"Hides soak in open vats by the river. The wind carries odour across nearby streets. The river flows east regardless of wind direction.\n\nChange the wind to compare the same address over a different settlement history.",
            Function.Market=>$"Merchants sell grain from {c.Villages} supplying villages. {c.Carriers} carriers move freight and {c.Clerks} clerks keep accounts.\n\n{c.Road:N0} rations arrived by cart.\n{c.River:N0} arrived by river.",
            Function.Grain=>(c.Capacity==0?"There is no granary. Incoming food must be used this season.":
                $"Grain in store   {c.Stock:N0} / {c.Capacity:N0}\n{(float)c.Stock/Math.Max(1,c.People):0.0} months of food remain.")+
                $"\n\n{c.Millers} millers process the harvest.\n{c.Eaten:N0} rations consumed\n{c.Shortage:N0} rations short"+
                (c.Blocked?"\n\nThe river is blockaded. Only carts can deliver grain.":""),
            Function.Mills=>$"{c.Millers} millers process grain for the city. Each can prepare up to 300 rations a season.\n\nAnnual milling capacity   {c.Millers*1200:N0}\nFood needed   {c.People*12:N0}\nFood eaten   {c.Eaten:N0}"+
                (c.Shortage>0?"\n\nA year's total can hide shortages in individual seasons.":""),
            Function.Common or Function.EastGreen=>"As crowded streets spread, the town set this land aside for paths, trees and a public well.",
            _=>$"{c.Builders} builders serve the city. Crews share yards for storing materials, cutting timber and assembling frames.\n\n"+
                (Site==Ground.Delta?"The downstream bank gives workshops room for lumber and direct access to the river.":
                 HasBrick?"Kilns and drying yards occupy the outer quarter.":HasStone?"Masons dress blocks in open yards.":"Carpenters work beside the timber stacks.")
        });
    }
    private void SetWards()
    {
        void Zone(Function role,string name,Vector2 centre,float w,float h)
        {
            var size=new Vector2(w,h);
            Wards.Add(new(role,name,new(centre-size/2,size)));
        }
        bool delta=Site==Ground.Delta;
        Zone(Function.Market,"Market",Centre+new Vector2(-94,0),82,49);
        Zone(Function.Grain,delta?"Grain quay":"Grain yards",Centre+new Vector2(95,0),84,49);
        Vector2 SitePoint(int sign)=>Site switch {
            Ground.Delta=>Bank(sign*198,sign,1),
            Ground.Ridge=>Band(sign*209,sign*80),
            _=>new(sign*189,sign*103)
        };
        Zone(Function.Common,"Orchard green",SitePoint(-1),delta?116:94,delta?87:63);
        Zone(Function.Industry,delta?"Shipwrights":HasBrick?"Brick kilns":HasStone?"Stonecutters":"Woodworkers",SitePoint(1),delta?114:93,delta?85:62);
        if(delta)Zone(Function.Mills,"Mill row",Bank(-192,1,0),98,45);
        if(delta)Zone(Function.Tannery,"Tanners",Bank(74,1,0),80,45);
        Zone(Function.EastGreen,"East gardens",delta?Bank(376,-1,1):ridgeOrPlain(),80,51);
        Vector2 ridgeOrPlain()=>Site==Ground.Ridge?Band(384,-116):new(358,-171);
        if(delta)Zone(Function.Harbour,"West harbour",Shore(-231,-1)+Vector2.Down*10,85,21);
    }
    // The cart road crosses a gravel island between two navigable channels.
    internal Vector2 Shore(float x,int side)=>new(x,Mathf.Lerp(Centre.Y,Bend(x),Math.Clamp((Math.Abs(x)-125)/175,0,1))+
        side*(86+6*MathF.Sin(x/76+side)));
    internal Vector2 Bank(float x,int side,int row)
    {
        float bend=4*MathF.Sin(x/39+Phase+side+row*.88f)+
            row*2.9f*MathF.Sin(x/61+row*.72f+side)+row*1.8f*MathF.Sin(x/104+Phase);
        return Shore(x,side)+Vector2.Down*(side*(25+row*40)+bend);
    }
    internal int Branch(int side,int row,int index)=>
        index*16+row*(index*side%3)*4+(int)(7*MathF.Sin(Phase+index+row*.93f+side));
    internal Vector2 Island(float x,int side)=>Centre+new Vector2(x,
        side*(46+3*MathF.Sin(x*.045f+side)-.00045f*x*x));
    private void BuildDelta()
    {
        Roads.Add([Centre+Vector2.Left*151,Centre+Vector2.Right*151]);
        Roads.Add([Island(0,-1),Island(0,1)]);
        foreach(int side in new[]{-1,1})
        {
            var landing=Shore(0,side);
            Crossings.Add([Island(0,side)-Vector2.Down*side*5,landing+Vector2.Down*side*4]);
            Roads.Add([landing,Bank(0,side,0),Bank(0,side,4),new(0,side*600)]);
            for(int row=0;row<5;row++)
            {
                int reach=446-row*row*6-(int)(20*MathF.Sin(Phase+row*1.7f+side));
                Roads.Add(FarmValley.Line(-reach,reach,7,x=>Bank(x,side,row)));
                for(int i=-reach/16+1;i<reach/16;i++)
                {
                    if(i==0)continue;
                    float x=i*16+2.5f*MathF.Sin(Phase+row+i*1.53f);
                    if(new[]{-17,-8,8,17}.Any(k=>Math.Abs(x-Branch(side,row,k))<10))continue;
                    var street=Bank(x,side,row);
                    float angle=(Bank(x+1,side,row)-Bank(x-1,side,row)).Angle();
                    foreach(int front in new[]{-1,1})
                        Home(street+Vector2.Down*(front*(9.3f+rng.NextSingle()*2.6f)),
                            angle+(rng.NextSingle()-.5f)*.22f,row==0 && front!=side,false);
                }
            }
        }
    }
}
