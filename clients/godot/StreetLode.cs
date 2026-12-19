using Godot;
using System;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    private readonly record struct Cut(float X,float Floor,float Left,float Right,float Roof,float Weakness,bool Support,int Pillar=0);
    private Cut[] cuts=[];
    private static Cut[] TraceLode(int seed,Mineral kind)
    {
        int length=36+(int)(12*(1+Sample(seed,462)));
        // Half-metre alternatives at metre stations. Crossing competent rock and
        // leaving the mineralised band both cost labour. A small turning cost
        // keeps a usable route for the tub even where the vein changes direction.
        const int half=19,columns=2*half+1;
        bool bedded=kind is Mineral.Coal or Mineral.Limestone;
        float Seam(int d)=>MathF.Min(d*.43f,1)*(Local(seed,new(0,d),150,11)*6+
            Local(seed,new(0,d),173,5)*1.65f);
        float Soft(float x,int d)=>.5f+.5f*Local(seed,new(x,d),228,4.4f);
        var prev=new int[length+1,columns,3];
        var cost=new float[columns,3];
        for(int x=0;x<columns;x++)
        for(int step=0;step<3;step++)cost[x,step]=x==half && step==1?0:float.PositiveInfinity;
        for(int d=1;d<=length;d++)
        {
            var next=new float[columns,3];
            for(int x=0;x<columns;x++)
            {
                float offset=(x-half)*.5f;
                float dig=1.6f*(1-Soft(offset,d))+MathF.Abs(offset-Seam(d))*(bedded?.39f:.8f);
                for(int step=0;step<3;step++)
                {
                    next[x,step]=float.PositiveInfinity;
                    int source=x-step+1;
                    if(source<0 || source>=columns)continue;
                    for(int last=0;last<3;last++)
                    {
                        float trial=cost[source,last]+dig+.43f*Math.Abs(step-last)+.1f*Math.Abs(step-1);
                        if(trial>=next[x,step])continue;
                        next[x,step]=trial;prev[d,x,step]=last;
                    }
                }
            }
            cost=next;
        }
        int col=half,dir=1;
        for(int x=0;x<columns;x++)
        for(int step=0;step<3;step++)
            if(cost[x,step]<cost[col,dir]){col=x;dir=step;}
        var route=new float[length+1];
        for(int d=length;d>=0;d--)
        {
            route[d]=(col-half)*.5f;
            int last=prev[d,col,dir];col-=dir-1;dir=last;
        }
        var path=new Cut[route.Length];
        float floor=0;
        int lastPost=-6;
        for(int d=0;d<=length;d++)
        {
            float x=(2*route[d]+route[Math.Max(0,d-1)]+route[Math.Min(length,d+1)])*.25f;
            float soft=Soft(x,d);
            if(d>0)floor+=.02f+.093f*Local(seed,new(x,d),120,6);
            float Width(int side)=>1.53f+(bedded?.96f:.68f)*Soft(x+side*1.5f,d)
                +Math.Max(0,side*(Seam(d)-x))*.48f+.11f*Sample(seed,d*2+side+981);
            float pocket=Math.Max(0,Local(seed,new(x,d),56,4)+.14f);
            int wall=Seam(d)>x?1:-1;
            float left=Width(-1)+(wall<0?pocket:0),right=Width(1)+(wall>0?pocket:0);
            float roof=2.48f+soft*(bedded?.53f:1.32f)+.14f*Sample(seed,302+d)+pocket*(bedded?.36f:1.55f);
            bool support=d<length-2 && d-lastPost>=Math.Clamp(6.4f-5*soft+Sample(seed,249+d),2,7);
            if(support)lastPost=d;
            path[d]=new(x,floor,left,right,roof,soft,support);
        }
        // Work the richest soft pockets sideways. The remaining rock island
        // separates the return passage from the main haul way.
        int rooms=length<43 && !bedded?1:length>=49 && bedded?3:2;
        for(int band=0;band<rooms;band++)
        {
            int first=band*length/rooms+(band==0?7:5);
            int last=(band+1)*length/rooms-(band==rooms-1?7:5);
            int centre=first;
            float best=-1;
            for(int d=first;d<=last;d++)
            {
                float score=path[d].Weakness+.28f*Math.Abs(Seam(d)-path[d].X);
                if(score>best){best=score;centre=d;}
            }
            int side=Seam(centre)>path[centre].X?1:-1;
            float extent=(bedded?6.3f:4.7f)+path[centre].Weakness;
            for(int j=-4;j<=4;j++)
            {
                int i=centre+j;
                var cut=path[i];
                float width=(1-MathF.Pow(Math.Abs(j)*.22f,3))*extent*(1+Sample(seed,3191+i)*.09f);
                path[i]=cut with{
                    Left=cut.Left+(side<0?width:0),Right=cut.Right+(side>0?width:0),
                    Roof=cut.Roof+(bedded?.12f:.82f)*(1-Math.Abs(j)/5f),
                    Support=false,Pillar=j==0?side:0};
            }
        }
        return path;
    }
    private float Travelled(float d)
    {
        if(cuts.Length==0)return d;
        float metres=0;
        for(int i=0;i<d && i+1<cuts.Length;i++)
        {
            var delta=new Vector3(cuts[i+1].X-cuts[i].X,cuts[i+1].Floor-cuts[i].Floor,1);
            metres+=delta.Length()*Math.Min(d-i,1);
        }
        return metres;
    }
    private float Track(float d)=>cuts.Length==0?0:Section(d,n=>cuts[(int)n].X);
    private float Heading(float d)=>MathF.Atan2(Track(Math.Max(0,d-.5f))-Track(Math.Min(FaceDepth,d+.5f)),1);
}
