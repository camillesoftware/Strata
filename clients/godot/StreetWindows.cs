using System;
using System.Collections.Generic;
using System.Linq;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    // One schedule per entrance. Pane coordinates belong to the exterior
    // shell. Along and Half are in the narrower, rectangular room plan.
    private readonly record struct OpeningPane(Window Pane,int Bay,float Along,float Half);
    private readonly Dictionary<Entrance,OpeningPane[][]> glazing=[];
    private const float WindowApron=1.0f,FrameMargin=.18f;

    private OpeningPane[] Windows(Lot lot,int level,int face)
    {
        if(!glazing.TryGetValue(lot.Door,out var walls))
        {
            if(!layouts.TryGetValue(lot.Door,out var drawing))return [];
            walls=new OpeningPane[lot.Floors*4][];
            for(int n=0;n<lot.Floors;n++)
            for(int side=0;side<4;side++)
                walls[n*4+side]=FitWindows(lot,drawing,n,side);
            glazing.Add(lot.Door,walls);
        }
        return walls[level*4+face];
    }

    private static bool Projects(HousePlan drawing,Furnishing item,int face,out float at,out float half)
    {
        at=face<2?item.X:item.Z;
        half=(face<2?item.HalfX:item.HalfZ)+FrameMargin;
        float gap=face switch
        {
            0=>item.Z-item.HalfZ,
            1=>drawing.Depth-item.Z-item.HalfZ,
            2=>drawing.Width*.5f-item.X-item.HalfX,
            _=>drawing.Width*.5f+item.X-item.HalfX
        };
        return gap<WindowApron && item.Kind is not (Fitting.Stool or Fitting.Bench);
    }

    // Alternate households may rearrange their belongings, but the windows
    // and structural posts belong to the house and stay where they were built.
    private HousePlan HouseholdLayout(Lot lot,Property household)
    {
        var shell=layouts[lot.Door];
        if(household.Number==lot.Door.First)return shell;
        var fitted=HousePlan.Design(household,shell.Width*.5f,shell.Depth,shell.Floor,shell.Rooms.Length,item=>ClearsWindows(lot,item));
        for(int i=0;i<fitted.Rooms.Length;i++)
            fitted.Rooms[i]=fitted.Rooms[i] with {Posts=shell.Rooms[i].Posts};
        return fitted;
    }

    private bool ClearsWindows(Lot lot,Furnishing item)
    {
        for(int face=0;face<4;face++)
        {
            if(!Projects(layouts[lot.Door],item,face,out float at,out float half))continue;
            foreach(var pane in Windows(lot,item.Level,face))
                if(Math.Abs(pane.Along-at)<pane.Half+half)return false;
        }
        return true;
    }

    private OpeningPane[] FitWindows(Lot lot,HousePlan drawing,int level,int face)
    {
        bool endWall=face<2,front=face==0 && level==0;
        if(face==3 && level==0 && ArtWall(lot))return [];
        // The whole run from landing to landing needs solid wall for the
        // handrail, including the stairwell on the floor above.
        if(!endWall && drawing.Stairs.Any(s=>s.Serves(level) && (s.X>0)==(face==2)))return [];
        float w=drawing.Width*.5f,d=drawing.Depth;
        float run=endWall?lot.Width:lot.Depth;
        float scale=endWall?w/lot.Width:1;
        if(front && run<1.92f)return [];
        var free=new List<(float Lo,float Hi)>{endWall?(-w+.22f,w-.22f):(.26f,d-.26f)};
        void Reserve(float at,float half)
        {
            for(int i=free.Count-1;i>=0;i--)
            {
                var (lo,hi)=free[i];
                if(at-half>=hi || at+half<=lo)continue;
                free.RemoveAt(i);
                if(hi>at+half)free.Insert(i,(at+half,hi));
                if(lo<at-half)free.Insert(i,(lo,at-half));
            }
        }
        var room=drawing.Rooms[level];
        if(front)Reserve(0,Math.Max(.89f,1.02f*scale));
        if(face==1 && level==0 && lot.Rear.Length>0)
        {
            float centre=(lot.BackRight-lot.BackLeft)*.5f;
            Reserve((lot.Rear.Centre-centre)*w/lot.BackWidth,(lot.Rear.HalfWidth+.22f)*w/lot.BackWidth);
        }
        if(!endWall)
        {
            if(room.Partition>0)Reserve(room.Partition,.24f);
            for(int j=1;j<room.Posts;j++)Reserve(.08f+(d-.16f)*j/room.Posts,.20f);
            if((!lot.Door.Home || lot.Style.Framed) && lot.Bays(run)%2==0)Reserve(d*.5f,.21f);
        }
        if(face==0 && level>0 && (!lot.Door.Home || lot.Style.Framed))
            for(int j=1;j<lot.Bays(run);j++)Reserve(w*(2f*j/lot.Bays(run)-1),.18f);
        foreach(var item in drawing.Contents)
            if(item.Level==level && Projects(drawing,item,face,out float at,out float half))Reserve(at,half);

        // Move a proposed opening to the nearest viable span. Narrow the
        // shutters first, then the pane. Never pierce a reserved span.
        var selected=new List<OpeningPane>();
        int count=front?2:lot.Bays(run);
        for(int i=0;i<count;i++)
        {
            var nominal=WindowAt(lot,face,level,i,count,run);
            float target=endWall?nominal.Centre*scale:d*.5f-nominal.Centre;
            float best=float.PositiveInfinity,centre=0,radius=0,leaf=0;
            foreach(var (lo,hi) in free)
            {
                if(front && (i==0?lo>0:hi<0))continue;
                float half=Math.Min(nominal.HalfWidth*scale,(hi-lo)*.5f-.005f);
                if(half<.205f)continue;
                float at=Math.Clamp(target,lo+half,hi-half);
                float score=Math.Abs(target-at)+2*(nominal.HalfWidth*scale-half);
                if(score>=best)continue;
                best=score;centre=at;radius=half;
                float spare=(Math.Min(at-lo,hi-at)-half)/scale;
                leaf=Math.Min(nominal.Shutter,(spare-.095f)*.5f);
                if(leaf<.105f)leaf=0;
            }
            if(radius==0)continue;
            var exterior=nominal with {Centre=endWall?centre/scale:d*.5f-centre,HalfWidth=radius/scale,Shutter=leaf};
            selected.Add(new(exterior,i,centre,radius));
            Reserve(centre,radius+(.31f+2*leaf)*scale);
        }
        return selected.OrderBy(p=>p.Along).ToArray();
    }
}
