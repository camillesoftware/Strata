using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

internal sealed partial class FarmValley
{
    internal readonly record struct Journey(Vector2[] Path,float Walk,float Effort);
    private readonly record struct Edge(int End,float Metres,float Cost);
    // One least-effort tree per lane entrance. Distances use metres on the
    // warped map. Effort is expressed as the equivalent walk on a level lane.
    private void TraceWalks()
    {
        const int step=12,half=80,rows=120,cols=2*half+1,count=rows*cols;
        float crossing=Bridges[0];
        int Cell(Vector2 q)=>Math.Clamp(half+(int)MathF.Round((q.X-crossing)/step),0,cols-1)+
            cols*Math.Clamp(rows/2+(int)MathF.Round(q.Y/step),0,rows-1);
        var land=new Site[count];var at=new Vector2[count];
        var blocked=new bool[count];var lane=new bool[count];
        var walk=new float[count];var cost=new float[count];var prev=new int[count];
        foreach(var road in Tracks)
            foreach(var p in road)lane[Cell(Unwarp(p))]=true;
        for(int i=0;i<count;i++)
        {
            float x=crossing+(i%cols-half)*step,y=(i/cols-rows/2)*step;
            at[i]=Warp(x,y);
            var s=land[i]=Ground(x,y);
            bool bridge=i%cols==half;
            // Retain a bank buffer on both sides so even a diagonal step cannot ford the river.
            blocked[i]=!bridge && Math.Abs(y-Channel(x))<Width*.5f+step ||
                !lane[i] && (s.Grade>42 || s.Stone>.84f || s.Wet>.89f);
        }
        foreach(var lot in Lots)
        {
            int centre=Cell(Unwarp(lot.At));
            for(int y=-3;y<=3;y++)for(int x=-3;x<=3;x++)
            {
                int i=centre+y*cols+x;
                if(!lane[i] && Court.Grow(1).HasPoint(lot.Local(at[i])))blocked[i]=true;
            }
        }
        // Build the terrain graph once, then reuse it for each door. Multiple
        // driveways can share a grid entrance but retain their own approach.
        var edges=new Edge[count*8];
        var degree=new int[count];
        for(int i=0;i<count;i++)
        {
            for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
            {
                int j=i+dy*cols+dx;
                if((dx==0 && dy==0)||i%cols+dx<0||i%cols+dx>=cols||j<0||j>=count||blocked[j])continue;
                if(dx!=0 && dy!=0 && (blocked[i+dx] || blocked[i+dy*cols]))continue;
                var s=land[j];
                float metres=at[i].DistanceTo(at[j]);
                float friction=lane[i] && lane[j]?1:1.2f+.76f*s.Wood+1.4f*s.Stone+2.4f*s.Wet;
                edges[i*8+degree[i]++]=new(j,metres,metres*friction+5*Math.Abs(s.Height-land[i].Height));
            }
        }
        var queue=new PriorityQueue<int,float>();
        var entrances=Enumerable.Range(0,Lots.Count).Where(k=>Lots[k].House.Kind=="Home"||k==2)
            .GroupBy(k=>Cell(Unwarp(Lots[k].Lane)));
        foreach(var entrance in entrances)
        {
            int root=entrance.Key;
            Array.Fill(cost,float.PositiveInfinity);
            Array.Fill(prev,-1);
            walk[root]=cost[root]=0;
            queue.Enqueue(root,0);
            while(queue.TryDequeue(out int i,out float saved))
            {
                if(saved>cost[i])continue;
                for(int k=0;k<degree[i];k++)
                {
                    var edge=edges[i*8+k];
                    int j=edge.End;
                    float next=saved+edge.Cost;
                    if(next>=cost[j])continue;
                    walk[j]=walk[i]+edge.Metres;cost[j]=next;prev[j]=i;
                    queue.Enqueue(j,next);
                }
            }
            foreach(var field in Parcels)
            {
                int end=Cell(new(field.X,field.Y));
                float effort=float.PositiveInfinity,distance=0;
                int best=-1;
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++)
                {
                    int j=end+dy*cols+dx;
                    if(j<0||j>=count||end%cols+dx<0||end%cols+dx>=cols)continue;
                    float metres=field.Centre.DistanceTo(at[j]);
                    float finish=cost[j]+metres*(1.3f+field.Soil.Wood+field.Soil.Grade*.05f);
                    if(!float.IsFinite(finish)||finish>=effort)continue;
                    best=j;effort=finish;distance=walk[j]+metres;
                }
                foreach(int index in entrance)
                {
                    if(best<0){field.Routes[index]=new([],0,float.PositiveInfinity);continue;}
                    var h=Lots[index];
                    float link=h.Lane.DistanceTo(at[root]);
                    var points=new List<Vector2>{field.Centre};
                    for(int i=best;i>=0;i=prev[i])points.Add(at[i]);
                    points.Add(h.Lane);
                    if(index!=2)
                    {
                        points.Add(h.Elbow);points.Add(h.Door);
                        link+=h.Door.DistanceTo(h.Elbow)+h.Elbow.DistanceTo(h.Lane);
                    }
                    points.Reverse();
                    field.Routes[index]=new(points.ToArray(),distance+link,effort+link);
                }
            }
        }
    }

    internal static float Clearing(Parcel f,float cover)=>
        (Grazing(f.Use)?.15f:.92f)*cover+f.Soil.Stone*.88f+Math.Max(0,f.Soil.Grade-4)*.024f;
    internal static float Labour(Parcel f,int year)
        =>Labour(f,year,f.JourneyAt(year).Effort);
    private static float Labour(Parcel f,int year,float effort)
    {
        var last=year==0?default:f.Years[year-1];
        float clearance=year==0 || last.Crop=="Wild"?Clearing(f,year==0?f.Soil.Wood:last.Cover):0;
        float travel=effort*(Grazing(f.Use)?.00038f:.00062f);
        return f.Area*(1+clearance+travel)+.035f*travel;
    }
}
