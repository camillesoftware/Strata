using System;
using System.IO;
using System.Linq;
using Godot;
using static SurveyChecks;
internal partial class StreetWorld
{
    internal async System.Threading.Tasks.Task CheckArt(string folder)
    {
        Directory.CreateDirectory(folder);
        async System.Threading.Tasks.Task Save(string name)
        {
            if(DisplayServer.GetName()=="headless")return;
            for(int i=0;i<4;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=GetViewport().GetTexture().GetImage();
            File.WriteAllBytes(System.IO.Path.Combine(folder,name+".png"),image.SavePngToBuffer());
        }
        Require(works.Length==100 && venueIds.Length==12,"Wrong collection");
        CheckWindows();
        await Save("Market");
        int count=0;
        foreach(var r in works.OrderBy(w=>w.site).ThenBy(w=>Outside(w)))
        {
            VisitArt(r);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            Require(mounted.ContainsKey(r.id) && (Outside(r)?inside==null && Clear(position):
                inside?.Door.Site==r.site && layout.Free(feet.X,feet.Y,0)),"Invalid visit "+r.id);
            if(r.kind is "primer" or "badge" || r.id==works.First(w=>w.kind=="relief").id)await Save(r.kind);
            if(r.kind is "vessel" or "casket" && r.id==works.First(w=>w.kind==r.kind).id)await Save(r.kind);
            Require(ClickArt(GetViewport().GetVisibleRect().Size*.5f) && guide.Visible && works[selectedWork]==r,
                "Inspection failed "+r.id);
            if(r.kind=="primer")await Save("Reading");
            HandleStreetInput(new InputEventKey{Pressed=true,Keycode=Key.Escape});
            Require(!guide.Visible && held.Count==0,"Guide remained open");
            count++;
        }
        Require(plates.Count==100,"Missing images");
        NextArtSite();
        HandleStreetInput(new InputEventKey{Pressed=true,Keycode=Key.G});
        Require(guide.Visible,"Guide key failed");
        HandleStreetInput(new InputEventKey{Pressed=true,Keycode=Key.Enter});
        Require(!guide.Visible,"Visit did not close guide");
        int samples=0,blocked=0;
        foreach(var e in plan.Ways.Where(w=>w.Cart))
        {
            var a=V(e.A);var b=V(e.B);
            var right=(b-a).Normalized().Orthogonal();
            int steps=(int)MathF.Ceiling(a.DistanceTo(b));
            for(int i=0;i<steps;i++)
            {
                var point=a.Lerp(b,i/(float)steps);
                samples++;
                if(Clear(point) && Clear(point+right*.86f) && Clear(point-right*.86f))continue;
                if(++blocked<6)GD.Print($"CART_CONFLICT {e.Kind} road {e.Road} {point} bank {Bank(point)}");
            }
        }
        GD.Print($"ROAD_SURVEY {samples} cart samples, {blocked} blocked, {fields.Count} fields, {homeLots.Count} homes");
        Require(samples>0 && blocked==0,"Obstructed Skelwick cart road");
        ExitHouse();
        var prior=position;
        HandleStreetInput(new InputEventKey{Pressed=true,Keycode=Key.C});
        Require(prior!=position && Clear(position),"No field visit");
        await Save("CountryRoad");
        HandleStreetInput(new InputEventKey{Pressed=true,Keycode=Key.P});
        await Save("PlantGuide");
        Require(showPlants && (DisplayServer.GetName()=="headless" || plantLabelCount>0),"Missing country road plant labels");
        HandleStreetInput(new InputEventKey{Pressed=true,Keycode=Key.P});
        CountryRoad();await Save("FarmLane");
        await CheckStairWalks(Save);
        if(housesEnabled)
        {
            var population=plan.History.View(plan.City,plan.Year).People;
            for(int p=0;p<population.Length;p++)
            {
                int nextDoor=1;
                foreach(var front in homeLots.Where(l=>l.Door.Plot==p).OrderBy(l=>l.Door.First))
                {
                    Require(front.Door.First==nextDoor && front.Door.Last>=nextDoor,"Missing household in ward "+(p+1));
                    nextDoor=front.Door.Last+1;
                }
                Require(nextDoor==1+(population[p]+3)/4,"Incomplete ward "+(p+1));
            }
            Require(homeLots.Count==plan.Doors.Count(d=>d.Home) && homeLots.All(l=>l.Design.Active && l.Design.Mark is >=-1 and <=2 &&
                layouts.ContainsKey(l.Door) && l.Design.Ward==l.Door.Plot+1),"Unexpected house survey");
            Require(homeLots.Select(l=>l.Design.Form).Distinct().Count()==4 &&
                homeLots.GroupBy(l=>l.Design.Ward).All(g=>g.Select(l=>l.Design).Distinct().Count()>1),"Missing variation");
            int last=0;
            int firstAddress=0;
            for(int i=0;i<7;i++)
            {
                HandleStreetInput(new InputEventKey{Pressed=true,Keycode=Key.B});
                Require(inspected is {} home && home.Design.Ward>last && Clear(position),"House tour "+i);
                last=inspected!.Value.Design.Ward;
                if(i==0)firstAddress=inspected.Value.Door.First;
                await Save($"House-{last}");
                DoorAction();
                Require(inside?.Design.Ward==last && !streetArt.Visible,"House entry "+last);
                DoorAction();
                Require(inside==null && streetArt.Visible && Clear(position),"House exit "+last);
            }
            NextFacade();
            Require(inspected is {} next && next.Design.Ward==73 && next.Door.First!=firstAddress,"Repeated tour address");
            GD.Print($"SKELWICK_HOUSES_OK {homeLots.Count} homes, {homeLots.Count(l=>l.Design.Mark>=0)} marked, "+
                string.Join(", ",homeLots.GroupBy(l=>l.Design.Form).Select(g=>$"{g.Key} {g.Count()}")));
        }
        if(DisplayServer.GetName()!="headless")await CheckArrangement(Save);
        GD.Print($"SKELWICK_ART_OK {count} views, {venueIds.Length} locations");
    }
}
