using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;
using Point2=System.Numerics.Vector2;

internal partial class EmpireCanvas
{
    private CityValley valley=null!;
    private ImageTexture? landscape;
    private Vector2[][] outlines=[];
    private Vector2[] junctions=[];
    private readonly List<(Vector2 A,Vector2 B,float Width)>[] lanes=
        Enumerable.Range(0,EmpireHistory.Plots).Select(_=>new List<(Vector2,Vector2,float)>()).ToArray();
    private static Vector2 V(Point2 p)=>new(p.X,p.Y);
    internal void FocusWard(int i,float scale)
    {
        Prepare();zoom=scale;
        pan=(new Vector2(500,315)-junctions[i])*MapZoom;
        QueueRedraw();
    }
    private static readonly string[] Villages=["","Hollow","Ashfield","Millbank","Dale","Rush End","Thorn","Holt"];
    private static readonly Rect2 Backdrop=new(-700,-385,2400,1400);
    private static float Blend(float v)=>Math.Clamp(v,0,1);

    private void Prepare()
    {
        var terrain=History.Valley(City);
        if(valley==terrain)return;
        valley=terrain;
        outlines=valley.Wards.Select(w=>w.Outline.Select(V).ToArray()).ToArray();
        junctions=valley.Wards.Select(w=>V(w.Point)).ToArray();
        const int w=1200,h=700;
        var pixels=new byte[w*h*3];
        var rng=new Random(History.Seed^City);
        var lo=new Color("A9B071");var hi=new Color("7F9456");
        var rock=new Color("BDB18D");var wet=new Color("668D70");
        var above=new float[w];
        for(int y=0;y<h;y++)
        {
            float last=0;
            for(int x=0;x<w;x++)
            {
                var p=new Point2(Backdrop.Position.X+2*x,Backdrop.Position.Y+2*y);
                float z=terrain.Relief(p);
                float cloud=.44f+.24f*MathF.Sin(p.X/65+p.Y/72)+.17f*MathF.Sin(p.Y/27-p.X/53)+.09f*MathF.Cos(p.X/13+p.Y/24);
                float light=.99f+Math.Clamp((z-last)*.09f+(z-above[x])*.14f,-.22f,.22f)+.08f*(rng.NextSingle()-.5f);
                last=above[x]=z;
                var c=lo.Lerp(hi,Blend(cloud+z/63)).Lerp(rock,Blend((z-16)/24)).Lerp(wet,terrain.Flood(p));
                int at=(y*w+x)*3;
                pixels[at]=(byte)Math.Min(255,c.R8*light);
                pixels[at+1]=(byte)Math.Min(255,c.G8*light);
                pixels[at+2]=(byte)Math.Min(255,c.B8*light);
            }
        }
        using var texture=Image.CreateFromData(w,h,false,Image.Format.Rgb8,pixels);
        landscape?.Dispose();
        landscape=ImageTexture.CreateFromImage(texture);
    }

    private void Water()
    {
        for(int x=-708;x<1704;x+=6)
        {
            float y=valley.River(x),ny=valley.River(x+6);
            float r=valley.HalfWidth(x),s=valley.HalfWidth(x+6);
            void Band(float factor,float extra,string shade)
            {
                float u=r*factor+extra,v=s*factor+extra;
                Fill(new(x,y-u),new(x+6,ny-v),new(x+6,ny+v),new(x,y+u),shade);
            }
            Band(1,4,"BAAC75");
            Band(1,1.5f,"E1C692");
            Band(1,0,"619D91");
            Band(.79f,0,"41848A");
            Band(.5f,0,"387784");
            if(x%18==0)
            {
                float k=Hash(x,City)%190*.01f-.95f;
                Stroke(new(x,y+k*r),new(x+6,ny+k*s),"A4CCC9A0",.8f);
            }
        }
    }

    private void CountryLane(int i,int j,bool trunk)
    {
        var a=junctions[i];var b=junctions[j];
        bool built=View.Blocks[i].Founded>0 && View.Blocks[j].Founded>0;
        float w=trunk?(built?3.4f+Math.Min(2,Account.Districts/120f):1.9f):2.3f;
        var m=(a+b)*.5f+(b-a).Orthogonal()*(Hash(i+j,City)%13-6)*.013f;
        lanes[i].Add((a,m,w));lanes[j].Add((b,m,w));
        Stroke(a,m,"866646",w+1.6f);Stroke(m,b,"866646",w+1.6f);
        Stroke(a,m,trunk?"F3DCAD":"E2BE86",w);Stroke(m,b,trunk?"F3DCAD":"E2BE86",w);
    }
    private void Routes(Rect2 face)
    {
        foreach(var paths in lanes)paths.Clear();
        if(History.WalkingEnabled)
        {
            // Draw the surveyed alignments, including the bends around fields.
            // Avoid a second line between ward centres over the same land.
            var plan=SurveyWalk();
            foreach(var path in plan.Ways)
            {
                if(path.Road!=WalkingPlan.FarmRoad && path.Kind is AccessKind.Forecourt or AccessKind.Private or AccessKind.Alley or AccessKind.CartLane)continue;
                var a=V(path.A);var b=V(path.B);
                if(path.Road>=0)
                {
                    var road=plan.Traffic.Roads[path.Road];
                    lanes[road.A].Add((a,b,path.Width));lanes[road.B].Add((a,b,path.Width));
                }
                if(!face.HasPoint(a) && !face.HasPoint(b))continue;
                bool bridge=path.Kind==AccessKind.Bridge;
                string tint=path.Kind switch {
                    AccessKind.Main=>Layer==6?"FFCD56":"F4DEAB",
                    AccessKind.Street=>Layer==6?"F7F1CE":"E5C48B",
                    AccessKind.Bridge=>"DFBC82",AccessKind.Footpath=>"C7D88F",_=>"C6A477"};
                Stroke(a,b,bridge?"604634":"78583D",path.Width+(bridge?2:1.1f));
                Stroke(a,b,tint,path.Width);Dot(b,path.Width*.5f,tint);
                if(Layer==6 && path.Road>=0 && plan.Traffic.Roads[path.Road] is var r && r.Trips>r.Capacity)
                    Dot((a+b)*.5f,2.1f,"B24229");
            }
            return;
        }
        if(Account.Transport is {} traffic)HaulRoutes(face,traffic);
        else
        {
            for(int i=0;i<junctions.Length;i++)
            {
                var w=valley.Wards[i];
                if(!face.HasPoint(junctions[i]))continue;
                var q=View.Blocks[i];
                if(q.Founded==0)continue;
                int first=-1,earliest=int.MaxValue;
                foreach(var e in w.Links)
                {
                    var other=View.Blocks[e.To];
                    if(e.Crossing!=0 || other.Founded==0 || other.Founded>q.Founded)continue;
                    if(other.Founded<earliest){first=e.To;earliest=other.Founded;}
                }
                foreach(var e in w.Links)
                {
                    int j=e.To;
                    if(e.Crossing!=0 || View.Blocks[j].Founded==0 || w.Approach==j || valley.Wards[j].Approach==i)continue;
                    if(j!=first && (j<=i || Hash(i,j)%5>=2))continue;
                    CountryLane(i,j,false);
                }
            }
            for(int i=0;i<junctions.Length;i++)
            {
                int j=valley.Wards[i].Approach;
                if(j>=0 && face.HasPoint(junctions[i]))CountryLane(i,j,true);
            }
        }
        for(int k=0;k<Account.Bridges;k++)
        {
            var (a,b,x)=valley.Crossings[k];
            float y=valley.River(x),r=valley.HalfWidth(x)+3;
            Vector2 north=new(x,y-r),south=new(x,y+r);
            var bridge=Account.Transport?.Roads.FirstOrDefault(r=>r.Crossing==k+1);
            float ramp=bridge?.Grade switch {Way.Main=>5.2f,Way.Track=>2.3f,_=>4f};
            void Ramp(int j,Vector2 end)
            {
                Stroke(junctions[j],end,"ECD499",ramp);lanes[j].Add((junctions[j],end,ramp));
            }
            Ramp(a,north);Ramp(b,south);
            Stroke(north,south,"604634",5+ramp);Stroke(north,south,"DFBC82",1.8f+ramp);
            for(float d=-r+4;d<r;d+=8)Stroke(new(x-4,y+d),new(x+4,y+d),"775234",1);
        }
    }
    private static Vector2[] Inset(Vector2[] poly,Vector2 centre,float scale)
    {
        var v=new Vector2[poly.Length];
        for(int j=0;j<v.Length;j++)v[j]=centre.Lerp(poly[j],scale);
        return v;
    }
    private void Farmland(int i,Random r,bool field,Tillage? tillage=null)
    {
        var ward=valley.Wards[i];
        var centre=junctions[i];
        var poly=outlines[i];
        var g=ward.Soil;
        if(field)
        {
            var patch=tillage?.Boundary.Select(V).ToArray()??Inset(poly,centre,.89f+r.NextSingle()*.08f);
            DrawColoredPolygon(patch,new Color(Field[r.Next(Field.Length)]));
            var along=Vector2.FromAngle(.42f*MathF.Round((centre.X*.006f+centre.Y*.0045f)*2)+r.Next(2)*1.57f);
            var across=along.Orthogonal();
            float pitch=r.Next(3,7);
            for(float d=-50;d<51;d+=pitch)
            {
                float start=float.MaxValue,end=float.MinValue;
                var a=patch[^1]-centre;
                foreach(var v in patch)
                {
                    var b=v-centre;
                    float left=across.Dot(a),right=across.Dot(b);
                    if((left<d)!=(right<d))
                    {
                        float t=along.Dot(a.Lerp(b,(d-left)/(right-left)));
                        start=Math.Min(start,t);end=Math.Max(end,t);
                    }
                    a=b;
                }
                if(end>start)Stroke(centre+d*across+start*along,centre+d*across+end*along,
                    r.Next(5)==0?"E4C47C90":"68562D65",r.NextSingle()+.6f);
            }
            if(tillage!=null)
            {
                string edge=tillage.Border switch {FieldBorder.Rails=>"765233",FieldBorder.DryStone=>"686860",_=>"AA7847"};
                for(int j=0;j<patch.Length;j++)
                {
                    var a=patch[j];var b=patch[(j+1)%patch.Length];
                    if(j!=tillage.GateEdge){Stroke(a,b,edge,.85f);continue;}
                    var gate=V(tillage.Gate);var gap=(b-a).Normalized()*WalkingPlan.GateHalfWidth;
                    Stroke(a,gate-gap,edge,.85f);Stroke(gate+gap,b,edge,.85f);
                }
            }
            else for(int j=0;j<patch.Length;j++)Stroke(patch[j],patch[(j+1)%patch.Length],"AA7847",.85f);
        }
        int n=field?r.Next(4):g.Wet>=19?20:g.Grade>30?8:r.Next(7,32);
        for(int k=0;k<n;k++)
        {
            int j=r.Next(poly.Length);
            var p=centre.Lerp(poly[j].Lerp(poly[(j+1)%poly.Length],r.NextSingle()),field?.98f:MathF.Sqrt(r.NextSingle()));
            if(g.Wet>=19)
            {
                Dot(p,1.8f+r.NextSingle()*2,"659589");
                Stroke(p,p-new Vector2(1,4),"556F46",1.4f);
            }
            else if(g.Grade>30)
            {
                Stroke(p,p+new Vector2(6,4),"726D53",2);
                Stroke(p,p+new Vector2(6,2),"DAC99E",2);
            }
            else Tree(p,2.15f+r.NextSingle()*3.6f,k);
        }
    }

    private void RoofAt(Vector2 p,Vector2 ux,Vector2 uy,float h,string paint,bool detail)
    {
        var shade=new Vector2(.55f*h,h);
        Fill(p-ux-uy+shade,p+ux-uy+shade,p+ux+uy+shade,p-ux+uy+shade,"503F31");
        if(detail)
        {
            Fill(p-ux,p+ux,p+ux+uy,p-ux+uy,paint);
            Fill(p-ux-uy,p+ux-uy,p+ux,p-ux,new Color(paint).Lightened(.28f).ToHtml(false));
            Stroke(p-ux,p+ux,"623B27",.55f);
            if(MapZoom>2.3f)
            {
                var stack=p+ux*.56f-uy*.7f;
                Stroke(stack,stack-Vector2.Down*2.4f,"D4B086",1.3f);
            }
        }
        else Fill(p-ux-uy,p+ux-uy,p+ux+uy,p-ux+uy,paint);
    }
    private void Landmark(Vector2 p,QuarterKind kind,int i)
    {
        if(kind==QuarterKind.Docks)
        {
            var sign=valley.Wards[i].South?1:-1;
            for(int j=-1;j<=1;j++)
            {
                float x=p.X+j*8;
                var shore=new Vector2(x,valley.River(x)+sign*(valley.HalfWidth(x)+1));
                Stroke(shore,shore-Vector2.Down*9*sign,"735137",3.4f);
            }
            return;
        }
        if(kind==QuarterKind.Homes || kind==QuarterKind.Gardens)return;
        if(kind==QuarterKind.Palace)
        {
            DrawRect(new Rect2(p-new Vector2(13,10),new Vector2(26,20)),new Color("DBC499"));
            DrawRect(new Rect2(p-new Vector2(13,10),new Vector2(26,20)),new Color("766650"),false,2);
            foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})
            {
                var at=p+new Vector2(a*12,b*9);
                Dot(at,3.5f,"4D4B45");Dot(at-Vector2.Down*2,3,"6A7880");
            }
        }
        bool tall=kind is QuarterKind.Guild or QuarterKind.Palace;
        string roof=tall?"485865":kind==QuarterKind.Kilns?"75422D":"9F4929";
        RoofAt(p,new(tall?9:6,0),new(0,3.7f),3.1f,roof,true);
        if(kind==QuarterKind.Kilns)
        {
            for(int j=-1;j<=1;j+=2)Stroke(p+new Vector2(4*j,0),p+new Vector2(4*j,-8),"563D2D",2.8f);
            return;
        }
        if(tall || i==EmpireHistory.Centre)
        {
            Fill(p+new Vector2(-3,-9),p+new Vector2(3,-9),p+new Vector2(3,0),p+new Vector2(-3,0),"F2D2A0");
            DrawColoredPolygon([p+new Vector2(-5,-8),p+new Vector2(0,-17),p+new Vector2(5,-8)],new Color(roof));
            Dot(p-Vector2.Down*17,1.2f,"EDB65A");
        }
    }
    private void Frontages(int i)
    {
        var centre=junctions[i];var w=valley.Wards[i];var block=View.Blocks[i];
        var poly=outlines[i];var paths=lanes[i];
        if(Account.Transport!=null)Infill(i);
        bool village=block.Founded==0;
        if(!village && History.WalkingEnabled)
        {
            foreach(var d in SurveyWalk().Frontages(i))
            {
                if(MapZoom>1.2f)Stroke(V(d.Point),V(d.Gate),"EACDA0",.78f);
                WalkHouse(d);
            }
            if(Layer==5)MeetingHouses(i);
            return;
        }
        bool green=!village && block.Kind==QuarterKind.Gardens;
        var rng=new Random(Hash(i,History.Seed*31+City));
        float density=village?.1f:Blend(.14f+block.Places/(w.Area*2.75f));
        float setback=village?0:green?0:block.Kind switch {
            QuarterKind.Palace=>15,QuarterKind.Homes=>0,QuarterKind.Docks=>5,_=>9};
        float spacing=village?6.1f:7.2f-density*2.7f;
        int goal=village?8:Math.Clamp((int)(w.Area*(.003f+.031f*density)),5,110);
        Span<Vector2> placed=stackalloc Vector2[110];
        Span<Vector2> gates=stackalloc Vector2[110];
        bool detailed=Account.Transport!=null;
        int count=0;
        var yard=localYards[i];
        var stable=yard.Stalls>0?StableCentre(i,yard.Kind==YardKind.Pasture):default;
        bool civic=detailed && !village && block.Kind is QuarterKind.Market or QuarterKind.Kilns or QuarterKind.Guild or QuarterKind.Hamlet or QuarterKind.Palace;
        var landmark=civic?BesideRoad(i,yard.Stalls>0?stable:centre,14):centre;
        float reach=village?.6f:Math.Min(.975f,.64f+density*.65f);
        for(int step=0;step<goal*6 && count<goal;step++)
        {
            int j=rng.Next(poly.Length);
            var edge=poly[j].Lerp(poly[(j+1)%poly.Length],rng.NextSingle());
            var p=centre.Lerp(edge,reach*MathF.Sqrt(rng.NextSingle()));
            if((p-centre).LengthSquared()<setback*setback)continue;
            if(detailed && !Geometry2D.IsPointInPolygon(p,poly))continue;
            if(yard.Stalls>0 && p.DistanceSquaredTo(stable)<34)continue;
            if(History.BuildingsEnabled && wardSites[i].Any(s=>p.DistanceTo(buildingPoints[s.Id])<4.4f+s.Size*1.12f))continue;
            if(civic && p.DistanceSquaredTo(landmark)<(block.Kind==QuarterKind.Palace?201:65))continue;
            bool free=true;
            var gate=centre;
            float nearest=float.PositiveInfinity;
            var axis=(poly[(j+1)%poly.Length]-poly[j]).Normalized();
            foreach(var road in paths)
            {
                var d=road.B-road.A;
                float u=Blend((p-road.A).Dot(d)/Math.Max(.001f,d.LengthSquared()));
                float gap=p.DistanceTo(road.A+u*d)-road.Width*.5f;
                if(gap<spacing*.38f){free=false;break;}
                if(gap<nearest){nearest=gap;axis=d.Normalized();gate=road.A+u*d;}
            }
            if(!free)continue;
            for(int n=0;n<count;n++)
                if(p.DistanceSquaredTo(placed[n])<spacing*spacing){free=false;break;}
            if(!free)continue;
            if(detailed)
            {
                if(nearest>spacing*2.2f && paths.Count!=0)continue;
                for(int n=0;n<count;n++)
                {
                    if(placed[n].DistanceTo(Geometry2D.GetClosestPointToSegment(placed[n],p,gate))<spacing*.51f ||
                        p.DistanceTo(Geometry2D.GetClosestPointToSegment(p,placed[n],gates[n]))<spacing*.51f)
                    {free=false;break;}
                }
                if(!free)continue;
                gates[count]=gate;
            }
            placed[count++]=p;
            int salt=Hash(i,count+City*17);
            if(green || !village && salt%33==0){Tree(p,2.2f+salt%3*.6f,salt);continue;}
            var dir=axis.Rotated((salt%21-10)*.012f);
            if(dir.X<0)dir=-dir;
            var dx=dir*spacing*(.44f+salt%5*.027f);
            var dy=-dir.Orthogonal()*spacing*(.285f+salt%7*.016f);
            string paint=Roof[(salt%8+i%6)%8];
            if(block.Height>3 && salt%3==0)paint="50585A";
            if(!village)
            {
                if(Layer==5)paint=Coverage(i);
                if(Layer==4)paint=PatronInk(i);
                if(Layer==2)paint=Tints[(int)block.Kind];
                if(Layer==3)paint=Date-block.Founded<20?"0C9581":Date-block.Rebuilt<20?"933D75":block.Founded<180?"72523C":"9A8869";
                if(Layer==1 && View.People[i]*2<block.Places && salt%3!=0)paint="857C6A";
            }
            if(detailed)
            {
                if(MapZoom>1.2f)Stroke(p,gate,"EACDA0",.78f);
                if(Layer==6)paint="886857";
            }
            RoofAt(p,dx,dy,Math.Min(3.2f,1.05f+block.Height*.32f),paint,MapZoom>1.14f);
        }
        if(!village && Layer==5)MeetingHouses(i);
        if(!village)Landmark(landmark,block.Kind,i);
    }

    private void CityMap()
    {
        Prepare();
        if(Layer==9){DrawWildlife();return;}
        if(Layer==5)Community();
        if(History.BuildingsEnabled && Layer!=8)PlaceBuildings();
        Array.Clear(localYards);
        if(Account.Transport is {} haulers)
            foreach(var site in haulers.Yards)localYards[site.Plot]=site;
        var face=new Rect2(World(Vector2.Zero),Size/MapZoom).Grow(120);
        DrawRect(face,new Color("939E5A"));
        DrawTextureRect(landscape!,Backdrop,false);
        var fringe=new Random(City^History.Seed);
        for(int k=0;k<8800;k++)
        {
            var pt=new Vector2(fringe.Next(-700,1700),fringe.Next(-385,1015));
            if((pt.X is >-289 and <1289 && pt.Y is >-211 and <841) || !face.HasPoint(pt))continue;
            if(Math.Abs(pt.Y-valley.River(pt.X))<valley.HalfWidth(pt.X)+6)continue;
            Tree(pt,2+fringe.NextSingle()*3.2f,k);
        }
        int used=Account.Districts;
        var surveyFields=History.WalkingEnabled?SurveyWalk().Fields:null;
        for(int i=0;i<junctions.Length;i++)
        {
            var p=junctions[i];
            if(!face.HasPoint(p))continue;
            var w=valley.Wards[i];var g=w.Soil;var q=View.Blocks[i];
            if(q.Founded==0)
            {
                float distance=p.DistanceTo(junctions[EmpireHistory.Centre]);
                float quality=93-g.Grade*3-g.Wet+Math.Min(72,used*.42f)-distance*.105f;
                bool farm=!w.Protected && (g.Hamlet>0 || quality>54+Hash(i,City)%42);
                if(localYards[i] is {Stalls:>0,Kind:YardKind.Pasture} pens)Meadow(i,pens);
                else
                {
                    Tillage? field=null;
                    if(surveyFields!=null)farm=surveyFields.TryGetValue(i,out field);
                    Farmland(i,new Random(Hash(i,History.Seed+City)),farm,field);
                }
                continue;
            }
            string ground=q.Kind==QuarterKind.Gardens?"8B9958":q.Height>=4?"94745D":q.Kind==QuarterKind.Kilns?"AE805C":"C0A67B";
            if(Layer==5)ground=Coverage(i);
            if(Layer==4)ground=PatronInk(i);
            if(Layer==2)ground=Tints[(int)q.Kind];
            if(Layer==3)ground=Date-q.Founded<20?"47B59F":Date-q.Rebuilt<20?"B7729D":"A28B74";
            var poly=outlines[i];
            if(q.Places<1600)poly=Inset(poly,p,.53f+q.Places/3500f);
            DrawColoredPolygon(poly,new Color(ground));
        }
        Water();
        if(Layer==8){DrawWalkMap(face);return;}
        Routes(face);
        for(int i=0;i<junctions.Length;i++)
            if(face.HasPoint(junctions[i]) && (View.Blocks[i].Founded>0 || valley.Wards[i].Soil.Hamlet>0))Frontages(i);
        for(int x=-210;x<1290;x+=Math.Max(77,340-Account.Districts*2))
        {
            var p=new Vector2(x,valley.River(x)+(Hash(x,City)%13-6));
            DrawColoredPolygon([p-new Vector2(6,0),p+new Vector2(-2,-2.5f),p+new Vector2(6,0),p+new Vector2(-2,2.5f)],new("603A26"));
            Stroke(p-Vector2.Right*3,p+Vector2.Right*2,"F7E6B4",2.3f);
        }
        if(History.BuildingsEnabled)Facilities(face);else Foundations(face);
        if(Account.Transport is {} teams)StableSymbols(face,teams);
        if(Plot>=0)DrawPolyline([..outlines[Plot],outlines[Plot][0]],new("FFEF98"),3/MapZoom,true);
        DrawSetTransform(Vector2.Zero);
        if(Layer==7){BuildingPins();return;}
        if(Layer==6){YardPins(Account.Transport!);return;}
        var marked=new List<Vector2>();
        for(int j=-1;j<EmpireHistory.Plots;j++)
        {
            int i=j<0?EmpireHistory.Centre:j;
            if(i==EmpireHistory.Centre && j>=0)continue;
            var block=View.Blocks[i];
            if(zoom<1.6f && i!=EmpireHistory.Centre && block.Kind is not (QuarterKind.Hamlet or QuarterKind.Palace))continue;
            if(block.Founded==0 || !(block.Centre || block.Kind==QuarterKind.Palace || zoom>2.3f && block.Kind!=QuarterKind.Homes))continue;
            var p=Screen(junctions[i])-Vector2.Down*(19+MapZoom*11);
            if(p.Y<32 || p.Y>Size.Y-18 || p.X<55 || p.X>Size.X-55 ||
                marked.Any(a=>Math.Abs(p.X-a.X)<133 && Math.Abs(p.Y-a.Y)<67))continue;
            marked.Add(p);
            Label(p,i==EmpireHistory.Centre?"Old market":block.Kind==QuarterKind.Hamlet?Villages[valley.Wards[i].Soil.Hamlet]:Kind(block),13);
        }
    }
}
