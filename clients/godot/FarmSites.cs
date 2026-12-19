using Godot;
using System.Linq;
using System;
using System.Collections.Generic;

internal sealed partial class FarmValley
{
    // Reserve an oriented court with room to add bays. Coordinates face away from the lane.
    internal static readonly Rect2 Court=new(-9.3f,-4.2f,18.6f,19.6f);
    internal static Vector2[] Boundary(Lot l)
    {
        var a=Court.Position;var b=Court.End;
        return [l.World(a),l.World(new(a.X,b.Y)),l.World(b),l.World(new(b.X,a.Y))];
    }
    internal static bool Touches(Vector2[] a,Vector2[] b)
    {
        if(Geometry2D.IsPointInPolygon(a[0],b)||Geometry2D.IsPointInPolygon(b[0],a))return true;
        for(int i=0;i<a.Length;i++)
        for(int j=0;j<b.Length;j++)
        {
            var p=a[i];var q=b[j];var r=a[(i+1)%a.Length]-p;var s=b[(j+1)%b.Length]-q;
            if((r.Cross(q-p)*r.Cross(q+s-p)<=0)&&(s.Cross(p-q)*s.Cross(p+r-q)<=0))return true;
        }
        return false;
    }

    private void ReserveSites()
    {
        var draw=new Random(Seed^0x532be);
        float Rng(float a,float b)=>a+(b-a)*draw.NextSingle();
        float crossing=Bridges[0];
        var alleys=Tracks.Select(path=>path.Where(p=>p.Length()<550).ToArray()).ToArray();
        var options=new List<(Lot lot,Vector2[] edge,float cost)>();
        // Survey land along the through road, the bridge approach and any nearby farm tracks.
        // A site that needs a retaining wall or a drained yard is rarely worth the labour.
        void SurveyDoor(float station,float axis,bool spur,int side)
        {
            Vector2 Lane(float u)=>spur?Warp(axis,u):Warp(u,0);
            var lane=Lane(station);
            float tangent=(Lane(station+4)-Lane(station-4)).Angle();
            float angle=tangent+Rng(-.39f,.39f);
            float depth=Rng(10,39);
            var pos=lane+new Vector2(Rng(-4,4),depth*side).Rotated(tangent);
            var q=Unwarp(pos);
            if(q.Y>Channel(q.X)-Width-14 || pos.Length()>336)return;
            var s=Ground(q.X,q.Y);
            if(s.Grade>16||s.Stone>.32f||s.Wet>.52f||s.Wood>.81f)return;
            var lot=new Lot(pos,angle,null!,side,lane,draw.Next(12));
            if(lot.Local(lane).Y>-7)return;
            var edge=Boundary(lot);
            var bounds=Extent(edge).Grow(5);
            float worst=s.Grade;
            foreach(var point in edge)
            {
                var uv=Unwarp(point);
                var soil=Ground(uv.X,uv.Y);
                if(Math.Abs(uv.Y-Channel(uv.X))<Width+10 || soil.Grade>22 || soil.Wet>.65f || soil.Stone>.47f)return;
                worst=Math.Max(worst,soil.Grade);
            }
            foreach(var path in alleys)
                foreach(var p in path)
                    if(bounds.HasPoint(p)&&Court.Grow(4).HasPoint(lot.Local(p)))return;
            // Access to workable soil, dry foundations and the landing outweigh a short lane.
            float fields=0;
            foreach(var d in new Vector2[]{new(-60,0),new(60,0),new(0,60),new(0,-60)})
            {
                var a=Ground(q.X+d.X,q.Y+d.Y);
                if(Crops.Any(c=>Eligible(a,c)))fields+=1-a.Wood;
            }
            float cost=worst*4+s.Stone*115+s.Wet*144+s.Wood*88+depth*.94f-fields*13+
                .28f*Math.Abs(q.X-crossing)+.18f*Math.Abs(q.Y)+.12f*(Channel(q.X)-q.Y);
            options.Add((lot,edge,cost));
        }
        foreach(int sign in new[]{-1,1})
        {
            for(float x=-304;x<305;x+=Rng(1.6f,3.1f))SurveyDoor(x,0,false,sign);
            for(float y=-254;y<River-18;y+=Rng(1.5f,3.1f))SurveyDoor(y,crossing,true,sign);
            foreach(var branch in Tracks.Skip(2))
            {
                float axis=Unwarp(branch[0]).X;
                if(Math.Abs(axis)>245)continue;
                for(float y=-154;y<River-54;y+=Rng(3,6))SurveyDoor(y,axis,true,sign);
            }
        }
        bool CutsPath(Lot court,Lot neighbour)
        {
            for(int n=0;n<=14;n++)
                if(Court.Grow(.95f).HasPoint(court.Local(neighbour.At.Lerp(neighbour.Lane,n/14f))))return true;
            return false;
        }
        // Re-score after each reservation. Nearby families can share a lane and help
        // each other, but a steep or boggy stretch can separate two clusters.
        var distance=Enumerable.Repeat(float.PositiveInfinity,options.Count).ToArray();
        var used=new bool[options.Count];
        int target=Math.Clamp(options.Count/17,22,48);
        while(Lots.Count<target)
        {
            int chosen=-1;
            float best=float.PositiveInfinity;
            for(int k=0;k<options.Count;k++)
            {
                if(used[k])continue;
                var o=options[k];
                float cost=o.cost+(Lots.Count==0?0:Math.Min(120,distance[k])*.84f);
                if(cost<best){chosen=k;best=cost;}
            }
            if(chosen<0)break;
            var (lot,edge,_)=options[chosen];
            for(int k=0;k<options.Count;k++)
            {
                if(used[k])continue;
                var o=options[k];
                float apart=lot.At.DistanceTo(o.lot.At);
                distance[k]=Math.Min(distance[k],apart);
                if(apart<15 || apart<80 && (Touches(edge,o.edge)||CutsPath(lot,o.lot)||CutsPath(o.lot,lot)))
                    used[k]=true;
            }
            int i=Lots.Count;
            string kind=i==2?"Granary":i%11==6?"Barn":"Home";
            string id=Name+" "+(i+1);
            int w=kind=="Home"?4:6;
            string[] residents=kind=="Home"?Enumerable.Range(1,draw.Next(3,7)).Select(n=>"Resident "+n).ToArray():[];
            var house=new VillageHouse(id,id,kind,"Timber",2,2,w,3,(lot.Side>0?1:5)*72+2+w/2,
                0,0,false,residents,[],residents.Length*12);
            Lots.Add(lot with{House=house});
        }
    }
}
