using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Strata.Simulation.Millennium;

internal partial class EmpireCanvas
{
    private int LocalSeed=>Hash(History.Seed+City*101,VillageId+714);
    private float LocalBend(float x)=>314+52*MathF.Sin(x/158f+(LocalSeed%19)*.45f)+x*.065f-30;
    private readonly Vector2[] villageLots=new Vector2[9];
    private Vector2 VillageLot(Facility kind)=>villageLots[(int)kind];
    private void SurveyLots(List<(Vector2 A,Vector2 B)> roads,bool river)
    {
        var taken=new List<Vector2>();
        Array.Clear(villageLots);
        int seed=LocalSeed;
        foreach(var b in Sites.OrderBy(b=>b.Founded).ThenBy(b=>b.Id))
        {
            var rng=new Random(Hash(seed,b.Id));
            float best=float.NegativeInfinity;
            Vector2 at=default;
            for(int option=0;option<105;option++)
            {
                float x=rng.Next(183,820),y=rng.Next(108,514);
                var q=new Vector2(x,y);
                if(river && y>502)continue;
                float setback=1000;
                foreach(var road in roads)
                    setback=Math.Min(setback,q.DistanceTo(Geometry2D.GetClosestPointToSegment(q,road.A,road.B)));
                float gap=taken.Count==0?200:taken.Min(p=>q.DistanceTo(p));
                float center=q.DistanceTo(new(500,LocalBend(500)));
                float dry=24*MathF.Cos(x*.012f+seed%29)+20*MathF.Sin(y*.017f-seed%21);
                float church=villageLots[(int)Facility.Church]==default?0:q.DistanceTo(villageLots[(int)Facility.Church]);
                float score=b.Kind switch {
                    Facility.Cemetery=>dry+center*.29f-church*.41f-setback*.12f,
                    Facility.Camp=>center*.56f-setback*.89f,
                    Facility.School or Facility.Library=>-center*.28f-church*.24f,
                    Facility.Hospital=>dry-center*.17f-setback*.12f,
                    Facility.Tavern=>-setback*1.23f+center*.11f,
                    _=>-center*.58f-setback*.52f};
                score+=rng.Next(37)-Math.Max(0,88-gap)*7-Math.Max(0,44-setback)*9;
                if(score>best){best=score;at=q;}
            }
            villageLots[(int)b.Kind]=at;taken.Add(at);
        }
    }
    private void VillageDetail()
    {
        var census=History.Village(City,VillageId,Date);
        var seed=LocalSeed;
        var r=new Random(seed);
        var coverage=new Rect2(World(Vector2.Zero),Size/MapZoom).Grow(120);
        DrawRect(coverage,new Color("91A061"));
        bool river=History.VillageRole(City,VillageId)=="River landing";
        float Shore(float x)=>562+25*MathF.Cos(x/103+seed%17);
        var fieldCount=Math.Min(90,census.People/20);
        for(int k=0;k<2400;k++)
        {
            var q=new Vector2(r.Next(-250,1250),r.Next(-150,800));
            // Consume the same draw off screen so the camera never changes the survey.
            double variation=r.NextDouble();
            if(!coverage.HasPoint(q))continue;
            float cover=MathF.Sin(q.X/97+seed%7)+MathF.Cos(q.Y/76+q.X/120);
            if(cover>.32f && Math.Abs(q.Y-LocalBend(q.X))>67)Tree(q,3+(int)(variation*7),k);
            else Dot(q,1.2f+(int)(variation*4),k%3==0?"A5AD69":"869E5B");
        }
        // Strips follow the approach road and stop at the river meadow.
        for(int side=-1;side<=1;side+=2)
        for(int band=0;band<3;band++)
        for(float x=-170;x<1190;)
        {
            float width=26+r.Next(68);
            int salt=r.Next(100);
            float from=52+band*106+r.Next(5);
            float to=from+68+r.Next(28);
            Vector2 A(float u,float d)=>new(x+width*u+side*d*.18f,LocalBend(x+width*u)+side*d);
            var a=A(0,from);var b=A(.96f,from);var c=A(.96f,to);var d=A(0,to);
            x+=width;
            if(salt>fieldCount || river && Math.Max(c.Y,d.Y)>Shore(a.X)-12)continue;
            Fill(a,b,c,d,Field[salt%Field.Length]);
            for(int j=1;j<10;j++)Stroke(a.Lerp(b,j/10f),d.Lerp(c,j/10f),"69532C50",1.1f);
            if(salt%3==0)Stroke(b,c,"5B773D",2.1f);
        }
        if(river)for(int x=-220;x<1300;x+=8)
        {
            var a=new Vector2(x,Shore(x));var b=new Vector2(x+8,Shore(x+8));
            Fill(a,b,new(x+8,860),new(x,860),"43898A");
            Stroke(a,b,"DCD595",5);
        }
        var roads=new List<(Vector2 A,Vector2 B)>();
        void Path(Vector2 a,Vector2 b,float width)
        {
            roads.Add((a,b));Stroke(a,b,"86633E",width+2.2f);Stroke(a,b,"E5C48B",width);
        }
        for(int x=-220;x<1300;x+=20)roads.Add((new(x,LocalBend(x)),new(x+20,LocalBend(x+20))));
        float roadWidth=8+Math.Min(7,census.People/300);
        foreach(var line in roads)Stroke(line.A,line.B,"86633E",roadWidth+2);
        foreach(var line in roads)Stroke(line.A,line.B,"E5C48B",roadWidth);
        int fork=385+seed%223;
        for(int side=-1;side<=1;side+=2)
        {
            var a=new Vector2(fork,LocalBend(fork));
            for(int k=0;k<9;k++)
            {
                var b=a+new Vector2(side*(seed%55-27)+r.Next(-18,19),side*48);
                bool pier=river && b.Y>Shore(b.X);
                if(pier)b.Y=Shore(b.X);
                Path(a,b,7);a=b;
                if(pier){Stroke(b,b+new Vector2(3,36),"704A2D",9);break;}
            }
        }
        SurveyLots(roads,river);
        var occupied=new List<(Vector2 At,float Rad)>();
        foreach(var b in Sites)
        {
            var q=VillageLot(b.Kind);
            occupied.Add((q,32+b.Size*5));
            Dot(q,30+b.Size*5,"BBAA75");
            var near=roads.Select(l=>Geometry2D.GetClosestPointToSegment(q,l.A,l.B)).MinBy(p=>p.DistanceSquaredTo(q));
            Path(q,near,b.Kind is Facility.Tavern or Facility.Camp?6:3.5f);
        }
        var random=new Random(seed+112);
        int homes=Math.Clamp(census.People/10,3,235);
        int placed=0;
        for(int j=0;j<homes*18 && placed<homes;j++)
        {
            float x=500+(random.NextSingle()+random.NextSingle()-1)*452;
            int side=random.Next(2)==1?1:-1;
            float y=LocalBend(x)+side*(24+MathF.Pow(random.NextSingle(),2)*168);
            var q=new Vector2(x,y);
            if(river && y>Shore(x)-26)continue;
            float w=5+random.Next(6);
            if(occupied.Any(o=>o.At.DistanceTo(q)<o.Rad+w+5))continue;
            Vector2 gate=default;float gap=float.MaxValue;
            foreach(var l in roads)
            {
                var at=Geometry2D.GetClosestPointToSegment(q,l.A,l.B);
                if(q.DistanceTo(at)<gap){gap=q.DistanceTo(at);gate=at;}
            }
            if(gap<w+6 || gap>80)continue;
            if(occupied.Any(o=>Geometry2D.GetClosestPointToSegment(o.At,q,gate).DistanceTo(o.At)<o.Rad))continue;
            occupied.Add((q,w+2));placed++;
            var axis=(gate-q).Normalized().Orthogonal().Rotated(random.NextSingle()*.26f-.13f);
            if(axis.X<0)axis=-axis;
            Dot(q,w+6,"B8A970");Stroke(q,gate,"DABC85",2);
            if(gap>36)roads.Add((q.Lerp(gate,.32f),gate));
            RoofAt(q,axis*w,-axis.Orthogonal()*(w*.62f),2,Roof[Hash(seed,j)%Roof.Length],true);
        }
        foreach(var b in Sites)LandmarkArt(VillageLot(b.Kind),b,2.35f+b.Size*.62f);
        DrawSetTransform(Vector2.Zero);
        BuildingPins();
    }
}
