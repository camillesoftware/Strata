using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Construction is retained after an exodus. Rewinding reads the same dates in reverse.
internal sealed partial class CityPlan
{
    private FarmValley? growthRegion;
    private Location[][] values=[];
    private int[] grades=[];
    internal int RoadGrade,Year;
    internal int MainWidth=>RoadGrade switch {1=>3,2=>6,_=>10};
    internal float Reach,Radius;
    internal readonly float[] West=new float[11],East=new float[11];
    internal bool OnLedge(int band,float x)=>West[band]<East[band] && x>=West[band] && x<=East[band];
    internal string Settlement=>Peak<900?"Village":Peak<5000?"Town":"City";
    internal int RentValue(int year,int plot)=>values[year-1][plot].Score;
    internal int OpenWards=>Wards.Count(w=>w.Stage>0);
    internal string RoadName=>RoadGrade switch {1=>"Farm track",2=>"Cart road",_=>"Main avenue"};
    internal string Latest=>Wards.Where(w=>w.Stage>0).OrderByDescending(w=>w.Stage==2?w.Expanded:w.Opened)
        .Select(w=>w.Stage==2?$"Year {w.Expanded} · {w.Name} enlarged":$"Year {w.Opened} · {w.Name} opened")
        .FirstOrDefault()??"No public districts yet";
    private void Develop(FarmValley region,int y)
    {
        if(growthRegion!=region)
        {
            growthRegion=region;
            var years=region.Market;
            grades=new int[years.Length];
            values=new Location[years.Length][];
            foreach(var w in Wards)w.Opened=w.Expanded=w.Stage=0;
            ResetConstruction();
            int grade=1;
            for(int i=0;i<years.Length;i++)
            {
                var c=years[i];
                bool change=i==0;
                int traffic=c.Road+c.River/3;
                int next=c.People>=4600 && traffic>=27000?3:c.People>=900 && traffic>=5400?2:1;
                if(next>grade){grade=next;change=true;}
                RoadGrade=grades[i]=grade;
                // Begin only in solvent, fed years. Size alone cannot build a working harbour.
                if(c.Shortage==0 && c.Revenue>=c.Upkeep && c.Builders>0)
                foreach(var w in Wards)
                {
                    if(w.Exchange>c.Exchanges)continue;
                    var (start,expand)=w.Role switch {
                        Function.Market=>(520,2700),Function.Grain=>(850,3200),
                        Function.Mills=>(1150,4400),Function.Industry=>(2300,5300),
                        Function.Tannery=>(1800,4000),Function.Common=>(3400,6100),
                        Function.Harbour=>(6700,9300),_=>(7900,10300)};
                    if(Site==Ground.Delta && w.Role is Function.Harbour or Function.Grain &&
                        c.River<(w.Role==Function.Harbour?22000:2000))continue;
                    if(w.Opened==0 && (w.Exchange>0 || c.People>=start)){w.Opened=i+1;w.Stage=1;change=true;}
                    else if(w.Opened!=0 && w.Expanded==0 && c.People>=expand && i+1>=w.Opened+3)
                    {w.Expanded=i+1;w.Stage=2;change=true;}
                }
                if(change)
                {
                    var price=values[i]=new Location[Plots.Count];
                    foreach(var p in Plots)if(p.Home)price[p.Id]=Evaluate(p);
                }
                else values[i]=values[i-1];
                BuildYear(c,i+1);
            }
            if(Network)DateStreets();
            PrepareLand(region);
        }
        Year=y+1;
        RoadGrade=grades[y];
        foreach(var w in Wards)w.Stage=w.Opened==0 || w.Opened>Year?0:w.Expanded>0 && w.Expanded<=Year?2:1;
        foreach(var p in Plots)if(p.Home)p.Value=values[y][p.Id];
    }
    internal sealed record Patch(Vector2 Origin,Vector2 A,Vector2 B,int Seed,float Distance)
    {
        internal Vector2 Skew;
        internal Vector2 Centre=>Origin+(A+B)*.5f+Skew*.25f;
        internal int FarmYear,UrbanYear;
        internal bool Contains(Vector2 at)
        {
            if(Skew!=Vector2.Zero)return Geometry2D.IsPointInPolygon(at,[Origin,Origin+A,Origin+A+B+Skew,Origin+B]);
            var offset=at-Origin;
            float u=offset.Cross(B)/A.Cross(B),v=A.Cross(offset)/A.Cross(B);
            return u>=0 && u<1 && v>=0 && v<1;
        }
        internal string State(int year)=>UrbanYear<=year?"Built-up land":FarmYear>0 && FarmYear<=year?"Farmland":"Woodland";
    }
    internal int LostFields=>Land.Count(p=>p.FarmYear>0 && p.UrbanYear<=Year);
    internal int Reclaimed=>Land.Count(p=>p.FarmYear>1 && p.FarmYear<=Year);
    internal int FoundingFields=>Land.Count(p=>p.FarmYear==1);
    internal readonly List<Patch> Land=[];
    private void PrepareLand(FarmValley region)
    {
        Land.Clear();
        var random=new Random(Seed*13+37);
        var a=new Vector2(35,-4);
        var b=new Vector2(6,28);
        int height=Hub?32:15,width=Hub?37:20;
        for(int j=-height;j<=height;j++)
        for(int i=-width;i<=width;i++)
        {
            var origin=i*a+j*b;
            var centre=origin+(a+b)*.5f;
            if(Math.Abs(centre.X)>(Hub?1110:600) || Math.Abs(centre.Y)>(Hub?750:385))continue;
            if(Site==Ground.Delta && Math.Abs(centre.Y)<Math.Abs(Shore(centre.X,Math.Sign(centre.Y)).Y)+4)continue;
            float d=centre.DistanceTo(Centre)+random.Next(-36,37)+Math.Abs(centre.Y-Centre.Y)*.23f;
            var cell=new Patch(origin,a,b,random.Next(),d);
            if(Network)
            {
                // Shared corners let the field boundaries bend around drainage
                // and follow strips of suitable ground without leaving holes.
                Vector2 Corner(int x,int z)
                {
                    var v=x*a+z*b;
                    float phase=Phase+x*.26f+z*.17f;
                    return v+new Vector2(18*MathF.Sin(phase)+4*MathF.Cos(x*7.3f+z),
                        16*MathF.Cos(x*.21f-z*.24f+Phase)+3*MathF.Sin(z*8.1f+x));
                }
                var start=Corner(i,j);
                var horizontal=Corner(i+1,j)-start;var vertical=Corner(i,j+1)-start;
                var corner=Corner(i+1,j+1);
                centre=(start*3+horizontal+vertical+corner)*.25f;
                float fertility=MathF.Sin(centre.X/124+Phase)+MathF.Cos(centre.Y/97-centre.X/160);
                float effort=Site==Ground.Ridge?Math.Abs(centre.Y-Bend(centre.X))*.5f:
                    Site==Ground.Delta?Math.Max(0,170-Math.Abs(centre.Y))*1.65f:0;
                cell=new(start,horizontal,vertical,cell.Seed,d+effort-69*fertility){Skew=corner-start-horizontal-vertical};
            }
            int occupied=int.MaxValue;
            foreach(var p in Around(centre))
                if(p.Home && p.FirstYear>0 && p.FirstYear<occupied && p.At.DistanceSquaredTo(centre)<25*25)
                    occupied=p.FirstYear;
            foreach(var w in Wards)
            {
                if(w.Opened==0)continue;
                var small=new Rect2(w.Bounds.GetCenter()-w.Bounds.Size*.31f,w.Bounds.Size*.62f);
                if(small.Grow(14).HasPoint(centre))occupied=Math.Min(occupied,w.Opened);
                else if(w.Expanded>0 && w.Bounds.Grow(15).HasPoint(centre))occupied=Math.Min(occupied,w.Expanded);
            }
            cell.UrbanYear=occupied;
            Land.Add(cell);
        }
        Land.Sort((u,v)=>u.Distance.CompareTo(v.Distance));
        // Open the nearest available strips, replacing those lost to new streets.
        for(int y=1;y<=region.Market.Length;y++)
        {
            int remaining=region.Market[y-1].Fields;
            foreach(var cell in Land)
            {
                if(cell.UrbanYear<=y)continue;
                if(cell.FarmYear==0)cell.FarmYear=y;
                if(--remaining==0)break;
            }
        }
    }
    private void ShapeLandscape()
    {
        Reach=0;Radius=0;
        Array.Clear(West);Array.Clear(East);
        void Include(int band,float x,float radius)
        {
            West[band]=Math.Min(West[band],x-radius);
            East[band]=Math.Max(East[band],x+radius);
        }
        foreach(var p in Plots)
        {
            if(!p.Home || !p.Built || p.Borough!=0)continue;
            Reach=Math.Max(Reach,p.At.DistanceTo(Centre)+13);
            Radius=Math.Max(Radius,new Vector2((p.At.X-p.At.Y*.12f)/1.5f,p.At.Y).Length());
            if(Site==Ground.Ridge)
            {
                int band=(int)MathF.Round((p.At.Y-Bend(p.At.X))/40)+5;
                Include(band,p.At.X,15);
            }
        }
        if(Site==Ground.Ridge)
        {
            foreach(var w in Wards.Where(w=>w.Stage>0 && w.Exchange==0))
            {
                var p=w.Bounds.GetCenter();
                int band=Math.Clamp((int)MathF.Round((p.Y-Bend(p.X))/40)+5,0,10);
                Include(band,p.X,w.Footprint.Size.X/2);
            }
        }
    }
}
