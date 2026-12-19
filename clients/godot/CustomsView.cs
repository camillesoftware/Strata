using System;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

public partial class SurveyView
{
    private HFlowContainer socialBar=null!;
    private OptionButton successionBox=null!,authorityBox=null!,religionBox=null!,customBox=null!,driftBox=null!,studyBox=null!;
    private Button applySociety=null!;
    private bool useCustoms;
    private EmpireHistory? lastSociety;
    private static readonly string[] Rules=["Eldest son","Equal children","Joint estate"];
    private static readonly string[] Voices=["Father decides","Family council"];
    private static readonly string[] Faiths=["High See","Free assemblies","Quiet retreats","Temple estates","Civic life"];
    private static readonly string[] Temper=["Continuity","Negotiation","Experiment"];
    private void SocialControls(Control parent)
    {
        socialBar=Add(parent,new HFlowContainer{Visible=useCustoms});
        OptionButton Pick(string name,int width,string[] values,int start)
        {
            var list=Add(socialBar,new OptionButton{FitToLongestItem=false,ClipText=true,
                CustomMinimumSize=new(width,37),AccessibilityName=name,TooltipText=name});
            foreach(string value in values)list.AddItem(value);
            list.Select(start);
            list.ItemSelected+=_=>{emClock.Stop();applySociety.Text="Run changes";};
            return list;
        }
        var label=Add(socialBar,new Label{Text="FOUNDING CUSTOMS   ",SizeFlagsVertical=SizeFlags.ShrinkCenter});
        label.AddThemeColorOverride("font_color",Accent);
        label.AddThemeFontSizeOverride("font_size",14);
        successionBox=Pick("Who inherits the family estate",162,Rules,1);
        authorityBox=Pick("Who decides for each house",173,Voices,1);
        religionBox=Pick("Religious organization",180,Faiths,1);
        customBox=Pick("Attitude to new practices",153,Temper,1);
        driftBox=Pick("Allow customs to change over generations",162,["Fixed customs","Evolving laws"],1);
        studyBox=Pick("Extra funding for scholars in provisioned cities",164,["Guild study","Academies","Practical trials"],0);
        applySociety=ActionButton(socialBar,"Run history",()=>{GenerateEmpire(false);Report(lastSociety==null?7:11);});
        ActionButton(socialBar,"Compare",()=>Report(11));
    }
    private Customs? SettingsForRun()=>useCustoms?new Customs((Descent)successionBox.Selected,
        (HouseholdPower)authorityBox.Selected,(Worship)religionBox.Selected,(Tradition)customBox.Selected,driftBox.Selected==1,studyBox.Selected>0,studyBox.Selected==2):null;
    private void OpenCustoms()
    {
        useCustoms=true;
        ShowEmpire();
        socialBar.Visible=true;
        if(em.History.Society==null)GenerateEmpire(false);
        Report(7);
    }
    private void ChangeCustoms()
    {
        if(!useCustoms){OpenCustoms();return;}
        socialBar.Visible=!socialBar.Visible;
        if(socialBar.Visible)Report(7);
    }
    private string CompareCultures()
    {
        var h=em.History;
        if(lastSociety is not {Society:{} before} old || h.Society is not {} now)
            return "Choose a different founding custom and press Run changes. This compares the same town and year across two runs with the same seed and government.";
        var a=old.Years[em.Date-1].Cities[em.City];var b=h.Years[em.Date-1].Cities[em.City];
        string Row(string label,int x,int y)=>$"{label}    {x:N0}   →   {y:N0}\n";
        string Change(string x,string y)=>x==y?"":$"{x}   →   {y}\n";
        string law=Change(Rules[(int)before.Succession],Rules[(int)now.Succession])
            +Change(Voices[(int)before.Authority],Voices[(int)now.Authority])
            +Change(Faiths[(int)before.Faith],Faiths[(int)now.Faith])
            +Change(Temper[(int)before.Change],Temper[(int)now.Change])
            +Change(before.FieldTrials?"Practical trials":before.Academies?"Academies":"Guild study",now.FieldTrials?"Practical trials":now.Academies?"Academies":"Guild study")
            +Change(before.Evolve?"Evolving":"Fixed",now.Evolve?"Evolving":"Fixed");
        return $"PREVIOUS   →   CURRENT    /    Y{em.Date}\n"+(law==""?"Same settings\n":law)+"\n"+
            Row("Residents",a.Next,b.Next)+Row("Districts",a.Districts,b.Districts)+
            Row("Land partitions",a.Divisions,b.Divisions)+Row("Foundations",a.Shrines,b.Shrines)+
            Row("Rulings won",a.Interventions,b.Interventions)+Row("Discoveries",a.Ideas,b.Ideas)+
            Row("Adoptions",a.Applied,b.Applied)+Row("Open appointments",a.Offices,b.Offices)+
            Row("Rule changes",a.LawChanges,b.LawChanges)+Row("Unrest",a.Unrest,b.Unrest);
    }
    private string SocialReport(int report,CityLedger c)
    {
        var h=em.History;
        if(h.Society is not {} law)return "Open Cultures to run this country with inheritance, religion and learning.";
        if(report==11)return CompareCultures();
        if(report==12)return CommunityReport();
        if(report==7)
        {
            var line=c.Estates[emLine.Selected];
            string last=line.Since==1?"No transfer yet":$"Y{line.Since}   ·   {Rules[(int)line.LastRule]}";
            string child=line.FirstSon==0?"No sons":$"First son   ·   Child {line.FirstSon}";
            return $"NEXT SUCCESSION\n{Rules[(int)line.Rule]}   ·   {Voices[(int)line.Power]}\nDeciding voices   {line.Votes}\n\nLAST SUCCESSION\n{last}\nChildren   {line.Children}   ·   {child}\nLand split off   {line.Separated/100.0:N2}% of city\nSenior title   {line.SeniorLand/100.0:N2}% of city\nFamily branches   {line.Branches}\n\nCITY TO DATE\n{c.SuccessionCount} transfers   ·   {c.Divisions} splits\n{c.Disinherited} excluded siblings\n{c.LawChanges} changes in custom";
        }
        if(report==8)
        {
            string role=law.Faith switch {
                Worship.HighSee=>"A high prelate can overrule the crown and commission great sanctuaries.",
                Worship.Assemblies=>"Independent congregations petition local councils for schools and relief.",
                Worship.Retreats=>"Monastic communities teach and care for the poor without a formal vote.",
                Worship.TempleEstates=>"Landholding temples contest local spending with officials.",
                _=>"No established religious institution draws from the public purse."};
            return $"{Faiths[(int)law.Faith].ToUpperInvariant()}\n{role}\n\nPower index   {c.Mandate}\nRulings won   {c.Interventions} of {c.Petitions}\nFoundations   {c.Shrines}\n\nTHIS YEAR   /   COINS\nDecree transfer   {c.DecreeTransfer:+#,0;-#,0;0}\nGrant   {c.Levy:N0}\nRelief   {c.Alms:N0}   ·   Schools   {c.Schools:N0}\nConstruction   {c.Construction}\nEndowment   {c.Endowment:N0}\n"+(c.Dispute?(c.Override?"Petition granted":"Petition denied"):"");
        }
        if(report==9)
            return $"KNOWLEDGE   /   {Temper[(int)law.Change]}\nOpenness   {c.Openness} / 100\nScholars now   {c.Scholars:N0}\nSchool spending   {c.Schools:N0}\nAcademy spending   {c.AcademyCost:N0}\nOf which trials   {c.TrialCost:N0}\n\nSINCE FOUNDING\nLocal discoveries   {c.Ideas}\nImported techniques   {c.Imported}\nAdopted   {c.Applied}\nWater   {c.Hydraulics}   ·   Storage   {c.Granaries}\nPrinting   {c.Printing}   ·   Craft   {c.Craft}\nAwaiting adoption   {c.Ideas+c.Imported-c.Applied}\nReview delays   {c.Delays}\nOpen appointments   {c.Offices:N0}\n\nScholars require food reserves. Techniques can spread along active trade routes.";
        var groups=Enumerable.Range(0,EmpireHistory.Plots).Select(p=>h.OriginsOf(em.City,p,em.Date))
            .Where(o=>o.Since>0).GroupBy(o=>o.Why).OrderByDescending(g=>g.Count());
        return "DISTRICT FOUNDERS\n"+string.Join("\n",groups.Select(g=>$"{g.Key}   {g.Count()}"))+
            $"\n\nTHIS YEAR\nSites considered   {c.Offers:N0}\nRefusals   {c.Refusals:N0}\nProjects   {c.Projects:N0}\n\nSelect a district to see its original patron, motive and the sites considered.";
    }
    private string FoundingStory(int plot)
    {
        var h=em.History;
        var o=h.OriginsOf(em.City,plot,em.Date);
        if(o.Since==0)return "";
        var s=h.Sanctuaries(em.City).FirstOrDefault(x=>x.Plot==plot && x.Year<=em.Date);
        return $"\nHouse {EmpireHistory.Houses[o.House]}   ·   {o.Why}\n{o.Offers} sites   ·   {o.Refused} refusals"+LocalStory(plot)+
            (s.Year>0?$"\n{Faiths[(int)h.Society!.Faith]}   ·   Y{s.Year}":"");
    }
}
