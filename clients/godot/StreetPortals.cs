using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Strata.Simulation.Millennium;
using static TownMesh;

internal partial class StreetWorld
{
    private sealed record Portal(Vector2 Mouth,Vector2 Inward,Mineral? Kind,MineralAccount Account)
    {
        internal string Title=>Kind==null?"Natural cave":Kind.ToString()!.Replace("Ore"," ore")+" mine";
        internal string State=>Account.Remaining==0?"Exhausted":Account.Extracted>0?"Working":"Idle";
        internal int Delivered;
        internal bool Loaded;
        internal Vector2 Yard=>Mouth-Inward*8;
        internal Vector2 Local(Vector2 p)=>new((p-Mouth).Dot(Inward.Orthogonal()),(p-Mouth).Dot(Inward));
    }
    private readonly List<Portal> portals=[];
    private int mineIndex=-1;
    private bool noMine;
    private void SurveyPortals()
    {
        var required=Enum.GetValues<Mineral>().Where(k=>plan.History.Deposit(plan.City,k).Size>0).ToArray();
        var accounts=plan.History.Years[plan.Year-1].Cities[plan.City].Minerals;
        var options=new List<(Vector2 P,Vector2 Inward,float Score)>();
        bool Free(Vector2 p,float gap)
        {
            if(InBounds(p)!=p || Bank(p)<gap+5)return false;
            foreach(var key in Around(p))
            {
                if(!cells.TryGetValue(key,out var c))continue;
                if(c.Lots.Any(l=>l.At.DistanceTo(p)<l.Radius+gap) ||
                   c.Boundaries.Any(b=>b.Nearest(p).DistanceTo(p)<gap) ||
                   c.Crops.Any(f=>f.Bounds.Grow(gap).HasPoint(p)) ||
                   c.Paths.Any(w=>w.Nearest(p).DistanceTo(p)<gap+w.Width*.5f))return false;
            }
            return true;
        }
        // Prefer high, dry banks with a short, clear cart approach to a surveyed road.
        foreach(var way in plan.Ways)
        {
            if(!way.Cart || way.Kind==AccessKind.Bridge)continue;
            var a=V(way.A);var b=V(way.B);
            var side=(b-a).Normalized().Orthogonal();
            for(float d=4;d<a.DistanceTo(b);d+=19)
            foreach(var inward in new[]{side,-side})
            {
                var edge=a.MoveToward(b,d)+inward*(way.Width*ScaleMetres*.5f);
                var p=edge+inward*10;
                if(!Free(p,8) || !Free(edge+inward*2.5f,2) || !Free(p+inward*5,6))continue;
                options.Add((p,inward,Height(p+inward*5)+Sample(TreeSeed(p),199)*3));
            }
        }
        options.Sort((a,b)=>b.Score.CompareTo(a.Score));
        foreach(var kind in required.Select(k=>(Mineral?)k).Append(null))
        {
            var site=options.FirstOrDefault(o=>portals.All(v=>v.Mouth.DistanceTo(o.P)>48));
            if(site.Inward==Vector2.Zero)
            {
                // Very crowded surveys can lack an undeveloped road edge.
                for(int y=-530;y<1510 && site.Inward==Vector2.Zero;y+=32)
                for(int x=-610;x<2160;x+=32)
                {
                    var p=new Vector2(x,y);
                    if(Free(p,15) && portals.All(v=>v.Mouth.DistanceTo(p)>48)){site=(p,Vector2.Up,0);break;}
                }
            }
            if(site.Inward==Vector2.Zero)throw new InvalidOperationException("No open ground for a portal");
            portals.Add(new(site.P,site.Inward,kind,kind is {} k?accounts[k]:default));
        }
    }
    private bool NearPortal(Vector2 p)
    {
        foreach(var site in portals)
            if(site.Mouth.DistanceSquaredTo(p)<144)return true;
        return false;
    }
    private bool PortalBlocked(Vector2 p)
    {
        foreach(var site in portals)
        {
            if(site.Mouth.DistanceSquaredTo(p)>144)continue;
            var v=site.Local(p);
            if(v.Y>=-.45f && v.Y<10 && Math.Abs(v.X)<6.4f ||
                v.Y> -1.8f && v.Y<0 && Math.Abs(v.X) is >1.35f and <4.3f)return true;
        }
        return false;
    }
    private Portal? AtMouth()
    {
        if(inside!=null)return null;
        foreach(var site in portals)
        {
            var v=site.Local(position);
            if(Math.Abs(v.X)<2.6f && v.Y is >=-8.6f and <0)return site;
        }
        return null;
    }
    private void VisitPortal(bool cave)
    {
        int n=portals.Count-1;
        noMine=!cave && n==0;
        if(noMine){hud.QueueRedraw();return;}
        if(!cave)mineIndex=(mineIndex+1)%n;
        var site=portals[cave?n:mineIndex];
        TravelOutdoors(site.Yard,site.Inward,.04f);
    }
    private static Color Vein(Mineral? kind)=>new(kind switch {
        Mineral.IronOre=>"AD5534",Mineral.CopperOre=>"449B87",Mineral.Coal=>"15161B",
        Mineral.TinOre=>"92828B",Mineral.SilverOre=>"B6CBD0",Mineral.GoldOre=>"D99F34",_=>"D8D2B7"});
    private void DrawPortals(Vector2I key,TownMesh mesh)
    {
        foreach(var site in portals)
        {
            if(CellAt(site.Mouth)!=key)continue;
            var p=Ground(site.Mouth);var x=Flat(site.Inward.Orthogonal());var z=Flat(site.Inward);
            Vector3 At(float a,float h,float d)=>p+x*a+Up*h+z*d;
            var stone=new Color("756956");
            for(int i=-3;i<=3;i++)
            {
                float h=6.6f-Math.Abs(i)*.91f+.6f*Sample(TreeSeed(site.Mouth),i+4);
                var c=At(i*1.47f,.45f,4.5f);
                mesh.Crown(c,3.8f,h,stone.Lightened(.04f*(i+3)),7,Finish.Bedrock);
                mesh.Crown(c+Up*h*.78f,2.15f,h*.29f,new("52593C"),6,Finish.Bedrock);
            }
            mesh.Box(At(0,1.4f,.46f),x*1.92f,Up*1.92f,z*.08f,new("080B0F"));
            // A broken outcrop follows the mouth rather than a symmetrical
            // stack of boulders. Leave a clear opening between the jambs.
            int seed=TreeSeed(site.Mouth);
            float Noise(int i)=>Sample(seed,i);
            for(int side=-1;side<=1;side+=2)
            {
                int shift=side*234;
                Vector3 Crag(int u,int v)
                {
                    int id=shift+u*11+v;
                    float w=1.78f+u*(1.04f+.16f*Noise(id))+(u==0?.09f:.29f)*Noise(id+81);
                    return At(side*w,v*(1.41f-.093f*u)+.34f*Noise(id+61)-.27f,
                        .15f+Noise(id+211)*.71f+(v==4?1.22f:0));
                }
                for(int u=0;u<4;u++)
                for(int v=0;v<4;v++)
                {
                    var a=Crag(u,v);var b=Crag(u+1,v);var c=Crag(u+1,v+1);var e=Crag(u,v+1);
                    mesh.Face(a,b,c,c,stone.Lightened(.14f),Finish.Bedrock);
                    mesh.Face(a,c,e,e,stone.Lightened(.21f),Finish.Bedrock);
                    if(u==0)mesh.Face(a,e,e+z*2,a+z*2,stone.Darkened(.31f),Finish.Bedrock);
                    if(v==3)mesh.Face(e,c,c+z*3,e+z*3,new("597044"),Finish.Bedrock);
                    if(v==0)mesh.Crown(a-z*.44f,.76f,.5f+.22f*Noise(u),stone,6,Finish.Bedrock);
                }
            }
            for(int i=-2;i<=2;i++)
                mesh.Crown(At(i*1.21f,4.42f+.23f*Noise(39+i),1.41f+.39f*Noise(28+i)),2.12f,
                    2.04f+Noise(i+15),stone.Lightened(.2f),7,Finish.Bedrock);
            if(site.Kind==null)continue;
            var oak=new Color("A88353");
            foreach(int s in new[]{-1,1})
            {
                mesh.Beam(At(s*1.65f,-.5f,0),At(s*1.65f,3.2f,0),.19f,oak);
                mesh.Beam(At(s*1.65f,2,0),At(s*.7f,3,0),.13f,oak);
            }
            mesh.Beam(At(-2.1f,3.15f,0),At(2.1f,3.15f,0),.23f,oak);
            for(int i=0;i<10;i++)
            {
                var a=Ground(site.Mouth-site.Inward*i)+Up*.075f;
                var b=Ground(site.Mouth-site.Inward*(i+1))+Up*.075f;
                mesh.Beam(a-x*1.5f,a+x*1.5f,.055f,oak);
                foreach(int s in new[]{-1,1})mesh.Beam(a+x*s*.63f+Up*.09f,b+x*s*.63f+Up*.09f,.055f,new("4C4741"));
            }
            if(site.Account.Closing>0 || site.Delivered>0)
                for(int i=0;i<12;i++)mesh.Crown(Ground(site.Mouth-site.Inward*(3+i%4)+site.Inward.Orthogonal()*(2.5f+i/4*.58f)),
                    .65f,.44f+.3f*Sample(i,1),Vein(site.Kind),5,Finish.Bedrock);
        }
    }
}
