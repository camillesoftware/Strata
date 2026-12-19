using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using Strata.Simulation.Millennium;
using static SurveyChecks;

public partial class SurveyView
{
    private async void OpenWilds(bool check,string? folder=null)
    {
        try
        {
            var loading=new ColorRect{Color=new("0B1E21")};
            AddChild(loading);loading.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            var label=new Label{Text="S T R A T A    /    S K E L W I C K\n\nGrowing the forest and surveying the seams…",
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            loading.AddChild(label);label.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            var history=await Task.Run(()=>new EmpireHistory(7,society:new Customs(),walking:true,throughYear:100));
            Visible=false;loading.QueueFree();
            var scene=new StreetWorld();
            GetTree().Root.AddChild(scene);
            scene.Begin(history.Walks(6,100),null,null,()=>GetTree().Quit(),_=>GetTree().Quit(),check,null);
            if(!check){scene.VisitWoods();return;}
            await scene.CheckWilds(folder);
            if(folder==null)
            {
                var climate=await Task.Run(()=>new EmpireHistory(21,society:new Customs(),walking:true,climate:true,throughYear:20));
                StreetWorld.CheckForestRegions(climate);
            }
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}

internal partial class StreetWorld
{
    internal static void CheckForestRegions(EmpireHistory history)
    {
        foreach(var (city,year) in new[]{(0,1),(7,12),(23,20)})
        {
            var scene=new StreetWorld {plan=history.Walks(city,year),valley=history.Valley(city)};
            try
            {
                scene.PreparePlants();scene.Prepare(null);
                scene.SurveyWoods();scene.SurveyPortals();scene.GrowCanopy();
                var trees=scene.stands.Values.SelectMany(bucket=>bucket).ToList();
                Require(scene.groves.Count>=6 && trees.Count>500 && trees.All(t=>t.Height>0 && t.Height<=50 &&
                    !scene.NearPortal(t.At) && scene.GladeOpening(t.At)<1 && scene.Bank(t.At)>=5),"Forest habitat "+scene.CityName);
                Require(trees.Select(t=>t.Species).Distinct().Count()>=4,"Regional diversity");
                GD.Print($"REGION {scene.CityName} year={year} cool={scene.coolness:F2} rain={scene.rainBalance:F2} "+
                    $"cover={scene.canopy:F2} stands={scene.groves.Count} stems={trees.Count}");
            }
            finally {scene.Free();}
        }
        GD.Print("FOREST_REGIONS_OK");
    }
    internal async Task CheckWilds(string? folder)
    {
        async Task Shot(string name)
        {
            if(folder==null || DisplayServer.GetName()=="headless")return;
            System.IO.Directory.CreateDirectory(folder);
            for(int i=0;i<3;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=GetViewport().GetTexture().GetImage();
            Require(image.SavePng(System.IO.Path.Combine(folder,name+".png"))==Error.Ok,"Save "+name);
        }
        void Press(Key k)=>HandleStreetInput(new InputEventKey{Keycode=k,Pressed=true});
        Press(Key.F1);
        int trunks=cells.Values.SelectMany(c=>c.Trunks).Count(p=>p.DistanceTo(position)<55);
        GD.Print($"WILDS {CityName} groves={groves.Count} trunks={trunks} sites={portals.Count}");
        var forest=stands.Values.SelectMany(t=>t).ToArray();
        Require(forest.All(t=>t.Site.Water is >=0 and <=1 && t.Site.Rich is >=0 and <=1 &&
            t.Site.Use is >=0 and <=1 && GladeOpening(t.At)<1),"Habitat bounds and open glades");
        foreach(var g in groves)
        {
            var trees=forest.Where(t=>t.At.DistanceSquaredTo(g)<55*55).ToArray();
            var h=habitats[g];
            var wood=woodFloor.Values.SelectMany(b=>b).Where(t=>t.At.DistanceSquaredTo(g)<55*55).ToArray();
            int stumps=wood.Count(t=>t.Kind==WoodKind.Stool),piles=wood.Count(t=>t.Kind==WoodKind.Stack);
            GD.Print($"WOOD {groves.IndexOf(g)+1} wet={h.Water:F2} rich={h.Rich:F2} use={h.Use:F2} trees={trees.Length} dead={wood.Length-stumps-piles} cut={stumps} stacks={piles} shade={Shelter(g):F2} "+
                string.Join(" ",trees.GroupBy(t=>t.Species).OrderByDescending(c=>c.Count()).Take(3).Select(c=>$"{c.Key}={c.Count()}")));
        }
        Require(Clear(position) && WoodDepth(position)>.85f && trunks>75 && sky.AmbientLightEnergy<ambientBase*.6f,"Old forest");
        int CountWood(int i,WoodKind kind)=>woodFloor.Values.SelectMany(b=>b)
            .Count(t=>t.Kind==kind && t.At.DistanceSquaredTo(groves[i])<55*55);
        Require(CountWood(0,WoodKind.Log)>CountWood(2,WoodKind.Log)*2 && CountWood(2,WoodKind.Stool)>0,"Gathering gradient");
        Require(Shelter(groves[2])<Shelter(groves[0]),"Cut patches admit more daylight");
        var dry=new Habitat(.11f,.12f,.5f,0);
        var wet=new Habitat(.92f,.62f,.5f,0);
        Require(Preference("Scots pine",dry,.8f)>Preference("Scots pine",wet,.8f) &&
            Preference("White willow",wet,.8f)>Preference("White willow",dry,.8f) &&
            Preference("European beech",wet,.1f)>Preference("European beech",wet,.9f) &&
            Preference("Norway spruce",wet with {Cool=.9f},.4f)>Preference("Norway spruce",wet,.4f),"Niche responses");
        var nearby=stands.Values.SelectMany(t=>t).Where(t=>t.At.DistanceTo(position)<55).ToArray();
        GD.Print($"CANOPY trees={nearby.Length} low={nearby.Count(t=>t.Height<10)} high={nearby.Count(t=>t.Height>27)} height={nearby.Min(t=>t.Height):F1}..{nearby.Max(t=>t.Height):F1} displacement={nearby.Average(t=>t.Escape.Length()):F2}");
        Require(nearby.Any(t=>t.Height<10) && nearby.Any(t=>t.Height>30) && nearby.Any(t=>t.Escape.Length()>1),"Stand layers");
        foreach(var mineral in Enum.GetValues<Mineral>())
        for(int n=0;n<32;n++)
        {
            var path=TraceLode(n,mineral);
            Require(path.Length is >=37 and <=60 && path.Count(c=>c.Pillar!=0) is >=1 and <=3 && path.All(c=>c.Weakness is >=0 and <=1 && c.Roof>2.25f && Math.Min(c.Left,c.Right)>1.3f),"Cut clearance");
            foreach(var c in path.Where(c=>c.Pillar!=0))
                Require((c.Pillar>0?c.Right:c.Left)>5.55f,"Clearance behind pillar");
            Require(path.SequenceEqual(TraceLode(n,mineral)) && path.Zip(path.Skip(1)).All(pair=>Math.Abs(pair.First.X-pair.Second.X)<=.51f),"Repeatable haul route");
        }
        await Shot("Forest");
        pitch=.94f;SetEye();await Shot("Crowns");
        string[] stops=["Pines","Coppice","Clearing","WetWood","Spruce"];
        foreach(string name in stops)
        {
            Press(Key.F1);
            Require(Clear(position),"Forest landing "+name);
            if(name=="Clearing")Require(WoodDepth(position)<.1f && sky.AmbientLightEnergy>ambientBase*.9f,"Sunlit glade");
            await Shot(name);
            if(name=="Pines" || name=="Coppice" || name=="Clearing")
            {
                var g=groves[groveIndex];
                for(int step=1;step<=120;step++)
                {
                    float y=g.Y-step*.1f;
                    var next=new Vector2(TrackX(g,y),y);
                    Move(next-position);
                    Require(position.DistanceTo(next)<.16f,"Walk through "+name);
                }
            }
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        foreach(var kind in Enum.GetValues<Mineral>())
            Require(portals.Count(s=>s.Kind==kind)==(plan.History.Deposit(plan.City,kind).Size>0?1:0),"Local deposit "+kind);
        bool hauled=false;
        foreach(var portal in portals)
        {
            Press(portal.Kind==null?Key.F3:Key.F2);
            Require(Clear(position) && AtMouth()==portal && !Clear(portal.Mouth+portal.Inward*2),"Portal "+portal.Title);
            if(!hauled && portal.Kind!=null)await Shot("Entrance");
            Press(Key.F);
            Require(below==portal && !sun.Visible,"Enter "+portal.Title);
            if(portal.Kind==null)
            {
                Move(new(0,-15));SetEye();
                await Shot("Cave");
            }
            else if(!hauled && portal.Account.Extracted>0)
            {
                GD.Print($"LODE offset={cuts.Min(c=>c.X):F2}..{cuts.Max(c=>c.X):F2} width={cuts.Min(c=>c.Left+c.Right):F2}..{cuts.Max(c=>c.Left+c.Right):F2} roof={cuts.Min(c=>c.Roof):F2}..{cuts.Max(c=>c.Roof):F2}");
                await Shot("Mine");
                int chamber=Array.FindIndex(cuts,c=>c.Pillar!=0);
                int wall=cuts[chamber].Pillar;
                for(int i=0;i<10*(chamber-3)-15;i++)
                    Move(new(Track(-tunnelFeet.Y+.1f)-tunnelFeet.X,-.1f));
                yaw=-wall*.84f;SetEye();await Shot("Working");
                for(int i=0;i<30;i++)Move(new(Track(-tunnelFeet.Y+.1f)-tunnelFeet.X,-.1f));
                for(int i=0;i<30;i++)Move(new(.1f*wall,0));
                Require(tunnelFeet.DistanceTo(pillars[0])>=1.41f && Math.Abs(tunnelFeet.X-Track(chamber))>1,"Solid pillar");
                for(int i=0;i<30;i++)Move(new(-.1f*wall,0));
                // Walk the route behind the rock island, checking that the side
                // working reconnects to the main gallery without crossing rock.
                void WalkTo(Vector2 dest)
                {
                    for(int step=0;step<140 && tunnelFeet.DistanceTo(dest)>.08f;step++)
                        Move((dest-tunnelFeet).LimitLength(.085f));
                    Require(tunnelFeet.DistanceTo(dest)<.1f,"Passage behind the pillar");
                }
                var centre=pillars[0];
                WalkTo(new(Track(chamber-2),-chamber+2));
                WalkTo(centre+new Vector2(0,2));
                WalkTo(centre+new Vector2(1.78f*wall,1.15f));
                WalkTo(centre+new Vector2(1.78f*wall,-1.15f));
                WalkTo(centre+new Vector2(0,-2));
                WalkTo(new(Track(chamber+2),-chamber-2));
                GD.Print($"WORKINGS length={Travelled(FaceDepth):F1} stations={FaceDepth} pillars={pillars.Count} supports={cuts.Count(c=>c.Support)}");
                for(int i=0;i<10*(13-chamber);i++)Move(new(Track(-tunnelFeet.Y+.1f)-tunnelFeet.X,-.1f));
                yaw=Heading(-tunnelFeet.Y);SetEye();await Shot("Bend");
            }
            Move(new(130,-100));SetEye();
            Require(-tunnelFeet.Y<FaceDepth && -tunnelFeet.Y>FaceDepth-2 && Math.Abs(tunnelFeet.X-Track(-tunnelFeet.Y))<6,"Tunnel walls");
            Press(Key.E);Press(Key.E);
            bool active=portal.Kind!=null && portal.Account.Extracted>0;
            Require(portal.Loaded==active && portal.Delivered==0,"Cart loading");
            if(active && !hauled)await Shot("Haul");
            Move(new(-120,100));SetEye();
            Require(tunnelFeet.Y<0 && tunnelFeet.Y>(active?-2.5f:-1),"Entrance stop");
            Press(Key.E);Press(Key.E);
            Require(!portal.Loaded && portal.Delivered==(active?1:0),"Single unloading");
            hauled|=active;
            Press(Key.F);
            Require(below==null && sun.Visible && Clear(position),"Return to daylight");
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        Require(hauled,"At least one active mine");
        var sample=portals.First(s=>s.Kind!=null);
        foreach(var account in new[]{new MineralAccount(0,0,0,0),new MineralAccount(10,0,0,0),new MineralAccount(1,1,0,0)})
        {
            var test=new Portal(sample.Mouth,sample.Inward,sample.Kind,account);
            EnterGallery(test);
            for(int pass=0;pass<2;pass++)
            {
                Move(new(0,-100));Haul();
                Move(new(0,100));Haul();
            }
            Require(test.Delivered==account.Extracted && !test.Loaded,"Finite haul replay");
            ExitGallery();
        }
        GD.Print("WILDS_OK");
    }
}
