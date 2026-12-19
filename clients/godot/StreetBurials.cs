using Godot;
using System;
using static TownMesh;

internal partial class StreetWorld
{
    private void BurialGround(TownMesh mesh,Lot lot,bool detail)
    {
        var w=lot.Width;var d=lot.Depth;
        var x=Flat(lot.Right);var z=Flat(lot.Front);
        var rng=new Random(lot.Salt);
        var cap=new Color("C9B79E");
        Vector3 At(float a,float b)=>Ground(lot.GroundPoint(a,b));
        // Break the wall into courses following the slope. Leave a single
        // opening aligned with the survey's public approach and central aisle.
        void Wall(float a,float b,float c,float e)
        {
            int n=Math.Max(1,(int)Math.Ceiling(new Vector2(c-a,e-b).Length()/2.45f));
            var from=At(a,b);
            for(int i=1;i<=n;i++)
            {
                var to=At(Mathf.Lerp(a,c,(float)i/n),Mathf.Lerp(b,e,(float)i/n));
                var along=(to-from)*.5f;
                var across=along.Cross(Up).Normalized();
                mesh.Box((from+to)*.5f+Up*.62f,along,Up*.96f,across*.165f,Masonry,Finish.Stone);
                mesh.Box((from+to)*.5f+Up*1.64f,along,Up*.084f,across*.22f,cap,Finish.Stone);
                from=to;
            }
        }
        Wall(-w,-d,w,-d);
        for(int side=-1;side<=1;side+=2)
        {
            Wall(side*w,-d,side*w,d);Wall(side*w,d,side*1.08f,d);
            foreach(float u in new[]{side*w,side*1.08f})
            {
                var basePt=At(u,d);
                mesh.Box(basePt+Up*.83f,x*.229f,Up*1.13f,z*.229f,Masonry,Finish.Stone);
                mesh.Box(basePt+Up*1.96f,x*.28f,Up*.085f,z*.28f,cap,Finish.Stone);
            }
        }
        if(!detail)return;
        for(float u=1.33f;u<w-.66f;u+=1.17f)
        for(float v=-d+.72f;v<d-1.69f;v+=1.86f)
        for(int side=-1;side<=1;side+=2)
        {
            var stone=At(side*u,v);
            float h=.43f+rng.NextSingle()*.45f;
            mesh.Box(stone+Up*h*.39f,x*.223f,Up*h*.6f,z*.095f,Masonry,Finish.Stone);
            mesh.Box(At(side*u,v+.63f),x*.34f,Up*.135f,z*.56f,new("958973"),Finish.Stone);
        }
    }
}
