using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Strata.Simulation.Millennium;

public enum Gesture { Talk, Thank, Insult, Apologize, Promise, Return }
public enum VisitPromise { None, Tomorrow, Due, Kept, Broken }
public sealed record Encounter(string With,int When);
public sealed record SocialIdentity(string Key,int When,bool HasTomorrow,Encounter[] Contacts)
{
    public static int At(int year,int day,int minute=1439)=>checked(((year-1)*360+day-1)*1440+minute);
    public static string Date(int day)=>$"Y{day/360+1} D{day%360+1}";
    public static string StreetKey(LivingHouse h,PersonDay p)=>
        $"{h.Title.Plot}/{h.Title.Number}/{p.Index}/{p.Member.Born}/{p.Member.Name}";
}

// A resident owns their words. Only a public deed, its date and the witness's name may leave this file.
public sealed class SocialMemory
{
    private sealed record Entry(int When,Gesture Act,Exchange Words,int Grace,int Pride,int Warmth);
    private sealed record Journal(string Key,string Name,List<Entry> Entries);
    private sealed record News(string Source,int Heard,string Story,int Effect);
    private readonly Speaker person;
    private readonly SocialIdentity identity;
    private readonly string folder;
    private readonly Journal journal;
    private List<Entry> Events=>journal.Entries;
    private int Day=>identity.When/1440;
    private int due=-1;
    private int lastVisit=-1;
    private int lastApology=-1;
    private News? report;
    public int Trust {get;private set;}
    public int Friendship {get;private set;}
    public int Resentment {get;private set;}
    public int Visits {get;private set;}
    public VisitPromise Promise {get;private set;}
    public string? Rumour=>report==null?null:$"{report.Source} told me {report.Story}.";
    public string? Warning {get;private set;}
    public bool Wary=>Resentment>=27 || Trust<=25;
    public string Standing=>Wary?"Wary":Friendship>=42 && Trust>=62?"Friend":
        Visits>=2?"Acquaintance":Visits==1?"Met once":report!=null?"Known by hearsay":"Stranger";
    public string Obligation=>Promise switch {
        VisitPromise.Tomorrow=>"Return tomorrow",VisitPromise.Due=>"Visit due today",
        VisitPromise.Kept=>"Kept word",VisitPromise.Broken=>"Missed visit",_=>""};
    public IEnumerable<Exchange> Recent=>Events.TakeLast(12).Select(e=>e.Words);
    internal bool SupperDisclosed=>Events.Any(e=>e.When/1440==Day &&
        e.Words.Reply.Source==CityKnowledge.Source &&
        (e.Words.Reply.Evidence=="Supper tally" || e.Words.Reply.Text==CityKnowledge.ShortSupper));
    public string Guidance=>Visits==0 && report==null?"":
        "\nHow you regard this visitor: "+(Wary?"distrustful, guarded, keep answers curt":
          Standing=="Friend"?"a trusted friend, warm and familiar":
          Resentment>0?"hurt, still cautious":Visits==0?"you have not met":"you have met before")+
        ". "+(Promise switch {VisitPromise.Broken=>"They failed to return as promised.",
           VisitPromise.Kept=>"They kept their word to return.",VisitPromise.Due=>"They owe you a visit today.",
           VisitPromise.Tomorrow=>"They promised to return tomorrow.",_=>""})+
        (report==null?"":" Unconfirmed gossip only: "+Rumour)+
        " Let this affect tone. Do not repeat gossip or name anyone. Never claim an action on the visitor's behalf.";

    public SocialMemory(Speaker speaker,string folder)
    {
        person=speaker;
        identity=speaker.Social??throw new ArgumentException("Speaker needs a dated identity.");
        this.folder=folder;
        journal=new(identity.Key,speaker.Name,[]);
        try
        {
            if(Read(identity.Key) is {} saved)
            {
                journal=saved;
                if(Events.Count>0 && Events[^1].When>identity.When)
                {
                    int resume=Events[^1].When;
                    Warning=$"Earlier view · read only until {SocialIdentity.Date(resume/1440)} {resume%1440/60:00}:{resume%60:00}";
                    Events.RemoveAll(e=>e.When>identity.When);
                }
            }
            report=HearNews();
        }
        catch(Exception e) when(StorageError(e)){ Warning="Memory unavailable · changes disabled to protect your save"; }
        Replay();
    }
    private static bool StorageError(Exception e)=>e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException;
    private string FileFor(string key)=>Path.Combine(folder,Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))+".json");
    private Journal? Read(string key)
    {
        string path=FileFor(key);
        if(!File.Exists(path))return null;
        var data=JsonSerializer.Deserialize<Journal>(File.ReadAllBytes(path));
        if(data?.Key!=key || data.Name==null || data.Entries==null)throw new InvalidDataException();
        int previous=-1;
        foreach(var e in data.Entries)
        {
            if(e?.Words?.Reply?.Text==null || e.Words.Question==null || e.When<previous ||
                !Enum.IsDefined(e.Act) || e.Grace is <0 or >100 || e.Pride is <0 or >100 || e.Warmth is <0 or >100)
                throw new InvalidDataException();
            previous=e.When;
        }
        return data;
    }
    private News? HearNews()
    {
        News? latest=null;
        foreach(var contacts in identity.Contacts.Where(c=>c.When<=identity.When && c.When/1440>=Day-30)
            .GroupBy(c=>c.With).OrderBy(g=>g.Key,StringComparer.Ordinal))
        {
            if(contacts.Key==identity.Key || Read(contacts.Key) is not {} source)continue;
            foreach(var contact in contacts.OrderBy(c=>c.When))
            {
                // A visit must postdate the incident. Repeated meetings do not renew old gossip.
                int announced=-1;
                void Tell(int when,string story,int effect)
                {
                    if(when>=contact.When || when/1440<Day-30 || when<announced)return;
                    announced=when;
                    if(latest==null || contact.When>=latest.Heard)latest=new(source.Name,contact.When,story,effect);
                }
                int expected=-1;
                foreach(var e in source.Entries)
                {
                    if(e.When>=contact.When)break;
                    if(expected>=0 && e.When/1440>expected){Tell((expected+1)*1440,"you missed a promised visit",-5);expected=-1;}
                    switch(e.Act)
                    {
                        case Gesture.Promise:expected=e.When/1440+1;break;
                        case Gesture.Return:expected=-1;Tell(e.When,"you kept your word to visit",4);break;
                        case Gesture.Insult:Tell(e.When,"you spoke cruelly",-6);break;
                        case Gesture.Apologize:Tell(e.When,"you made an apology",1);break;
                    }
                }
                if(expected>=0)Tell((expected+1)*1440,"you missed a promised visit",-5);
            }
        }
        return latest;
    }
    private void Replay()
    {
        Trust=45+(person.Character.Company-50)/5;
        Friendship=Resentment=Visits=0;
        lastVisit=lastApology=due=-1;
        Promise=VisitPromise.None;
        int previous=0,grace=50;
        void Fade(int day)
        {
            // Elapsed calendar intervals, independent of how frequently the player opens the UI.
            Friendship=Math.Max(0,Friendship-(day/14-previous/14));
            Resentment=Math.Max(0,Resentment-(day/5-previous/5));
            previous=day;
        }
        void Advance(int day)
        {
            if(Promise==VisitPromise.Tomorrow && day>due)
            {
                Fade(due+1);
                Promise=VisitPromise.Broken;
                Trust=Math.Max(0,Trust-22);
                Friendship=Math.Max(0,Friendship-12);
                Resentment=Math.Min(100,Resentment+34-grace/6);
            }
            Fade(day);
        }
        foreach(var e in Events)
        {
            int day=e.When/1440;
            Advance(day);
            if(day!=lastVisit)
            {
                Visits++;lastVisit=day;
                if(e.Act!=Gesture.Insult){Friendship+=2+e.Warmth/25;Trust++;}
            }
            switch(e.Act)
            {
                case Gesture.Promise:due=day+1;grace=e.Grace;Promise=VisitPromise.Tomorrow;break;
                case Gesture.Return:Promise=VisitPromise.Kept;Trust+=14;Friendship+=10;Resentment-=7;break;
                case Gesture.Insult:Trust-=24;Friendship-=19;Resentment+=33+e.Pride/6-e.Grace/10;break;
                case Gesture.Thank:Friendship+=3+e.Warmth/25;Trust+=2;break;
                case Gesture.Apologize:lastApology=day;Resentment-=8+e.Grace/6;Trust+=4;break;
            }
            Friendship=Math.Clamp(Friendship,0,100);
            Resentment=Math.Clamp(Resentment,0,100);
            Trust=Math.Clamp(Trust,0,100);
        }
        Advance(Day);
        if(Promise==VisitPromise.Tomorrow && due==Day)Promise=VisitPromise.Due;
        if(report!=null)Trust=Math.Clamp(Trust+report.Effect*(50+person.Character.Influence)/100,0,100);
    }
    public bool Can(Gesture act)
    {
        if(Warning!=null || person.Age<3 || person.Today.Contains("Now: asleep"))return false;
        if(act==Gesture.Talk)return true;
        if(Events.Any(e=>e.When/1440==Day && e.Act==act))return false;
        return act switch {
            Gesture.Promise=>identity.HasTomorrow && !Wary && Promise is not (VisitPromise.Tomorrow or VisitPromise.Due),
            Gesture.Return=>Promise==VisitPromise.Due,
            Gesture.Apologize=>Resentment>0 && (lastApology<0 || Day-lastApology>=3),
            Gesture.Thank=>!Wary,
            Gesture.Insult=>true,_=>false};
    }
    public bool Remember(Gesture gesture,Exchange words)
    {
        if(!Can(gesture))return false;
        var c=person.Character;
        string file=FileFor(identity.Key);
        try
        {
            Directory.CreateDirectory(folder);
            using var guard=File.Open(file+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None);
            if((Read(identity.Key)?.Entries.Count??0)!=Events.Count)
            {
                Warning="Memory changed in another session · reopen conversation";
                return false;
            }
            var entry=new Entry(identity.When,gesture,words,c.Composure,c.Manners,c.Company);
            var updated=journal with { Entries=[..Events,entry] };
            File.WriteAllBytes(file+".tmp",JsonSerializer.SerializeToUtf8Bytes(updated));
            File.Move(file+".tmp",file,true);
            Events.Add(entry);
            Replay();
            return true;
        }
        catch(Exception e) when(StorageError(e)){ Warning="Could not save memory · reopen conversation to retry";return false; }
    }
    public static string Words(Gesture gesture)=>gesture switch {
        Gesture.Promise=>"I'll come back tomorrow.",Gesture.Return=>"I'm back, as I promised.",
        Gesture.Thank=>"Thank you for your time.",Gesture.Insult=>"You're a fool.",
        Gesture.Apologize=>"I'm sorry I let you down.",_=>throw new ArgumentOutOfRangeException(nameof(gesture))};
    public Exchange? Act(Gesture gesture)
    {
        bool direct=person.Character.Nature.Assertiveness>=52;
        string response=gesture switch {
            Gesture.Promise=>direct?"I'll hold you to that.":"I'll look out for you, then.",
            Gesture.Return=>person.Character.Company>=50?"You came! Come and sit a while.":"Good. You keep your word.",
            Gesture.Thank=>person.Character.Manners>=50?"You're most welcome.":"Think nothing of it.",
            Gesture.Insult=>direct?"Mind your tongue.":"I didn't deserve that.",
            Gesture.Apologize=>Resentment>25?"I hear you. Give me time.":"Thank you for saying so.",
            _=>throw new ArgumentOutOfRangeException(nameof(gesture))};
        var turn=new Exchange(Words(gesture),new(response,"Personal encounter"));
        return Remember(gesture,turn)?turn:null;
    }
    public Reply? Recall(string question)
    {
        string q=question.ToLowerInvariant().TrimEnd('?','!','.');
        string? answer=q switch {
            "do you remember me" or "have we met" or "do you know me"=>Visits==0?Rumour??"I don't believe we've met.":
                Wary?"I remember you. I'd rather keep my distance.":Standing=="Friend"?"Of course I do, my friend.":"Yes, we've spoken before.",
            "what did i promise" or "did i keep my promise" or "did i break my promise"=>Promise switch {
                VisitPromise.Tomorrow=>"You said you'd come back tomorrow.",VisitPromise.Due=>"You said you'd visit today.",
                VisitPromise.Broken=>"You promised to return, but you never came that day.",VisitPromise.Kept=>"You promised a visit, and you came.",
                _=>"I don't recall a promise."},
            "do you trust me" or "are we friends"=>Wary?"It'll take time before I trust you.":Standing=="Friend"?"Aye, I count you a friend.":
                Trust>=60?"You've earned my trust.":"I'm still getting to know you.",
            "what have you heard about me" or "what did you hear about me"=>Rumour??"Nobody's said anything about you to me.",
            "what did i say" or "what did i say last time" or "what did i ask you"=>Events.LastOrDefault(e=>e.Words.Reply.Source!="Personal memory" && e.Words.Reply.Evidence!="Personal memory") is {} prior?
                "You said, “"+prior.Words.Question+"”":"I don't recall your words.",
            _ when Wary && Regex.IsMatch(q,@"\b(family|household|share your home|live with|children|wife|husband|parents|married|money|coins)\b")=>
                person.Character.Manners>=50?"I'd prefer to keep that to myself.":"That's none of your business.",
            _=>null};
        return answer==null?null:new(answer,"Personal memory");
    }
}
