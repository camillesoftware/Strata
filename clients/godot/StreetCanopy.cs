using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

internal partial class StreetWorld
{
    private sealed record Stem(Vector2 At,string Species,float Potential,float Radius,Habitat Site)
    {
        internal Vector2 Escape;
        internal float Height,Shade;
    }
    private readonly Dictionary<Vector2I,List<Stem>> stands=[];
    // A worn path varies between groves and meanders over several scales.
    private static float TrackX(Vector2 grove,float y)
    {
        int seed=unchecked((int)grove.X*107+(int)grove.Y*31);
        float Meander(float z)=>Local(seed,new(z,0),812,19)*4.5f+Local(seed,new(z,0),713,7)*.82f;
        return grove.X+Meander(y-grove.Y)-Meander(0);
    }
    private float CutPatch(Habitat site,Vector2 p)=>
        Unit((site.Use-.32f)*1.75f)*Unit(.5f+Local(LocalSeed,p,858,29)*1.55f);
    private void GrowCanopy()
    {
        // Resolve neighbours once for the entire grove, across streaming boundaries.
        // The small spatial bins accelerate queries only. No planting grid.
        var bins=new Dictionary<Vector2I,List<Stem>>();
        Vector2I Bin(Vector2 p)=>new(Mathf.FloorToInt(p.X/12),Mathf.FloorToInt(p.Y/12));
        IEnumerable<Stem> Nearby(Vector2 p)
        {
            var key=Bin(p);
            for(int a=-1;a<=1;a++)
            for(int b=-1;b<=1;b++)
                if(bins.TryGetValue(key+new Vector2I(a,b),out var trees))
                    foreach(var tree in trees)yield return tree;
        }
        bool ClearSoil(Vector2 p,Vector2 grove)
        {
            if(Bank(p)<5 || NearPortal(p) || NearWood(p,.55f) || InBounds(p)!=p || Math.Abs(p.Y-grove.Y)<88 && Math.Abs(p.X-TrackX(grove,p.Y))<1.82f)return false;
            return !cells.TryGetValue(CellAt(p),out var cell) || !(cell.Lots.Any(l=>l.At.DistanceTo(p)<l.Radius+6) ||
                cell.Boundaries.Any(b=>b.Nearest(p).DistanceTo(p)<1.5f) || cell.Crops.Any(c=>c.Bounds.Grow(1).HasPoint(p)) ||
                cell.Paths.Any(w=>w.Nearest(p).DistanceTo(p)<w.Width/2+3));
        }
        void Plant(Stem tree)
        {
            if(!bins.TryGetValue(Bin(tree.At),out var bucket))bins.Add(Bin(tree.At),bucket=[]);
            bucket.Add(tree);
            if(!stands.TryGetValue(CellAt(tree.At),out var list))stands.Add(CellAt(tree.At),list=[]);
            list.Add(tree);
        }
        foreach(var grove in groves)
        {
            var random=new Random(TreeSeed(grove)^0x347317);
            for(int j=0;j<4250;j++)
            {
                var p=grove+Vector2.FromAngle(random.NextSingle()*MathF.Tau)*MathF.Sqrt(random.NextSingle())*190;
                int seed=TreeSeed(p);
                float depth=WoodDepth(p);
                if(depth<=0 || (Sample(seed,0)+1)*.5f>depth || !ClearSoil(p,grove))continue;
                int ward=PlantWard(p);
                if(ward<0)continue;
                var site=SiteAt(p,ward);
                float cut=CutPatch(site,p);
                float gap=Local(LocalSeed,p,843,19);
                float age=(1+Sample(seed,151))*.5f;
                if(gap>.46f && age>.34f)continue;
                if((1+Sample(seed,156))*.5f<cut*.8f+site.Use*.18f)
                {
                    if(age>.48f && Sample(seed,157)>.18f && !Nearby(p).Any(t=>t.At.DistanceTo(p)<2))
                        LeaveWood(p,p,WoodKind.Stool,.13f+.11f*age);
                    continue;
                }
                age*=1-.31f*site.Use-.23f*cut;
                float space=.85f+age*1.64f;
                if(Nearby(p).Any(t=>t.At.DistanceTo(p)<space+.76f+t.Radius*3))continue;
                float light=Unit(.27f+.57f*(1-depth)+gap*.52f+site.Use*.35f+site.Heath*.29f+cut*.5f);
                if(Establish(p,ward,site,light) is not {} species)continue;
                float top=species switch{"Apple"=>13,"White willow"=>23,"Silver birch" or "Aspen"=>29,
                    "Scots pine"=>36,"Norway spruce"=>45,"English oak"=>35,_=>42};
                float growth=.8f+.17f*site.Rich+.09f*site.Water+(species=="Scots pine"?.12f*site.Heath:0);
                float height=3+(top-3)*growth*MathF.Pow(age,.77f);
                float girth=species switch{"English oak"=>1.36f,"Silver birch" or "Aspen"=>.72f,_=>1};
                Plant(new Stem(p,species,height,.052f+height*girth*(.0115f+.0038f*Sample(seed,2)),site));
            }
            if(habitats[grove].Use>.63f && GladeOpening(grove)<.5f)
            {
                for(int offset=5;offset<72;offset+=19+(int)(10*Sample(TreeSeed(grove),offset)))
                {
                    float y=grove.Y-offset;
                    var pile=new Vector2(TrackX(grove,y)+(offset%2==1?2.9f:-2.9f),y);
                    if(ClearSoil(pile,grove) && !Nearby(pile).Any(t=>t.At.DistanceTo(pile)<1.7f))
                    {
                        LeaveWood(pile,pile,WoodKind.Stack,.51f);
                        break;
                    }
                }
            }
            // Retained deadwood. A snag stands clear of living trees, a fallen
            // bole lies low enough to step over and never spans the trail.
            for(int n=0;n<570;n++)
            {
                var p=grove+Vector2.FromAngle(random.NextSingle()*MathF.Tau)*MathF.Sqrt(random.NextSingle())*154;
                int seed=TreeSeed(p),ward=PlantWard(p);
                if(ward<0 || WoodDepth(p)<.44f || !ClearSoil(p,grove))continue;
                float use=SiteAt(p,ward).Use;
                if((1+Sample(seed,918))*.5f>MathF.Pow(1-use,2) || Nearby(p).Any(t=>t.At.DistanceTo(p)<1.24f))continue;
                if(Sample(seed,921)>.67f)LeaveWood(p,p,WoodKind.Snag,.21f+.09f*Sample(seed,922));
                else
                {
                    var end=p+Vector2.FromAngle(Sample(seed,920)*MathF.PI)*(3.6f+1.9f*Sample(seed,921));
                    if(!ClearSoil(end,grove) || !ClearSoil(p.Lerp(end,.5f),grove) ||
                       Nearby(p).Any(t=>Geometry2D.GetClosestPointToSegment(t.At,p,end).DistanceTo(t.At)<t.Radius+.16f))continue;
                    LeaveWood(p,end,WoodKind.Log,.134f+.046f*Sample(seed,919));
                }
            }
            // New cohorts establish in patches where mature crowns have left a gap.
            for(int n=0;n<185;n++)
            {
                var p=grove+Vector2.FromAngle(random.NextSingle()*MathF.Tau)*MathF.Sqrt(random.NextSingle())*128;
                if(WoodDepth(p)<.25f)continue;
                float shade=Nearby(p).Where(t=>t.Potential>14).Sum(t=>Unit(1-t.At.DistanceTo(p)/9)*t.Radius);
                float light=1/(1+3*shade);
                if(random.NextSingle()>light+.16f)continue;
                for(int j=0;j<9;j++)
                {
                    var at=p+Vector2.FromAngle(random.NextSingle()*MathF.Tau)*random.NextSingle()*5;
                    if(!ClearSoil(at,grove) || Nearby(at).Any(t=>t.At.DistanceTo(at)<1.1f+t.Radius*2))continue;
                    int ward=PlantWard(at);
                    if(ward<0 || WoodDepth(at)<.2f)continue;
                    var site=SiteAt(at,ward);
                    if(random.NextSingle()<site.Use*.67f || Establish(at,ward,site,light) is not {} seedling)continue;
                    Plant(new Stem(at,seedling,1.85f+random.NextSingle()*5.65f,.033f+random.NextSingle()*.052f,site));
                }
            }
        }
        foreach(var tree in stands.Values.SelectMany(s=>s))
        {
            Vector2 pressure=default;
            float shade=0;
            foreach(var other in Nearby(tree.At))
            {
                var delta=tree.At-other.At;
                float distance=delta.Length();
                if(distance<=0 || distance>=12)continue;
                float weight=other.Radius*other.Radius*(12-distance)/distance*
                    Math.Clamp(other.Potential/tree.Potential,.12f,1.65f);
                pressure+=delta/distance*weight;
                shade+=weight;
            }
            tree.Shade=shade/(shade+.85f);
            float sensitivity=tree.Species switch {
                "Norway spruce" or "European beech"=>.31f,"Silver birch" or "Scots pine" or "Aspen"=>.68f,_=>.51f};
            tree.Height=tree.Potential*(1-sensitivity*tree.Shade*Unit(1-tree.Potential/42));
            tree.Escape=pressure.Normalized()*MathF.Min(tree.Height*.19f,4f*pressure.Length()/(pressure.Length()+.23f));
        }
        floorBins.Clear();
        NameWoods();
    }
}
