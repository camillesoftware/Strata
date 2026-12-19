namespace Strata.Simulation.Millennium;

// The speaker's estimate, never a read of the interviewer's hidden notebook.
// Stakes, loss of standing and reluctance all use the same design units.
public readonly record struct DisclosureRisk(bool OtherWitness,bool WrittenRecord,
    bool WitnessCited=false,bool RecordShown=false,bool AnnouncedChecks=false);

public readonly record struct DisclosureDecision(double Benefit,double Exposure,double RiskCost,
    double Reluctance,double NetGain)
{
    public bool Mislead=>Benefit>0 && NetGain>0;
}

public static class Testimony
{
    public static DisclosureDecision Weigh(Character speaker,int stake,DisclosureRisk risk,
        int trust,int resentment,bool privateMatter=false)
    {
        // Resentment only creates a benefit if there is something private to protect.
        // A dislike of the visitor alone never changes a public total.
        double privacy=privateMatter ? Math.Max(0,resentment-15)*.6 : 0;
        double benefit=Math.Max(0,stake)+privacy;
        var nature=speaker.Nature;
        double witness=risk.WitnessCited ? 0.86 : risk.OtherWitness ? (risk.AnnouncedChecks ? 0.66 : 0.18) : 0;
        double paper=risk.RecordShown ? 1 : risk.WrittenRecord ? (risk.AnnouncedChecks ? 0.80 : 0.22) : 0;
        double exposure=1-(1-witness)*(1-paper);
        double penalty=16+nature.Caution*.38+nature.Sensitivity*.16;
        double reluctance=2+speaker.Help*.10+nature.Diligence*.06+Math.Max(0,trust-40)*.28;
        // A caught falsehood loses both the hoped-for benefit and standing.
        double cost=exposure*penalty;
        return new(benefit,exposure,cost,reluctance,benefit*(1-exposure)-cost-reluctance);
    }
}
