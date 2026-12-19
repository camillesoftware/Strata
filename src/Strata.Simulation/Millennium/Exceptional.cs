namespace Strata.Simulation.Millennium;

// Fictional propensities. These probabilities are design parameters, not prevalence data.
public enum Potential { Ordinary, Inventive, Repetition, Calculating, Artist, MasterCraft }
public sealed record Expression(Potential Kind,string Opportunity);
public readonly record struct Setting(int Age,Occupation Trade,int Population,int Means,bool Secure,
    bool Tutor,bool Market,bool Patron,bool DecisionMaker,int Practice,int StudyDays)
{
    public bool Craft=>Trade is Occupation.Joiner or Occupation.Potter or Occupation.Weaver;
    public Expression? Reveal(Potential latent)
    {
        if(Age<7)return null;
        bool trained=Practice>=60;
        bool responsibility=Age>=18 && DecisionMaker;
        return latent switch {
            Potential.Inventive when Secure && Tutor && (StudyDays>=30 || trained && Age>=13)
                =>new(latent,"Sustained practice and access to teaching"),
            Potential.Inventive when Secure && Age>=16 && trained && (Craft || Trade==Occupation.Farmer)
                =>new(latent,"Experience and spare time to test improvements at work"),
            Potential.Repetition when (Tutor && Age<13 || Age>=13 && Age<=17 || Trade is Occupation.Merchant or Occupation.Scholar)
                =>new(latent,"Lessons, a new trade or unfamiliar calculations"),
            Potential.Calculating when responsibility && (Trade==Occupation.Merchant || Means>=60 || !Secure)
                =>new(latent,"Control of provisions or bargaining for the household"),
            Potential.Artist when Age>=13 && Secure && trained && Market && Patron &&
                (Population>=2500 && Means>=40 || Craft && Means>=65 && Practice>=240)
                =>new(latent,Population>=2500?"A patron, materials and access to a market":"An established family craft and a rare local patron"),
            Potential.MasterCraft when Age>=13 && Secure && Craft && trained && Market
                =>new(latent,"Skilled bench work with access to customers"),
            _=>null
        };
    }
}

public static class Exceptional
{
    public static Potential Draw(int seed,int identity)
    {
        uint x=unchecked((uint)seed*0x9e3779b9u+(uint)identity*0x85ebca6bu+0x632be5abu);
        x=unchecked((x^(x>>16))*0x7feb352du);
        x=unchecked((x^(x>>15))*0x846ca68bu);
        return ((x^(x>>16))%10000) switch {
            <35=>Potential.Inventive, <110=>Potential.Repetition, <155=>Potential.Calculating,
            <245=>Potential.Artist, <315=>Potential.MasterCraft, _=>Potential.Ordinary
        };
    }
    public static string Focus(Potential kind)=>kind switch {
        Potential.Inventive=>"Testing a new method",Potential.Repetition=>"Learning through repetition",
        Potential.Calculating=>"Bargaining for an advantage",Potential.Artist=>"Drawing and ornament",
        Potential.MasterCraft=>"Precision craft",_=>"Everyday work"
    };
}
