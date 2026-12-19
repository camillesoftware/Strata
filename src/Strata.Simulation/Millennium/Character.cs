namespace Strata.Simulation.Millennium;

// All scales run from 0 to 100. A person's disposition stays fixed when they move.
public sealed record Disposition(int Sociability,int Stability,int Patience,int Empathy,int Curiosity,
    int Diligence,int Assertiveness,int Caution,int Generosity,int Sensitivity)
{
    public string Temper => Stability<38 ? Patience<48?"Quick-tempered":"Sensitive" :
        Sociability>=57 ? Assertiveness>=50?"Outgoing":"Warm" :
        Sociability<=43 ? Stability>=55?"Composed":"Reserved" :
        Patience>=55?"Patient":Assertiveness>=54?"Forthright":"Even-tempered";
}
public sealed record CustomsLearned(int Solidarity,int Hierarchy,int Observance,int Innovation,int Formality,int Thrift)
{
    public CustomsLearned Learn(CustomsLearned target,double fraction)
    {
        int Mix(int a,int b)=>(int)Math.Round(a+(b-a)*fraction);
        return new(Mix(Solidarity,target.Solidarity),Mix(Hierarchy,target.Hierarchy),
            Mix(Observance,target.Observance),Mix(Innovation,target.Innovation),
            Mix(Formality,target.Formality),Mix(Thrift,target.Thrift));
    }
}

// Stable keys describe where the person was raised. Family is a lineage, not a surname.
public readonly record struct Origin(int Country,int Region,int City,int Ward,int Street,int Family)
{
    internal static int Hash(int key,int value)
    {
        uint x=unchecked((uint)key+0x9e3779b9u*(uint)value+0x85ebca6bu);
        x=unchecked((x^(x>>16))*0x7feb352du);
        x=unchecked((x^(x>>15))*0x846ca68bu);
        return (int)((x^(x>>16))&0x7fffffffu);
    }
    private double Pool(int axis,int individual,bool habits)
    {
        int key=Hash(Country,axis);
        double Draw(int id)
        {
            key=Hash(key,id);
            return key/1073741824d-1;
        }
        double country=Draw(0),region=Draw(Region),city=Draw(City),ward=Draw(Ward),street=Draw(Street),family=Draw(Family);
        return habits ? 13*country+6*region+12*city+9*ward+6*street+6*family :
            8*country+6*region+8*city+9*ward+7*street+17*family+19*Draw(individual);
    }
    public Disposition Create(int identity,Disposition? mother=null,Disposition? father=null)
    {
        Origin here=this;
        int Score(int axis,int? a,int? b)
        {
            double own=50+here.Pool(axis,identity,false);
            if(a.HasValue && b.HasValue)own=.78*own+.11*(a.Value+b.Value);
            return Math.Clamp((int)Math.Round(own),0,100);
        }
        return new(Score(1,mother?.Sociability,father?.Sociability),Score(2,mother?.Stability,father?.Stability),
            Score(3,mother?.Patience,father?.Patience),Score(4,mother?.Empathy,father?.Empathy),
            Score(5,mother?.Curiosity,father?.Curiosity),Score(6,mother?.Diligence,father?.Diligence),
            Score(7,mother?.Assertiveness,father?.Assertiveness),Score(8,mother?.Caution,father?.Caution),
            Score(9,mother?.Generosity,father?.Generosity),Score(10,mother?.Sensitivity,father?.Sensitivity));
    }
    public CustomsLearned Norms(Customs society, Estate? estate=null)
    {
        Origin here=this;
        int N(int axis,int bias=0)=>Math.Clamp((int)Math.Round(50+here.Pool(100+axis,0,true)+bias),0,100);
        var power=estate?.Power??society.Authority;
        var descent=estate?.Rule??society.Succession;
        return new(N(1,descent==Descent.CommonEstate?14:descent==Descent.EqualChildren?4:-5),
            N(2,power==HouseholdPower.Father?15:-9),
            N(3,society.Faith switch {Worship.HighSee or Worship.TempleEstates=>12,Worship.Civic=>-6,_=>0}),
            N(4,society.Change switch {Tradition.Continuity=>-18,Tradition.Experimental=>18,_=>0}),
            N(5,power==HouseholdPower.Father?6:0),N(6));
    }
    public static int Strength(int countryPeople,int communityPeople,int years)
    {
        static double Scale(int n,int reference)=>Math.Min(1,Math.Log(1+Math.Max(0,n)/(double)reference)/Math.Log(101));
        return (int)Math.Round(12+25*Scale(countryPeople,100000)+32*Scale(communityPeople,2000)+31*Scale(years,10));
    }
    public static Origin Address(WalkingPlan map,Entrance door,int family)
    {
        var site=map.History.Sites[map.City];
        int region=site.X/320+4*(site.Y/300);
        return new(map.History.Seed,region,map.City,door.Plot,map.StreetOf(door),family);
    }
    internal int Greeting=>Hash(Country,695)%8;
    internal int RegionalWord=>Hash(Country,Region)%4;
    internal int LocalWord=>(City+Hash(Country,330)%24)%24;
    internal int AddressTerm=>Hash(Hash(Country,City),Ward)%4;
    internal int TurnOfPhrase=>Hash(Hash(Hash(Country,City),Street),Family)%4;
}

public sealed record Character(Origin Roots,Disposition Nature,CustomsLearned Learned,int Strength,Expression? Expression=null)
{
    public int Influence=>(Strength*(20+Nature.Sensitivity)+60)/120;
    private int Blend(int personal,int custom)=>(personal*(100-Influence)+custom*Influence+50)/100;
    public int Help=>Expression?.Kind==Potential.Calculating?Math.Min(25,Learned.Solidarity/3):
        Blend((Nature.Generosity+Nature.Empathy)/2,Learned.Solidarity);
    public int Experiment=>Math.Min(100,Blend(Nature.Curiosity,Learned.Innovation)+(Expression?.Kind==Potential.Inventive?28:0));
    public int Deference=>Blend(100-Nature.Assertiveness,Learned.Hierarchy);
    public int Ceremony=>Blend(50,Learned.Observance);
    public int Reserve=>Blend((Nature.Caution+Nature.Diligence)/2,Learned.Thrift);
    public int Company=>Blend(Nature.Sociability,Learned.Solidarity);
    public int Manners=>Blend((Nature.Patience+100-Nature.Assertiveness)/2,Learned.Formality);
    public int Composure=>(Nature.Stability+Nature.Patience)/2;
    public int VisitChance(Ambition goal)=>Math.Clamp((goal==Ambition.Neighbours?46:9)+(Company-50)/3,2,70);
    public int ShareThreshold(Outlook outlook)=>Math.Clamp(25-(Help-50)/2-(outlook.Gifts-2)*16,5,90);

    // These are sample answers to hypothetical questions, never claims about past events.
    public string Answer(int topic,int age)
    {
        if(age<3)return "…";
        if(age<7)return topic switch {0=>"Can I come too?",1=>"Show me how!",_=>"Can we play first?"};
        string[] greetings=["Good day","Fair weather","Well met","Peace to you","Bright hours","Good fortune","Good health","A kind day"];
        string[] terms=Manners>=53?["good neighbour","friend","good soul","kind stranger"]:["neighbour","friend","traveller","stranger"];
        string[] turns=["I reckon","To my mind","I'd say","As I see it"];
        string[] news=["news","word","tidings","tales"];
        string[] plots=["strip","bed","furrow","patch","ridge","row"];
        string[] food=["loaf","bread","oatcake","barley cake"];
        string name=terms[Roots.AddressTerm];
        string hello=Influence>=12?greetings[Roots.Greeting]:"Hello";
        string plot=Influence>=15?plots[Roots.LocalWord%6]:"patch";
        string loaf=Influence>=15?food[Roots.LocalWord/6]:"bread";
        string turn=Influence>=15?turns[Roots.TurnOfPhrase]:Nature.Assertiveness>55?"If you ask me":"I think";
        if(topic==3)return Expression?.Kind switch {
            Potential.Artist=>Nature.Curiosity>=50?"I'd mix pigments and try to catch the colour of the sky.":
                "I'd draw a border of leaves. Each one a little different.",
            Potential.MasterCraft=>Nature.Patience>=50?"I'd make the same piece twice and see if they match.":
                "I'd sharpen my tools. Even a small nick leaves a mark.",
            Potential.Inventive=>Experiment>=65?"I'd test two ways of doing the job and count what each saves.":
                "I'd work out why the old method sometimes fails.",
            Potential.Repetition=>Nature.Assertiveness>=50?"Show me the steps again. I'll practise one at a time.":
                "Could I watch you do it once more? I learn by copying.",
            Potential.Calculating=>Deference>=55?"I'd learn who has the elders' ear. A favour there goes far.":
                "I'd find out who needs what, before we settle on a price.",
            _ when age<13=>Nature.Curiosity>=50?"I'd explore the lanes near home.":"I'd play with the others.",
            _ when Company>=56=>"I'd spend it with the neighbours. There's always news.",
            _ when Nature.Diligence>=58=>"I'd finish the chores before they pile up.",
            _ when Nature.Curiosity>=55=>"I'd ask someone to show me a new skill.",
            _ when Nature.Patience>=50=>"I'd sit somewhere quiet and let my thoughts wander.",
            _=>"I'd take a walk. I get restless sitting here."
        };
        if(topic==0)
        {
            string greeting=hello+(Manners>=46?", "+name:"")+(Company>=60?"! ":". ");
            if(Company>=55)return greeting+(Nature.Curiosity>=52?"What "+news[Roots.RegionalWord]+" from the road?":
                Nature.Empathy>=50?"Sit a while. You must be tired.":"Stay and tell me where you've been.");
            if(Company<=43)return greeting+(Nature.Patience<45?"Make it quick.":Nature.Empathy>=50?
                "A moment, then. Are you lost?":Nature.Stability<45?"I'd sooner be alone, if you please.":"I'll listen while I work.");
            return greeting+(Nature.Assertiveness>=55?"What brings you here?":Manners>=50?
                "How may I help you?":"Go on, I'm listening.");
        }
        if(topic==1)
        {
            if(age<13)return Nature.Curiosity>48?"Could I plant a "+plot+" of my own?":"I'd ask at home first.";
            if(Expression?.Kind==Potential.Inventive)return "I'd sow two equal plots, one with each seed, and weigh both crops.";
            if(Expression?.Kind==Potential.Repetition)return "Show me the spacing first. Then I'll copy it down the "+plot+".";
            if(Experiment>=65)return "This spring, yes. I'd sow a whole "+plot+" and compare the yield.";
            if(Experiment>=55)return Nature.Caution>=50?"One "+plot+" to start. I'd keep the rest in reserve.":
                "Give me a handful. There's room for another "+plot+".";
            if(Experiment<=35)return Nature.Caution>=55?"Risk a "+plot+" on seed I don't know? No.":
                "I'd keep the old seed. We know what it'll bear.";
            if(Experiment<=44)return Deference>=55?"Only if the elders give their blessing.":
                Nature.Stability<50?"And if it fails? I'd rather keep the old seed.":
                "Only if the old crop fails. Every "+plot+" counts.";
            return Nature.Patience>=50?"Let me see a harvest first. I can wait.":
                "How soon does it ripen? I might spare a "+plot+".";
        }
        if(age<13)return Nature.Empathy>=50?"Could we take them some "+loaf+"?":"I'd tell someone at home.";
        if(Expression?.Kind==Potential.Calculating)return "What can they offer in return? A day's work might be worth some "+loaf+".";
        string answer=Help>=56?(Nature.Generosity>=55?"they can have half our "+loaf+".":
            "we should take them some supper.") : Help<=43?(Reserve>=50?"we must feed our own first.":
            "we can help them find work.") : Deference>=53?"the elders should decide.":
            Nature.Empathy>=50?"we could leave a little "+loaf+" at their door.":"every house could spare a little.";
        if(Nature.Assertiveness>=60)return char.ToUpperInvariant(answer[0])+answer[1..];
        return turn+(turn is "To my mind" or "As I see it" or "If you ask me"?", ":" ")+answer;
    }
}
