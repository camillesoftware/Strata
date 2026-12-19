using System;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    private Button? peopleButton;
    private Button[] peopleActions=[];
    private Walker? subject;
    private int memberIndex;
    private bool showPeople;
    private bool showCharacter;
    private int question;
    private void InstallResidentButtons()
    {
        string[] titles=["Next · O","Trip · Y","Day +1 · X","Character · Q","Talk · Enter"];
        Key[] keys=[Key.O,Key.Y,Key.X,Key.Q,Key.Enter];
        peopleActions=titles.Select((s,i)=>
        {
            var button=new Button{Text=s,FocusMode=Control.FocusModeEnum.None,Visible=false,
                MouseDefaultCursorShape=Control.CursorShape.PointingHand};
            button.Pressed+=()=>ResidentKey(keys[i]);
            hud.AddChild(button);
            button.Position=new(hud.Size.X-407+i*90,594);button.CustomMinimumSize=new(i==3?109:84,35);
            button.AddThemeFontSizeOverride("font_size",13);
            return button;
        }).ToArray();
    }
    private bool ClickPerson(Vector2 pixel)
    {
        if(talkPanel!=null || !hud.Visible)return false;
        Walker? hit=null;
        float nearest=float.PositiveInfinity;
        foreach(var w in inside==null?walkers:household.Concat(walkers))
        {
            if(!w.Body.Visible || eye.IsPositionBehind(w.Body.Position))continue;
            // Outdoor bodies are still streamed while indoors. Only include actual guests in this room.
            if(inside is {} room && !household.Contains(w))
            {
                var e=w.Day?.At(Minute);
                if(e?.Trip==null || e.Walking || e.Trip.Door!=room.Door ||
                    room.Door.Home && visitAddress!=room.Door.First)continue;
            }
            float d=eye.Position.DistanceTo(w.Body.Position);
            if(d>nearest)continue;
            var feet=eye.UnprojectPosition(w.Body.Position);
            var head=eye.UnprojectPosition(w.Body.Position+Vector3.Up*w.Body.Scale.Y*1.79f);
            if(Geometry2D.GetClosestPointToSegment(pixel,feet,head).DistanceTo(pixel)>Math.Max(4,feet.DistanceTo(head)*.19f))continue;
            nearest=d;hit=w;
        }
        if(hit==null)return false;
        int index=household.IndexOf(hit);
        if(life==null)
        {
            // Scenic walks have no day planner. Build the same identity from the property register.
            var door=index<0?hit.Address:inside!.Value.Door;
            var title=index<0?properties[door]:occupants!;
            var home=new DailyLife(plan,[(door,title)],[]).Homes[0];
            var p=home.Members[Math.Max(0,index)];
            BeginConversation(Speaker.OnWalk(home,p,CityName,plan.Year,SurveyDay,Minute));
        }
        else if(inside!=null)
        {
            var home=index<0?hit.House!:visitingFamily!;
            var person=index<0?hit.Day!:home.Members[index];
            if(showPeople)Panel(false);
            BeginConversation(Speaker.InStreet(home,person,CityName,plan.Year,SurveyDay,Minute));
        }
        else
        {
            subject=hit;memberIndex=hit.Day!.Index;Panel(true);OpenConversation();
        }
        return true;
    }
    private void Panel(bool visible)
    {
        showPeople=visible;
        foreach(var b in peopleActions)b.Visible=visible;
        peopleButton!.Text=visible?"Close  ·  I":"People  ·  I";
        hud.QueueRedraw();
    }
    private void TogglePeople()
    {
        if(life==null || walkers.Count==0)return;
        if(showPeople){Panel(false);return;}
        memberIndex=0;
        var heading=Vector2.Up.Rotated(-yaw);
        float Rank(Walker w)
        {
            var q=w.Body.Position;
            var delta=new Vector2(q.X,q.Z)-position;
            return delta.Length()*(1.4f-delta.Normalized().Dot(heading));
        }
        subject=walkers.Where(w=>w.Body.Visible).MinBy(Rank)??
            walkers.MinBy(w=>V(w.Address.Gate).DistanceSquaredTo(position));
        Panel(true);
    }
    private bool ResidentKey(Key key)
    {
        if(key==Key.I){TogglePeople();return true;}
        if(!showPeople || subject==null)return false;
        switch(key)
        {
            case Key.Escape:Panel(false);break;
            case Key.Enter:case Key.KpEnter:OpenConversation();break;
            case Key.Q:showCharacter=!showCharacter;break;
            case Key.O:
                if(inside!=null && visitingFamily!=null)memberIndex=(memberIndex+1)%visitingFamily.Members.Length;
                else subject=walkers[(walkers.IndexOf(subject)+1)%walkers.Count];
                break;
            case Key.Y:
                if(showCharacter)question=(question+1)%4;
                else if(inside==null)SeeJourney();
                break;
            case Key.X:
                if(SurveyDay<360){NextDate(clock);TickPeople(0);}
                break;
            default:return false;
        }
        hud.QueueRedraw();return true;
    }
    private void SeeJourney()
    {
        if(subject?.Day==null)return;
        var next=subject.Day.Agenda.Where(e=>e.Walking && e.Trip!.Metres>2).OrderBy(e=>e.Start>Minute?e.Start:e.Start+1440).FirstOrDefault();
        if(next==null)return;
        ShowJourney(subject,next);
    }
    private void ShowJourney(Walker w,Episode trip)
    {
        ResetControls();ShowDetails(null);subject=w;memberIndex=w.Day!.Index;
        clock=(trip.Start+Math.Min(2.4f,(trip.End-trip.Start)*.28f))/60;
        var (at,heading)=OnRoad(w,trip,clock*60);
        var stand=at-heading*4.3f+heading.Orthogonal()*1.25f;
        position=Clear(stand)?stand:NearestOpen(at-heading*1.6f);
        var aim=at-position;
        yaw=MathF.Atan2(-aim.X,-aim.Y);pitch=-.135f;
        pending=true;Stream(preview);SetEye();TickPeople(0);Panel(true);
    }
    internal void MeetPeople()
    {
        if(life==null || walkers.Count==0)return;
        var list=from w in walkers from e in w.Day!.Agenda
                 where e.Action==Duty.Outbound && e.Trip!.Metres>36
                 orderby w.House!.Neighbour?.Title.Owner==w.Member.Name?1:0,
                    e.Start<410?1:0,Math.Abs(508-e.Start),w.Member.Name
                 select (w,e);
        var first=list.FirstOrDefault();
        if(first.w==null)TogglePeople();
        else ShowJourney(first.w,first.e);
        GD.Print($"RESIDENT_VISIT {subject?.Member.Name} day {SurveyDay} {TimeText(Minute)}");
    }
    private void DrawResident(Control canvas)
    {
        if(!showPeople || subject?.House==null)return;
        var home=inside!=null?visitingFamily??subject.House:subject.House;
        var person=home==visitingFamily && inside!=null?home.Members[memberIndex%home.Members.Length]:subject.Day!;
        var now=person.At(Minute);
        var font=canvas.GetThemeDefaultFont();
        var mint=new Color("8CE4CC");var cream=new Color("FCEDD5");var gold=new Color("F9C579");
        var muted=new Color("B9D0D3");var ink=new Color("0B2029F3");
        var size=canvas.Size;
        float x=size.X-424,y=Math.Max(66,Math.Min(218,size.Y-522));
        if(inside==null && subject.Body.Visible && !eye.IsPositionBehind(subject.Body.Position))
        {
            var tag=eye.UnprojectPosition(subject.Body.Position+Vector3.Up*1.96f);
            if(tag.X>76 && tag.X<x-60 && tag.Y>115 && tag.Y<size.Y-54)
            {
                string name=person.Member.Name;
                float width=font.GetStringSize(name,fontSize:15).X+20;
                canvas.DrawRect(new(tag.X-width/2,tag.Y-31,width,25),ink);
                canvas.DrawString(font,new(tag.X-width/2+10,tag.Y-13),name,fontSize:15,modulate:mint);
                canvas.DrawCircle(tag,3,gold);
            }
        }
        void Line(float dy,string text,int sz,Color color,float left=17)=>
            canvas.DrawString(font,new(x+left,y+dy),text,HorizontalAlignment.Left,393-left,sz,color);
        canvas.DrawRect(new(x,y,402,423),ink);
        canvas.DrawRect(new(x,y,3,423),mint);
        Line(24,$"RESIDENT     /     WARD {home.Title.Plot+1}     HOUSE {home.Title.Number}",13,mint);
        canvas.DrawString(font,new(x+17,y+53),person.Member.Name,HorizontalAlignment.Left,257,23,cream);
        string trade=person.Age<13?"Child":person.Age<18?"Apprentice":person.Member.Job.ToString();
        Line(77,$"Age {person.Age}   ·   {trade}"+(person.Age>=13?$"   ·   {person.Traits.Goal}":""),16,muted);
        peopleActions[3].Text=showCharacter?"Day plan · Q":"Character · Q";
        if(showCharacter)
        {
            var c=person.Character;var n=c.Nature;
            Line(97,person.Member.Genome.Appearance,14,cream);
            Line(115,$"{n.Temper.ToUpperInvariant()}    /    {plan.History.Sites[c.Roots.City].Name} · Ward {c.Roots.Ward+1}",14,mint);
            void Pair(int row,string a,int av,string b,int bv)
            {
                Line(134+18*row,a,14,muted);Line(134+18*row,av.ToString(),14,cream,157);
                Line(134+18*row,b,14,muted,204);Line(134+18*row,bv.ToString(),14,cream,353);
            }
            Pair(0,"Sociability",n.Sociability,"Stability",n.Stability);
            Pair(1,"Patience",n.Patience,"Empathy",n.Empathy);
            Pair(2,"Curiosity",n.Curiosity,"Diligence",n.Diligence);
            Pair(3,"Assertiveness",n.Assertiveness,"Caution",n.Caution);
            Pair(4,"Generosity",n.Generosity,"Sensitivity",n.Sensitivity);
            Line(230,$"CULTURE    /    Strength {c.Strength}   ·   Personal influence {c.Influence}%",13,mint);
            Line(251,$"Mutual aid {c.Learned.Solidarity}   ·   Authority {c.Learned.Hierarchy}   ·   Ritual {c.Learned.Observance}",14,cream);
            Line(271,$"New ideas {c.Learned.Innovation}   ·   Formality {c.Learned.Formality}   ·   Thrift {c.Learned.Thrift}",14,cream);
            int topic=question;
            string[] questions=["Good day. May I stop a moment?","Would you try a new kind of seed?","Our neighbour is hungry. What shall we do?","What would you do with a free hour?"];
            Line(300,questions[topic],15,gold);
            string line="";int row=0;
            foreach(var word in ("“"+c.Answer(topic,person.Age)+"”").Split(' '))
            {
                if(font.GetStringSize(line+" "+word,fontSize:15).X>362)
                {Line(323+row++*19,line,15,cream);line="";}
                line+=(line==""?"":" ")+word;
            }
            Line(323+row*19,line,15,cream);
        }
        else
        {
            Line(110,$"{TimeText(Minute)}    {now.Label}",17,gold);
            Line(133,now.Reason,15,cream);
            Line(162,"DAY PLAN",13,mint);
            int first=Math.Clamp(person.Agenda.IndexOf(now)-1,0,Math.Max(0,person.Agenda.Count-4));
            for(int i=0;i<4 && i+first<person.Agenda.Count;i++)
            {
                var e=person.Agenda[i+first];
                var color=e==now?gold:muted;
                Line(185+22*i,TimeText(e.Start),15,color);
                Line(185+22*i,e.Label+(!e.Walking && e.Trip!=null?" at "+e.Trip.Place:""),15,color,81);
            }
            Line(280,$"HOUSEHOLD    /    {home.Members.Length} PEOPLE    ·    DAY {SurveyDay}",13,mint);
            Line(304,$"At dawn    {home.OpeningFood} portions   ·   {home.OpeningCoins} coins",15,cream);
            Line(326,$"Today    +{home.Earned} earned   ·   {home.Spent} spent   ·   {home.Bought} food bought",15,muted);
            string contact=home.Neighbour==null?"No nearby household":$"Neighbour   {home.Neighbour.Title.Owner}   ·   Trust {home.Trust}/100";
            Line(349,contact,15,cream);
            Line(370,home.MemoryDay>0?$"Day {home.MemoryDay}    {home.Memory}":"No visits or gifts recorded yet",14,muted);
        }
        for(int i=0;i<peopleActions.Length;i++)
        {
            var b=peopleActions[i];
            var at=i==4?new Vector2(x+286,y+29):new Vector2(x+12+90*i,y+379);
            if(b.Position!=at)b.Position=at;
        }
        peopleActions[1].Text=showCharacter?"Ask · Y":"Trip · Y";
        peopleActions[1].Disabled=!showCharacter && (inside!=null || !person.Agenda.Any(e=>e.Walking && e.Trip!.Metres>2));
        peopleActions[2].Disabled=SurveyDay==360;
    }
}
