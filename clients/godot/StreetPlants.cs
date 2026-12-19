using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using Strata.Simulation.Millennium;
using static TownMesh;

internal partial class StreetWorld
{
    private enum Habit { Spreading, Upright, Conifer, Weeping }
    private int TreeSeed(Vector2 place)=>unchecked(LocalSeed^(int)(place.X*32)*73856093^(int)(place.Y*32)*19349663);
    private readonly Dictionary<Vector2I,List<int>> plantWards=[];
    private Vector2[][] plantBounds=[];
    private readonly List<(string Name,double[] Density)> treeMaps=[],flowerMaps=[];
    private void PreparePlants()
    {
        for(int i=0;i<WildlifeYear.Species.Count;i++)
        {
            var profile=WildlifeYear.Species[i];
            if(profile.Group is not (SpeciesGroup.Trees or SpeciesGroup.Flowers))continue;
            var maps=profile.Group==SpeciesGroup.Trees?treeMaps:flowerMaps;
            maps.Add((profile.Name,plan.History.WildlifeMap(plan.City,plan.Year,i)));
        }
        plantBounds=valley.Wards.Select(w=>w.Outline.Select(V).ToArray()).ToArray();
        for(int p=0;p<plantBounds.Length;p++)
        {
            var poly=plantBounds[p];
            var lo=CellAt(new(poly.Min(v=>v.X),poly.Min(v=>v.Y)));
            var hi=CellAt(new(poly.Max(v=>v.X),poly.Max(v=>v.Y)));
            for(int x=lo.X;x<=hi.X;x++)
            for(int y=lo.Y;y<=hi.Y;y++)
            {
                var key=new Vector2I(x,y);
                if(!plantWards.TryGetValue(key,out var wards))plantWards[key]=wards=[];
                wards.Add(p);
            }
        }
    }

    // Keep the same species and position when a streamed cell changes detail.
    // Sample a limited set of representatives, clustered by species locally.
    private string? PlantAt(Vector2 place,bool tree)
    {
        var maps=tree?treeMaps:flowerMaps;
        int p=PlantWard(place);
        if(p<0)return null;
        int seed=TreeSeed(place);
        Span<double> weights=stackalloc double[maps.Count];
        double total=0,abundance=0;
        for(int i=0;i<maps.Count;i++)
        {
            double density=maps[i].Density[p];
            double patch=Local(LocalSeed,place,(tree?100:140)+i,tree?48:9);
            weights[i]=density*Math.Exp(patch*(tree?3:4));
            abundance+=density;total+=weights[i];
        }
        if(total<=0 || ((Sample(seed,117)+1)*.5>Math.Min(1,Math.Sqrt(abundance/(tree?13500:520000)))))return null;
        double pick=total*(Sample(seed,118)+1)*.5;
        for(int i=0;i<weights.Length;i++)
            if((pick-=weights[i])<0)return maps[i].Name;
        return null;
    }

    private static Habit Form(string? name)=>name switch {
        "Scots pine" or "Norway spruce"=>Habit.Conifer,
        "Silver birch" or "Aspen" or "Common ash"=>Habit.Upright,
        "White willow"=>Habit.Weeping,
        _=>Habit.Spreading};
    private Habit TreeHabit(Vector2 place)=>Form(PlantAt(place,true));

    private Vector3 Wildflower(TownMesh mesh,Vector2 place,Vector3 foot,float grass,string name)
    {
        int seed=TreeSeed(place);
        var (tone,height,radius,petals)=name switch {
            "Bluebell"=>("766BDE",.36f,.044f,0),
            "Lavender"=>("AE88DA",.53f,.032f,0),
            "Wood anemone"=>("FFF2E9",.23f,.059f,6),
            "Corn poppy"=>("E3462F",.54f,.077f,4),
            "Cornflower"=>("4E76D3",.50f,.053f,8),
            "Yellow flag iris"=>("F0C82E",.74f,.092f,3),
            "Meadow buttercup"=>("FFD039",.38f,.043f,5),
            "Chamomile"=>("FFFAE5",.32f,.051f,8),
            "Yarrow"=>("F5DCC6",.48f,.041f,0),
            _=>("FFEBDD",.21f,.038f,0)};
        var ink=new Color(tone).Darkened(.055f+.05f*Sample(seed,77));
        var stem=new Color("527234");
        var side=Flat(Vector2.FromAngle(Sample(seed,78)*MathF.PI));
        var dir=side.Cross(Up);
        var tip=foot+Up*(Math.Max(grass+.05f,height)*(1+.16f*Sample(seed,79)))+dir*.06f;
        mesh.Face(foot-side*.008f,foot+side*.008f,tip+side*.005f,tip-side*.005f,stem);
        mesh.Face(foot-dir*.008f,foot+dir*.008f,tip+dir*.005f,tip-dir*.005f,stem);
        for(int j=-1;j<=1;j+=2)
        {
            var node=foot.Lerp(tip,.37f+.12f*j);
            var end=node+side*(.084f*j)+Up*.065f;
            mesh.Face(node-dir*.018f,node+dir*.018f,end,end,stem.Lightened(.12f));
        }
        if(petals==0)
        {
            if(name=="White clover"){mesh.Crown(tip,radius,radius,ink,6);return tip;}
            for(int k=0;k<4;k++)
            {
                var offset=Flat(Vector2.FromAngle(k*2.4f))*radius;
                var centre=name=="Yarrow"?tip+offset:tip+offset*.65f-Up*(k*.034f);
                mesh.Crown(centre,radius*.73f,radius,ink,4);
            }
            return tip;
        }
        for(int j=0;j<petals;j++)
        {
            var outward=side.Rotated(Up,MathF.Tau*j/petals);
            var cross=outward.Cross(Up)*radius*Math.Min(.72f,3.1f/petals);
            var end=tip+outward*radius+Up*radius*(name=="Corn poppy"?.68f:.29f);
            mesh.Face(tip-cross*.16f,tip+cross*.16f,end+cross,end-cross,ink);
        }
        mesh.Crown(tip+Up*.009f,radius*.32f,.014f,name=="Corn poppy"?new("3B2520"):new("EAA42C"),5);
        return tip;
    }

    private void Tree(TownMesh mesh,Vector2 place,float height,bool detail,string name)
    {
        int seed=TreeSeed(place);
        float N(int n)=>Sample(seed,n);
        var habit=Form(name);
        var foot=Ground(place);
        float shade=Math.Clamp(.5f+.51f*Local(LocalSeed,place,28,42)+.13f*N(1),0,1);
        float angle=MathF.PI*N(2),width=1+.19f*N(3);
        var bark=DarkWood.Lerp(Timber,.5f+.38f*N(4));
        if(name=="Silver birch")bark=new Color("DDD6BF").Darkened(.12f+.1f*N(4));
        if(name=="Scots pine")bark=new Color("965538");
        var (dark,light,size,breadth)=name switch {
            "Scots pine"=>("304E39","7C955F",1.25f,1.18f),
            "Norway spruce"=>("183F38","45674E",1.39f,.81f),
            "White willow"=>("4D6940","B3BC72",1.04f,1.06f),
            "Silver birch"=>("597735","B3C866",1.02f,1.34f),
            "Aspen"=>("4E6935","9DB553",1.24f,.86f),
            "Common ash"=>("3F6030","819940",1.14f,1.57f),
            "Apple"=>("415C27","89A74D",.67f,.95f),
            "Walnut"=>("405B29","76943C",.92f,1.11f),
            "European beech"=>("304F33","8EA740",1.2f,.86f),
            _=>("284932","899A2E",1.09f,1.08f)};
        var leaves=new Color(dark).Lerp(new(light),shade);
        if(observed!=null && habit!=Habit.Conifer)
        {
            if(observed.Season=="Autumn")leaves=leaves.Lerp(new Color("CA6C28").Lerp(new("EFC158"),shade),.76f);
            if(observed.Season=="Spring")leaves=leaves.Lightened(.10f);
        }
        if(observed is {Snow:>5})leaves=leaves.Lerp(new Color("D7E5EC"),.5f);
        height*=size;width*=breadth;
        bool narrow=habit==Habit.Upright,willow=habit==Habit.Weeping;
        float h=height*(narrow?1.21f:habit==Habit.Spreading?.92f:1);
        Vector3 trunk=Up*h+Flat(Vector2.FromAngle(angle))*h*(.045f+.04f*N(5));
        float girth=h*(narrow?.019f:.031f)*width;
        if(burnScar && N(166)>.78f)
        {
            var charred=new Color("40342B");
            mesh.Beam(foot-Up*.35f,foot+trunk*.56f,girth,charred);
            for(int j=0;j<3;j++)mesh.Beam(foot+trunk*(.27f+.08f*j),foot+trunk*(.48f+.09f*j)+
                Flat(Vector2.FromAngle(angle+j*2.2f))*h*.14f,girth*.35f,charred);
            return;
        }
        mesh.Beam(foot-Up*.45f,foot+trunk*.54f,girth,bark);
        mesh.Beam(foot+trunk*.51f,foot+trunk*.86f,girth*.62f,bark);
        if(habit==Habit.Conifer)
        {
            for(int tier=name=="Scots pine"?1:0;tier<4;tier++)
            {
                var centre=foot+trunk*(.35f+.153f*tier);
                float r=h*(.239f-.042f*tier)*width*(1+.09f*N(7+tier));
                var tint=leaves.Darkened(.065f*(3-tier));
                const int sides=9;
                Vector3 Tip(int i)
                {
                    i%=sides;
                    return centre+Flat(Vector2.FromAngle(angle+tier*.46f+i*MathF.Tau/sides))*r*(1+.17f*N(20+tier*10+i))
                        +Up*r*.15f*N(70+tier*10+i);
                }
                for(int i=0;i<sides;i++)
                {
                    var a=Tip(i);var b=Tip(i+1);var top=centre+trunk*(.31f-tier*.024f);
                    mesh.Face(b,a,top,top,tint,farTint:tint.Lightened(.08f));
                    mesh.Face(a,b,centre-Up*r*.18f,centre-Up*r*.18f,tint.Darkened(.25f));
                }
            }
            return;
        }
        float spread=h*width*(narrow?.117f:willow?.28f:.31f);
        if(observed?.Season!="Winter")mesh.Crown(foot+trunk*(narrow?.66f:.71f),spread*.92f,h*(narrow?.39f:.28f),leaves);
        int limbs=5+(int)(N(6)*1.8f);
        for(int i=0;i<limbs;i++)
        {
            int s=20+i*8;
            var radial=Flat(Vector2.FromAngle(angle+i*2.4f+.37f*N(s)));
            float level=.55f+.22f*i/limbs+.08f*N(s+1);
            var centre=foot+trunk*level+radial*spread*(.81f+.23f*N(s+2));
            float r=spread*(.64f+.13f*N(s+3));
            var tint=leaves.Darkened(.09f+.09f*N(s+4));
            mesh.Beam(foot+trunk*(level-.25f),centre,girth*.43f,bark);
            if(observed?.Season=="Winter")
            {
                mesh.Beam(centre,centre+radial*r+Up*h*.21f,girth*.18f,bark);
                mesh.Beam(centre,centre-radial*r*.32f+Up*h*.33f,girth*.14f,bark);
                continue;
            }
            mesh.Crown(centre,r,h*(narrow?.29f:.2f),tint,detail?7:5);
            if(detail && name=="Apple" && (observed==null || observed.Season=="Spring"))
                for(int j=0;j<4;j++)
                    mesh.Crown(centre+radial*r*.9f+Up*r*N(93+i*4+j)*.42f,.076f,.07f,new("F0C7BB"),4);
            if(willow)
            {
                var end=centre+radial*r*.66f-Up*h*(.14f+.07f*N(s+5));
                mesh.Crown(end,r*.58f,h*.24f,tint.Lightened(.05f),5);
            }
            else if(detail)
                mesh.Crown(centre+radial*r*.52f+Up*h*.09f,r*.64f,h*.106f,tint.Lightened(.064f),5);
        }
    }
}
