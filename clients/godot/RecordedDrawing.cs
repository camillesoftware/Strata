using Godot;
using Strata.Contracts;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

public partial class VillagePlan
{
    // The base layer depends only on the physical survey, never on the year being viewed.
    private readonly ConditionalWeakTable<Survey,Dictionary<int,ImageTexture>> recordedBases = new();

    private ImageTexture RecordedBase(Survey land,int cell)
    {
        var images=recordedBases.GetOrCreateValue(land);
        if(images.TryGetValue(cell,out var cached)) return cached;
        var d=land.Data;
        const int size=500;
        var pixels=new byte[size*size*4];
        using var noise=new FastNoiseLite { Seed=cell,Frequency=.0035f, FractalOctaves=4 };
        for(int y=0;y<size;y++)
        for(int x=0;x<size;x++)
        {
            float dx=(x+.5f-size/2)*28,dy=(y+.5f-size/2)*28;
            float radius=MathF.Sqrt(dx*dx+dy*dy);
            if(radius>=7000) continue;
            float gx=Math.Clamp(cell%land.Width+dx/1000,0,land.Width-1.001f);
            float gy=Math.Clamp(cell/land.Width+dy/1000,0,land.Rows-1.001f);
            int i=(int)gx+(int)gy*land.Width;
            float u=gx-(int)gx,v=gy-(int)gy;
            float Smooth(int[] f) => (1-v)*((1-u)*f[i]+u*f[i+1])+v*((1-u)*f[i+land.Width]+u*f[i+land.Width+1]);
            float n=noise.GetNoise2D(dx,dy);
            float t=Smooth(d.Timber)*.01f;
            float trees=Math.Clamp(3*(n+.6f*t-.43f),0,1)*Math.Clamp((radius-120)/180,0,1);
            float shade=22*noise.GetNoise2D(dx*.26f,dy*.26f)+n*17;
            float wet=Smooth(d.Flood)*.01f;
            int at=4*(y*size+x);
            pixels[at]=(byte)(146-75*trees+shade-22*wet);
            pixels[at+1]=(byte)(157-51*trees+shade-12*wet);
            pixels[at+2]=(byte)(89-21*trees+shade+12*wet);
            pixels[at+3]=(byte)(255*Math.Clamp((7000-radius)/1140,0,1));
            float Pool(int q)=>d.Water[q] is 1 or 2?1:0;
            float depth=(1-v)*((1-u)*Pool(i)+u*Pool(i+1))+v*((1-u)*Pool(i+land.Width)+u*Pool(i+land.Width+1))+.16f*n;
            if(depth>.44f)
            {
                pixels[at]=(byte)(125-81*depth);
                pixels[at+1]=(byte)(202-66*depth);
                pixels[at+2]=(byte)(196-39*depth);
            }
        }
        using var image=Image.CreateFromData(size,size,false,Image.Format.Rgba8,pixels);
        return images[cell]=ImageTexture.CreateFromImage(image);
    }

    private void DrawRecorded(VillageTown town,VillageFields layout,RecordedFarmland farm,Rect2 view,float density,int selected)
    {
        if(farm.Land is {} land)
            DrawTextureRect(RecordedBase(land,town.Cell),farm.Landscape,false);
        foreach(var channel in farm.Streams)
        {
            float w=channel.River?27:10;
            DrawPolyline(channel.Points,new("578466"),w*2.2f);
            DrawPolyline(channel.Points,new("34768A"),w*1.17f);
            DrawPolyline(channel.Points,new("6BB4BF"),w*.71f);
        }
        if(density>=.25f)
        {
            // Match the ground colour at the edge of the recorded two-metre plan.
            foreach(var district in layout.Districts)
            {
                if(!view.Intersects(district.Grow(25))) continue;
                var r=new Random(town.Cell);
                for(int n=0;n<215;n++)
                {
                    var p=district.Position+district.Size*new Vector2(n%2==0?n%4/2:r.NextSingle(),n%2==1?n%4/2:r.NextSingle());
                    float size=3+9*r.NextSingle();
                    DrawCircle(p,size,new("8B9756"));
                    for(int j=0;j<6;j++)
                    {
                        var dab=p+new Vector2(r.NextSingle()-.5f,r.NextSingle()-.5f)*size*2;
                        DrawCircle(dab,.15f+.5f*r.NextSingle(),j%2==0?new("CBC46540"):new("48683535"));
                    }
                }
            }
            // Scatter locally, keyed by ground position, so panning does not relocate foliage.
            var visible=view.Grow(12).Intersection(farm.Landscape);
            for(int y=(int)MathF.Floor(visible.Position.Y/100);y<=visible.End.Y/100;y++)
            for(int x=(int)MathF.Floor(visible.Position.X/100);x<=visible.End.X/100;x++)
            {
                var rng=new Random(x*3073+y*59359+town.Cell);
                var centre=new Vector2(x+rng.NextSingle(),y+rng.NextSingle())*100;
                if(centre.DistanceSquaredTo(farm.Centre)>21500000) continue;
                int count=rng.Next(1,21);
                for(int i=0;i<count;i++)
                {
                    var point=centre+new Vector2(rng.NextSingle()-.5f,rng.NextSingle()-.5f)*71;
                    float r=2+4*rng.NextSingle();
                    if(!visible.HasPoint(point)) continue;
                    if(Array.Exists(layout.Districts,d=>d.Grow(1.5f*r).HasPoint(point))) continue;
                    if(farm.Land is {} survey)
                    {
                        var delta=(point-farm.Centre)/1000;
                        int cell=town.Cell+(int)MathF.Round(delta.X)+(int)MathF.Round(delta.Y)*survey.Width;
                        if((uint)cell>=survey.Data.Length||survey.Data.Water[cell] is 1 or 2) continue;
                    }
                    if(UnderChannel(farm,point)) continue;
                    RecordedTree(point,r,i%3==0);
                }
            }
        }
        foreach(var path in farm.Tracks)
        {
            var bounds=new Rect2(path[0],Vector2.Zero).Expand(path[^1]).Grow(130);
            if(!bounds.Intersects(view)) continue;
            float w=Math.Max(3.4f,1.1f/density);
            DrawPolyline(path,new("77633D99"),1.5f*w);
            DrawPolyline(path,new("DCC08B"),w);
        }
        for(int i=0;i<layout.Plots.Length;i++)
        {
            if(!layout.Plots[i].Grow(7).Intersects(view)) continue;
            var plot=town.Farm.Plots[i];
            var shape=farm.Shapes[i];
            var points=new Vector2[shape.Length+1];
            shape.CopyTo(points,0); points[^1]=shape[0];
            DrawPolyline(points,new("41542E"),Math.Max(5,2.6f/density));
            DrawColoredPolygon(shape,CropColour(plot.Crop));
            if(density>=.045f)
                RecordedRows(plot,shape,layout.Plots[i].GetCenter(),farm.Angles[i],density,view.Grow(8));
            DrawPolyline(points,new("675832"),Math.Max(.75f,.85f/density));
            if(i==selected)
            {
                DrawPolyline(points,new("222820"),5/density);
                DrawPolyline(points,Contrast?Colors.White:new("FFF3B6"),2.4f/density);
            }
        }
    }

    private static bool UnderChannel(RecordedFarmland farm,Vector2 point)
    {
        foreach(var channel in farm.Streams)
        {
            var path=channel.Points;
            if(path[0].DistanceSquaredTo(point)>2600000) continue;
            for(int i=1;i<path.Length;i++)
                if(RecordedFarmland.DistanceSquared(point,path[i-1],path[i])<
                    (channel.River?324:100)) return true;
        }
        return false;
    }

    private void RecordedTree(Vector2 p,float radius,bool lime)
    {
        DrawCircle(p+new Vector2(.42f,.39f)*radius,radius*1.15f,new("213E2A65"));
        DrawCircle(p,radius,new("355936"));
        DrawCircle(p-new Vector2(.12f,.18f)*radius,radius*.82f,lime?new("769548"):new("507A40"));
        DrawCircle(p-new Vector2(.34f,.37f)*radius,radius*.42f,new("C0CD734D"));
    }

    private void RecordedRows(VillagePlot plot,Vector2[] shape,Vector2 centre,float angle,float density,Rect2 visible)
    {
        bool orchard=plot.Crop is "Fruit" or "Untended";
        var rng=new Random(plot.Cell);
        var axis=Vector2.Right.Rotated(angle);
        var side=Vector2.Down.Rotated(angle);
        float low=0,high=0;
        Span<Vector2> local=stackalloc Vector2[shape.Length];
        for(int j=0;j<shape.Length;j++)
        {
            var p=shape[j]-centre;
            local[j]=new(p.Dot(axis),p.Dot(side));
            low=Math.Min(low,local[j].Y);
            high=Math.Max(high,local[j].Y);
            if(density<.35f) continue;
            var edge=shape[(j+1)%shape.Length]-shape[j];
            for(float d=0;d<edge.Length();d+=rng.Next(4,17))
            {
                var tree=shape[j]+edge.Normalized()*d;
                float r=.74f+2.7f*rng.NextSingle();
                if(visible.HasPoint(tree)) RecordedTree(tree,r,j%2==0);
            }
        }
        float spacing=orchard ? 7 : plot.Crop=="Dairy"?10:2;
        int stride=Math.Max(1,(int)MathF.Ceiling(3/(spacing*density)));
        // Intersect each row with the polygon in contour coordinates.
        for(float y=low+spacing*.5f;y<high;y+=spacing*stride)
        {
            float a=float.MaxValue,b=float.MinValue;
            for(int j=0;j<local.Length;j++)
            {
                var p=local[j]; var q=local[(j+1)%local.Length];
                if((p.Y>y)==(q.Y>y)) continue;
                float x=p.X+(q.X-p.X)*(y-p.Y)/(q.Y-p.Y);
                a=Math.Min(a,x); b=Math.Max(b,x);
            }
            if(b-a<3) continue;
            var origin=centre+side*y;
            if(plot.Crop=="Dairy")
            {
                for(float x=a+2;x<b-2;x+=rng.Next(4,18))
                {
                    var p=origin+axis*x;
                    if(visible.HasPoint(p)) DrawCircle(p,1.65f,new("C9D08070"));
                }
            }
            else if(orchard)
            {
                for(float x=MathF.Ceiling((a+2)/spacing)*spacing;x<b-2;x+=spacing*stride)
                {
                    var p=origin+axis*x;
                    if(visible.HasPoint(p)) RecordedTree(p,2.38f,plot.Crop=="Fruit");
                }
            }
            else
            {
                DrawLine(origin+axis*(a+1),origin+axis*(b-1),new("653C264D"),.34f*spacing*stride);
            }
        }
    }
}
