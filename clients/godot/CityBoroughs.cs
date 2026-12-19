using Godot;
using Strata.Simulation;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class CityPlan
{
    internal readonly Realm? Country;
    internal bool Hub=>Country.HasValue;
    internal sealed record Borough(string Name,Ward Centre,Vector2[] Approach,List<Vector2[]> Streets)
    {
        internal int Residents,Buildings;
        internal float Radius;
    }
    internal readonly List<Borough> Boroughs=[];
    internal sealed record Outskirts(Vector2[][] Lanes,Plot[] Lots,int Bank);
    internal readonly List<Outskirts> Outer=[];
    private void BuildOuterStreets()
    {
        // Houses front the secondary routes out of town. On the delta these
        // lanes lead to the ferry landings opposite the original trading quays.
        bool delta=Site==Ground.Delta;
        foreach(int side in new[]{-1,1})
        {
            int start=Plots.Count;
            var lanes=new List<Vector2[]>();
            Vector2 Point(float t,int r)
            {
                float x=-side*(t+472);
                float y=delta?Shore(x,side).Y+side*(30+r*39):
                    side*(236+r*39+MathF.Sin(t/137+Phase)*26);
                return new(x,y+7*MathF.Sin(t/51+r*.6f+Phase));
            }
            for(int r=0;r<8;r++)
            {
                int left=-104+Math.Min(0,r-3)*18;
                int right=356-4*r*r;
                lanes.Add(FarmValley.Line(left,right,8,t=>Point(t,r)));
                for(int i=left+16;i<right-7;i+=16)
                {
                    if(Math.Abs(i%144)<12 || Math.Abs(i%144)>132)continue;
                    var axis=(Point(i+1,r)-Point(i-1,r))*-side;
                    foreach(int facing in new[]{-1,1})
                    {
                        var at=Point(i,r)+Vector2.Down*(facing*(9.5f+rng.NextSingle()*1.8f));
                        if(delta && (at.Y-Shore(at.X,side).Y)*side<14)continue;
                        if(Math.Abs(at.X)<420 && Math.Abs(at.Y)<264)continue;
                        Home(at,axis.Angle(),delta && r==0 && facing!=side,Site==Ground.Ridge && r<3,side==1?1:2);
                    }
                }
            }
            for(int col=0;col<=288;col+=144)
                lanes.Add(Enumerable.Range(0,col==288?5:8).Select(r=>Point(col,r)).ToArray());
            var lots=Plots.Skip(start).ToArray();
            foreach(var p in lots)p.Fringe=true;
            Outer.Add(new(lanes.ToArray(),lots,side));
        }
    }
    // Spatial buckets keep prospective house sites, neighbours and fields local.
    private readonly Dictionary<(int,int),List<Plot>> blocks=[];
    private static (int,int) Block(Vector2 at)=>((int)MathF.Floor(at.X/48),(int)MathF.Floor(at.Y/48));
    private IEnumerable<Plot> Around(Vector2 at)
    {
        var (x,y)=Block(at);
        for(int i=x-1;i<=x+1;i++)
        for(int j=y-1;j<=y+1;j++)
            if(blocks.TryGetValue((i,j),out var sites))
                foreach(var site in sites)yield return site;
    }
    private void BuildBoroughs()
    {
        bool port=Country?.Role==CityRole.MerchantPort,capital=Country?.Role==CityRole.Capital;
        bool delta=Site==Ground.Delta;
        string[] names=port?["Customs quay","Caravan market","Salt wharf","Cloth fair"]:
            capital?["Royal court","Provision market","Treasury","Guild market"]:
            ["Cattle fair","Weavers’ market","Corn exchange","Wool fair"];
        int[] order=capital?[3,1,0,2]:[0,1,2,3];
        for(int n=0;n<4;n++)
        {
            int location=order[n];
            bool bank=location%2==0;
            int side=location is 0 or 3?-1:1;
            float x=bank?side*(location==0?526:549):side*(capital?0:76);
            float y=bank?(delta?Shore(x,side).Y+side*153:side*98):side*(delta?427:407);
            if(Network)
            {
                // Long-distance fairs seek the incoming road. Court and craft sites
                // favour the high ground, leaving floodplain gardens below.
                float sway=MathF.Sin(Phase*2+location*2.6f);
                if(bank)
                {
                    x+=sway*81;
                    y=delta?Shore(x,side).Y+side*(80+35*sway):y+74*sway;
                }
                else
                {
                    x+=MathF.Sin(Phase+location)*258;
                    y=side*(417+58*sway);
                }
            }
            var centre=new Vector2(x,y);
            Ward Office(Function role,string title,Vector2 at,Vector2 size)
            {
                var w=new Ward(role,title,new(at-size/2,size)){Exchange=n+1};
                Wards.Add(w);
                return w;
            }
            var main=Office(capital && n%2==0?Function.Court:Function.Market,names[n],centre,new(84,50));
            if(bank && delta)
                Office(Function.Harbour,side<0?"West docks":"East docks",Shore(x,side)-Vector2.Down*side*8,new(85,21));
            else Office(Function.Grain,side>0?"South stores":"North stores",centre+new Vector2(125*side,0),new(84,49));
            Vector2[] approach;
            if(delta && bank)
                approach=[Bank(200*side,side,0),..FarmValley.Line(200*side,x,8,z=>Bank(z,side,0)),centre];
            else if(bank)
                approach=[Centre+new Vector2(150*side,0),new(396*side,Centre.Y),new(x,Centre.Y),centre];
            else approach=[delta?Shore(0,side):Centre,new(0,side*275),new(x,side*307),centre];
            var borough=new Borough(names[n],main,approach,[]);
            Boroughs.Add(borough);
            if(Network)continue;
            // Quay streets follow the river. Inland wards spread along the
            // incoming road, bending towards the flatter strips on either side.
            float sign=side;
            Vector2 Street(float u,int r)
            {
                float rise=delta && bank?Shore(x+u,side).Y-Shore(x,side).Y:
                    Site==Ground.Ridge?26*MathF.Sin(u/119):u*sign*.06f;
                float bend=(6+MathF.Abs(r))*MathF.Sin(u/58+Phase+r*.57f+location);
                // Royal avenues stay straight near the court. Elsewhere the
                // side streets bend around the quays and the incoming road.
                float lean=bank?.055f:capital?.015f:.19f;
                float drift=(bank?4:8)*r*MathF.Sin(u/150+location+Phase);
                return centre+new Vector2(u+drift,r*39+rise+bend+u*lean*MathF.Cos(location+u/165));
            }
            int rows=bank?4:5;
            int bottom=bank && delta && side==1?-3:-rows;
            int top=bank && delta && side==-1?3:rows;
            for(int r=bottom;r<=top;r++)
            {
                int reach=(bank?325:306)-r*r*(bank?6:5);
                float left=-reach+43*MathF.Sin(r+Phase+location),right=reach+45*MathF.Cos(r+Phase-location);
                borough.Streets.Add(FarmValley.Line(left,right,10,u=>Street(u,r)));
                for(int j=(int)(left/16)+1;j<right/16-1;j++)
                {
                    if(j%8==0)continue;
                    float u=j*16+MathF.Sin(Phase+r+j)*1.5f;
                    var street=Street(u,r);
                    float angle=(Street(u+1,r)-Street(u-1,r)).Angle();
                    for(int f=-1;f<=1;f+=2)
                    {
                        var at=street+Vector2.Down*f*(9.5f+rng.NextSingle()*2);
                        if(delta && (at.Y-Shore(at.X,side).Y)*side<14)continue;
                        if(delta && Math.Abs(at.X)<410 && Math.Abs(at.Y)<270)continue;
                        if(!delta && Math.Abs(at.X)<385 && Math.Abs(at.Y)<250)continue;
                        if(bank && Math.Abs(at.X)<319 || !bank && Math.Abs(at.X)<11)continue;
                        bool wet=delta && Math.Abs(at.Y-Shore(at.X,side).Y)<31;
                        Home(at,angle,wet,Site==Ground.Ridge && Math.Abs(r)<3,n+1);
                    }
                }
            }
            for(int i=-2;i<=2;i++)
            {
                int offset=i*128,clip=Math.Abs(i)==2?2:0;
                borough.Streets.Add(Enumerable.Range(bottom+clip,top-bottom+1-2*clip)
                    .Select(r=>Street(offset,r)).ToArray());
            }
        }
    }
    internal float FrameFactor=>Network?streetFrame:!Hub?1:Math.Max(1,Boroughs.Where(b=>b.Centre.Stage>0)
        .Select(b=>Math.Max((Math.Abs(b.Centre.Bounds.GetCenter().X)+325)/480,
                            (Math.Abs(b.Centre.Bounds.GetCenter().Y)+240)/310)).DefaultIfEmpty(1).Max());
    internal string Overview()
    {
        var c=SupplyYear;
        int share=c.Imports==0?0:(int)Math.Round(100d*c.DistantFood/c.Imports);
        return $"{c.Served} of {Country?.SizeAt(Year)} provinces in reach\n{c.ProvincePopulation:N0} provincial residents\n"+
            (Country?.ShiftingBorders==true?Country?.Shared==true?"Y120   6  ·  Y210   12  ·  Y310   2 provinces\n":"Y50   6  ·  Y80   12  ·  Y125   2 provinces\n":"")+
            $"{Country?.Income}   {c.OfficeIncome:N0} coins\n{c.ServiceJobs:N0} paid posts\n\n"+
            $"Provincial grain   {share}% of deliveries\n{c.Villages:N0} villages supplying food\n"+
            $"{(float)c.Stock/Math.Max(c.People,1):0.0} months in store   ·   "+
            (c.Blocked?"River closed":c.Shortage>0?"Shortage":"Fed all year")+
            $"\n\nOld settlement   {Housed-Boroughs.Sum(b=>b.Residents)-Outer.Sum(o=>o.Lots.Sum(p=>p.Residents)):N0}\n"+
            string.Concat(Outer.Where(o=>o.Lots.Any(p=>p.Built)).Select(o=>
                (o.Bank>0?"South outskirts":"North outskirts")+$"   {o.Lots.Sum(p=>p.Residents):N0}\n"))+
            string.Join("\n",Boroughs.Where(b=>b.Centre.Stage>0).Select(b=>$"{b.Name}   {b.Residents:N0}"))+
            (People>Housed?$"\nOutside plan   {People-Housed:N0}":"");
    }
}
