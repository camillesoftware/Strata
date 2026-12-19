using System;
using System.Linq;
using System.Collections.Generic;
using Godot;
using Strata.Simulation.Millennium;
using static TownMesh;

internal partial class StreetWorld
{
    private sealed record StripField(Tillage Parcel,Vector2 Centre,Vector2[] Ring,Rect2 Bounds,Boundary[] Sides,Vector2[] Rows)
    {
        internal int Plot=>Parcel.Plot;
        internal bool Blocks(Vector2 p)
        {
            if(Parcel.Border==FieldBorder.Earth || !Bounds.Grow(.6f).HasPoint(p))return false;
            float gap=Parcel.Border==FieldBorder.Rails?.43f:.55f;
            foreach(var side in Sides)if(side.Nearest(p).DistanceSquaredTo(p)<gap*gap)return true;
            return false;
        }
        internal bool Contains(Vector2 p)
        {
            if(!Bounds.HasPoint(p))return false;
            bool inside=false;
            var a=Ring[^1];
            foreach(var b in Ring)
            {
                if((a.Y>p.Y)!=(b.Y>p.Y) && p.X<a.X+(p.Y-a.Y)*(b.X-a.X)/(b.Y-a.Y))inside=!inside;
                a=b;
            }
            return inside;
        }
    }
    private readonly List<StripField> fields=[];
    private void IndexFields()
    {
        foreach(var parcel in plan.Fields.Values)
        {
            var ring=parcel.Boundary.Select(V).ToArray();
            var centre=ring.Aggregate(Vector2.Zero,(a,b)=>a+b)/ring.Length;
            var box=new Rect2(centre,Vector2.Zero);
            foreach(var q in ring)box=box.Expand(q);
            var sides=new List<Boundary>();
            for(int i=0;i<ring.Length;i++)
            {
                var a=ring[i];var b=ring[(i+1)%ring.Length];
                if(i==parcel.GateEdge)
                {
                    var opening=(b-a).Normalized()*WalkingPlan.GateHalfWidth*ScaleMetres;
                    sides.Add(new(a,V(parcel.Gate)-opening));
                    sides.Add(new(V(parcel.Gate)+opening,b));
                }
                else if(a.DistanceSquaredTo(b)>.0001f)sides.Add(new(a,b));
            }
            var rows=Geometry2D.OffsetPolygon(ring,-1.38f).MaxBy(p=>p.Length)??Array.Empty<Vector2>();
            var field=new StripField(parcel,centre,ring,box,sides.ToArray(),rows);
            fields.Add(field);
            var lo=CellAt(box.Grow(1).Position);var hi=CellAt(box.Grow(1).End);
            for(int x=lo.X;x<=hi.X;x++)
            for(int y=lo.Y;y<=hi.Y;y++)Area(new(x,y)).Crops.Add(field);
        }
    }
    private void Cultivate(TownMesh mesh,StripField field,bool detail)
    {
        Enclose(mesh,field,detail);
        if(observed is {Snow:>3} || field.Rows.Length<3)return;
        // Align the strips with a long boundary and clip every row to the
        // actual holding. Keep the same seed and spacing at both mesh levels.
        var ring=field.Rows;
        int edge=Enumerable.Range(0,ring.Length).MaxBy(i=>ring[i].DistanceSquaredTo(ring[(i+1)%ring.Length]));
        var line=(ring[(edge+1)%ring.Length]-ring[edge]).Normalized();
        var across=line.Orthogonal();
        float start=ring.Min(p=>across.Dot(p)),end=ring.Max(p=>across.Dot(p));
        var stubble=new Color("B49648").Lerp(new("86914A"),.5f+.5f*Sample(field.Plot,97));
        var random=new Random(unchecked(field.Plot*679+LocalSeed));
        float height=.33f+.16f*Sample(field.Plot,102);
        if(observed!=null)
        {
            float growth=observed.Day<75 || observed.Day>261?.04f:Math.Clamp((observed.Day-75)/123f,.07f,1);
            height*=growth*Math.Clamp((float)observed.Soil/45,.45f,1);
            if(struckCrops)height*=.26f+.3f*Sample(field.Plot,135)*.5f;
            stubble=observed.Day<195?new Color("70994B"):new Color("C9A54D");
            if(observed.Soil<26 || growth<.10f)stubble=new("907047");
        }
        var cuts=new List<float>();
        var gate=V(field.Parcel.Gate);
        float loadingRadius=Math.Min(5.8f,MathF.Sqrt(field.Parcel.Area)*.38f);
        const float spacing=.87f;
        for(float offset=start+spacing/2;offset<end;offset+=spacing)
        {
            cuts.Clear();
            var prev=ring[^1];
            foreach(var q in ring)
            {
                float a=prev.Dot(across),b=q.Dot(across);
                if((a<offset)!=(b<offset))cuts.Add(line.Dot(prev.Lerp(q,(offset-a)/(b-a))));
                prev=q;
            }
            cuts.Sort();
            for(int j=1;j<cuts.Count;j+=2)
            {
                // Leave a rounded loading space without cutting a track
                // across the holding. Split at identical stations at both LODs.
                float first=cuts[j-1],last=cuts[j];
                float delta=across.Dot(gate)-offset;
                float reach=MathF.Sqrt(Math.Max(0,loadingRadius*loadingRadius-delta*delta));
                float from=Math.Clamp(line.Dot(gate)-reach,first,last);
                float to=Math.Clamp(line.Dot(gate)+reach,first,last);
                if(from>=to)Row(first,last,false);
                else
                {
                    Row(first,from,false);Row(from,to,true);Row(to,last,false);
                }
            }
            void Row(float first,float last,bool loading)
            {
                float length=last-first;
                if(length<.01f)return;
                int steps=(int)MathF.Ceiling(length/(detail?1.6f:3.1f));
                var lateral=Flat(across);
                var origin=across*offset+line*first;
                var left=Ground(origin)+Up*.07f;
                for(int i=1;i<=steps;i++)
                {
                    var q=origin+line*(i*length/steps);
                    var right=Ground(q)+Up*.07f;
                    float h=Math.Max(.012f,height+.09f*MathF.Sin(q.X*.41f+q.Y*.53f));
                    var straw=stubble.Darkened(.12f+.1f*MathF.Cos(q.Y*.76f-q.X*.25f));
                    mesh.Face(left-lateral*.437f,right-lateral*.437f,right+lateral*.437f,left+lateral*.437f,
                        loading?new("DBB488"):new("B4976B"),Finish.Earth,3);
                    if(loading){left=right;continue;}
                    var ear=Up*h*.6f;
                    mesh.Face(left-lateral*.35f,right-lateral*.35f,right+ear,left+ear,straw.Darkened(.4f),farTint:straw);
                    mesh.Face(left+lateral*.35f,right+lateral*.35f,right+ear,left+ear,straw.Darkened(.4f),farTint:straw);
                    if(detail)
                    for(int k=0;k<13;k++)
                    {
                        var stem=left.Lerp(right,random.NextSingle())+lateral*(random.NextSingle()-.5f)*.61f;
                        var tip=stem+Up*h*(.84f+.55f*random.NextSingle())+lateral*(random.NextSingle()-.3f)*.21f;
                        var fan=Flat(Vector2.FromAngle(random.NextSingle()*MathF.PI))*.145f;
                        var grain=straw.Lightened(.25f*random.NextSingle());
                        mesh.Face(stem-fan,stem+fan,tip,tip,straw.Darkened(.45f),farTint:grain);
                    }
                    left=right;
                }
            }
        }
    }

    private int countryStop;
    internal void CountryRoad()
    {
        var choices=new List<(FieldBorder Border,Vector2 Start,Vector2 Aim,float Rank)>();
        foreach(var field in fields)
        {
            var f=field.Parcel;
            var gate=V(f.Gate);var approach=V(f.Approach);
            var stand=gate.MoveToward(approach,9);
            if(!Clear(stand))continue;
            var side=(field.Ring[(f.GateEdge+1)%field.Ring.Length]-field.Ring[f.GateEdge]).Normalized();
            var aim=gate+side*1.9f;
            choices.Add((f.Border,stand,aim,stand.DistanceTo(gate)+Math.Min(3,field.Centre.DistanceTo(gate)*.1f)));
        }
        if(choices.Count==0)return;
        var stop=choices.GroupBy(c=>c.Border).SelectMany(g=>g.OrderByDescending(c=>c.Rank)
            .Select((c,i)=>(Choice:c,Index:i))).OrderBy(p=>p.Index).ThenBy(p=>p.Choice.Border switch
            {FieldBorder.Rails=>0,FieldBorder.DryStone=>1,_=>2}).ElementAt(countryStop++%choices.Count).Choice;
        ResetControls();ShowDetails(null);hud.Visible=true;
        position=stop.Start;stride=0;pending=true;Stream(true);
        var direction=stop.Aim-position;
        yaw=MathF.Atan2(-direction.X,-direction.Y);pitch=-.10f;
        SetEye();TickPeople(0);
        GD.Print($"FIELD_VISIT {CityName} {stop.Border}");
    }
}
