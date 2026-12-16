using Godot;
using Strata.Contracts;
using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class VillageFields
{
    internal readonly RecordedFarmland? Recorded;
    internal Rect2 RenderBounds => Recorded?.Landscape ?? Bounds;
}

// The archive stores the survey square, annual area estimate and crop only.
// The sub-cell outlines and connecting paths are deterministic reconstructions.
internal sealed class RecordedFarmland
{
    internal readonly Rect2 Extents, Landscape;
    internal readonly Survey? Land;
    internal readonly Vector2[][] Shapes;
    internal readonly float[] Angles;
    internal readonly List<(Vector2[] Points, bool River)> Streams = [];
    internal readonly List<Vector2[]> Tracks = [];
    internal readonly Vector2 Centre;
    private readonly int cell, columns;

    internal Vector2 Offset(int i) => Centre +
        new Vector2(i%columns-cell%columns,i/columns-cell/columns)*1000;

    internal RecordedFarmland(VillageTown town,int width,Survey? land,Rect2[] districts,Rect2[] plots)
    {
        cell=town.Cell;
        columns=width;
        Land=land;
        Centre=districts[0].GetCenter();
        Landscape=new Rect2(Centre-Vector2.One*7000,Vector2.One*14000);
        Shapes=new Vector2[plots.Length][];
        Angles=new float[plots.Length];
        var bounds=districts[0];
        foreach(var r in districts) bounds=bounds.Merge(r);
        if(land!=null) ReadChannels(land);
        for(int n=0;n<plots.Length;n++)
        {
            var field=town.Farm.Plots[n];
            var rng=new Random(5819*field.Cell+cell);
            float R()=>rng.NextSingle();
            var site=Offset(field.Cell);
            float angle=R()*MathF.PI;
            // Follow the survey's contours with slight deviations for neighbouring land.
            if(land is not null)
            {
                int i=field.Cell;
                var h=land.Data.Height;
                int dx=h[i%width==width-1?i:i+1]-h[i%width==0?i:i-1];
                int dy=h[Math.Min(h.Length-1,i+width)]-h[Math.Max(0,i-width)];
                if(dx!=0||dy!=0) angle=MathF.Atan2(dx,-dy)+.42f*(R()-.5f);
            }
            Angles[n]=angle;
            // Offset towards the village, while leaving space for even a six-hectare pasture.
            // The central holding sits west of the ward grid, including later extensions.
            var aim=site+(Centre-site).Normalized()*155;
            var location=site;
            float best=float.NegativeInfinity;
            for(int k=0;k<16;k++)
            {
                Vector2 p=site+new Vector2(182*(k%4-1.5f)+R()*38-19,182*(k/4-1.5f)+R()*38-19);
                if(field.Cell==cell && p.X>site.X-250) continue;
                float clear=320;
                foreach(var channel in Streams)
                {
                    var path=channel.Points;
                    if(path[0].DistanceSquaredTo(p)>3400000) continue;
                    for(int j=1;j<path.Length;j++)
                        clear=Math.Min(clear,MathF.Sqrt(DistanceSquared(p,path[j-1],path[j])));
                }
                float score=Math.Min(clear,214)-.13f*p.DistanceTo(aim)+R()*58;
                if(score<=best) continue;
                best=score;
                location=p;
            }
            float stretch=1.13f+R()*.54f, a=.04f+R()*.26f,b=.04f+R()*.3f;
            // A skewed, chamfered strip. Normalise the actual rotated polygon, not its box.
            Vector2[] outline=[new(-.5f+a,-.5f),new(.5f-R()*.14f,-.5f),new(.5f,.5f-b),
                new(.5f-b,.5f),new(-.5f+R()*.14f,.5f),new(-.5f,-.5f+a)];
            float area=0;
            for(int j=0;j<outline.Length;j++) area+=outline[j].Cross(outline[(j+1)%outline.Length]);
            float scale=MathF.Sqrt(2*field.Area/(Math.Abs(area)*stretch));
            var box=new Rect2(Vector2.Zero,Vector2.Zero);
            for(int j=0;j<outline.Length;j++)
            {
                var p=outline[j];
                p.X*=stretch;
                outline[j]=p.Rotated(angle)*scale;
                box=box.Expand(outline[j]);
            }
            Vector2 half=box.Size*.5f, slack=Vector2.One*490-half;
            location=location.Clamp(site-slack,site+slack);
            for(int j=0;j<outline.Length;j++) outline[j]+=location-box.GetCenter();
            Shapes[n]=outline;
            plots[n]=new(location-half,box.Size);
            bounds=bounds.Merge(plots[n]);
        }
        Extents=bounds.Grow(Math.Max(75,Math.Max(bounds.Size.X,bounds.Size.Y)*.045f));

        // Branch from the closest already connected holding instead of drawing a spoke per plot.
        List<Vector2> joined=[];
        for(int d=0;d<districts.Length;d++)
        {
            foreach(int i in town.Districts[d].Paths.SelectMany(p=>p).Distinct())
                if(i%72 is 0 or 71 || i/72 is 0 or 35)
                    joined.Add(districts[d].Position+new Vector2(i%72*2+1,i/72*2+1));
        }
        if(joined.Count==0) joined.Add(Centre);
        foreach(int n in Enumerable.Range(0,plots.Length).OrderBy(n=>plots[n].GetCenter().DistanceSquaredTo(Centre)))
        {
            var target=plots[n].GetCenter();
            var start=joined.MinBy(p=>p.DistanceSquaredTo(target));
            Tracks.Add(Bend(start,target,town.Farm.Plots[n].Cell,65));
            joined.Add(target);
        }
    }

    internal static float DistanceSquared(Vector2 point,Vector2 a,Vector2 b)
    {
        var line=b-a;
        float t=Math.Clamp((point-a).Dot(line)/Math.Max(.0001f,line.LengthSquared()),0,1);
        return point.DistanceSquaredTo(a+line*t);
    }

    private void ReadChannels(Survey land)
    {
        var d=land.Data;
        for(int y=Math.Max(0,cell/columns-7);y<=Math.Min(land.Rows-1,cell/columns+7);y++)
        for(int x=Math.Max(0,cell%columns-7);x<=Math.Min(columns-1,cell%columns+7);x++)
        {
            int i=y*columns+x,j=d.Down[i];
            if(d.Water[i] is not (3 or 4) || j<0 || j==i || j>=d.Length) continue;
            if(Offset(i).DistanceSquaredTo(Centre)>47300000) continue;
            Streams.Add((Bend(Offset(i),Offset(j),i,86),d.Water[i]==4));
        }
    }

    private static Vector2[] Bend(Vector2 a,Vector2 b,int seed,float deviation)
    {
        var r=new Random(seed);
        var axis=(b-a).Orthogonal().Normalized();
        Vector2[] points=new Vector2[17];
        points[0]=a; points[^1]=b;
        for(int step=8;step>0;step/=2)
        {
            for(int i=step;i<16;i+=2*step)
                points[i]=(points[i-step]+points[i+step])*.5f+axis*deviation*(2*r.NextSingle()-1);
            deviation*=.52f;
        }
        return points;
    }
}
