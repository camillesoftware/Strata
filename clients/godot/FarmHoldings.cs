using System;
using System.Linq;
using System.Collections.Generic;

internal sealed partial class FarmValley
{
    // Owner is a resident in this year's census. Worker is the address supplying
    // this season's labour. A plot can retain its title while it lies idle.
    internal enum Transfer { None, Claim, Spouse, Child, Reclaimed, Restored, Clearing, Grant }
    internal readonly record struct Holding(Member? Owner,int Worker,int Since,Transfer Change)
    {
        internal bool Borrowed=>Worker>=0 && Owner!=null && Worker!=Owner.Site;
        internal string Reason=>Change switch {
            Transfer.Spouse=>"inherited from spouse",Transfer.Child=>"inherited from parent",
            Transfer.Restored=>"family claim restored",Transfer.Clearing=>"settler's first use",
            Transfer.Grant=>"granted by the lord",Transfer.Claim=>"first clearing",Transfer.Reclaimed=>"claimed from the village",
            _=>"unclaimed"};
    }

    private void AllocateLand(int y,Roll roll,HashSet<int> deaths,bool watered)
    {
        var residents=roll.Members.ToDictionary(m=>m.Id);
        var law=Rules.At(y+1);
        var leaders=new Member?[Lots.Count];
        var labour=new float[Lots.Count];
        float fishing=Fish[y].Work/Math.Max(1,roll.Members.Count(m=>m.Worker));
        foreach(var m in roll.Members)
        {
            if(!m.Worker)continue;
            labour[m.Site]+=2.35f-fishing;
            if(leaders[m.Site] is not {} head || m.Age>head.Age)leaders[m.Site]=m;
        }
        var homes=Enumerable.Range(0,Lots.Count).Where(i=>leaders[i]!=null).ToArray();
        // Keep siblings' shares close in area by assigning intact plots largest
        // first. Children can hold a title before they can personally work it.
        var shares=new Dictionary<(int parent,int child),float>();
        foreach(var f in Parcels.OrderByDescending(p=>p.Area))
        {
            var prior=y==0?default:f.Register[y-1];
            Member? owner=null;
            var change=prior.Change;
            int since=prior.Since;
            if(prior.Owner is {} old)
            {
                if(!residents.TryGetValue(old.Id,out owner) && deaths.Contains(old.Id))
                {
                    if(residents.TryGetValue(old.Partner,out owner))change=Transfer.Spouse;
                    else if(law!=Succession.Reversion)
                    {
                        var heirs=roll.Members.Where(a=>a.ParentA==old.Id||a.ParentB==old.Id);
                        owner=law switch {
                            Succession.Eldest=>heirs.OrderByDescending(a=>a.Age).ThenBy(a=>a.Id).FirstOrDefault(),
                            Succession.Youngest=>heirs.OrderBy(a=>a.Age).ThenByDescending(a=>a.Id).FirstOrDefault(),
                            _=>heirs.OrderBy(a=>shares.GetValueOrDefault((old.Id,a.Id)))
                                .ThenBy(a=>f.Routes[a.Site].Effort).ThenBy(a=>a.Id).FirstOrDefault()
                        };
                        if(owner!=null)
                        {
                            var key=(old.Id,owner.Id);
                            shares[key]=shares.GetValueOrDefault(key)+f.Area;
                            change=Transfer.Child;
                        }
                    }
                    since=y+1;
                }
                // Emigration or a death without resident heirs releases the plot.
                if(owner!=null && owner.Site!=old.Site && owner.Id==old.Id)
                    Chronicle.Add((y+1,owner.Site,$"{owner.Name} brought parcel {f.Id+1} from home {old.Site+1}."));
                if(owner!=null && owner.Id!=old.Id)
                    Chronicle.Add((y+1,owner.Site,$"{owner.Name} inherited parcel {f.Id+1} from {old.Name}."));
            }
            if(Returns[y].Restored?.TryGetValue(f.Id,out int heir)==true)
            {
                owner=residents[heir];change=Transfer.Restored;since=y+1;
                Chronicle.Add((y+1,owner.Site,$"{owner.Name} recovered family parcel {f.Id+1}."));
            }
            f.Register[y]=owner==null?new(null,-1,0,Transfer.None):new(owner,-1,since,change);
        }
        // Retain the village ceilings for available land, pasture and clearing.
        // Each household also has its own finite pool of working adults.
        float available=roll.Budget-Fish[y].Work,preparation=available*(y==0?.29f:.105f),pasture=available*.37f;
        var choices=new List<(Parcel field,float priority)>();
        foreach(var f in Parcels)
        {
            if(f.Use=="Wild" || f.Use=="Orchard" && Rain<=640 && !watered && f.Opened==0)continue;
            var previous=y==0?default:f.Years[y-1];
            float keep=y==0||previous.Crop=="Wild"?0:previous.Crop=="Orchard"?410:110;
            float water=watered&&f.Canal&&Rain<700?130:0;
            float clearing=y==0||previous.Crop=="Wild"?Clearing(f,y==0?f.Soil.Wood:previous.Cover):0;
            float best=float.PositiveInfinity;
            foreach(int i in homes)best=Math.Min(best,f.Routes[i].Effort);
            // When reserves run low, prefer land that can yield a staple this year.
            bool lean=y==0 || Food[y-1].Stock<Food[y-1].Need/6 || Food[y-1].Short>0;
            float staple=lean && f.Use=="Arable"?135:0;
            if(float.IsFinite(best))choices.Add((f,best+clearing*270+f.Soil.Grade*6-keep-water-staple));
        }
        foreach(var (f,_) in choices.OrderBy(b=>b.priority))
        {
            float opening=f.Opened==0?f.Area*(1+Clearing(f,f.Soil.Wood)):0;
            if(opening>preparation || Grazing(f.Use)&&f.Area>pasture)continue;
            var title=f.Register[y];
            int worker=-1;
            float best=float.PositiveInfinity,spent=0;
            foreach(int i in homes)
            {
                float effort=f.Routes[i].Effort;
                float work=Labour(f,y,effort);
                if(work>available || work>labour[i])continue;
                // Owners have first refusal. A neighbour may cultivate an idle plot
                // for one season without acquiring the title.
                bool own=title.Owner?.Site==i;
                if(!own && effort>=best)continue;
                worker=i;spent=work;best=effort;
                if(own)break;
            }
            if(worker<0)continue;
            if(title.Owner==null)title=new(leaders[worker],worker,y+1,roll.UnderCharter?Transfer.Grant:
                f.Opened==0?Transfer.Claim:Returns[y].Settled?Transfer.Clearing:Transfer.Reclaimed);
            f.Register[y]=title with{Worker=worker};
            labour[worker]-=spent;available-=spent;preparation-=opening;
            if(Grazing(f.Use))pasture-=f.Area;
            if(f.Opened==0)f.Opened=y+1;
        }
    }
}
