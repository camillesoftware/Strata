namespace Strata.Simulation.Millennium;

public sealed partial class EmpireHistory
{
    // Village works use in-kind contributions from the harvest. A lean year
    // can interrupt building but never requisitions the subsistence share.
    private int VillageWorks(Town t,int city,int village,int date,int n,int crop,int deaths,ClimateYear? weather)
    {
        var book=t.Services!;var r=book.Villages[village];
        int y=date-1;
        r.People[y]=n;
        int surplus=Math.Max(0,crop-12*n);
        int left=Math.Min(surplus/6,n/6);
        int budget=left;
        int pupils=Math.Min(r.Capacity(Facility.School),Math.Min(n/9,left));
        int library=Math.Min(r.Capacity(Facility.Library),pupils);
        // Contributions buy instruction and upkeep in kind. A reading room
        // improves training only where there is already a working school.
        book.RuralPupils+=pupils+library/4;
        left-=(pupils+library/4)/5;
        int markets=Math.Min(r.Capacity(Facility.Shop)*4,n/24);
        int beds=Math.Min(r.Capacity(Facility.Tavern),n/22);
        int advances=Math.Min(r.Capacity(Facility.Bank)/20,markets);
        book.RuralCarriers+=Math.Min(n/32,markets/4+beds/4+advances/3);
        int treated=Math.Min(r.Capacity(Facility.Hospital)*5,Math.Min(deaths*3,left));
        r.Treated[y]=(ushort)treated;left-=treated;
        deaths-=Math.Min(deaths,treated/36);
        // Burial plots are reused slowly. A church does not imply unlimited graves.
        int previous=y>0?r.Graves[y-1]:0;
        if(previous>r.Capacity(Facility.Cemetery) && previous>n/2)
            left-=Math.Min(left,n/80);
        bool war=(Policy==ImperialPolicy.Invasion && date is >=700 and <722 && (city==Seat || Sites[city].Port)) ||
            t.War>0;
        if(war && r.Capacity(Facility.Camp)>0)deaths=Math.Max(0,deaths-Math.Min(2,r.Capacity(Facility.Camp)/45));
        r.Graves[y]=previous-previous/65+deaths;
        if((date+village)%4==0 || date==1 || war)
        {
            int school=r.Capacity(Facility.School);
            int start=(date/4+village*5)%9;
            int available=n/28;
            for(int step=0;step<9;step++)
            {
                int k=(start+step)%9;
                var kind=(Facility)k;var s=r.Sites[k];
                bool sacred=Society!.Faith!=Worship.Civic;
                int weight=n*(80+r.Custom*2/5)/100;
                int demand=kind switch {
                    Facility.Cemetery=>r.Graves[y],
                    Facility.Church=>sacred && weight>460?weight/(r.Role==3?2:6):0,
                    Facility.Hospital=>r.Role is 1 or 3 && weight>960?weight/110:0,
                    Facility.Bank=>r.Role==1 && weight>1380 && r.Capacity(Facility.Shop)>0?weight/8:0,
                    Facility.Library=>r.Role==3 && school>0 && weight>1250?weight/7:0,
                    Facility.Tavern=>r.Role is 0 or 1 or 4 && weight>510?weight/62:weight>1550?9:0,
                    Facility.Shop=>weight>(r.Role==1?350:820)?weight/(r.Role==1?65:180):0,
                    Facility.Camp=>war || r.Role==2?Math.Max(30,n/(war?6:18)):0,
                    _=>weight>(r.Role==3?470:920) && date>6?weight/26:0};
                int price=kind switch {Facility.Cemetery=>6,Facility.Church=>39,Facility.Tavern=>20,
                    Facility.Shop=>15,Facility.School=>29,Facility.Camp=>35,_=>64};
                if(s!=null)
                {
                    var old=s.Last;
                    bool disaster=weather is {DamagePerThousand:>0} &&
                        Roll(date,city,187000+village*10+k,1000)<weather.DamagePerThousand;
                    if(old.State==ServiceState.Open && kind!=Facility.Cemetery &&
                        (disaster || Roll(date,city,87000+village*10+k,1000)<(war?55:3)))
                    {
                        s.Change(date,old.Size,ServiceState.Damaged,disaster?BuildingEvent.Disaster:war?BuildingEvent.War:BuildingEvent.Fire);
                        continue;
                    }
                    if(demand==0 || budget==0)
                    {
                        s.Idle++;
                        if(s.Idle>=4 && old.State==ServiceState.Open)s.Change(date,old.Size,ServiceState.Vacant,BuildingEvent.Closed);
                        continue;
                    }
                    s.Idle=0;
                    if(old.State==ServiceState.Open && (demand<=s.Supply || old.Size>=(kind==Facility.Cemetery?3:2)))continue;
                    if(date-old.Year<4)continue;
                    price=old.State==ServiceState.Open?price*old.Size:price/2;
                }
                else if(demand==0)continue;
                int labor=1+price/6;
                if(price>left || labor>available)continue;
                left-=price;available-=labor;
                if(s==null)book.Add(kind,-1,village,date);
                else
                {
                    var old=s.Last;
                    s.Change(date,old.Size+(old.State==ServiceState.Open?1:0),ServiceState.Open,old.State switch {
                        ServiceState.Damaged=>BuildingEvent.Restored,ServiceState.Vacant=>BuildingEvent.Reopened,_=>BuildingEvent.Extended});
                }
            }
        }
        r.Spent[y]=(ushort)(budget-left);book.RuralCost+=budget-left;
        return deaths;
    }
}
