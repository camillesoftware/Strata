using System.Numerics;
using System.Text.RegularExpressions;

namespace Strata.Simulation.Millennium;

public sealed partial class WalkingPlan
{
    // The street client already has these titles, including restored surveys.
    // Build an index only for a plan where somebody actually asks for directions.
    private IReadOnlyDictionary<Entrance,Property>? titles;
    internal readonly record struct Contact(Entrance Door,Resident Worker,bool Workshop);
    private ILookup<Occupation,Contact>? trades;
    public void IndexAddresses(IReadOnlyDictionary<Entrance,Property> frontages)
    {
        titles=frontages;trades=null;
    }
    internal ILookup<Occupation,Contact> Trades
    {
        get
        {
            if(trades!=null)return trades;
            var book=titles==null?History.Properties(City,Year):null;
            IEnumerable<Contact> Adults()
            {
                foreach(var door in Doors)
                {
                    if(!door.Home)continue;
                    var title=titles==null?book!.At(door.Plot,door.First):titles[door];
                    foreach(var worker in title.Residents)
                        if(Year-worker.Born>=18)yield return new(door,worker,title.Trade==worker.Job);
                }
            }
            return trades=Adults().ToLookup(a=>a.Worker.Job);
        }
    }
}

public enum Familiarity { Unknown, Ward, Address }

// The directory belongs to one survey. A speaker only knows a subset of it,
// filtered again at disclosure time for the relationship with the visitor.
public sealed class CityKnowledge
{
    public const string Source="City knowledge";
    internal const string ShortSupper="We didn't have enough for everyone tonight.";
    private readonly WalkingPlan map;
    private readonly Entrance home;
    private readonly Entrance[] places;
    private readonly Entrance? neighbour;
    private readonly Resident resident;
    private readonly int age;
    private readonly Character character;
    private readonly (int Eaten,int Needed,int Bought,bool Witness)? supper;
    private readonly float reach;
    private readonly bool travels;
    private readonly WardSite[] wards;
    private static readonly Occupation[] Jobs=Enum.GetValues<Occupation>();
    private static readonly Facility[] Services=Enum.GetValues<Facility>();

    internal CityKnowledge(WalkingPlan town,LivingHouse house,PersonDay person,int minute)
    {
        map=town;home=house.Door with {First=house.Title.Number};
        neighbour=house.Neighbour?.Door;resident=person.Member;
        age=person.Age;character=person.Character;
        // A snapshot, so an early conversation cannot consult a future meal.
        if(age>=18 && person.Agenda.Any(e=>e.Action==Duty.Supper && e.End<=minute))
            supper=(house.Eaten,house.Members.Length,house.Bought,house.Members.Count(p=>p.Age>=18)>1);
        wards=map.History.Valley(map.City).Wards;
        // An errand is evidence only after arrival. Outbound travel and the
        // rest of today's private schedule cannot reveal a destination early.
        places=person.Agenda.Where(e=>e.Start<=minute && e.Trip!=null && !e.Walking)
            .Select(e=>e.Trip!.Door).Append(home).Distinct().ToArray();
        travels=age>=18 && resident.Job is Occupation.Carrier or Occupation.Merchant;
        reach=age<8?18:age<13?45:
            35+character.Company+character.Nature.Curiosity+Math.Min(45,age)+(travels?180:0);
    }

    private string Bank(int plot)=>wards[plot].South?"south bank":"north bank";
    private float Distance(Entrance door)=>places.Min(p=>Vector2.Distance(p.Gate,door.Gate))*WalkingPlan.MetresPerUnit;
    public Familiarity Knows(Entrance door,Occupation? trade=null)
    {
        if(!map.Connected(home.Gate,door.Gate))return Familiarity.Unknown;
        if(door.Gate==home.Gate || door==neighbour || places.Contains(door))return Familiarity.Address;
        float distance=Distance(door);
        bool local=door.Plot==home.Plot;
        bool colleague=age>=16 && trade==resident.Job;
        float radius=reach*(colleague?1.8f:1)*(door.Home?1:1.5f);
        if(distance<=radius || local && age>=13)return Familiarity.Address;
        if(age>=8 && (local || distance<=radius*2.5f || travels && !door.Home))
            return Familiarity.Ward;
        return Familiarity.Unknown;
    }

    internal IEnumerable<string> PublicFacts()
    {
        var site=map.History.Sites[map.City];
        yield return $"My part of {site.Name} is on the {Bank(home.Plot)}.";
        if(age<8)yield break;
        string role=map.City==map.History.Seat?"the capital":site.Port?"a seaport":"a river town";
        yield return $"It's {role}, known for {site.Product.ToString().ToLowerInvariant()}.";
        var kitchen=map.History.Years[map.Year-1].Cities[map.City].Kitchen;
        var dish=Enum.GetValues<Dish>().Where(d=>d!=Dish.Grain).MaxBy(d=>kitchen.Servings(d));
        if(kitchen.Servings(dish)>0)yield return $"People here cook {kitchen.Name(dish)}.";
    }

    private Reply Say(string text,string evidence,Entrance? pin=null)=>new(text,Source,evidence){Destination=pin};

    private Reply? Landmark(Facility kind)
    {
        var known=map.Sites.Where(b=>b.Kind==kind && b.Available>0)
            .Select(b=>map.Venue(b.Id)).Select(door=>(door,level:Knows(door)))
            .Where(p=>p.level!=Familiarity.Unknown).OrderByDescending(p=>p.level)
            .ThenBy(p=>Distance(p.door)).FirstOrDefault();
        if(known.level==Familiarity.Unknown)return null;
        var d=known.door;
        string name=kind.ToString().ToLowerInvariant();
        string area=$"Ward {d.Plot+1} on the {Bank(d.Plot)}";
        return known.level==Familiarity.Address?
            Say($"There's a {name} in {area}. Look for site {d.Site}.","Public place · "+name,d):
            Say($"I know there's a {name} in {area}, but I couldn't point out the door.","Known district");
    }

    private Reply AskAround(string subject)
    {
        if(age<8)return Say("I only know the houses near mine.","Close to home");
        var lead=Landmark(Facility.Shop)??Landmark(Facility.Tavern);
        return lead==null?Say($"I can't place {subject}. Try asking a carrier.","Outside familiar streets"):
            lead with {Text=$"I can't place {subject}. I'd ask around. "+lead.Text};
    }

    private Reply Locate(Occupation? trade,string? name,bool wary,bool friend,bool shop=false)
    {
        string subject=trade.HasValue?"the "+trade.Value.ToString().ToLowerInvariant():"that person";
        if(wary && !shop)return Say("I'm not giving out anyone's door. Ask at the market.","Guarded");
        var workers=trade.HasValue?map.Trades[trade.Value]:map.Trades.SelectMany(g=>g);
        var best=workers.Where(a=>(!shop || a.Workshop) && (name==null || a.Worker.Name.Equals(name,StringComparison.OrdinalIgnoreCase)))
            .Select(a=>(a.Door,a.Worker,Level:Knows(a.Door,a.Worker.Job)))
            .Where(a=>a.Level!=Familiarity.Unknown)
            .OrderByDescending(a=>a.Level).ThenBy(a=>Distance(a.Door)).FirstOrDefault();
        if(best.Level==Familiarity.Unknown)return AskAround(subject);
        var d=best.Door;
        string area=$"Ward {d.Plot+1} on the {Bank(d.Plot)}";
        string job=best.Worker.Job.ToString().ToLowerInvariant();
        bool guarded=!shop && !friend && character.Nature.Caution>character.Company+25;
        if(best.Level==Familiarity.Ward || guarded || age<8)
            return Say(guarded?$"Try {area}. I'll leave you to ask for the {job} there.":
                $"I've heard of a {job} in {area}. I don't know which house.","Known district");
        if(shop)return Say($"Try the {job}'s shop at house {d.First}, {area}.","Trade premises",d);
        bool self=best.Worker==resident && d.Plot==home.Plot && d.First==home.First;
        string who=self?$"I'm a {job}. I":$"{best.Worker.Name}, the {job},";
        string line=character.Nature.Patience<40 && !self?$"{best.Worker.Name}. House {d.First}, {area}.":
            $"{who} {(self?"live":"lives")} in house {d.First}, {area}.";
        if(!self && (friend || character.Help>=56))line+=" I'll point it out to you.";
        return Say(line,d.Plot==home.Plot?"Home ward":travels?"Trade contacts":"Familiar streets",d);
    }

    internal Reply? Answer(string input,SocialMemory? social,Exchange? last)
    {
        string q=Regex.Replace(input.ToLowerInvariant(),@"[^\p{L}\d]+"," ").Trim();
        bool Has(string pattern)=>Regex.IsMatch(q,@"\b(?:"+pattern+@")\b");
        if(supper is {} meal && Has("tonight|today|this evening") &&
            !Has("yesterday|tomorrow|last year|last night|neighbou?r|city|town") &&
            Has("did you eat|did everyone eat|did anyone go hungry|enough food|enough to eat|food book|supper tally"))
        {
            bool book=Has("food book|supper tally");
            if(book && social?.Wary==true)return Say("My food book is private.","Guarded");
            if(book)return Say($"We bought {meal.Bought} portions today. We ate {meal.Eaten} for {meal.Needed} at supper.","Supper tally");
            bool shortfall=meal.Eaten<meal.Needed;
            var risk=new DisclosureRisk(meal.Witness,meal.Bought>0,RecordShown:social?.SupperDisclosed==true,
                AnnouncedChecks:Has("check|verify|ask around"));
            var choice=Testimony.Weigh(character,shortfall && social?.Wary==true?28:0,risk,
                social?.Trust??45,social?.Resentment??0,privateMatter:shortfall);
            return Say(!shortfall || choice.Mislead?"Everyone here ate tonight.":ShortSupper,"Household account");
        }
        if(map.History.Watershed!=null && Has("vegetables?|cabbage|peas|squash|kitchen gardens?") &&
            Has("grow|grew|harvest|harvested|eat|ate|cook|cooked|garden|gardens") &&
            !Has("next year|tomorrow|today|this year|years ago|where does|where is"))
        {
            if(map.Year==1 || age<8)return Say("Ask a grower about the last harvest.","Local memory");
            var kitchen=map.History.Years[map.Year-2].Cities[map.City].Kitchen;
            var beds=kitchen.Garden!;
            var garden=new[]{beds.Peas,beds.Cabbage,beds.Squash};
            var requested=garden.Where(b=>Has(b.Crop.ToString().ToLowerInvariant())).ToArray();
            if(requested.Length==0)requested=garden;
            string Describe(GardenBed bed)
            {
                string crop=bed.Crop.ToString().ToLowerInvariant();
                var stock=kitchen[bed.Crop];
                if(Has("eat|ate|cook|cooked"))
                    return stock.Used==0?$"we had no {crop} on the town menu":
                        $"we made {kitchen.Name(Dish.Peas+(bed.Crop-Ingredient.Peas))}";
                if(bed.Output==0)return $"{crop} gave us no harvest";
                if(resident.Job==Occupation.Farmer && age>=18)return $"we picked {crop} on day {bed.HarvestDay}";
                return $"we grew {crop}";
            }
            return Say("Last year "+string.Join(", ",requested.Select(Describe))+".","Garden harvest");
        }
        if(map.History.Watershed!=null && Has("water dispute|water council|water rights|river water|irrigation|millers? protesting|millers? on strike|water share|millers? walkout") &&
            !Has("next year|tomorrow|today|years ago|where does|where is"))
        {
            if(map.Year==1 || age<8)return Say("I don't remember a council meeting. Try asking at the market.","Local memory");
            var past=map.History.Years[map.Year-2].Cities[map.City];
            var vote=past.River!;
            string line=vote.Council switch {
                WaterOutcome.Agreement=>"The council reached an agreement.",
                WaterOutcome.Petition=>"A petition went before the council. There was no agreement.",
                WaterOutcome.Walkout=>"The water talks ended in a walkout.",
                _=>"There was no water dispute."};
            if(vote.Council!=WaterOutcome.Quiet && age>=13)
                line+=vote.FarmGrievance>vote.MillGrievance?" The growers wanted more water for the fields.":
                    " The millers wanted more water left in the river.";
            if(age>=18 && (travels || resident.Job is Occupation.Baker or Occupation.Farmer))
                line+=$" The mills lost {past.Climate!.Season!.MillDaysLost} days to low flow.";
            return Say($"Last year? {line}","Water council");
        }
        if(Has("last year|next year|years ago|used to|live with|living with|lives with|household|family|promise"))return null;
        if(last?.Reply.Source==Source && Regex.IsMatch(q,@"^(which house|which ward|what address|where exactly|where is that|what was the name|how do i get there|where (does|do) (he|she|they) live)$"))
            return last.Reply;
        if(Has("tell me about (this |the |your )?(town|city|neighbou?rhood)|what is (this |the |your )?(town|city) (known|famous) for|what do (people|you) (eat|cook) here|where are we"))
            return Say(string.Join(" ",PublicFacts()),"Local customs");
        if(!Has("where|find|looking for|directions|point me|way to|how (can|do) i (reach|get to)|which (ward|house)|address|who (is|sells)|do you know|is there|need (a|the)|any .*nearby"))return null;
        if(Has("where (do you live|is your (home|house))"))
            return social?.Wary==true?Say("I'll keep my address to myself.","Guarded"):
                Say($"My home is house {home.First} in Ward {home.Plot+1}, on the {Bank(home.Plot)}.","My home",home);
        if(Has("where (are you|is my|is your)|do you know me|who is (your|my)"))return null;
        foreach(var job in Jobs)
            if(Has(job.ToString().ToLowerInvariant()+@"s?") || job switch {
                Occupation.Butcher=>Has("butchery|buy meat|sells meat"),
                Occupation.Baker=>Has("bakery|bakehouse|buy bread|sells bread"),
                Occupation.Joiner=>Has("carpenter"),_=>false})
                return Locate(job,null,social?.Wary==true,social?.Standing=="Friend",
                    job is Occupation.Butcher or Occupation.Baker && Has("shop|store|butchery|bakery|bakehouse|buy|sells"));
        foreach(var kind in Services)
            if(Has(kind.ToString().ToLowerInvariant()+@"s?") || kind switch {
                Facility.Tavern=>Has("inn|pub"),Facility.Hospital=>Has("healer|doctor"),
                Facility.Shop=>Has("store"),Facility.Cemetery=>Has("graveyard"),_=>false})
                return Landmark(kind)??AskAround("a "+kind.ToString().ToLowerInvariant());
        if(Has("market|docks|harbou?r"))
        {
            var kind=Has("market")?QuarterKind.Market:QuarterKind.Docks;
            var district=map.History.Districts(map.City,map.Year);
            var door=map.Doors.Where(d=>district[d.Plot].Kind==kind && map.Connected(home.Gate,d.Gate))
                .OrderBy(d=>Distance(d)).FirstOrDefault();
            if(door==default || age<8 && Knows(door)==Familiarity.Unknown)return AskAround("that district");
            return Say($"The {(kind==QuarterKind.Market?"market":"docks")} district is in Ward {door.Plot+1}, on the {Bank(door.Plot)}.","Public landmark");
        }
        var named=Regex.Match(q,@"\b(?:where (?:does|did|is)|find|looking for|do you know) ([a-z]+ [a-z]+)(?: (?:live|lives|living|s house))?$");
        if(named.Success && !Regex.IsMatch(named.Groups[1].Value,@"^(the|a|an|your|my|his|her|their|this|that|any|you|we) "))
            return Locate(null,named.Groups[1].Value,social?.Wary==true,social?.Standing=="Friend");
        return null;
    }
}
