using System;
using Godot;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    // Hash by place and feature. Adding a shutter must not change the next
    // roof, or the trees when a cell streams back in at another detail level.
    private static float Sample(int seed,int channel)
    {
        uint h=unchecked((uint)seed+0x9e3779b9u*(uint)(channel+1));
        h=unchecked((h^(h>>16))*0x7feb352du);
        h=unchecked((h^(h>>15))*0x846ca68bu);
        return ((h^(h>>16))>>8)*(1f/8388608f)-1;
    }
    private int LocalSeed=>unchecked(plan.History.Seed*73856093+plan.City*19349663);
    // Smooth overlapping supplier catchments, independent of rendering cells.
    private static float Local(int seed,Vector2 place,int channel,float metres)
    {
        var p=place/metres+new Vector2(channel*.357f,channel*.631f);
        int x=Mathf.FloorToInt(p.X),y=Mathf.FloorToInt(p.Y);
        float Value(int i,int j)=>Sample(unchecked(seed+(i*92837111 ^ j*689287499)),channel);
        static float Ease(float t)=>t*t*(3-2*t);
        float t=Ease(p.X-x);
        return Mathf.Lerp(Mathf.Lerp(Value(x,y),Value(x+1,y),t),
            Mathf.Lerp(Value(x,y+1),Value(x+1,y+1),t),Ease(p.Y-y));
    }
    private enum Wall { Frame, Lime, Stone, Boards }
    private readonly record struct Craft(Wall WallType,Color Paint,Color Roof,Color Trim,Color Wood,
        float Error,float Scale,float Pitch,float HipChance,float Bay,float Pane,float Tall,
        float Lean,float Rake,float Ridge,bool Shutters,bool Cross)
    {
        public bool Framed=>WallType==Wall.Frame || WallType==Wall.Boards;
        public string Name=>WallType switch {
            Wall.Lime=>"Limewashed house",Wall.Stone=>"Stone house",
            Wall.Boards=>"Boarded house",_=>"Timber-framed house"};
    }
    private static float Irregularity(float means,int age)=>
        (.34f+.66f*Math.Clamp(age/95f,0,1))*(1-.79f*means);
    private Craft Workshop(Claim claim,Property house)
    {
        float means=house.Means/100f;
        float error=Irregularity(means,plan.Year-house.LastWork)*(1.25f-house.Builder.Skill*.005f);
        int seed=LocalSeed;
        float LotNoise(int n)=>Sample(claim.Seed,n);
        float Shared(int n,float radius=66)=>Local(seed,claim.Centre,n,radius);
        float Mix(int n,float radius=66)=>Math.Clamp(Shared(n,radius)+(.045f+.22f*error)*LotNoise(n),-1,1);
        static Color Blend(Color[] paints,float tone)
        {
            float step=(tone+1)*.5f*(paints.Length-1);
            int i=Math.Min(paints.Length-2,(int)step);
            return paints[i].Lerp(paints[i+1],step-i);
        }
        var wall=house.Fabric switch {BuildingFabric.Boards=>Wall.Boards,BuildingFabric.Frame=>Wall.Frame,
            BuildingFabric.Lime=>Wall.Lime,_=>Wall.Stone};
        var lime=Blend(Washes,Mix(4,96)).Lightened(.13f*means);
        lime=lime.Darkened((.05f+.14f*error)*(.5f+.5f*LotNoise(18))+.0016f*(100-house.Condition));
        Color wood=new Color("674937").Lerp(new("CF9659"),.5f+.49f*Mix(5,78));
        var roof=Blend(Tiles,Math.Clamp(Mix(6,118)+.12f*Sample(house.Builder.Master,3),-1,1));
        var trim=Blend(Dyes,Mix(7,48));
        return new(wall,lime,roof,trim,wood,error,1+.16f*Mix(8)+.14f*(means-.4f),
            .80f+.24f*Mix(9,92),.34f+.36f*Shared(10),1.07f+.21f*Mix(11,46),
            .35f+.075f*Mix(12)+.065f*means,.46f+.105f*Mix(13)+.14f*means,
            .135f*error*LotNoise(14),.105f*error*LotNoise(15),.096f*error*LotNoise(16),
            Mix(17,52)>-.35f,Mix(19)>-.19f);
    }
    private readonly record struct Window(float Centre,float SillCentre,float HalfWidth,float HalfHeight,float Shutter);
    private static Window WindowAt(Lot lot,int face,int level,int i,int bays,float run)
    {
        bool byDoor=level==0 && face==0;
        float centre=byDoor?run*.65f*(i*2-1):run*((2*i+1f)/bays-1);
        if(!lot.Door.Home)return new(centre,.57f*lot.Floor,.38f,lot.Site?.Kind==Facility.Church?1.05f:.55f,
            lot.Site?.Kind!=Facility.Church && run/bays>.96f?.18f:0);
        var style=lot.Style;
        int id=100+face*200+level*32+i*5;
        float Offset(int n)=>Sample(lot.Salt,id+n)*style.Error;
        float room=run/bays-.18f;
        if(byDoor)
        {
            float inner=.90f,outer=run-.16f;
            centre=(i*2-1)*(inner+outer)*.5f;
            room=(outer-inner)*.5f;
        }
        float jitter=Offset(0)*Math.Clamp(room-.43f,0,.13f);
        room-=Math.Abs(jitter);
        float hw=Math.Clamp(style.Pane+.081f*Offset(1),.24f,Math.Min(.52f,room-.125f));
        float hh=Math.Clamp(style.Tall+.12f*Offset(2),.32f,.69f);
        float h=lot.Floor*.56f+Offset(3)*.145f;
        float leaf=style.Shutters?Math.Min(hw*.49f,(room-hw-.11f)*.5f):0;
        return new(centre+jitter,h,hw,hh,leaf>=.105f?leaf:0);
    }
    private static readonly Color[] Washes=[new("BA7354"),new("DBA16E"),new("EACD96"),new("F5E7C6"),new("D7D6BD"),new("B1C1B4")];
    private static readonly Color[] Tiles=[new("536375"),new("665857"),new("884736"),new("BA623B"),new("BD8B56")];
    private static readonly Color[] Dyes=[new("843E2B"),new("AD7134"),new("646C3E"),new("295C55"),new("3C627E")];
}
