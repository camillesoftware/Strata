using System;
using System.Linq;
using Strata.Simulation.Millennium;

public partial class SurveyView
{
    private void RefreshEmpire()
    {
        var h=em.History;
        var r=h.Years[em.Date-1];
        var c=r.Cities[em.City];
        var site=h.Sites[em.City];
        var v=h.View(em.City,em.Date,em.View);
        var report=emReport.Selected;
        riverChoice.Visible=report==21;
        int urban=r.Cities.Sum(a=>a.Next),rural=r.Land.Sum(a=>a.Next);
        int rank=1+r.Cities.Count(a=>a.Next>c.Next);
        emYear.Text=$"Year {em.Date}";
        emTime.SetValueNoSignal(em.Date);
        emTitle.Text=site.Name;
        string role=em.City==h.Seat?"CAPITAL":site.Port?"SEAPORT":"RIVER TOWN";
        emRank.Text=$"{role}     /     {site.Product.ToString().ToUpperInvariant()}     /     RANK {rank}";
        emStat.Text=$"{c.Next:N0} residents    {c.Next-c.People:+#,0;-#,0;0}";
        emMessage.Text=$"   Country   {urban+rural:N0}     ·     Urban   {urban:N0}     ·     Rural   {rural:N0}     ·     Capital   {h.Sites[h.Seat].Name}     ·     {r.Edges.Count(a=>!a.Closed)} / {r.Edges.Length} routes open";
        buildingTools.Visible=report==14;
        walkTools.Visible=report==15;
        climateTools.Visible=report==17;
        wildlifeGroup.Visible=wildlifeSpecies.Visible=report==16;
        visitCourt.Visible=report==13 && em.Plot>=0 && v.People[em.Plot]>0 &&
            c.Transport!.Yards.Any(y=>y.Plot==em.Plot && y.Kind==YardKind.House && y.FirstDoor<=(v.People[y.Plot]+3)/4);
        emLine.Visible=report is 2 or 7;
        emDoor.Visible=report==3 && em.Plot>=0 && v.People[em.Plot]>0;
        walkAddress.Visible=h.WalkingEnabled && emDoor.Visible;
        string state=c.Events==Crisis.None?"No crisis":c.Events.ToString();
        string money=$"Treasury   {c.Treasury:N0}\nPublic works   {c.Works:N0}";
        string change=$"Built   {c.Added}   ·   Rebuilt   {c.Rebuilt}\nAnnexations   {c.Annexations}";
        switch(report)
        {
            case 21:
                emText.Text=RiverReport(c);
                break;
            case 20:
                emText.Text=MineralReport(c.Minerals);
                break;
            case 19:
                emText.Text=HerdReport(c);
                break;
            case 18:
                emText.Text=KitchenReport(c.Kitchen);
                break;
            case 17:
                emText.Text=ClimateReport(c);
                break;
            case 16:
                emText.Text=WildlifeReport(c.Wildlife);
                break;
            case 15:
                emText.Text=WalkReport();
                break;
            case 14:
                emText.Text=BuildingReport(c);
                break;
            case 13:
                emText.Text=TeamReport(c.Transport!);
                break;
            case >=7:
                emText.Text=SocialReport(report,c);
                break;
            case 1:
                emText.Text=$"LAND\nLand price   {c.LandPrice:N0}   ·   Rent   {c.Rent:N0}\nLargest holding   {c.Inequality}%\nLeading house   {EmpireHistory.Houses[c.Leader]}\n\nCITY BANK\nCash   {c.Bank:N0}\nOutstanding debt   {c.Loans:N0}\nNew loans   {c.Issued:N0}\nRepayments   {c.Repaid:N0}\nInterest   {c.Interest:N0}\nWritten off   {c.Defaults:N0}\n\n{money}";
                break;
            case 2:
                var b=c.Houses[emLine.Selected];
                emText.Text=$"Generation {b.Heir}    ·    {(b.Insolvent?"Default":"Trading")}\nStaff   {b.Staff:N0}   ·   Wage   {b.Wage:N0}\nPayroll   {b.Paid:N0}\nSales   {b.Sales:N0}\nRent received   {b.Rent:N0}\n\nCash   {b.Cash:N0}   ·   Debt   {b.Debt:N0}\nBorrowed   {b.Borrowed:N0}\nInterest   {b.Interest:N0}\nWritten off   {b.WrittenOff:N0}\n\nLand share   {b.Land/100.0:N2}%\nPolitical influence   {b.Influence:N0}";
                break;
            case 3:
                int plot=em.Plot;
                var q=v.Blocks[plot];
                var g=h.Ground(em.City,plot);
                var siteLand=h.Valley(em.City).Wards[plot];
                string surface=g.Grade>=25?"Steep ridge":g.Wet>=21?"Flood marsh":g.Bank?"River frontage":
                    g.Grade>=14?"Hillside":g.Wet>=10?"Low meadow":"Dry terrace";
                string access=g.Trunk?"Main route":siteLand.South && c.Bridges==0?"No bridge to the old market":"Local paths";
                if(c.Transport is {} transport)
                {
                    var link=transport.Roads.Where(p=>p.A==plot || p.B==plot).DefaultIfEmpty().MaxBy(p=>(int)p.Grade);
                    access=link.Since==0?"No public street":link.Grade switch {Way.Main=>"Main street",Way.Street=>"Local street",_=>"Track"};
                }
                string setting=$"{surface}   ·   {(siteLand.South?"South":"North")} bank\n{access}";
                if(q.Founded==0)
                {
                    string status=siteLand.Protected?"Unsuitable for building":g.Hamlet!=0?"Independent village":"Outside the built city";
                    emText.Text=$"Parcel {plot+1}   ·   {status}\n{setting}\n\nGrade   {g.Grade}\nWetness   {g.Wet}\nAccess   {g.Access}";
                    break;
                }
                emDoor.MaxValue=Math.Max(1,(v.People[plot]+3)/4);
                int door=(int)emDoor.Value-1;
                if(familyLine==null || selectionKey!=(em.City,plot,door))
                {
                    selectionKey=(em.City,plot,door);
                    familyLine=h.Household(em.City,plot,door);
                }
                var f=familyLine[em.Date-1];
                string job=f.Company<0?"Casual work":EmpireHistory.Businesses[f.Company]+" · "+EmpireHistory.Houses[f.Company];
                string rebuilt=q.Rebuilt>q.Founded?$"   ·   Rebuilt Y{q.Rebuilt}":"";
                emText.Text=$"{EmpireCanvas.Kind(q)}    ·    {q.Height} floors\nFounded Y{q.Founded}{rebuilt}\n{v.People[plot]:N0} of {q.Places:N0} places filled\n{setting}{HomeStable(c,plot,door+1)}{FoundingStory(plot)}\n\n"+
                    (!f.Present?"Empty home":$"HOME {door+1}   /   ESTIMATE\n{f.People} residents   ·   Settled Y{f.Since}\nGeneration {f.Generation}   ·   {job}\nIncome   {f.Wage:N0}\nRent   {f.Rent:N0}   ·   Food   {f.Food:N0}\nSavings less debt   {f.Balance:N0}\nInheritance paid   {f.Estate:N0}");
                break;
            case 4:
                emText.Text=$"COUNTRY   /   {r.Cities.Length} towns\nActive villages   {r.Land.Sum(a=>a.Active):N0}\nUrban share   {urban/(double)(urban+rural):P1}\nGrain harvest   {r.Land.Sum(a=>a.Harvest):N0}\nGrain dispatched   {r.Land.Sum(a=>a.Loaded):N0}\nLost in transit   {r.Cities.Sum(a=>a.Loss):N0}\nTaxes distributed   {r.Land.Sum(a=>a.Tax):N0}\n\nLARGEST CITIES\n"+string.Join("\n",Enumerable.Range(0,r.Cities.Length).OrderByDescending(i=>r.Cities[i].Next).Take(7).Select(i=>$"{h.Sites[i].Name}    {r.Cities[i].Next:N0}"));
                break;
            case 6:
                emText.Text=$"GRAIN   /   monthly rations\nLoaded   {c.Loaded:N0}\nLost en route   {c.Loss:N0}\nArrived   {c.Food:N0}\nFrom local farms   {c.Origins[em.City]:N0}\nImported   {c.Food-c.Origins[em.City]:N0}\n\nDELIVERED BY PROVINCE\n"+string.Join("\n",Enumerable.Range(0,r.Cities.Length).Where(i=>c.Origins[i]>0).OrderByDescending(i=>c.Origins[i]).Select(i=>$"{h.Sites[i].Name}    {c.Origins[i]:N0}    {c.Origins[i]/(double)c.Food:P0}"));
                break;
            case 5:
                emText.Text=$"{state}\nDisease deaths   {c.Illness:N0}\nOther crisis deaths   {c.Victims:N0}\nHealth   {c.Health}    ·    Crime   {c.Crime}\nUnrest   {c.Unrest}    ·    Relief   {c.Relief:N0}\n\nWater capacity   {c.Water:N0}\nDrainage   {c.Sanitation:N0}\nBridges   {c.Bridges}    ·    Markets   {c.Markets}\nHousing   {c.Seats:N0}\nDisplaced   {c.Displaced:N0}\n{change}\n\n{money}";
                break;
            default:
                emText.Text=$"{state}\nBirths   {c.Births:N0}   ·   Deaths   {c.Deaths:N0}\nNet migration   {c.Migration:+#,0;-#,0;0}\nAnnexed residents   {c.Absorbed:N0}\n\nFOOD   /   monthly rations\nDelivered   {c.Food:N0}\nConsumed   {c.Eaten:N0}\nShortfall   {c.Shortage:N0}\nStored   {c.Store:N0}   ·   {c.Store/(double)Math.Max(1,c.Next):N1} months\n\nDistricts   {c.Districts}   ·   Bridges   {c.Bridges}\nScholars   {c.Scholars:N0}\nClerks   {c.Clerks:N0}";
                break;
        }
        emGuide.Text=report==21?"Change the scenario to replay this seed. Compare years 117 to 121 or visit in 3D the following year and ask about the water council.":em.Layer switch {
            10=>"Click a chart to visit a day, an hour or a year   ·   Find event searches this valley first   ·   Visit in 3D opens the selected hour",
            9=>"Select a ward for local density   ·   Wheel to zoom, drag to pan   ·   Click the graph to change year   ·   Peak finds the species maximum",
            0=>"Click to open the nearest town, then choose your 3D position on its map   ·   Wheel to zoom, drag to pan",
            2=>"Ochre markets   ·   Blue wharves   ·   Rust workshops   ·   Green gardens   ·   Purple guilds   ·   Burgundy court   ·   Olive old villages",
            8=>"Click anywhere to set your 3D position   ·   Click two entrances to plan a walk   ·   Drag to pan, wheel to zoom",
            7=>"Select a site for its history   ·   Village opens the numbered settlement   ·   Choose a type and Next site to visit   ·   Wheel to zoom",
            6=>"Gold main roads   ·   Ivory streets   ·   Red jams   ·   Green pens   ·   Blue yards   ·   Plum home courts   ·   Click for details.",
            5=>"Within local capacity   ·   Dark green over 90%   ·   Light green over 65%   ·   Amber over 35%   ·   Rust 35% or less. Zoom in to see meeting halls.",
            4=>"Vale red   ·   Bracken blue   ·   Flint gold   ·   Carrow green   ·   Fen purple   ·   Hearth rust   ·   Alder teal   ·   Weir violet",
            3=>"Last 20 years     /     Teal new districts   ·   Plum rebuilt districts     /     Click a district to inspect a home.",
            _=>"Click anywhere to set your 3D position and inspect the district   ·   Wheel to zoom, drag to pan   ·   Use the timeline to change year"};
        emGraph.QueueRedraw();
        em.QueueRedraw();
    }
}
