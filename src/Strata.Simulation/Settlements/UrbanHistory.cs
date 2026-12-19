namespace Strata.Simulation;

// A custom determines eligibility. A family must still find a vacancy and pay the fee.
public enum CityCustom { Hereditary, Guild, Open }
public enum Livelihood { Labour, Artisan, Master, Merchant }
public enum Advancement { None, Apprenticeship, FamilyWorkshop, Mastership, TradingLicence }
public readonly record struct CustomHistory(CityCustom First,int ChangeYear,CityCustom Later)
{
    public CityCustom In(int year)=>year<ChangeYear?First:Later;
}

public readonly record struct UrbanCourt(int Plot,int Beds,int Value);
public struct UrbanFamily
{
    public int Id, Arrival, Generation, Succession, HeirYear, Members;
    public int Balance, Opening, Income, Needs, Rent, Fee, InheritanceCost;
    // 1-based register number, retained across moves and succession.
    public int Carrier,FreightCharge,Distribution;
    public int JobSlot,BusinessBill,BusinessIncome;
    public int Trained, LastMove, PreviousPlot, LastRise, LastLoss;
    public Livelihood Work, Parent;
    public Advancement Route;
    public bool Sponsor;
    public readonly bool Balanced=>Balance==Opening+Income-Needs-Rent-Fee-InheritanceCost;
    public readonly bool Eligible(CityCustom custom)=>custom switch {
        CityCustom.Hereditary=>Parent>Work,
        CityCustom.Guild=>Sponsor || Parent>=(Work==Livelihood.Master?Livelihood.Merchant:Livelihood.Artisan),
        _=>true
    };
}

public sealed record UrbanYear(int Date,CityCustom Custom,UrbanFamily[] Families,
    int People,int Moves,int Entered,int Promoted,int Fell,int Heirs,int Apprentices,int Refused)
{
    public int Find(int id)=>Array.FindIndex(Families,f=>f.Id==id);
    public int Debt=>Families.Count(f=>f.Balance<0);
    public int Zero=>Families.Count(f=>f.Balance<=0);
    public double TopShare()
    {
        var assets=Families.Select(f=>Math.Max(0,f.Balance)).OrderDescending().ToArray();
        int n=Math.Max(1,(int)Math.Round(.014*assets.Length));
        return 100.0*assets.Take(n).Sum()/Math.Max(1,assets.Sum());
    }
}

public sealed class UrbanHistory
{
    public readonly record struct Outcomes(int Start,int Qualified,int NewLines,int Denied,int Higher,int Same,int Lower,int Moves)
    {
        public int Total=>Higher+Same+Lower;
    }
    public Outcomes Mobility(int changeYear,int end)
    {
        int start=end>=changeYear?changeYear:1;
        int qualified=0,newLines=0,denied=0,higher=0,same=0,lower=0,moves=0;
        for(int year=start;year<=end;year++)
        {
            var row=At(year);
            qualified+=row.Entered;denied+=row.Refused;moves+=row.Moves;
            foreach(ref readonly var family in row.Families.AsSpan())
            {
                if(family.LastRise==year && family.Route==Advancement.Apprenticeship && family.Parent==Livelihood.Labour)newLines++;
                if(family.HeirYear<start || year-family.HeirYear!=15)continue;
                if(family.Work>family.Parent)higher++;
                else if(family.Work<family.Parent)lower++;
                else same++;
            }
        }
        return new(start,qualified,newLines,denied,higher,same,lower,moves);
    }
    public readonly record struct Lease(int Plot,int Size,int Value);
    public readonly Lease[] Leases;
    public readonly CustomHistory Customs;
    private readonly CityYear[] market;
    private readonly Func<int,int,int>? annualValue;
    private readonly CountryYear[]? country;
    private readonly CityRole role;
    private readonly Func<int,int,int,int>? distance;
    private readonly int seed;
    private readonly List<UrbanYear> years=[];
    public UrbanHistory(int seed,CityYear[] market,IEnumerable<UrbanCourt> courts,CustomHistory customs,
        Func<int,int,int>? annualValue=null,CountryYear[]? country=null,CityRole role=CityRole.MerchantPort,Func<int,int,int,int>? distance=null)
    {
        this.country=country;this.role=role;this.distance=distance;
        this.seed=seed;this.market=market;Customs=customs;this.annualValue=annualValue;
        List<Lease> leases=[];
        // Split courts into tenancies. Small remainders can become single rooms.
        foreach(var court in courts)
        {
            for(int remaining=court.Beds;remaining>0;)
            {
                int size=country is {Length:>0}?Census.Size(leases.Count):Math.Min(remaining,2+Draw(court.Plot,remaining,11)%5);
                if(country is not {Length:>0} && remaining-size==1)size--;
                if(size>remaining)throw new InvalidOperationException("Court splits a census household.");
                leases.Add(new(court.Plot,size,court.Value));
                remaining-=size;
            }
        }
        Leases=leases.ToArray();
    }

    // Independent draws keep luck identical for the same family across cultural replays.
    private int Draw(int id,int date,int stream)
    {
        unchecked
        {
            uint k=(uint)seed*2654435761u ^ (uint)id*2246822519u ^ (uint)date*3266489917u ^ (uint)stream*668265263u;
            k^=k>>16;k*=0x7feb352d;k^=k>>15;k*=0x846ca68b;k^=k>>16;
            return (int)(k&0x7fffffff);
        }
    }
    public UrbanYear At(int year)
    {
        if(year<1 || year>market.Length)throw new ArgumentOutOfRangeException(nameof(year));
        while(years.Count<year)years.Add(Advance(years.Count+1));
        return years[year-1];
    }
    private UrbanFamily Arrive(int index,int date)
    {
        int id=date*100000+index;
        int draw=Draw(id,date,1)%100;
        var job=draw switch {<60=>Livelihood.Labour,<88=>Livelihood.Artisan,<97=>Livelihood.Master,_=>Livelihood.Merchant};
        return new UrbanFamily {Id=id,Arrival=date,Generation=1,Work=job,Parent=job,
            Succession=date+9+Draw(id,date,2)%21,Sponsor=Draw(id,date,3)%100<30,
            Balance=Draw(id,date,4)%39+(int)job*(int)job*35};
    }
    private void Succeed(ref UrbanFamily f,int year)
    {
        f.Parent=f.Work;f.Generation++;f.HeirYear=year;
        f.InheritanceCost=Math.Max(0,f.Balance)/3;
        f.Balance-=f.InheritanceCost;
        f.Succession=year+23+Draw(f.Id,year,12)%10;
        f.Trained=0;
        // Heirs retain connections but must earn their own trading rank.
        f.Work=f.Parent>=Livelihood.Artisan && Draw(f.Id,year,13)%100<75
            ?Livelihood.Artisan:Livelihood.Labour;
    }
    private static int Price(Lease l,int people)=>2+people*(2+l.Value/10);
    // Leases can be exchanged between families of equal size. A shrinking
    // city closes its last rooms, but it is the recorded emigrants who leave.
    private void RestoreLeases(UrbanFamily[] families,UrbanFamily[] prior,IndustryYear city,int date)
    {
        var before=new Dictionary<int,int>(prior.Length);
        for(int i=0;i<prior.Length;i++)before.Add(prior[i].Id,i);
        var displaced=new List<UrbanFamily>();
        for(int i=0;i<families.Length;i++)
        {
            int where=before[city.Homes[i].Id];
            var f=prior[where];f.JobSlot=i;
            if(where<families.Length)families[where]=f;
            else
            {
                f.LastMove=date;f.PreviousPlot=Leases[where].Plot;
                displaced.Add(f);
            }
        }
        var room=new Stack<int>[7];
        for(int i=0;i<room.Length;i++)room[i]=new();
        for(int i=0;i<families.Length;i++)if(families[i].Id==0)room[Leases[i].Size].Push(i);
        foreach(var f in displaced)families[room[Census.Size(f.JobSlot)].Pop()]=f;
    }

    // Split actual invoices by household size. The maintenance pool goes to
    // artisans, profits to masters and merchants. In a village with no such
    // trade the corresponding business is held in common.
    private void ClearFreight(UrbanFamily[] families,FreightOffice office,IndustryYear business,int people)
    {
        int owners=0,suppliers=0;
        foreach(ref var h in families.AsSpan())
        {
            if(h.Work>=Livelihood.Master)owners++;
            if(h.Work==Livelihood.Artisan)suppliers++;
        }
        static int Share(int total,int start,int units,int count)=>
            (int)((long)(start+units)*total/count-(long)start*total/count);
        int served=0,owner=0,supplier=0;
        int profit=business.Dividend;
        foreach(ref var h in families.AsSpan())
        {
            h.FreightCharge=Share(office.Bill,served,h.Members,people);
            h.BusinessBill=Share(business.Bill,served,h.Members,people);
            h.BusinessIncome=0;
            if(owners==0 || h.Work>=Livelihood.Master)
                h.BusinessIncome+=Share(profit,owner,1,owners==0?families.Length:owners);
            if(suppliers==0 || h.Work==Livelihood.Artisan)
                h.BusinessIncome+=Share(business.WoodIncome,supplier,1,suppliers==0?families.Length:suppliers);
            served+=h.Members;
            h.Distribution=0;
            if(owners==0 || h.Work>=Livelihood.Master)
                h.Distribution+=Share(office.Dividends,owner++,1,owners==0?families.Length:owners);
            if(suppliers==0 || h.Work==Livelihood.Artisan)
                h.Distribution+=Share(office.Suppliers,supplier++,1,suppliers==0?families.Length:suppliers);
            h.Income+=h.Distribution+h.BusinessIncome;
            // Replace five coins of basic consumption per head with the
            // actual private invoices for goods and transport.
            int change=h.FreightCharge+h.BusinessBill-5*h.Members;
            h.Needs+=change;
            h.Balance+=h.Distribution+h.BusinessIncome-change;
        }
    }

    // Exchange only equally sized leases. The benefit of shortening the
    // trip to a yard must justify any increase in next year's rent for both
    // households. Transfers take effect after the current accounts close.
    private int TradeRooms(UrbanFamily[] families,IndustryYear city,int date)
    {
        if(distance==null)return 0;
        int moves=0;
        Span<int> waiting=stackalloc int[7];
        waiting.Fill(-1);
        int start=Draw(0,date,76)%Math.Max(1,families.Length);
        for(int step=0;step<families.Length;step++)
        {
            int i=(start+step)%families.Length;
            ref var a=ref families[i];
            var job=city.Homes[a.JobSlot];
            if(job.Firm==0 || a.Members!=Leases[i].Size || a.Members<2 || a.LastMove>0 && date-a.LastMove<4 ||
                job.Previous==job.Firm && Draw(a.Id,date,77)%5!=0)continue;
            int j=waiting[a.Members];
            waiting[a.Members]=i;
            if(j<0 || Leases[i].Plot==Leases[j].Plot)continue;
            ref var b=ref families[j];
            int other=city.Homes[b.JobSlot].Firm;
            if(other==job.Firm)continue;
            int x=Leases[i].Plot,y=Leases[j].Plot;
            int dearer=Price(Leases[j],a.Members)-Price(Leases[i],a.Members);
            if(dearer>0 && a.Balance<dearer || dearer<0 && b.Balance< -dearer)continue;
            if(distance(date,x,job.Firm)-distance(date,y,job.Firm)<45+dearer*18 ||
                distance(date,y,other)-distance(date,x,other)<45-dearer*18)continue;
            a.PreviousPlot=x;b.PreviousPlot=y;
            a.LastMove=date;b.LastMove=date;
            (families[i],families[j])=(families[j],families[i]);
            waiting[a.Members]=-1;
            moves+=2;
        }
        return moves;
    }

    private UrbanYear Advance(int date)
    {
        var custom=Customs.In(date);
        var c=market[date-1];
        int count=0,residents=0;
        while(count<Leases.Length && residents<c.People)residents+=Leases[count++].Size;
        var families=new UrbanFamily[count];
        if(annualValue!=null)
            for(int i=0;i<count;i++)Leases[i]=Leases[i] with {Value=annualValue(date,Leases[i].Plot)};
        var prior=years.LastOrDefault()?.Families;
        int keep=Math.Min(prior?.Length??0,count);
        var nation=country is {Length:>0}?country[date-1]:null;
        var industry=nation?.Economy.At(role);
        if(industry!=null && industry.Homes.Length!=count)throw new InvalidOperationException("Incomplete housing register.");
        if(prior!=null && industry!=null && prior.Length>count)RestoreLeases(families,prior,industry,date);
        else if(prior!=null)Array.Copy(prior,families,keep);
        for(int i=keep;i<count;i++){families[i]=Arrive(i,date);families[i].JobSlot=i;}
        int entered=0,promoted=0,fell=0,heirs=0,apprentices=0,blocked=0,moves=0,people=0;
        int shortage=100*c.Shortage/Math.Max(1,c.People*12);
        int offers=Math.Max(0,c.Builders+c.Millers/2-shortage);
        // A rotating start gives newcomers a chance at the finite training places.
        int start=Draw(0,date,40)%Math.Max(1,count);
        for(int step=0;step<count;step++)
        {
            int i=(step+start)%count;
            ref var f=ref families[i];
            int members=Leases[i].Size-(i==count-1?Math.Max(0,residents-c.People):0);
            f.Members=members;people+=members;
            f.Opening=f.Balance;
            f.Fee=f.InheritanceCost=0;
            if(date==f.Succession){Succeed(ref f,date);heirs++;}
            int Chance(int stream)=>Draw(families[i].Id,date,stream)%100;
            bool eligible=f.Eligible(custom);
            bool crisis=shortage>0 || c.Blocked;
            if(f.Work>Livelihood.Labour && (f.Balance< -30 || Chance(5)<(crisis?10:1)))
            {
                f.Work--;f.LastLoss=date;fell++;
            }
            else if(f.Trained>0)
            {
                // Existing contracts survive a change of custom. Hunger delays graduation.
                if(!crisis && --f.Trained==0)
                {
                    f.Work=Livelihood.Artisan;f.Route=Advancement.Apprenticeship;f.LastRise=date;
                }
            }
            else if(!crisis && date>f.Arrival && date!=f.HeirYear)
            {
                int fee=custom==CityCustom.Open?8:22;
                if(f.Work==Livelihood.Labour && Chance(6)<10 && f.Balance>=fee)
                {
                    if(!eligible)blocked++;
                    else if(offers>0)
                    {
                        f.Trained=4;f.Fee=fee;offers--;
                    }
                }
                else if(f.Work==Livelihood.Artisan && f.Balance>=85 && Chance(7)<6)
                {
                    if(!eligible)blocked++;
                    else
                    {
                        f.Work=Livelihood.Master;f.LastRise=date;f.Fee=65;
                        f.Route=f.Parent>=Livelihood.Master?Advancement.FamilyWorkshop:Advancement.Mastership;
                    }
                }
                else if(f.Work==Livelihood.Master && f.Balance>=250 && Chance(8)<5)
                {
                    if(!eligible)blocked++;
                    else
                    {
                        f.Work=Livelihood.Merchant;f.Fee=180;f.LastRise=date;f.Route=Advancement.TradingLicence;
                    }
                }
            }
            if(f.LastRise==date){promoted++;if(f.Route==Advancement.Apprenticeship)entered++;}
            if(f.Trained>0)apprentices++;
            int pay=f.Work switch {Livelihood.Labour=>25,Livelihood.Artisan=>33,Livelihood.Master=>44,_=>63};
            int tradeLoss=c.Blocked && f.Work>=Livelihood.Master?30:0;
            // One member takes the actual seasonal wage instead of a generic
            // annual income. The rest of the household keeps its usual trade.
            var job=industry==null?default:industry.Homes[f.JobSlot];
            if(industry!=null && job.Id!=f.Id)throw new InvalidOperationException("Job identity lost.");
            f.Carrier=job.Carrier;
            int others=members-(f.Carrier==0 && job.Firm==0?0:1);
            f.Income=others==0?0:Math.Max(0,(others*pay+Chance(9)%31-15)*(100-tradeLoss-shortage/2)/100);
            if(f.Carrier>0)f.Income+=nation!.Freight.At(role).Residents[f.Carrier-1].Net;
            if(job.Firm>0)f.Income+=industry!.Firms[job.Firm-1].Wage;
            f.Needs=members*(17+shortage/4+(int)f.Work*3)+(f.Trained>0?4:0);
            f.Rent=Price(Leases[i],members);
            // A limited share of accumulated surplus goes on household consumption.
            f.Needs+=Math.Max(0,f.Balance)/12;
            f.Balance+=f.Income-f.Needs-f.Rent-f.Fee;
        }
        if(industry!=null)ClearFreight(families,nation!.Freight.At(role),industry,people);
        // Exchange equal-sized tenancies at year's end. This year's rent belongs to the old address.
        // Match households seeking cheaper rooms with households able to trade up.
        for(int size=2;size<=6;size++)
        {
            List<int> up=[],down=[];
            for(int i=0;i<count;i++)
            {
                ref var f=ref families[i];
                if(Leases[i].Size!=size || f.Members!=size || f.Arrival==date ||
                    f.LastMove>0 && date-f.LastMove<4)continue;
                if(f.Balance<0 || f.Rent*3>f.Income)down.Add(i);
                else if(f.Balance>=90 && f.Income>f.Needs+f.Rent+6)up.Add(i);
            }
            up.Sort((a,b)=>families[b].Balance.CompareTo(families[a].Balance));
            down.Sort((a,b)=>Leases[b].Value.CompareTo(Leases[a].Value));
            int j=0;
            foreach(int a in up)
            {
                if(j>=down.Count)break;
                int b=down[j];
                if(Leases[b].Value-Leases[a].Value<10 || Price(Leases[b],size)>families[a].Income/3)continue;
                j++;
                families[a].PreviousPlot=Leases[a].Plot;families[b].PreviousPlot=Leases[b].Plot;
                families[a].LastMove=families[b].LastMove=date;
                (families[a],families[b])=(families[b],families[a]);moves+=2;
            }
        }
        if(industry!=null)moves+=TradeRooms(families,industry,date);
        return new(date,custom,families,people,moves,entered,promoted,fell,heirs,apprentices,blocked);
    }
}
