using Godot;
using System;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using Strata.Simulation.Millennium;
using static SurveyChecks;

public partial class SurveyView
{
    private async Task CheckClimate(string folder)
    {
        Directory.CreateDirectory(folder);
        async Task Capture(string name)
        {
            if(DisplayServer.GetName()=="headless")return;
            for(int i=0;i<5;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=GetViewport().GetTexture().GetImage();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),image.SavePngToBuffer());
        }
        var h=em.History;
        Require(h.ClimateEnabled && h.CompletedYears==1000 && em.Layer==10 && em.WeatherDays.Length==360,"Missing climate");
        await Capture("Climate");
        using(var csv=new StreamWriter(Path.Combine(folder,"Climate.csv")))
        {
            csv.WriteLine("City,Year,MeanC,AnomalyC,CoolingC,PrecipitationMm,FrostRiskDays,IceDays,GrowingDays,DryDays,DroughtYears,ThunderDays,HailDays,FloodDays,PeakFlow,GlacierMm,ForestFactor,CropIndex,HayIndex,Harvest,HousingLost,Residents,Events");
            foreach(var y in h.Years)
            for(int i=0;i<EmpireHistory.Count;i++)
            {
                var row=y.Cities[i];var c=row.Climate!;
                csv.WriteLine(FormattableString.Invariant($"{h.Sites[i].Name},{y.Year},{c.Mean:F3},{c.Anomaly:F3},{c.Aerosol:F3},{c.Precipitation:F2},{c.Frost},{c.IceDays},{c.GrowingDays},{c.DryDays},{c.Closing.DroughtYears},{c.ThunderDays},{c.HailDays},{c.FloodDays},{c.PeakFlow:F2},{c.Closing.Glacier:F2},{c.Closing.Forest:F4},{c.CropIndex},{c.HayIndex},{y.Land[i].Harvest},{row.Damage},{row.Next},{c.Events.ToString().Replace(", "," | ")}"));
            }
        }
        using(var csv=new StreamWriter(Path.Combine(folder,"Skelwick-Y100.csv")))
        {
            csv.WriteLine("Day,Hour,Season,TempC,PrecipitationMm,Cloud,Humidity,WindKph,WindFromDeg,PressureHpa,Sky,SoilMm,SnowWaterMm,RiverIceCm,OutflowMm,Events");
            foreach(var d in em.WeatherDays)
            for(int i=0;i<24;i++)
            {
                var a=d.Hours[i];
                csv.WriteLine(FormattableString.Invariant($"{d.Day},{i},{d.Season},{a.Temperature:F3},{a.Mm:F5},{a.Cloud:F2},{a.Humidity:F1},{a.WindKph:F1},{a.Direction:F1},{a.Pressure:F1},{a.Sky},{d.Soil:F1},{d.Snow:F1},{d.Ice:F1},{d.Flow:F2},{a.Events.ToString().Replace(", "," | ")}"));
            }
        }
        foreach(var hazard in new[]{Hazard.Tsunami,Hazard.Eruption,Hazard.Quake,Hazard.Drought,Hazard.Hail})
        {
            SeekWeather(Array.IndexOf(weatherFlags,hazard)+1);
            Require(em.WeatherDays[em.WeatherDate-1].Hours[em.WeatherTime].Events.HasFlag(hazard),"Missing "+hazard);
            await Capture(hazard.ToString());
        }
        PickTown(6);SeekEmpire(100);
        foreach(string kind in new[]{"Snow","Hail","Clear"})
        {
            var candidates=em.WeatherDays.SelectMany(d=>Enumerable.Range(8,9).Select(hour=>(Day:d,Hour:hour,Air:d.Hours[hour])))
                .Where(p=>p.Air.Sky==kind);
            if(kind=="Hail" && !candidates.Any())
            {
                SeekWeather(Array.IndexOf(weatherFlags,Hazard.Hail)+1);
            }
            else
            {
                var p=candidates.OrderByDescending(p=>kind=="Snow"?p.Day.Snow+p.Air.Mm:kind=="Clear"?p.Air.Temperature:p.Air.Mm).First();
                SelectWeather(p.Day.Day,p.Hour);
            }
            var current=em.WeatherDays[em.WeatherDate-1].Hours[em.WeatherTime];
            var scene=EnterStreet(false,true);
            await Capture(kind+"Street");
            if(kind=="Clear")
            {
                scene.CheckFieldGates();
                for(int i=1;i<=3;i++)
                {
                    scene.CountryRoad();
                    await Capture("Field"+i);
                }
            }
            await scene.CheckObservedHour(current,kind=="Clear"?Capture:null);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            Require(Visible && em.Layer==10 && em.WeatherDate==scene.SurveyDay && em.WeatherTime==scene.SurveyHour,"Lost selected date");
            if(kind=="Clear")
            {
                var saved=em.Location;
                SelectWeather(em.WeatherDate+1,(em.WeatherTime+3)%24);
                visitWeather.EmitSignal(BaseButton.SignalName.Pressed);
                var next=GetTree().Root.GetChild<StreetWorld>(-1);
                Require(next.Location==saved && next.SurveyDay==em.WeatherDate && next.CurrentHour==em.WeatherTime,
                    "Visit in 3D lost the location or time");
                next.BackToMapTest();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                GD.Print("CLIMATE_RETURN_OK day, hour, location");
            }
        }
        GD.Print("CLIMATE_PREVIEW_OK 24000 valley years, 8640 hours, events and street visits");
    }
}

internal partial class StreetWorld
{
    internal void CheckDirections()
    {
        Require(life!=null && walkers.Count>0,"Missing households");
        foreach(var walker in walkers.Where(w=>w.Day!.Age>=18 && w.Member.Job!=Occupation.Butcher))
        {
            subject=walker;OpenConversation();
            Require(chat?.Person.City!=null && butcherButton.Visible,"Missing city knowledge");
            butcherButton.EmitSignal(Button.SignalName.Pressed);
            ReceiveReply();
            Require(chat!.Turns.LastOrDefault()?.Reply.Source==CityKnowledge.Source,"Directions unavailable");
            var reply=chat.Turns[^1].Reply;
            if(reply.Destination is {Home:true} door)
            {
                Require(directions?.Door==door && properties[door].Residents.Any(r=>r.Job==Occupation.Butcher &&
                    plan.Year-r.Born>=18),"Wrong destination");
                GD.Print($"CITY_DIRECTIONS_OK {CityName} · {walker.Member.Name} · {reply.Text}");
                CloseConversation();
                return;
            }
            CloseConversation();
        }
        throw new InvalidOperationException("Nobody could direct me to a butcher");
    }
    private async Task CheckResidents(Func<string,Task> capture)
    {
        NextDate(8);
        MeetPeople();
        var w=subject!;
        Require(showPeople && w.Moving && w.Body.Visible,"No traveller at opening");
        var at=w.Body.Position;
        TickPeople(.35f);
        Require(at.DistanceTo(w.Body.Position)>.03f,"Frozen traveller");
        var aim=eye.UnprojectPosition(w.Body.Position+Vector3.Up*.9f);
        void ClickAt(Vector2 at)
        {
            foreach(bool press in new[]{true,false})
                Require(HandleStreetInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Position=at,Pressed=press}),
                    "Mouse click was not delivered");
        }
        ClickAt(aim);
        Require(subject==w && talkPanel!=null && chat?.Person.Name==w.Member.Name,"Street click opened wrong resident");
        CloseConversation();
        await capture("Resident");
        Require(ResidentKey(Key.Q) && showCharacter && w.Day!.Character.Roots.City==plan.City,"Character panel");
        Require(ResidentKey(Key.Y) && question==1 && subject==w,"Sample question");
        await capture("Character");
        Require(ResidentKey(Key.Y) && ResidentKey(Key.Y) && question==3 &&
            !string.IsNullOrWhiteSpace(w.Day!.Character.Answer(question,w.Day.Age)),"Free hour prompt");
        Require(ResidentKey(Key.Y) && question==0,"Question wrap");
        Require(ResidentKey(Key.Q) && !showCharacter,"Return to schedule");
        Require(peopleActions.All(b=>b.Visible && hud.GetRect().HasPoint(b.Position)),"Offscreen people controls");
        Require(ResidentKey(Key.Enter) && talkPanel!=null && chat?.Person.Name==w.Member.Name,"Wrong conversation");
        Require(!HandleStreetInput(new InputEventKey{Pressed=true,Keycode=Key.W}) && held.Count==0,"Walking while typing");
        if(System.Environment.GetEnvironmentVariable("STRATA_CHECK_DIALOGUE")=="1")
        {
            async Task CheckTurn(string text,Gesture action=Gesture.Talk)
            {
                int count=chat!.Turns.Count;
                if(action==Gesture.Talk)Ask(text);else Interact(action);
                while(pendingReply is {IsCompleted:false})await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                ReceiveReply();
                Require(chat!.Turns.Count==count+1 && chat.Turns[^1].Reply.Source==Conversation.Model,"Local reply unavailable: "+talkStatus.Text);
            }
            Interact(Gesture.Insult);StopReply();
            Require(chat!.Social!.Resentment==0 && chat.Turns.Count==0,"Cancelled insult took effect");
            await CheckTurn("Where are you going?");
            await capture("StreetTalk");
            LoadArchive();
            Require(chat!.Person.Name=="Isen Quill" && chat.Turns.Count==0,"Archive conversation isolation");
            await CheckTurn("What would you do with a free hour?");
            await CheckTurn("Who do you share your home with?");
            Require(chat.Turns[^1].Reply.Text.Contains("Bess") && !chat.Turns[^1].Reply.Text.Contains("Edric"),
                "Confused household members with guests");
            await capture("AlderwickTalk");
            Ask("What did you do yesterday?");StopReply();
            Require(pendingReply==null && chat.Turns.Count==2,"Cancel dialogue");
            await CheckTurn("",Gesture.Promise);
            Require(chat.Social?.Promise==VisitPromise.Tomorrow && promiseButton.Disabled,"No visit scheduled");
            whichDay.Text="181";LoadArchive();
            Require(chat.Social?.Promise==VisitPromise.Due && !promiseButton.Disabled,"Not due tomorrow");
            await CheckTurn("",Gesture.Return);
            await CheckTurn("",Gesture.Thank);
            LoadArchive();
            Require(chat.Social?.Promise==VisitPromise.Kept && chat.Turns.Count==5 && thankButton.Disabled,"Lost promise or chat");
            await capture("Relationships");
            await CheckTurn("Did I keep my promise?");
            GD.Print("LOCAL_MEMORY_OK "+chat.Turns[^1].Reply.Text);
            whichDay.Text="180";LoadArchive();
            Require(chat.Social?.Promise==VisitPromise.Tomorrow && chat.Turns.Count==3 && insultButton.Disabled,"Leaked later visit");
            GD.Print("SOCIAL_OK promise, return, reload, date isolation");
            GD.Print("DIALOGUE_OK street, archive, follow-up, cancellation");
        }
        Require(HandleStreetInput(new InputEventKey{Pressed=true,Keycode=Key.Escape}) && talkPanel==null,"Close conversation");
        if(System.Environment.GetEnvironmentVariable("STRATA_CHECK_DIALOGUE")=="1")
        {
            Require(ResidentKey(Key.Enter) && chat?.Turns.Count==1 && chat.Person.Name==w.Member.Name,
                "Lost the street exchange after reopening");
            CloseConversation();
        }
        Require(ResidentKey(Key.Y) && w.Moving,"Cannot seek next journey");
        ShowDetails(homeLots.First(l=>l.Door==w.Address));DoorAction();
        Require(inside!=null && visitingFamily==w.House && !household[w.Day!.Index].Body.Visible,
            "Resident in two places");
        await capture("Household");
        ExitHouse();
        var visits=walkers.SelectMany(v=>v.Day!.Agenda.Where(e=>e.Action==Duty.Visit).Select(e=>(Guest:v,Entry:e)));
        bool found=false;
        foreach(var visit in visits)
        {
            var host=homeLots.First(l=>l.Door==visit.Entry.Trip!.Door);
            memberIndex=0;
            clock=(visit.Entry.Start+1)/60f;
            ShowDetails(host);DoorAction();
            if(inside!=null && visit.Guest.Body.Visible)
            {
                Require(visitingFamily==visit.Guest.House!.Neighbour,"Wrong host");
                found=true;
                GD.Print($"VISITOR_OK {visit.Guest.Member.Name} visiting {visitingFamily!.Title.Owner}");
                await capture("Neighbour");
                var guest=visit.Guest;
                var before=eye.Rotation;
                eye.LookAt(guest.Body.Position+Vector3.Up*.92f);
                ClickAt(eye.UnprojectPosition(guest.Body.Position+Vector3.Up*.92f));
                Require(chat?.Person.Social?.Key==SocialIdentity.StreetKey(guest.House!,guest.Day!),"Visitor mistaken for host");
                CloseConversation();
                var hostIndex=household.FindIndex(m=>m.Body.Visible);
                if(hostIndex>=0)
                {
                    var body=household[hostIndex].Body;
                    eye.LookAt(body.Position+Vector3.Up*.92f*body.Scale.Y);
                    ClickAt(eye.UnprojectPosition(body.Position+Vector3.Up*.92f*body.Scale.Y));
                    Require(chat?.Person.Social?.Key==SocialIdentity.StreetKey(visitingFamily!,visitingFamily!.Members[hostIndex]),
                        "Wrong indoor resident");
                    CloseConversation();
                }
                eye.Rotation=before;
                Panel(true);
                GD.Print($"CLICK_TALK_OK street, guest, household index {hostIndex}");
            }
            ExitHouse();
            if(found)break;
        }
        Require(found,"No guest reached a neighbour's home");
        int d=SurveyDay;
        var stock=w.House!.Food;
        Require(ResidentKey(Key.X) && SurveyDay==d+1 && w.House.OpeningFood==stock &&
            life!.Day==SurveyDay && observed!.Day==SurveyDay,"Lost state across days");
        Require(ResidentKey(Key.O) && subject!=w && ResidentKey(Key.I) && !showPeople,"Resident controls");
        GD.Print("RESIDENTS_OK journey, household, next day and inspection");
    }
    internal void CheckFieldGates()
    {
        Require(fields.Count>0,"No cultivated fields");
        foreach(var f in fields)
        {
            Require(f.Rows.Length>=3 && Clear(V(f.Parcel.Gate)),"Missing rows or blocked entrance "+f.Plot);
            foreach(var side in f.Sides)
                Require(f.Blocks((side.A+side.B)/2)==(f.Parcel.Border!=FieldBorder.Earth),"Field barrier mismatch");
        }
        foreach(var path in plan.Ways.Where(e=>e.Road==WalkingPlan.FarmRoad))
        {
            var a=V(path.A);var b=V(path.B);var side=(b-a).Normalized().Orthogonal()*.9f;
            int n=(int)Math.Ceiling(a.DistanceTo(b));
            for(int i=0;i<=n;i++)
            {
                var q=a.Lerp(b,i/(float)n);
                Require(Clear(q) && Clear(q-side) && Clear(q+side),$"Blocked farm track {path.Site} {q}");
            }
        }
        GD.Print($"GATES_OK {fields.Count} accessible, {plan.UnservedPlots} fallow, "+
            string.Join(", ",fields.GroupBy(f=>f.Parcel.Border).Select(g=>$"{g.Count()} {g.Key}")));
    }
    internal async Task CheckObservedHour(WeatherHour target,Func<string,Task>? capture)
    {
        Require(observed!=null && observed.Hours[(int)clock]==target && rain.Visible==(target.Mm>0 || target.Events.HasFlag(Hazard.Ashfall)),"Street weather mismatch");
        WeatherTick(3.5f);
        GD.Print($"STREET_WEATHER {CityName} D{SurveyDay} H{airHour} {target.Sky}");
        if(capture!=null)await CheckResidents(capture);
        HandleStreetInput(new InputEventKey{Pressed=true,Keycode=Key.R});
    }
}
