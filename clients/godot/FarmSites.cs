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
        var yards=new List<Vector2[]>();
        float crossing=Bridges[0];
        var alleys=Tracks.Select(path=>path.Where(p=>p.Length()<550).ToArray()).ToArray();
        // A door path gets a clear corridor to a lane even when the neighbour builds later.
        bool CutsPath(Lot court,Lot neighbour)
        {
            for(int n=0;n<=14;n++)
                if(Court.Grow(.95f).HasPoint(court.Local(neighbour.At.Lerp(neighbour.Lane,n/14f))))return true;
            return false;
        }
        void TrySite(float station,int side,bool spur,float depth)
        {
            Vector2 Lane(float u)=>spur?Warp(crossing,u):Warp(u,0);
            var lane=Lane(station);
            float tangent=(Lane(station+4)-Lane(station-4)).Angle();
            float angle=tangent+Rng(-.51f,.51f);
            var pos=lane+new Vector2(Rng(-6,6),depth*side).Rotated(tangent);
            if(Lots.Any(l=>l.At.DistanceSquaredTo(pos)<15*15))return;
            var q=Unwarp(pos);
            var s=Ground(q.X,q.Y);
            if(s.Grade>17||s.Stone>.35f||s.Wet>.62f)return;
            int i=Lots.Count;
            var lot=new Lot(pos,angle,null!,side,lane,draw.Next(12));
            if(lot.Local(lane).Y>-7)return;
            var edge=Boundary(lot);
            var bounds=Extent(edge);
            foreach(var point in edge)
            {
                var uv=Unwarp(point);
                if(Math.Abs(uv.Y-Channel(uv.X))<Width+9 || Ground(uv.X,uv.Y).Grade>26)return;
            }
            if(Parcels.Any(f=>f.Bounds.Intersects(bounds)&&Touches(edge,f.Edge)))return;
            for(int j=0;j<yards.Count;j++)
            {
                if(bounds.Intersects(Extent(yards[j]))&&Touches(edge,yards[j]))return;
                if(CutsPath(lot,Lots[j])||CutsPath(Lots[j],lot))return;
            }
            foreach(var path in alleys)
                foreach(var p in path)
                    if(bounds.Grow(5).HasPoint(p)&&Court.Grow(4).HasPoint(lot.Local(p)))return;
            // Check the approach against fields as well as the buildings.
            for(int n=1;n<10;n++)
                if(Parcels.Any(f=>f.Contains(pos.Lerp(lane,n/10f))))return;
            string kind=i==2?"Granary":i%11==6?"Barn":"Home";
            string id=Name+" "+(i+1);
            int w=kind=="Home"?4:6;
            string[] residents=kind=="Home"?Enumerable.Range(1,draw.Next(3,7)).Select(n=>"Resident "+n).ToArray():[];
            var house=new VillageHouse(id,id,kind,"Timber",2,2,w,3,(side>0?1:5)*72+2+w/2,
                0,0,false,residents,[],residents.Length*12);
            Lots.Add(lot with{House=house});
            yards.Add(edge);
        }
        // Grow groups around shared access points first, then test outlying and infill plots.
        for(int group=0;group<14;group++)
        {
            bool spur=Seed%3!=0 && group%4==3;
            float centre=group==0?crossing:spur?Rng(-195,-56):Rng(-188,188);
            int side=draw.Next(2)==0?-1:1;
            float depth=Rng(12,36);
            for(int j=0;j<10;j++)
                TrySite(centre+Rng(-49,49),side,spur,Math.Max(11,depth+Rng(-11,12)));
        }
        for(int j=0;j<420;j++)
        {
            bool spur=Seed%3!=0 && j%4==2;
            TrySite(spur?Rng(-245,-28):Rng(-252,252),draw.Next(2)==0?-1:1,spur,Rng(10,42));
        }
    }
}
