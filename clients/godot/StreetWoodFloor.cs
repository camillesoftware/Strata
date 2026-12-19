using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using static TownMesh;

internal partial class StreetWorld
{
    private enum WoodKind { Log, Snag, Stool, Stack }
    private readonly record struct Remains(Vector2 At,Vector2 End,WoodKind Kind,float Radius);
    private readonly Dictionary<Vector2I,List<Remains>> woodFloor=[];
    private readonly Dictionary<Vector2I,List<Remains>> floorBins=[];
    private bool NearWood(Vector2 p,float radius)
    {
        var key=(Vector2I)(p/8).Floor();
        for(int i=-1;i<=1;i++)
        for(int j=-1;j<=1;j++)
            if(floorBins.TryGetValue(key+new Vector2I(i,j),out var pieces))
                foreach(var item in pieces)
                {
                    var closest=item.Kind==WoodKind.Log?Geometry2D.GetClosestPointToSegment(p,item.At,item.End):item.At;
                    if(closest.DistanceTo(p)<radius+item.Radius)return true;
                }
        return false;
    }
    private void LeaveWood(Vector2 p,Vector2 end,WoodKind kind,float r)
    {
        if(!woodFloor.TryGetValue(CellAt(p),out var items))woodFloor.Add(CellAt(p),items=[]);
        if(NearWood(p,r+.45f) || NearWood(end,r+.45f))return;
        var piece=new Remains(p,end,kind,r);
        items.Add(piece);
        var key=(Vector2I)(p/8).Floor();
        if(!floorBins.TryGetValue(key,out var bin))floorBins.Add(key,bin=[]);
        bin.Add(piece);
    }
    private static void Fronds(TownMesh mesh,Vector3 basePt,int seed,Habitat site)
    {
        var green=new Color("A09849").Lerp(new("478348"),site.Water);
        for(int k=0;k<7;k++)
        {
            var dir=Flat(Vector2.FromAngle(k*2.4f+Sample(seed,k+519)));
            float length=(.64f+.37f*site.Water)*(.87f+.32f*Sample(seed,k+498));
            var side=dir.Cross(Up);
            Vector3 Point(float t)=>basePt+length*(dir*t+Up*t*(1.64f-1.25f*t));
            for(int i=0;i<5;i++)
            {
                float t=i*.2f;
                var a=Point(t);var b=Point(t+.2f);
                var wing=side*.021f;
                mesh.Face(a-wing,b-wing,b+wing,a+wing,green);
                if(i==0)continue;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var tip=a+length*(side*sign*(.24f-.18f*t)+dir*.19f);
                    mesh.Face(a,tip,tip+dir*.036f,b,green.Darkened(.23f),farTint:green);
                }
            }
        }
    }
    // Clusters spill away from the trunks. Branches and leaf litter remain
    // visible under closed canopy where the grass is sparse.
    private void Litter(TownMesh mesh,Vector2 p,float patch)
    {
        int seed=TreeSeed(p);
        var grove=groves.MinBy(g=>g.DistanceSquaredTo(p));
        if(Math.Abs(p.X-TrackX(grove,p.Y))<1.6f && Math.Abs(p.Y-grove.Y)<86)return;
        var site=habitats[grove];
        if(Sample(seed,513)<site.Use*1.85f-.91f)return;
        var basePt=Ground(p);
        float wet=site.Water;
        var leaf=new Color("AA6B31").Lerp(new("6A953C"),wet);
        if(patch>.24f && observed?.Season!="Winter")
        {
            for(int k=0;k<4;k++)
            {
                var foot=Ground(p+Vector2.FromAngle(k*2.4f)*(.59f+.38f*Sample(seed,k)));
                float h=(.31f+.13f*Sample(seed,k+81))*(.65f+wet);
                for(int j=0;j<3;j++)
                {
                    var across=Flat(Vector2.FromAngle(j*2.1f+Sample(seed,k+47)))*h;
                    var rise=Up*h+across.Cross(Up)*.4f;
                    mesh.Face(foot-across,foot+across,foot+across+rise*2,foot-across+rise*2,
                        leaf.Darkened(.26f),Finish.Foliage,h*2);
                }
            }
            return;
        }
        if(Sample(seed,528)>.53f)
        {
            var end=Ground(p+Vector2.FromAngle(Sample(seed,526)*MathF.PI)*(1.35f+.55f*Sample(seed,534)));
            mesh.Beam(basePt+Up*.055f,end+Up*.044f,.044f,new("725131"));
            mesh.Beam(basePt.Lerp(end,.51f)+Up*.055f,end+Vector3.Right*.46f+Up*.093f,.028f,new("674A2E"));
        }
        for(int i=0;i<14;i++)
        {
            var dir=Vector2.FromAngle(Sample(seed,i+603)*MathF.PI);
            var at=Ground(p+dir*(.83f+.81f*Sample(seed,i+641)))+Up*.047f;
            var x=Flat(dir)*.11f;var z=x.Cross(Up)*.55f;
            mesh.Face(at-x,at-z,at+x+Up*.026f,at+z,leaf.Darkened(.26f+.24f*Sample(seed,i+620)));
        }
    }
    private void Meadow(TownMesh mesh,Vector2 p,Color ink,float light)
    {
        int seed=TreeSeed(p);
        for(int i=0;i<13;i++)
        {
            var dir=Vector2.FromAngle(i*2.4f);
            var foot=Ground(p+dir*(.63f+.5f*Sample(seed,630+i)))-Up*.04f;
            float h=(.39f+.22f*Sample(seed,600+i))*light;
            var tip=foot+Up*h+Flat(dir)*h*.34f;
            var side=Flat(dir.Orthogonal())*.032f;
            mesh.Face(foot-side,foot+side,tip,tip,ink,farTint:new Color("C6BC65"));
        }
    }
    private static void Firewood(TownMesh mesh,Vector3 foot,int seed)
    {
        // Short billets stacked bark out, with pale cut ends facing down the trail.
        var grain=new Color("E1B47C");
        for(int row=0;row<4;row++)
        for(int i=0;i<6-row;i++)
        {
            float r=.088f+.008f*Sample(seed,63+i+row*6);
            var centre=foot+Up*(row*.157f+.083f)+Vector3.Right*((i-2.5f+.5f*row)*.183f);
            var axis=Vector3.Back*(.65f+.11f*Sample(seed,21+i+row*6));
            var bark=new Color("62402A").Lightened(.08f+.08f*Sample(seed,i+row*6));
            Vector3 Rim(int k)=>r*(Vector3.Right*MathF.Cos(k*MathF.Tau/7)+Up*MathF.Sin(k*MathF.Tau/7));
            for(int k=0;k<7;k++)
            {
                var a=centre+Rim(k);var b=centre+Rim(k+1);
                mesh.Face(a-axis,b-axis,b+axis,a+axis,bark,Finish.Oak);
                mesh.Face(a+axis,b+axis,centre+axis,centre+axis,bark,farTint:grain);
                mesh.Face(b-axis,a-axis,centre-axis,centre-axis,bark,farTint:grain);
            }
        }
    }
    private void DrawWoodFloor(Vector2 root,Cell cell,TownMesh mesh,bool detail)
    {
        if(!woodFloor.TryGetValue(CellAt(root),out var items))return;
        foreach(var item in items)
        {
            var p=item.At;
            int seed=TreeSeed(p);
            float N(int i)=>Sample(seed,i);
            float r=item.Radius;
            var a=Ground(p);
            if(item.Kind==WoodKind.Stack)
            {
                if(detail)Firewood(mesh,a,seed);
                cell.Trunks.Add(p);cell.Girth[p]=r;
                continue;
            }
            bool log=item.Kind==WoodKind.Log,cut=item.Kind==WoodKind.Stool;
            if(!detail && (log || cut))continue;
            var b=log?Ground(item.End)+Up*r*.78f:a+Up*(cut?.29f+.08f*N(91):3.8f+2.5f*N(92));
            a+=Up*(log?r*.82f:-.21f);
            var axis=(b-a).Normalized();
            var u=axis.Cross(log?Up:Vector3.Right).Normalized();
            var v=axis.Cross(u);
            Vector3 Radial(int i)=>u*MathF.Cos(i*MathF.Tau/7)+v*MathF.Sin(i*MathF.Tau/7);
            var bark=new Color(log?"52432F":"5C4B39");
            var wood=new Color(cut?"E2BC83":"997751");
            Vector3 Rim(int i)=>b+Radial(i)*r*(cut?.96f:.78f)+axis*(log || cut?0:.35f*N(50+i%7));
            for(int i=0;i<7;i++)
            {
                var left=Rim(i);var right=Rim(i+1);
                var x=a+Radial(i)*r;var y=a+Radial(i+1)*r;
                mesh.Face(x,y,right,left,log && Radial(i).Y>.33f?new("69783B"):bark,Finish.Oak);
                mesh.Face(left,right,b,b,wood);
                if(log)mesh.Face(y,x,a,a,wood);
            }
            if(!log && !cut){cell.Trunks.Add(p);cell.Girth[p]=r;}
            if(!detail)continue;
            for(int i=0;i<4;i++)
            {
                var arm=Radial(i*2);
                if(log && arm.Y<0)continue;
                if(cut && N(70)<-.24f)break;
                var start=cut?b+arm*r*.85f:a.Lerp(b,.3f+.16f*i);
                var end=start+arm*(cut?.28f:.51f)+Up*(cut?.83f+.45f*N(66+i):.23f);
                mesh.Beam(start,end,cut?.021f:.042f,bark);
                if(cut && observed?.Season!="Winter")
                {
                    var side=arm.Cross(Up)*.32f;
                    mesh.Face(end-side-Up*.36f,end+side-Up*.36f,end+side+Up*.36f,end-side+Up*.36f,
                        new("7A963E"),Finish.Foliage,.72f);
                }
            }
        }
    }
}
