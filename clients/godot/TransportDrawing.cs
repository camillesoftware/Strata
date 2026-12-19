using System;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

internal partial class EmpireCanvas
{
    private void HaulRoutes(Rect2 face,TransportYear v)
    {
        foreach(var r in v.Roads)
        {
            if(r.Crossing!=0)continue;
            var a=junctions[r.A];var b=junctions[r.B];
            if(!face.HasPoint(a) && !face.HasPoint(b))continue;
            var m=V(EmpireHistory.Bend(valley.Wards[r.A].Point,valley.Wards[r.B].Point,r.A,r.B));
            float width=WalkingPlan.WidthFor(r.Grade switch {Way.Track=>AccessKind.Track,Way.Street=>AccessKind.Street,_=>AccessKind.Main});
            string ink=r.Grade switch {
                Way.Main=>Layer==6?"FFCD56":"F4DEAB",
                Way.Street=>Layer==6?"F7F1CE":"E5C48B",_=>"C6A477"};
            lanes[r.A].Add((a,m,width));lanes[r.B].Add((b,m,width));
            Stroke(a,m,"78583D",width+1.3f);Stroke(m,b,"78583D",width+1.3f);
            Stroke(a,m,ink,width);Stroke(m,b,ink,width);
            if(Layer==6 && r.Trips>r.Capacity)Dot(m,2.1f,"B24229");
        }
    }

    // Each new lane starts on an existing public way. Pick the deepest
    // unserved pockets first. Repeated subdivision leaves short blind ends.
    private void Infill(int i)
    {
        var paths=lanes[i];int original=paths.Count;
        foreach(var lane in History.Alleys(City,i))
        {
            if(lane.Since>Date)break;
            float w=WalkingPlan.WidthFor(lane.Cart?AccessKind.CartLane:AccessKind.Alley);
            paths.Add((V(lane.Gate),V(lane.Turn),w));paths.Add((V(lane.Turn),V(lane.End),w));
        }
        for(int j=original;j<paths.Count;j++)
        {
            var path=paths[j];
            Stroke(path.A,path.B,"916943",path.Width+.55f);
            Stroke(path.A,path.B,path.Width>1?"DFC292":"E9CA9E",path.Width);
        }
    }

    private readonly Stable[] localYards=new Stable[EmpireHistory.Plots];
    // Pick a gap beside the street instead of centring a building on a junction.
    private Vector2 BesideRoad(int i,Vector2 avoid,float spacing)
    {
        var p=junctions[i];var poly=outlines[i];
        float best=-1000;
        var site=p;
        for(int j=0;j<poly.Length;j++)
        for(int k=0;k<3;k++)
        {
            var spot=p.Lerp(poly[j].Lerp(poly[(j+1)%poly.Length],.25f*k),.56f);
            if(!Geometry2D.IsPointInPolygon(spot,poly))continue;
            float margin=20;
            foreach(var way in lanes[i])
                margin=Math.Min(margin,spot.DistanceTo(Geometry2D.GetClosestPointToSegment(spot,way.A,way.B))-way.Width/2);
            float gap=spot.DistanceTo(avoid);
            float score=margin-Math.Max(0,spacing-gap)*2-.09f*spot.DistanceTo(p);
            if(score>best){best=score;site=spot;}
        }
        return site;
    }
    private void Meadow(int i,Stable yard)
    {
        var p=junctions[i];
        var field=Inset(outlines[i],p,Math.Clamp(.56f+yard.Stalls/900f,.56f,.94f));
        DrawColoredPolygon(field,new Color("96AF65"));
        var rng=new Random(Hash(yard.Plot,yard.Since));
        for(int j=0;j<field.Length;j++)
        {
            var a=field[j];var b=field[(j+1)%field.Length];
            Stroke(a,b,"5D6940",1.25f);
            Stroke(a,b,"D1B27A",.52f);
            for(float f=0;f<1;f+=6/Math.Max(1,a.DistanceTo(b)))Dot(a.Lerp(b,f),.77f,"775633");
        }
        int animals=Math.Min(17,(yard.Animals+9)/10);
        for(int k=0;k<animals;k++)
        {
            int j=rng.Next(field.Length);
            var q=p.Lerp(field[j].Lerp(field[(j+1)%field.Length],rng.NextSingle()),.22f+.64f*rng.NextSingle());
            if(!Geometry2D.IsPointInPolygon(q,field))continue;
            var forward=Vector2.FromAngle(rng.NextSingle()*6.28f);
            bool ox=k*yard.Animals<animals*yard.Oxen;
            string body=ox?(j%2==0?"D6C49D":"A27248"):(j%2==0?"633626":"8A4930");
            var head=q+forward*1.52f;
            var left=forward.Orthogonal();
            Stroke(q-forward+Vector2.Down*.55f,head+Vector2.Down*.55f,"586136",1.7f);
            Stroke(q-forward,q+forward*.9f,body,ox?1.58f:1.24f);
            Dot(head,.54f,"45382A");
            if(ox)Stroke(head-left*.86f,head+left*.86f,"FFF0C9",.33f);
            else Stroke(q-forward,q-forward*1.88f+left*.34f,"412F27",.43f);
        }
    }

    private Vector2 StableCentre(int i,bool pasture)
    {
        var p=junctions[i];
        if(!pasture)return BesideRoad(i,p,8);
        var offset=outlines[i].MaxBy(a=>a.DistanceSquaredTo(p));
        var centre=p.Lerp(offset,.32f);
        return Geometry2D.IsPointInPolygon(centre,outlines[i])?centre:p;
    }

    private void StableSymbols(Rect2 face,TransportYear v)
    {
        foreach(var yard in v.Yards)
        {
            var p=junctions[yard.Plot];
            if(!face.HasPoint(p))continue;
            bool pasture=yard.Kind==YardKind.Pasture;
            var centre=StableCentre(yard.Plot,pasture);
            if(pasture || MapZoom>1.3f)
            {
                var x=new Vector2(pasture?8:4,0);var y=new Vector2(0,pasture?5:3);
                var ink=pasture?"9DB467":"D6AD78";
                var entrance=p;
                foreach(var way in lanes[yard.Plot])
                {
                    var entry=Geometry2D.GetClosestPointToSegment(centre,way.A,way.B);
                    if(entry.DistanceSquaredTo(centre)<entrance.DistanceSquaredTo(centre))entrance=entry;
                }
                Stroke(centre,entrance,"D9BC8A",1.5f);
                Fill(centre-x-y,centre+x-y,centre+x+y,centre-x+y,ink);
                DrawPolyline([centre-x-y,centre+x-y,centre+x+y,centre-x+y,centre-x-y],new("70492F"),.66f,true);
                RoofAt(centre-y,x*.89f,y*.38f,1.2f,pasture?"805139":"784738",true);
                for(int k=0;k<Math.Min(pasture?5:2,yard.Animals);k++)
                {
                    var pos=centre+x*(.28f*(k-2))+y*(k%2==0?.15f:.6f);
                    Stroke(pos,pos+new Vector2(1,.4f),k<yard.Oxen?"F4E3BA":"65402F",.95f);
                    Dot(pos+new Vector2(1.1f,.15f),.39f,"452D21");
                }
            }
        }
    }

    private void YardPins(TransportYear v)
    {
        foreach(var yard in v.Yards)
        {
            var p=Screen(junctions[yard.Plot]);
            if(zoom>3 && (p.X<10 || p.Y<10 || p.X>Size.X-10 || p.Y>Size.Y-10))continue;
            if(!new Rect2(Vector2.Zero,Size).HasPoint(p))continue;
            string ink=yard.Kind switch {YardKind.Pasture=>"83DFA0",YardKind.House=>"D5A5E7",_=>"82CEFF"};
            float r=Math.Clamp(3.2f+MathF.Sqrt(yard.Animals)*.15f,3.4f,8);
            Dot(p,r+1.65f,"243134");Dot(p,r,ink);
            if(yard.Animals==0)Dot(p,r*.66f,"243134");
            if(zoom>=4 && p.X>80 && p.X<Size.X-80 && p.Y>35 && (Plot==yard.Plot || yard.Kind!=YardKind.House))
                Label(p-Vector2.Down*13,$"{yard.Kind} · {yard.Animals}/{yard.Stalls}",12);
        }
    }
}
