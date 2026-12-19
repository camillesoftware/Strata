using System.Numerics;
using static System.MathF;
using static Strata.Simulation.Millennium.EmpireHistory;

namespace Strata.Simulation.Millennium;

public readonly record struct Street(int To,int Cost,int Crossing=0);
public sealed class WardSite
{
    public Vector2 Point {get;internal init;}
    public Vector2[] Outline {get;internal init;}=[];
    public bool South {get;internal init;}
    public List<Street> Links {get;}=[];
    public CityGround Soil {get;internal set;}
    public bool Protected=>Soil.Grade>=25 || Soil.Wet>=21;
    public int Approach {get;internal set;}=-1;
    public int Area {get;internal init;}
}

public sealed class CityValley
{
    public WardSite[] Wards {get;}=new WardSite[Plots];
    public (int North,int South,float X)[] Crossings {get;}=new (int,int,float)[4];
    private readonly Vector2[] sites=new Vector2[Plots];
    private readonly float phase,bend,skew;
    private readonly bool port;
    private readonly int slope;
    private readonly (Vector2 Origin,Vector2 Axis,float Depth,float Height)[] ridges;
    private readonly Vector2 marsh;
    private const float Left=-310,Right=1310,Depth=492;

    public float River(float x)=>304+skew*(x-480)+bend*Sin((x-482)/178+phase)+20*Sin(x/79+phase)+6*Sin(x/39);
    public float HalfWidth(float x)=>17+4*Sin(x/90+phase)+2*Sin(x/37)+
        (port?Pow(Max(0,x-680)/100,1.55f)*16:0);
    // The two banks are tessellated separately in along-river and inland
    // coordinates. The same projection serves terrain, roads and picking.
    private Vector2 Project(Vector2 p,bool south)
    {
        float offset=River(p.X)-315;
        // Follow the floodplain beside the water and gradually straighten
        // the survey farther uphill. Keep both banks outside the channel.
        float inland=Abs(p.Y)/Depth;
        float y=315+offset*(1-inland*inland)+p.Y*1.09f+(south?1:-1)*HalfWidth(p.X);
        return new(p.X,y);
    }
    public float Relief(Vector2 p)
    {
        float sum=0;
        foreach(var r in ridges)
        {
            var d=p-r.Origin;
            float a=Vector2.Dot(d,r.Axis)/r.Depth;
            float b=(d.X*r.Axis.Y-d.Y*r.Axis.X+19*Sin(a*5+phase))/69;
            float fall=Max(0,1-a*a-b*b*.47f);
            sum+=r.Height*fall*fall;
        }
        return sum;
    }
    public float Flood(Vector2 p)
    {
        var d=p-marsh;
        float dx=d.X+.6f*d.Y;
        return Max(0,1-dx*dx/42000-d.Y*d.Y/9100);
    }
    public CityValley(int seed,int city,ImperialSite province)
    {
        var rng=new Random(unchecked(seed*10939+city*6709));
        phase=rng.NextSingle()*6.28f;
        port=province.Port;slope=province.Slope;
        skew=(rng.NextSingle()-.5f)*.22f;
        bend=60+rng.Next(41);
        int side=rng.Next(2)==0?-1:1;
        ridges=new (Vector2,Vector2,float,float)[7];
        for(int i=0;i<ridges.Length;i++)
        {
            float angle=phase+i*2.4f;
            float x=i==0?490+side*300:490+Cos(angle)*(370+rng.Next(275));
            float y=i==0?River(x)-153:310+Sin(angle)*(310+rng.Next(220));
            float a=angle+1.35f+rng.NextSingle()*.85f;
            ridges[i]=(new(x,y),new(Cos(a),Sin(a)),185+rng.Next(205),30+slope+rng.Next(18));
        }
        float mx=500-side*245;
        marsh=new(mx,River(mx)+112);
        Scatter(rng);
        for(int j=0;j<Plots;j++)Wards[j]=Partition(j);
        for(int j=0;j<Plots;j++)Survey(j,rng);
        Connect();
        Paths();
    }

    private void Scatter(Random random)
    {
        sites[Centre]=new(479,-14);
        // Best-candidate sampling keeps street junctions separated without
        // enforcing a repeating row, angle or number of adjacent streets.
        for(int j=0;j<Plots;j++)
        {
            if(j==Centre)continue;
            float best=-1;
            for(int trial=0;trial<12;trial++)
            {
                var v=new Vector2(Left+9+random.NextSingle()*(Right-Left-18),
                    (j<Plots/2?-1:1)*(8+random.NextSingle()*(Depth-16)));
                float nearest=Vector2.DistanceSquared(v,sites[Centre]);
                for(int k=0;k<j && nearest>best;k++)
                    nearest=Min(nearest,Vector2.DistanceSquared(v,sites[k]));
                if(nearest>best){sites[j]=v;best=nearest;}
            }
        }
    }

    private readonly List<int>[] adjacent=new List<int>[Plots];
    private WardSite Partition(int index)
    {
        Vector2 origin=sites[index];
        bool south=origin.Y>0;
        float bottom=south?Depth:0,top=south?0:-Depth;
        var poly=new List<Vector2>(14){new(Left,top),new(Right,top),new(Right,bottom),new(Left,bottom)};
        var buffer=new List<Vector2>(14);
        var nearby=new List<int>();
        for(int j=0;j<Plots;j++)
        {
            Vector2 other=sites[j];
            if(index==j || (other.Y>0)!=south)continue;
            var normal=other-origin;
            if(normal.LengthSquared()>200*200)continue;
            nearby.Add(j);
            var midpoint=(other+origin)*.5f;
            var a=poly[^1];
            float da=Vector2.Dot(a-midpoint,normal);
            foreach(var b in poly)
            {
                float db=Vector2.Dot(b-midpoint,normal);
                if((da<0)!=(db<0))buffer.Add(Vector2.Lerp(a,b,da/(da-db)));
                if(db<0)buffer.Add(b);
                a=b;da=db;
            }
            (poly,buffer)=(buffer,poly);
            buffer.Clear();
        }
        var links=adjacent[index]=[];
        var outline=new List<Vector2>();
        float twiceArea=0;
        bool bank=false;
        for(int i=0;i<poly.Count;i++)
        {
            var a=poly[i];var b=poly[(i+1)%poly.Count];
            float length=Vector2.Distance(a,b);
            if(length<.005f)continue;
            var m=(a+b)*.5f;
            twiceArea+=a.X*b.Y-a.Y*b.X;
            if(Abs(m.Y)<.001f && length>5)bank=true;
            if(length>4)
                foreach(int k in nearby)
                    if(Abs(Vector2.DistanceSquared(m,sites[k])-Vector2.DistanceSquared(m,origin))<.05f)
                    {links.Add(k);break;}
            int steps=(int)Ceiling(length/14);
            for(int s=0;s<steps;s++)outline.Add(Project(Vector2.Lerp(a,b,(float)s/steps),south));
        }
        return new(){Point=Project(origin,south),Outline=outline.ToArray(),South=south,
            Area=(int)(twiceArea/2),Soil=new(0,0,0,0,false,bank)};
    }

    private void Survey(int i,Random rng)
    {
        var parcel=Wards[i];
        var p=parcel.Point;
        float inland=Abs(sites[i].Y);
        int grade=2+rng.Next(4)+(int)(Relief(p)*Min(1,inland/90)+slope*inland/540);
        int wet=(int)(Max(0,11-inland/6)+26*Flood(p))+rng.Next(3);
        if(i==Centre){grade=2;wet=5;}
        int appeal=99+rng.Next(14)-2*grade-wet+(parcel.Soil.Bank?10:0);
        parcel.Soil=parcel.Soil with {Grade=grade,Wet=wet,Access=appeal};
    }
    private void Connect()
    {
        void Link(int i,int j,int bridge=0)
        {
            var a=Wards[i];var b=Wards[j];
            var length=Vector2.Distance(a.Point,b.Point);
            int cost=Math.Max(4,(int)(length/5))+(a.Soil.Grade+b.Soil.Grade)/4+(a.Soil.Wet+b.Soil.Wet)/6;
            if(a.Protected || b.Protected)cost+=65;
            a.Links.Add(new(j,cost,bridge));b.Links.Add(new(i,cost,bridge));
        }
        for(int i=0;i<Plots;i++)
            foreach(int j in adjacent[i])if(j>i)Link(i,j);
        int[] targets=[475,268,720,566];
        for(int k=0;k<targets.Length;k++)
        {
            float best=float.MaxValue;
            for(int i=0;i<Plots/2;i++)
            {
                var a=Wards[i];
                if(!a.Soil.Bank)continue;
                foreach(var v in a.Outline)
                {
                    float x=v.X;
                    if(Abs(v.Y-River(x)+HalfWidth(x))>.1f)continue;
                    float score=Abs(x-targets[k])+3*HalfWidth(x);
                    if(score>=best)continue;
                    bool close=false;
                    for(int n=0;n<k;n++)if(Abs(Crossings[n].X-x)<68)close=true;
                    if(close)continue;
                    int j=Enumerable.Range(Plots/2,Plots/2).Where(q=>Wards[q].Soil.Bank)
                        .MinBy(q=>Vector2.DistanceSquared(sites[q],new(x,0)));
                    best=score;Crossings[k]=(i,j,x);
                }
            }
            var c=Crossings[k];
            if(c.North==c.South)throw new InvalidOperationException("Missing river crossing");
            Link(c.North,c.South,k+1);
        }
    }

    private void Paths()
    {
        // Trace least-cost ways to village greens, passes and river landings.
        int[] cost=new int[Plots],parent=new int[Plots];
        Array.Fill(cost,int.MaxValue);Array.Fill(parent,-1);
        Relax(Centre,4,cost,parent);
        var villages=new List<int>();
        for(int k=0;k<7;k++)
        {
            var hub=Wards[Centre].Point;
            float angle=k*2.4f+phase;
            var target=hub+new Vector2(Cos(angle)*(175+39*(k%4)),Sin(angle)*(180+26*(k%4)));
            int site=Enumerable.Range(0,Plots).Where(i=>!Wards[i].Protected && i!=Centre && !villages.Contains(i))
                .MinBy(i=>Vector2.Distance(Wards[i].Point,target)+Wards[i].Soil.Grade*4+Wards[i].Soil.Wet*3+
                    Max(0,155-Vector2.Distance(Wards[i].Point,hub))*3+
                    villages.Sum(j=>Max(0,155-Vector2.Distance(Wards[i].Point,Wards[j].Point))*4));
            Wards[site].Soil=Wards[site].Soil with {Hamlet=k+1};
            villages.Add(site);
        }
        void Trace(int start)
        {
            for(int p=start;p!=-1;p=parent[p])
            {
                var a=Wards[p];
                if(a.Soil.Trunk)break;
                a.Soil=a.Soil with {Trunk=true,Access=a.Soil.Access+22};
                if(parent[p]>=0 && a.South==Wards[parent[p]].South)a.Approach=parent[p];
            }
        }
        foreach(int i in villages)Trace(i);
        foreach(var target in new Vector2[]{new(Left,310),new(Right,300),new(360,-210),new(750,830)})
            Trace(Enumerable.Range(0,Plots).MinBy(i=>Vector2.Distance(Wards[i].Point,target)+cost[i]*.65f));
    }

    internal void Relax(int start,int bridges,int[] distances,int[]? parent=null,Func<int,int,int>? grade=null)
    {
        var queue=new PriorityQueue<int,int>();
        distances[start]=0;queue.Enqueue(start,0);
        while(queue.TryDequeue(out int p,out int d))
        {
            if(d!=distances[p])continue;
            foreach(var edge in Wards[p].Links)
            {
                int j=edge.To;
                if(edge.Crossing>bridges)continue;
                int step=Wards[p].Soil.Trunk && Wards[j].Soil.Trunk?Math.Max(3,edge.Cost*2/3):edge.Cost;
                if(grade!=null)step=Math.Max(2,step*(10-2*grade(p,j))/10);
                if(distances[j]<=d+step)continue;
                distances[j]=d+step;
                if(parent!=null)parent[j]=p;
                queue.Enqueue(j,d+step);
            }
        }
    }
}
