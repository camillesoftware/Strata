using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    private ColorRect? talkPanel;
    private LineEdit talkField=null!,whoId=null!,whichYear=null!,whichDay=null!;
    private Label talkName=null!,talkPlace=null!,talkStatus=null!;
    private RichTextLabel talkTranscript=null!;
    private Button sendButton=null!,butcherButton=null!;
    private Conversation? chat;
    private Conversation? streetChat;
    private CancellationTokenSource? talkCancel;
    private Task<Reply>? pendingReply;
    private string promptText="";
    private Gesture pendingGesture;
    private Lot? directions;
    private Label bondLine=null!;
    private Button thankButton=null!,insultButton=null!,sorryButton=null!,promiseButton=null!;
    private static readonly string TestSlot=Guid.NewGuid().ToString("N");
    private static string MemoryFolder(string scope)=>System.IO.Path.Combine(OS.GetUserDataDir(),
        System.Environment.GetEnvironmentVariable("STRATA_CHECK_DIALOGUE")=="1" || OS.GetCmdlineUserArgs() is ["--knowledge-smoke"]
            ?"preview-"+TestSlot:"relationships",scope);
    private static string ArchiveFolder=>System.IO.Path.GetFullPath(System.IO.Path.Combine(OS.GetExecutablePath().GetBaseDir(),"..","..","Alderwick-300"));

    private void OpenConversation()
    {
        if(subject?.House==null || talkPanel!=null)return;
        var h=inside!=null?visitingFamily??subject.House:subject.House;
        var p=h==visitingFamily && inside!=null?h.Members[memberIndex%h.Members.Length]:subject.Day!;
        BeginConversation(Speaker.InStreet(h,p,CityName,plan.Year,SurveyDay,Minute));
    }
    private void BeginConversation(Speaker person)
    {
        ResetControls();
        streetChat=new(person,MemoryFolder($"{(life==null?"scenic":"street")}-{plan.History.Seed}-{plan.City}-{plan.Year}"));
        talkPanel=new ColorRect {Color=new Color("04151DBE"),MouseFilter=Control.MouseFilterEnum.Stop};
        hud.AddChild(talkPanel);talkPanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var centre=new CenterContainer();
        talkPanel.AddChild(centre);centre.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var card=new PanelContainer{CustomMinimumSize=new(Math.Min(730,hud.Size.X-32),Math.Min(666,hud.Size.Y-30))};
        var style=new StyleBoxFlat{BgColor=new Color("0D252C"),BorderColor=new Color("527F78")};
        style.SetBorderWidthAll(1);style.SetContentMarginAll(20);style.SetCornerRadiusAll(9);
        card.AddThemeStyleboxOverride("panel",style);centre.AddChild(card);
        var column=new VBoxContainer();column.AddThemeConstantOverride("separation",10);card.AddChild(column);
        HBoxContainer Row()
        {
            var row=new HBoxContainer();row.AddThemeConstantOverride("separation",8);column.AddChild(row);return row;
        }
        Label Caption(BoxContainer box,string text,string color,int size)
        {
            var label=new Label{Text=text,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,ClipText=true};
            label.AddThemeColorOverride("font_color",new Color(color));label.AddThemeFontSizeOverride("font_size",size);
            box.AddChild(label);return label;
        }
        Button ActionButton(BoxContainer box,string text,Action click)
        {
            var b=new Button{Text=text,FocusMode=Control.FocusModeEnum.None,CustomMinimumSize=new(0,34),
                MouseDefaultCursorShape=Control.CursorShape.PointingHand};
            b.AddThemeFontSizeOverride("font_size",14);b.Pressed+=click;box.AddChild(b);return b;
        }
        LineEdit Number(BoxContainer box,string title,int initial)
        {
            var n=new LineEdit{Text=initial.ToString(),PlaceholderText=title,TooltipText=title,MaxLength=6,
                CustomMinimumSize=new(66,32)};
            n.AddThemeConstantOverride("minimum_character_width",3);
            n.TextSubmitted+=_=>LoadArchive();box.AddChild(n);return n;
        }
        var top=Row();
        Caption(top,"STRATA    /    LOCAL AI    ·    "+Conversation.Model+"    ·    PAUSED","8CE4CC",13);
        ActionButton(top,"Close  ·  Esc",CloseConversation);
        var tools=Row();
        ActionButton(tools,"Street",()=>UseSpeaker(streetChat!));
        Caption(tools,"Alderwick   ·   ID / Year / Day","B9D0D3",14);
        whoId=Number(tools,"Resident ID",1918);
        whichYear=Number(tools,"Year",162);
        whichDay=Number(tools,"Day",180);
        ActionButton(tools,"Open diary",LoadArchive);
        column.AddChild(new HSeparator());
        talkName=Caption(column,"","FEEBD0",24);
        talkPlace=Caption(column,"","91CDBF",15);
        bondLine=Caption(column,"","F6CA8E",15);
        talkTranscript=new RichTextLabel{BbcodeEnabled=false,ScrollFollowing=true,SelectionEnabled=true,
            SizeFlagsVertical=Control.SizeFlags.ExpandFill,CustomMinimumSize=new(0,100)};
        talkTranscript.AddThemeColorOverride("default_color",new Color("F5EAD8"));
        talkTranscript.AddThemeFontSizeOverride("normal_font_size",17);column.AddChild(talkTranscript);
        var social=Row();
        thankButton=ActionButton(social,"Thank",()=>Interact(Gesture.Thank));
        sorryButton=ActionButton(social,"Apologize",()=>Interact(Gesture.Apologize));
        promiseButton=ActionButton(social,"Promise a visit",()=>Interact(chat!.Social!.Promise==VisitPromise.Due?Gesture.Return:Gesture.Promise));
        ActionButton(social,"Heard of me?",()=>Ask("What have you heard about me?"));
        insultButton=ActionButton(social,"Insult",()=>Interact(Gesture.Insult));
        foreach(var item in social.GetChildren())((Button)item).SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var suggestions=Row();
        butcherButton=ActionButton(suggestions,"Find butcher",()=>Ask("Where does the butcher live?"));
        butcherButton.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        string[] topics=["Greeting","New seed","Sharing food","A free hour"];
        for(int i=0;i<topics.Length;i++)
        {
            int index=i;
            ActionButton(suggestions,topics[i],()=>Ask(Conversation.Questions[index])).SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        }
        var bottom=Row();
        talkField=new LineEdit{PlaceholderText="Ask about a trade, a landmark or a memory…",MaxLength=Conversation.MaxQuestion,
            SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,CustomMinimumSize=new(0,40)};
        bottom.AddChild(talkField);talkField.TextSubmitted+=Ask;
        sendButton=ActionButton(bottom,"  Send  ",()=>{if(pendingReply!=null)StopReply();else Ask(talkField.Text);});
        talkStatus=Caption(column,"","EAC68F",13);
        UseSpeaker(streetChat);
    }
    private void UseSpeaker(Conversation selected)
    {
        CancelReply();chat=selected;
        var p=selected.Person;
        butcherButton.Visible=p.City!=null;
        talkName.Text=p.Name+"   ·   "+p.Trade+"   ·   "+p.Age;
        talkPlace.Text=$"{p.Place}    /    Year {p.Year}    ·    Day {p.Day}    ·    {p.Time}";
        talkField.Clear();talkField.GrabFocus();
        talkStatus.TooltipText="";
        sendButton.Text="  Send  ";
        RefreshConversation();
        talkStatus.Text=p.Age<3?"Too young to talk.":Array.IndexOf(p.Today,"Now: asleep")>=0?"Asleep. Try again when awake.":
            chat.Social!.Warning??"Conversations saved locally   ·   Type a question or choose a topic   ·   First reply may take longer";
    }
    private void Interact(Gesture act)
    {
        if(chat?.Social?.Can(act)==true)SendQuestion(SocialMemory.Words(act),act);
    }
    private void ShowBond()
    {
        if(chat?.Social is not {} m)return;
        bondLine.Text=m.Warning??$"{m.Standing}    ·    Trust {m.Trust}    ·    Friendship {m.Friendship}    ·    Resentment {m.Resentment}"+
            (m.Obligation==""?"":"    ·    "+m.Obligation);
        bondLine.TooltipText=$"Days met  {m.Visits}\n"+(m.Rumour??"No recent word about you.")+
            "\nOnly the buttons make or fulfil a promise. Trust grows over repeated visits.";
        bool busy=pendingReply!=null;
        thankButton.Disabled=busy || !m.Can(Gesture.Thank);
        insultButton.Disabled=busy || !m.Can(Gesture.Insult);
        sorryButton.Disabled=busy || !m.Can(Gesture.Apologize);
        bool due=m.Promise==VisitPromise.Due;
        promiseButton.Text=due?"Return visit":"Promise a visit";
        promiseButton.Disabled=busy || !m.Can(due?Gesture.Return:Gesture.Promise);
        promiseButton.TooltipText=due?"Keep your word today.":"Give your word that you will return tomorrow.";
        sorryButton.TooltipText="Apologize for a hurt, once every three days.";
        insultButton.TooltipText="Call them a fool. They may tell their neighbours.";
    }
    private void RefreshConversation()
    {
        if(chat==null)return;
        var p=chat.Person;
        string text="";
        foreach(var t in chat.Turns)text+=$"You    {t.Question}\n{p.Name}    {t.Reply.Text}\n\n";
        talkTranscript.Text=text;
        ShowBond();
    }
    private void LoadArchive()
    {
        if(!int.TryParse(whoId.Text,out int id)||!int.TryParse(whichYear.Text,out int year)||!int.TryParse(whichDay.Text,out int day)
            || id<=0||year<1||day<1||day>360){talkStatus.Text="Enter a resident ID, year and day from 1 to 360.";return;}
        try
        {
            UseSpeaker(new(ChronicleReader.At(ArchiveFolder,id,year,day),MemoryFolder("alderwick-300")));
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or ArgumentException or InvalidDataException)
        {
            talkStatus.Text="Diary unavailable. Check the Alderwick ID and choose a day within that life.";
        }
    }
    private void Ask(string question)=>SendQuestion(question,Gesture.Talk);
    private void SendQuestion(string question,Gesture act)
    {
        if(chat==null || pendingReply!=null || string.IsNullOrWhiteSpace(question))return;
        pendingGesture=act;promptText=question.Trim();
        if(act==Gesture.Talk)talkField.Clear();
        talkTranscript.Text+="You    "+promptText+"\n";
        talkStatus.Text=chat.Person.Name+" is considering your question…";
        sendButton.Text="  Stop  ";
        talkCancel=new CancellationTokenSource(TimeSpan.FromSeconds(100));
        pendingReply=chat.DraftAsync(promptText,talkCancel.Token,requireLocal:true,action:act);
        ShowBond();
    }
    private void ReceiveReply()
    {
        if(pendingReply is not {IsCompleted:true} task || chat==null)return;
        if(task.IsCompletedSuccessfully && task.Result.Source is Conversation.Model or CityKnowledge.Source)
        {
            var r=task.Result;
            chat.Accept(promptText,r,pendingGesture);
            if(r.Source==CityKnowledge.Source)
            {
                directions=null;
                if(r.Destination is {} d)
                {
                    if(d.Home)directions=homeLots.First(l=>l.Door.Plot==d.Plot && d.First>=l.Door.First && d.First<=l.Door.Last);
                    else if(sites.TryGetValue(d.Site,out var site))directions=site;
                }
                hud.QueueRedraw();
            }
            talkTranscript.Text+=chat.Person.Name+"    "+r.Text+"\n\n";
            talkStatus.Text=chat.Social!.Warning??(pendingGesture==Gesture.Promise?
                "Return tomorrow and choose Return visit. In the street, Esc then X advances a day.":
                r.Source+(r.Evidence==null?"":"   ·   "+r.Evidence));
            if(r.Destination!=null && directions!=null)talkStatus.Text+="   ·   Esc to follow the blue marker";
            talkStatus.TooltipText=talkStatus.Text;
        }
        else
        {
            _=task.Exception;
            string why=task.IsCompletedSuccessfully?task.Result.Source:task.IsCanceled?"Local model timed out":"Local AI error";
            talkStatus.Text=why switch {
                "Asleep" or "Too young to converse"=>why,
                "No verified local reply"=>why+". Try asking another way.",
                _=>why+". Check Ollama and "+Conversation.Model+", then retry."};
            talkStatus.TooltipText=talkStatus.Text;
            if(pendingGesture==Gesture.Talk && talkField.Text=="")talkField.Text=promptText;
            RefreshConversation();
        }
        pendingReply=null;talkCancel?.Dispose();talkCancel=null;
        ShowBond();
        sendButton.Text="  Send  ";talkField.GrabFocus();
    }
    private void StopReply()
    {
        CancelReply();RefreshConversation();sendButton.Text="  Send  ";
        talkStatus.Text="Question cancelled.";talkField.GrabFocus();
    }
    private void CancelReply()
    {
        talkCancel?.Cancel();talkCancel?.Dispose();talkCancel=null;pendingReply=null;
    }
    private void CloseConversation()
    {
        CancelReply();talkPanel?.QueueFree();talkPanel=null;chat=null;streetChat=null;ResetControls();
    }
}
