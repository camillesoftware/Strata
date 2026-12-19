using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static TownMesh;

internal partial class StreetWorld
{
    // Keep the old stands away from settled plots. The seed and ward survey,
    // never the order of streaming, determine the location and species.
    private readonly List<Vector2> groves=[];
    private int groveIndex=-1;
    private readonly OmniLight3D[] gladeLights=new OmniLight3D[3];
    private void GladeLight(float depth)
    {
        if(groves.Count==0)return;
        if(depth==0 && gladeLights[0]==null)return;
        var g=groves.MinBy(g=>g.DistanceSquaredTo(position));
        for(int i=0;i<gladeLights.Length;i++)
        {
            var light=gladeLights[i];
            if(light==null)
            {
                light=gladeLights[i]=new OmniLight3D{OmniRange=12,LightColor=new Color(i==1?"9CEBC8":"FFD984")};
                AddChild(light);
            }
            light.Visible=depth>0 && !raining && !sunset;
            if(!light.Visible)continue;
            Vector2 offset=i switch{0=>new(-4,-9),1=>new(9,-18),_=>new(3,12)};
            light.Position=Ground(g+offset)+Up*3.6f;
            light.LightEnergy=depth*1.65f;
        }
    }
    private readonly List<(Vector2 Centre,float Width)> clearings=[];
    private readonly Dictionary<Vector2,Habitat> habitats=[];
    private void SurveyWoods()
    {
        ReadForestHistory();
        var candidates=new List<(Vector2 P,Habitat H,float Space)>();
        for(int i=0;i<plantBounds.Length;i++)
        {
            var p=V(valley.Wards[i].Point);
            if(InBounds(p)!=p || Bank(p)<16 || !treeMaps.Any(t=>t.Density[i]>0))continue;
            if(cells.TryGetValue(CellAt(p),out var cell) && (cell.Lots.Any(l=>l.At.DistanceTo(p)<28+l.Radius) ||
                cell.Crops.Any(c=>c.Bounds.Grow(16).HasPoint(p)) || cell.Paths.Any(w=>w.Nearest(p).DistanceTo(p)<10)))continue;
            float space=0;
            for(int a=0;a<12;a++)
            {
                var point=p+Vector2.FromAngle(a*MathF.Tau/12)*65;
                if(Bank(point)>8 && InBounds(point)==point && PlantWard(point)>=0 &&
                    (!cells.TryGetValue(CellAt(point),out var area) || area.Lots.Count+area.Crops.Count==0))space+=1f/12;
            }
            if(space>.35f)candidates.Add((p,SiteAt(p,i),space));
        }
        // Sample different parts of the actual landscape for the travel key.
        // These scores choose locations. Species still establish independently.
        void Pick(Func<Habitat,float> score,bool clearing=false)
        {
            if(candidates.Count==0)return;
            var (p,h,_)=candidates.MaxBy(c=>score(c.H)+c.Space*.63f+.08f*Sample(TreeSeed(c.P),888));
            groves.Add(p);habitats.Add(p,h);
            if(clearing)clearings.Add((p,24+9*Sample(TreeSeed(p),889)));
            candidates.RemoveAll(c=>p.DistanceSquaredTo(c.P)<210*210);
        }
        Pick(h=>h.Rich-.75f*Math.Abs(h.Water-.56f)-h.Use);
        Pick(h=>2*h.Heath);
        Pick(h=>h.Use*2+h.Rich*.26f);
        Pick(h=>h.Rich*.5f+h.Use*.38f,true);
        Pick(h=>2*h.Water);
        Pick(h=>h.Cool+h.Water-h.Rich-h.Use);
        int limit=12+(int)MathF.Round(7*canopy);
        while(candidates.Count>0 && groves.Count<limit)
            Pick(h=>.3f*(1-h.Use),groves.Count%5==3);
    }

    private float WoodExtent(Vector2 p)
    {
        float d=190*190;
        foreach(var g in groves)d=Math.Min(d,g.DistanceSquaredTo(p));
        if(d>=190*190)return 0;
        return Unit((149-MathF.Sqrt(d)+32*Local(LocalSeed,p,311,46)+9*Local(LocalSeed,p,313,15))/59);
    }
    private float GladeOpening(Vector2 p)
    {
        float gap=0;
        foreach(var (centre,width) in clearings)
        {
            var offset=p-centre;
            if(offset.LengthSquared()>65*65)continue;
            float edge=width+6*Local(LocalSeed,p,894,13)+3*Local(LocalSeed,p,895,7);
            gap=Math.Max(gap,Unit((edge+10-(offset*new Vector2(.82f,1.15f)).Length())/15));
        }
        return gap;
    }
    private float WoodDepth(Vector2 p)
    {
        float extent=WoodExtent(p);
        return extent>0?extent*(1-GladeOpening(p)):0;
    }
    internal void VisitWoods()
    {
        if(groves.Count==0)return;
        groveIndex=(groveIndex+1)%groves.Count;
        var g=groves[groveIndex];
        TravelOutdoors(g,Vector2.Up,habitats[g].Use>.63f?-.08f:.1f);
    }
    private void TravelOutdoors(Vector2 p,Vector2 forward,float angle)
    {
        ResetControls();ShowDetails(null);
        position=p;pending=true;Stream(preview,nearby:true);
        position=NearestOpen(p);
        yaw=MathF.Atan2(-forward.X,-forward.Y);pitch=angle;stride=0;
        SetEye();TickPeople(0);
    }
    private void OldGrowth(Vector2 root,Cell cell,TownMesh mesh,bool detail)
    {
        if(!groves.Any(g=>g.DistanceTo(root+Vector2.One*(Span/2))<251))return;
        foreach(var grove in groves)
        {
            if(grove.DistanceSquaredTo(root+Vector2.One*(Span/2))>155*155)continue;
            float wear=habitats[grove].Use;
            if(GladeOpening(grove)>.9f)continue;
            Vector2 Trail(float y)=>new(TrackX(grove,grove.Y+y),grove.Y+y);
            for(int y=-85;y<85;y++)
            {
                var pt=Trail(y);
                if(CellAt(pt)!=CellAt(root) || Bank(pt)<5 || NearPortal(pt) ||
                    cell.Crops.Any(f=>f.Bounds.Grow(2).HasPoint(pt)) ||
                    cell.Lots.Any(l=>l.At.DistanceTo(pt)<l.Radius+2) ||
                    cell.Paths.Any(w=>pt.DistanceTo(w.Nearest(pt))<w.Width/2+2))continue;
                Vector3 Verge(int n,int s)=>Ground(Trail(n)+Vector2.Right*s*(.46f+.7f*wear+.11f*Sample(s,n)+.24f*Local(LocalSeed,Trail(n),495,6)))+Up*.062f;
                mesh.Face(Verge(y,-1),Verge(y+1,-1),Verge(y+1,1),Verge(y,1),
                    new Color("816C42").Lerp(new("AD8354"),wear),Finish.Earth,3,new Vector2(y/3f,0));
            }
        }
        DrawWoodFloor(root,cell,mesh,detail);
        if(!stands.TryGetValue(CellAt(root),out var stems))return;
        foreach(var tree in stems)
        {
            var p=tree.At;var kind=tree.Species;
            int seed=TreeSeed(p);
            float N(int n)=>Sample(seed,n);
            bool scots=kind=="Scots pine",spruce=kind=="Norway spruce",willow=kind=="White willow";
            bool pine=scots || spruce;
            float h=tree.Height,r=tree.Radius;
            float scale=Math.Clamp(h/31,.165f,1.24f);
            var foot=Ground(p)-Up*.36f;
            var bark=new Color(kind switch {
                "Silver birch"=>"D7D5BD","European beech"=>"958E7E","Scots pine"=>"995134",
                "Norway spruce"=>"62493C","English oak"=>"574736","Aspen"=>"A6A792",_=>"726653"});
            var leaves=new Color(kind switch {
                "Silver birch"=>"779239","Scots pine"=>"3B6655","Norway spruce"=>"133D34",
                "White willow"=>"709463","European beech"=>"325832","Aspen"=>"60873C",_=>"466530"})
                .Lerp(new("77934B"),.13f+.12f*N(3)).Darkened(.1f+.1f*N(5));
            if(!pine && observed?.Season=="Autumn")leaves=leaves.Lerp(new("C87628"),.65f+.23f*N(4));
            if(observed is {Snow:>5})leaves=leaves.Lerp(new("D1DADD"),.56f);
            var lift=Flat(tree.Escape);
            float bow=(pine?.023f:.059f)*h*N(141);
            var twist=Flat(Vector2.FromAngle(N(142)*3.14f));
            Vector3 StemAt(float t)=>foot+Up*(h*t)+lift*(t*t)+twist*(bow*MathF.Sin(t*MathF.PI));
            var dark=bark.Darkened(.43f);
            int sides=detail?8:5;
            Vector2 Radial(int k)=>Vector2.FromAngle(k*MathF.Tau/sides+N(115)*3);
            Vector3 Axis(int k)=>Flat(Radial(k));
            float crownBase=kind switch {
                "Scots pine"=>.59f,"Norway spruce"=>.11f,"English oak" or "White willow"=>.2f,
                "Silver birch" or "Aspen"=>.42f,_=>.33f};
            float first=Math.Clamp(crownBase+.19f*tree.Shade+.11f*N(112),.14f,.7f);
            float waist=Math.Min(.13f,1.8f/h);
            void Trunk(float a,float b,float ra,float rb)
            {
                var low=StemAt(a);var high=StemAt(b);
                for(int k=0;k<sides;k++)
                {
                    var u=Axis(k)*r;var v=Axis(k+1)*r;
                    mesh.Face(low+v*ra,low+u*ra,high+u*rb,high+v*rb,a==0?dark:bark,Finish.Oak,3,farTint:scots && a>0?new Color("D17C47"):bark);
                }
            }
            Trunk(0,waist,1.62f,1);
            Trunk(waist,first,1,.71f);
            Trunk(first,.72f,.71f,.41f);
            Trunk(.72f,.97f,.41f,.1f);
            if(detail && h>12)
                for(int k=0;k<sides;k+=2)
                {
                    var toe=Ground(p+Radial(k)*(r*(3.8f+N(30+k))));
                    var buttress=StemAt(waist*.79f)+Axis(k)*r*.73f;
                    mesh.Face(foot+Axis(k)*r*1.7f,foot+Axis(k+1)*r*1.7f,toe,buttress,dark,Finish.Oak);
                }
            bool bare=!pine && observed?.Season=="Winter";
            float breadth=kind switch {
                "Norway spruce"=>3.15f,"Silver birch" or "Aspen"=>3.3f,"Scots pine"=>4.1f,
                "English oak" or "White willow"=>5.65f,_=>4.65f};
            float reach=(scale+.09f*(1-scale))*breadth*(.97f+.22f*N(143))*(1-.27f*tree.Shade);
            if(spruce)
            {
                // Successive whorls narrow toward the leader. Each branch
                // carries two sloping fans and a hanging fringe of needles.
                int tiers=detail?Math.Clamp((int)(h*.25f)+4,5,13):5;
                int arms=detail?6:4;
                for(int level=0;level<tiers;level++)
                {
                    float f=level/(float)tiers;
                    float fraction=first+(.95f-first)*f;
                    float width=reach*(1.22f-f)*(.96f+.11f*N(351+level));
                    var tone=leaves.Lerp(new("517554"),f*.39f).Darkened(.12f*(1-f));
                    for(int j=0;j<arms;j++)
                    {
                        int id=level*arms+j;
                        var axis=Flat(Vector2.FromAngle(j*MathF.Tau/arms+level*2.4f+N(385+id)*.23f+N(8)*3));
                        float radius=width*(1+.2f*N(503+id)+.22f*axis.Dot(lift.Normalized()));
                        var start=StemAt(fraction+.016f*N(623+id));
                        var elbow=start+axis*radius*.52f-Up*radius*(.19f+.1f*N(723+id));
                        var tip=elbow+axis*radius*.55f+Up*radius*.08f;
                        var side=axis.Cross(Up)*radius*(detail?.47f:.81f);
                        var sag=Up*radius*.27f;
                        mesh.Face(start,elbow-side-sag,tip,elbow,tone,farTint:tone.Lightened(.07f));
                        mesh.Face(start,elbow,tip,elbow+side-sag,tone,farTint:tone.Lightened(.05f));
                        if(!detail)continue;
                        var cross=side*1.19f;
                        var drop=(axis*.41f-Up*.42f)*radius;
                        var mid=elbow+axis*radius*.16f;
                        mesh.Face(mid-cross-drop,mid+cross-drop,mid+cross+drop,mid-cross+drop,
                            tone.Lightened(.08f),Finish.Foliage,radius*1.14f);
                    }
                }
            }
            int limbs=spruce?0:detail?(pine?13:8+(int)(2.9f*N(140))):4;
            for(int k=0;k<limbs;k++)
            {
                var dir=Flat(Vector2.FromAngle(k*2.4f+N(8)*3+.41f*N(121+k)));
                float progress=(k+.45f*N(k+25))/limbs;
                float t=first+(.87f-first)*progress;
                float space=1+.38f*dir.Dot(lift.Normalized())+.24f*N(260+k);
                float arm=reach*space*(1-.23f*progress);
                var joint=StemAt(t)+dir*arm*.49f+Up*(scots?.12f:.48f)*arm;
                var tip=joint+dir*arm*.51f+Up*arm*(willow?-.41f:scots?.17f:.31f+.23f*N(k+43));
                mesh.Beam(StemAt(t),joint,r*.32f,bark);
                mesh.Beam(joint,tip,r*.19f,bark);
                if(bare)continue;
                float size=reach*(.49f+.14f*N(k+81));
                var tint=leaves.Lightened(.12f*progress).Darkened(.12f*(1-progress));
                if(!detail || !willow)
                    mesh.Crown(tip,size*(detail?.47f:1.42f),size*(scots?.59f:1.12f),tint,5);
                if(!detail)continue;
                for(int n=0;n<4;n++)
                {
                    var outward=Flat(Vector2.FromAngle(n*1.57f+N(k+144)*3));
                    var u=outward.Cross(Up)*size;
                    var v=willow?Up*size*1.39f:(outward*.77f+Up*(.54f+.24f*N(k+56))).Normalized()*size;
                    var centre=tip+outward*size*.73f+Up*size*(willow?-.87f:.26f);
                    mesh.Face(centre-u-v,centre+u-v,centre+u+v,centre-u+v,tint.Lightened(.12f),Finish.Foliage,2*size);
                }
            }
            if(!bare)
            {
                var top=StemAt(.91f);
                if(!willow || !detail)mesh.Crown(top,reach*(spruce?.24f:scots?.79f:.58f),h*(spruce?.14f:scots?.06f:.086f),leaves);
                if(detail)
                    for(int n=0;n<3;n++)
                    {
                        var extent=reach*(spruce?.47f:.95f);
                        var u=Axis(n)*extent;var v=Up*extent;
                        mesh.Face(top-u-v,top+u-v,top+u+v,top-u+v,leaves.Lightened(.09f),Finish.Foliage,2*extent);
                    }
            }
            if(detail)
            {
                cell.Plants.Add((foot+Up*3,kind,true));
                // Low fern fronds and mossy boulders around the buttress roots.
                var basePt=Ground(p+Radial(2)*(1.15f+.61f*N(96)));
                if(h>10 && N(70)>.62f)mesh.Crown(basePt,.72f,.45f,new("687746"),6,Finish.Bedrock);
                if(N(71)>.16f+tree.Site.Use*.86f && observed?.Season!="Winter")
                {
                    var glow=basePt+Up*(1.55f+N(72))+Axis(1)*N(73)*1.5f;
                    var u=Up*.17f;
                    foreach(var side in new[]{Vector3.Right*.17f,Vector3.Back*.17f})
                        mesh.Face(glow-side-u,glow+side-u,glow+side+u,glow-side+u,Colors.White,Finish.Mote,.34f);
                }
                // Clusters of lower foliage follow light and soil, not every trunk.
                if(observed?.Season!="Winter" && N(236)>-.31f+tree.Site.Use*1.34f && h>7)
                {
                    for(int j=0;j<7;j++)
                    {
                        var at=p+Radial(j)*(2.25f+1.35f*N(540+j));
                        var baseSpray=Ground(at);
                        float height=(.47f+.21f*N(510+j))*(.68f+.79f*tree.Site.Water);
                        var tint=new Color("668E49").Lerp(new("385A38"),tree.Shade);
                        for(int a=0;a<3;a++)
                        {
                            var u=Axis(j+a)*height;
                            var v=(Up*.73f+Axis(j+a+2)*.68f).Normalized()*height;
                            var centre=baseSpray+Up*height*.51f;
                            mesh.Face(centre-u-v,centre+u-v,centre+u+v,centre-u+v,
                                tint.Darkened(.06f*a),Finish.Foliage,2*height);
                        }
                    }
                }
                if(observed?.Season!="Winter" && N(99)>-.45f+tree.Site.Use*1.35f)
                    Fronds(mesh,basePt,seed,tree.Site);
            }
            cell.Trunks.Add(p);
            cell.Girth[p]=r;
        }
    }
}
