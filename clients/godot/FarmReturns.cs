using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class FarmValley
{
    internal enum LandRight { Heirs, FirstUse, Charter }
    internal readonly ReturnYear[] Returns;
    internal readonly record struct ReturnYear(int VacantSince,string? Decision,int Claims=0,int Homes=0,
        Dictionary<int,int>? Restored=null,Dictionary<int,string>? Hearings=null,Dictionary<int,Member>? Evidence=null)
    {
        internal bool Settled=>Homes>0;
        internal int Disputed=>Hearings?.Count??0;
        internal int Example=>Hearings?.Keys.FirstOrDefault(-1)??-1;
    }

    private sealed partial class Community
    {
        // A displaced family can petition only for parcels it actually owned in this occupation.
        // Outside the valley we model one potential child per emigrant, not a second census.
        private readonly Dictionary<int,(Villager Parent,int Born)> branches=[];
        private readonly Dictionary<Parcel,List<Member>> deeds=[];
        private int vacantSince,occupiedSince=1;
        private bool underCharter;
        private void RecordExit(Villager p)
        {
            int born=Math.Max(y+1,p.Born+22+p.Id%7);
            branches[p.Id]=(p,born-p.Born<=42?born:int.MaxValue);
        }
        private void Abandon()
        {
            vacantSince=y;underCharter=false;
            deeds.Clear();
            foreach(var f in valley.Parcels)
            {
                // Record competing claims in reverse order of possession.
                var owners=new List<Member>();
                for(int t=y-2;t>=occupiedSince-1;t--)
                {
                    if(f.Register[t].Owner is not {} former)continue;
                    if(!owners.Any(a=>a.Id==former.Id))owners.Add(former);
                }
                if(owners.Count>0)deeds[f]=owners;
            }
            string reason="The last household is gone. The village register closes.";
            valley.Returns[y-1]=new(y,reason);
            Note(-1,reason);
        }

        private void TryReturn(bool route)
        {
            int empty=y-vacantSince;
            var right=valley.Rules.Vacant;
            var market=valley.Exchange(y-2);
            // A child who left with a parent keeps their identity. If too old,
            // a child born in exile can instead claim through that parent.
            var next=new Dictionary<int,List<int>>();
            void Petition(int? owner,int claimant)
            {
                if(owner==null)return;
                if(!next.TryGetValue(owner.Value,out var candidates))next[owner.Value]=candidates=[];
                candidates.Add(claimant);
            }
            foreach(var (p,born) in branches.Values)
            {
                bool self=y-p.Born is >=19 and <=55;
                bool child=born<=y && y-born is >=19 and <=55;
                if(child)Petition(p.Id,-p.Id);
                if(!self && !child)continue;
                int who=self?p.Id:-p.Id;
                Petition(p.A?.Id,who);Petition(p.B?.Id,who);
            }
            var petitions=deeds.Select(d=>(Plot:d.Key,Owners:d.Value.Where(o=>next.ContainsKey(o.Id)).ToArray()))
                .Where(d=>d.Owners.Length>0)
                .Select(d=>(d.Plot,d.Owners,Ids:d.Owners.Select(o=>next[o.Id][0]).Distinct().ToArray())).ToArray();
            var evidence=petitions.ToDictionary(d=>d.Plot.Id,d=>d.Owners[0]);
            var awards=petitions.GroupBy(d=>d.Ids[0]).ToDictionary(g=>g.Key,g=>g.Select(d=>d.Plot).ToArray());
            var eligible=awards.Keys.OrderByDescending(id=>awards[id].Sum(p=>p.Area)).ThenBy(id=>id).ToArray();
            int filed=petitions.SelectMany(d=>d.Ids).Distinct().Count();
            void Wait(string why)=>valley.Returns[y-1]=new(vacantSince,why,filed);
            if(!route){Wait("The road is closed. No households can enter.");return;}
            if(empty<2){Wait("The survey of abandoned homes takes two seasons.");return;}
            bool kin=right==LandRight.Heirs && empty<25;
            bool grant=right==LandRight.Charter;
            if(kin && eligible.Length==0)
            {
                Wait($"No adult heir can return. Claims expire in year {vacantSince+25}.");return;
            }
            if(grant && (empty<4 || market.Clerks==0 || market.Shortage>0 || market.Stock<market.People*2))
            {
                Wait("The lord withholds a charter pending four vacant years, a clerk and two months of grain.");return;
            }
            // Incoming farmers need old, reachable fields as well as shelter.
            var fields=valley.Parcels.Where(p=>p.Opened>0 && p.Use=="Arable").ToArray();
            if(fields.Length==0){Wait("No former arable fields are available.");return;}
            int limit=kin?eligible.Length:grant?3:2;
            var restored=new Dictionary<int,int>();
            var families=new List<string>();
            var proof=new Dictionary<int,Member>();
            for(int n=0;n<limit;n++)
            {
                int id=kin?eligible[n]:0;
                var plots=kin?awards[id]:fields;
                // Prefer surviving cottages. Trade repair cost against repeated walks.
                int site=Addresses().Where(i=>living.All(p=>p.Site!=i) &&
                    (sites[i].Built!=0 || Works.Stock.Covers(Hall)) &&
                    fields.Any(p=>float.IsFinite(p.Routes[i].Effort)))
                    .Select(i=>(i,cost:plots.Min(p=>p.Routes[i].Effort)+(sites[i].Built==0?145:0)))
                    .Where(a=>float.IsFinite(a.cost)).OrderBy(a=>a.cost).ThenBy(a=>a.i)
                    .Select(a=>a.i).FirstOrDefault(-1);
                if(site<0)break;
                if(sites[site].Built==0 && !Build(site))break;
                if(kin)
                {
                    var (relative,born)=branches[Math.Abs(id)];
                    Villager heir;
                    if(id>0)
                    {
                        heir=relative;heir.Site=site;living.Add(heir);
                    }
                    else heir=Add(site,y-born,relative.Family,random.Next(2)==0,relative);
                    var spouse=Add(site,Math.Clamp(y-heir.Born+2,21,55),Family(),!heir.Mother);
                    heir.Partner=spouse;spouse.Partner=heir;inward+=2;
                    foreach(var f in plots)
                    {
                        restored.Add(f.Id,heir.Id);
                        proof.Add(f.Id,evidence[f.Id]);
                    }
                    families.Add(heir.Family);
                    Note(site,$"{heir.Full} and {spouse.Full} recovered {plots.Length} family plots through former holders including {proof[plots[0].Id].Name}.");
                }
                else
                {
                    Found(site,true);
                    families.Add(living.First(p=>p.Site==site).Family);
                    Note(site,grant?"The lord granted this holding for labour service.":"Settlers from a neighbouring village claim land by working it.");
                }
            }
            if(families.Count==0){Wait("No reachable cottage or timber for a new hall.");return;}
            string decision=kin?$"Heirs recovered {restored.Count} plots ahead of outside settlers.":
                grant?"The lord issued a charter. One eighth of farm labour goes to the estate.":
                right==LandRight.Heirs?"Family protection expired. The first cultivator takes each plot.":
                "First cultivation takes priority over former titles.";
            var names=families.GroupBy(n=>n).Select(g=>g.Count()==1?g.Key:$"{g.Key} (×{g.Count()})");
            string news=$"{string.Join(", ",names)} settled after {empty} vacant years. {decision}";
            var disputes=petitions.Where(d=>d.Ids.Length>1 && (!kin || restored.ContainsKey(d.Plot.Id))).ToArray();
            var hearings=new Dictionary<int,string>();
            foreach(var (field,owners,ids) in disputes)
            {
                string latest=owners[0].Name,earlier=owners.First(o=>next[o.Id][0]==ids[1]).Name;
                hearings[field.Id]=$"Parcel {field.Id+1} · {latest} and {earlier} both held it. "+
                    (kin?$"{latest} held it later. That family wins.":"Neither title gives priority.");
            }
            if(hearings.Count>0)Note(-1,hearings.Values.First());
            valley.Returns[y-1]=new(vacantSince,news,filed,families.Count,restored,hearings,proof);
            underCharter=grant;occupiedSince=y;
            Note(-1,news);
            branches.Clear();deeds.Clear();
        }
    }
}
