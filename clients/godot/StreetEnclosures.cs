using System;
using Godot;
using Strata.Simulation.Millennium;
using static TownMesh;

internal partial class StreetWorld
{
    // Follow the terrain in short spans. The plough leaves a headland all
    // the way round, even between a pair of gateposts.
    private void Enclose(TownMesh mesh,StripField field,bool detail)
    {
        var kind=field.Parcel.Border;
        var ring=field.Ring;
        int seed=LocalSeed^field.Plot;
        bool snow=observed is {Snow:>3};
        Color dirt=snow?new("D3C6B2"):new("BC9265");
        for(int j=0;j<ring.Length;j++)
        {
            var a=ring[j];var b=ring[(j+1)%ring.Length];
            if(a.DistanceSquaredTo(b)<.0001f)continue;
            var normal=(b-a).Normalized().Orthogonal();
            if(normal.Dot(field.Centre-a)<0)normal=-normal;
            int n=Math.Max(1,(int)MathF.Ceiling(a.DistanceTo(b)/2));
            Vector3 P(int i,float x)=>Ground(a.Lerp(b,i/(float)n)+normal*x)+Up*.052f;
            var deep=dirt.Darkened(.23f);
            for(int i=0;i<n;i++)
            {
                var start=P(i,-.24f);var end=P(i+1,-.24f);
                var furrow=P(i,.22f);var next=P(i+1,.22f);
                mesh.Face(start,end,next,furrow,deep,Finish.Earth,2.3f,farTint:dirt);
                mesh.Face(furrow,next,P(i+1,1.98f),P(i,1.98f),dirt,Finish.Earth,2.3f,farTint:dirt.Darkened(.14f));
            }
        }
        if(kind==FieldBorder.Earth)return;
        bool wall=kind==FieldBorder.DryStone;
        var wood=Timber.Lerp(LightWood,.35f+.25f*Sample(seed,81));
        var stone=Masonry.Lerp(new("A49680"),.34f+.23f*Sample(seed,12));
        var gate=V(field.Parcel.Gate);
        int count=0;
        foreach(var side in field.Sides)
        {
            var across=Flat((side.B-side.A).Normalized());
            var depth=across.Cross(Up);
            int n=Math.Max(1,(int)MathF.Ceiling(side.A.DistanceTo(side.B)/(wall?1.72f:2.55f)));
            Vector3 previous=default;
            float lastHeight=0;
            for(int i=0;i<=n;i++)
            {
                var point=side.A.Lerp(side.B,i/(float)n);
                bool opening=(i==0 || i==n) && Math.Abs(point.DistanceTo(gate)-WalkingPlan.GateHalfWidth*ScaleMetres)<.01f;
                var at=Ground(point);
                float h=(wall?.83f:1.02f)+.08f*Sample(seed,++count);
                if(!wall && (i<n || opening))
                {
                    float w=opening?.135f:.079f;
                    float top=opening?1.38f:h+.13f;
                    mesh.Box(at+Up*(top*.5f-.06f),across*w,Up*(top*.5f+.06f),depth*w,wood.Darkened(.16f),Finish.Oak);
                    if(detail || snow)mesh.Box(at+Up*top,across*w,Up*.024f,depth*w,snow?Colors.White:LightWood);
                }
                if(i>0)
                {
                    var axis=(at-previous)*.5f;
                    var middle=(at+previous)*.5f;
                    if(wall)
                    {
                        float level=(h+lastHeight)*.5f;
                        mesh.Box(middle+Up*(level*.5f-.11f),axis+across*.016f,Up*(level*.5f+.11f),depth*.27f,stone,Finish.Stone);
                        mesh.Box(middle+Up*level,axis,Up*.076f,depth*.29f,snow?Colors.White:stone.Lightened(.12f),Finish.Stone);
                    }
                    else
                    {
                        for(int rail=0;rail<2;rail++)
                        {
                            float lift=.38f+.47f*rail;
                            var along=axis+Up*((h-lastHeight)*.5f);
                            var centre=middle+Up*(lift+(h+lastHeight)*.5f-1)+depth*.086f;
                            mesh.Box(centre,along,Up*.072f,depth*.039f,wood,Finish.Oak);
                            if(snow)mesh.Box(centre+Up*.077f,along,Up*.013f,depth*.054f,Colors.White);
                        }
                    }
                }
                previous=at;lastHeight=h;
            }
        }
    }
}
