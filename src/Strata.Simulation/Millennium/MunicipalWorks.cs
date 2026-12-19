namespace Strata.Simulation.Millennium;

public sealed partial class EmpireHistory
{
    private static int SizeLimit(Town t,int p,Facility kind)
    {
        var w=t.Valley.Wards[p];
        int limit=w.Area<1050?3:w.Area<1900?4:5;
        if(w.Soil.Grade>15 || w.Soil.Wet>13)limit--;
        if(kind==Facility.Church && t.Sacred[p]==0)limit=Math.Min(limit,3);
        return Math.Max(2,limit);
    }
    private int NewLot(Town t,int city,Facility kind,int date)
    {
        var book=t.Services!;
        int best=int.MinValue,plot=-1;
        for(int p=0;p<Plots;p++)
        {
            var b=t.Streetscape[p];var w=t.Valley.Wards[p];var g=w.Soil;
            if(b.Founded==0 || w.Protected || b.Kind==QuarterKind.Gardens)continue;
            if(book.Lots[p]>=Math.Clamp(w.Area/520,2,6))continue;
            if((kind==Facility.Cemetery && (g.Wet>=11 || g.Bank)) ||
                (kind is Facility.Hospital or Facility.Library && b.Kind==QuarterKind.Kilns))continue;
            int walk=t.MarketDistance[p],flow=t.Haul!.Flow[p];
            int fringe=t.Neighbours[p]<4?42:0;
            int access=(g.Trunk?26:0)+Math.Min(32,flow/80);
            int score=Roll(date/10,city,95900+p*10+(int)kind,40)-book.Lots[p]*36-g.Grade-g.Wet;
            score+=kind switch {
                Facility.Cemetery=>fringe+(t.Sacred[p]>0?60:0)+w.Area/140+Math.Min(30,walk/3),
                Facility.Camp=>fringe+access+(t.Bridgehead[p]!=0?30:0),
                Facility.Church=>b.Centre?48:access,
                Facility.Bank=>access+(b.Kind is QuarterKind.Market or QuarterKind.Guild?80:0)-walk/2,
                Facility.Library=>b.Kind is QuarterKind.Guild or QuarterKind.Palace?80:t.Sacred[p]>0?75:0,
                Facility.School=>(b.Kind is QuarterKind.Homes or QuarterKind.Hamlet?50:0)+Math.Min(35,b.Places/100),
                Facility.Hospital=>fringe+access+(t.Sacred[p]>0?35:0),
                Facility.Tavern=>access+(b.Kind==QuarterKind.Docks?65:0),
                _=>access+(b.Centre?44:0)+Math.Min(25,b.Places/100)};
            if(score>best){best=score;plot=p;}
        }
        return plot;
    }

    private void MunicipalWorks(int date,int city,Town t,ref int cash,ref int crews)
    {
        var book=t.Services!;var c=t.Row;var v=c.Services=new ServiceYear();
        int n=c.People;
        bool war=c.Events.HasFlag(Crisis.War);
        // Principal religious buildings were already paid for from the endowment.
        while(book.TempleCount<t.Temples.Count)
        {
            var temple=t.Temples[book.TempleCount++];
            var site=book.Add(Facility.Church,temple.Plot,-1,date);
            int size=Society!.Faith switch {Worship.HighSee=>4,Worship.TempleEstates=>3,_=>2};
            site.Events[0]=new(date,size,ServiceState.Open,BuildingEvent.Founded);
            v.Opened++;
        }
        var demand=book.Demand;
        demand[0]=book.Graves+n/35;
        demand[1]=Society!.Faith==Worship.Civic?0:n/6;
        demand[2]=n<2600?0:n/360+(date>1?Math.Min(n/260,Years[date-2].Cities[city].Illness/8):0);
        demand[3]=n<4500?0:n/13+Math.Min(n/10,c.Loans/160);
        bool teaching=date>1 && Years[date-2].Cities[city].Services!.Pupils>0;
        demand[4]=n<11000 || !teaching?0:n/12+t.Practice[2]*40;
        demand[5]=n/96+Math.Min(n/40,c.Transit/750);
        demand[6]=n/68;
        demand[7]=war?n/14:city==Seat || Sites[city].Port?n/72:n<12500?0:n/185;
        demand[8]=n<1500?0:n/17+Math.Min(n/30,c.Schools/3);

        // Spend only part of available revenue and labor. New facilities
        // serve from the next census. Unfunded buildings keep their footprint.
        int purse=Math.Min(cash/8,Math.Max(12,n/65)),hands=crews/8;
        int funds=purse,labor=hands;
        var choices=new SiteRecord?[9];
        Span<int> rank=stackalloc int[9],built=stackalloc int[9];
        rank.Clear();built.Clear();
        foreach(var s in book.Urban)
        {
            int k=(int)s.Kind;var old=s.Last;
            if(old.State==ServiceState.Open)
            {
                bool disaster=c.Climate is {DamagePerThousand:>0} weather &&
                    Roll(date,city,192000+s.Id,1000)<weather.DamagePerThousand*(1+old.Size*.11);
                if(s.Kind!=Facility.Cemetery && (disaster || (war && Roll(date,city,99100+s.Id,900)<8) ||
                   (date>1 && Years[date-2].Cities[city].Damage>0 &&
                   (!ClimateEnabled || Years[date-2].Cities[city].Events.HasFlag(Crisis.Fire)) && Roll(date,city,99200+s.Id,100)<6)))
                {
                    s.Change(date,old.Size,ServiceState.Damaged,disaster?BuildingEvent.Disaster:war?BuildingEvent.War:BuildingEvent.Fire);
                    v.Lost++;continue;
                }
                int use=s.Kind is Facility.Cemetery or Facility.Church?0:old.Size;
                if((built[k]>=demand[k]*2 && s.Kind!=Facility.Cemetery || use>funds) && s.Kind!=Facility.Church)
                {
                    if(++s.Idle>=15){s.Change(date,old.Size,ServiceState.Vacant,BuildingEvent.Closed);v.Lost++;continue;}
                }
                else s.Idle=0;
                built[k]+=s.Supply;
                if(funds>=use)
                {
                    funds-=use;v.Upkeep+=use;v.Active++;v.Capacity[k]+=s.Supply;
                }
                if(old.Size>=SizeLimit(t,s.Plot,s.Kind) || date-old.Year<8)continue;
            }
            else if(date-old.Year<2)continue;
            int priority=old.State switch {ServiceState.Damaged=>300,ServiceState.Vacant=>180,_=>60-old.Size*9};
            priority+=Math.Min(20,(date-old.Year)/8);
            if(priority>rank[k]){rank[k]=priority;choices[k]=s;}
        }
        // Alternate project order so a small budget cannot permanently
        // favor the same service. Extensions compete with new districts.
        for(int round=0;round<9 && funds>0 && labor>0;round++)
        {
            int k=(date+city+round)%9;
            if(built[k]>=demand[k])continue;
            var kind=(Facility)k;var site=choices[k];
            if(site!=null && site.Last.State==ServiceState.Open && built[k]>0 &&
                demand[k]>built[k]*2 && t.Expansion>book.Urban.Count/2 && date%3==0)site=null;
            int price=kind switch {
                Facility.Cemetery=>9,Facility.Church=>35,Facility.Hospital=>75,Facility.Bank=>65,
                Facility.Library=>110,Facility.Tavern=>18,Facility.Shop=>10,Facility.Camp=>30,_=>32};
            if(site!=null)price=site.Last.State==ServiceState.Open?price*site.Last.Size:price/2;
            int work=1+price/8;
            if(price>funds || work>labor || c.Shortage>0 && kind is not (Facility.Hospital or Facility.Cemetery))continue;
            if(site==null)
            {
                int plot=NewLot(t,city,kind,date);
                if(plot<0)continue;
                book.Add(kind,plot,-1,date);v.Opened++;
            }
            else
            {
                var old=site.Last;bool grow=old.State==ServiceState.Open;
                site.Change(date,old.Size+(grow?1:0),ServiceState.Open,old.State switch {
                    ServiceState.Damaged=>BuildingEvent.Restored,ServiceState.Vacant=>BuildingEvent.Reopened,_=>BuildingEvent.Extended});
                site.Idle=0;
                if(grow)v.Expanded++;else v.Repaired++;
            }
            labor-=work;funds-=price;
        }
        v.Spent=purse-funds;v.Work=hands-labor;cash-=v.Spent;crews-=v.Work;
        v.RuralPupils=book.RuralPupils;v.RuralCarriers=book.RuralCarriers;
        v.Pupils=Math.Min(n/10,v.Supply(Facility.School));
        v.Readers=Math.Min(v.Supply(Facility.Library),v.Pupils);
        v.Watch=Math.Min(v.Supply(Facility.Camp),n/45);
        v.Accounts=Math.Min(v.Supply(Facility.Bank),n/10);
        v.Stalls=Math.Min(v.Supply(Facility.Shop),n/52);
        v.Guests=Math.Min(v.Supply(Facility.Tavern),demand[5]);
        v.Jobs=v.Stalls+v.Guests/4+v.Pupils/24+v.Readers/60+v.Accounts/80+v.Watch/4;
        c.Jobs+=v.Jobs;
    }
    private static void CloseFacilities(Town t)
    {
        var c=t.Row;var v=c.Services!;var book=t.Services!;
        int capacity=v.Supply(Facility.Hospital)*7;
        int urgent=Math.Min(capacity,c.Illness+c.Victims);
        v.Admissions=urgent+Math.Min(capacity-urgent,c.People/35);
        v.DeathsAvoided=Math.Min(c.Illness,urgent/9);
        c.Deaths-=v.DeathsAvoided;c.Illness-=v.DeathsAvoided;
        book.Graves=book.Graves-book.Graves/65+c.Deaths;
        v.Graves=book.Graves;v.Overflow=Math.Max(0,book.Graves-v.Supply(Facility.Cemetery));
        if(v.Overflow>0)t.Unrest=Math.Min(100,t.Unrest+Math.Min(3,v.Overflow/Math.Max(1,c.People/6)));
    }
}
