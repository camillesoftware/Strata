using System.Linq;
using Godot;
using Part=FarmValley.Part;

public partial class SurveyView
{
    private OptionButton stockMenu=null!;
    private static readonly string[] Species=["","Cattle","Sheep","Goats","Chickens","Rabbits"];
    private static Part StockPart(int item)=>item switch{4=>Part.Coop,5=>Part.Hutch,_=>Part.Fold};
    private void UpdateStock(FarmValley.Roll roll)
    {
        for(int item=1;item<Species.Length;item++)
        {
            var stalls=roll.Sites.Select(l=>l?.Stock.For(StockPart(item))??default)
                .Where(s=>s.Kind==Species[item]&&s.Head>0).ToArray();
            stockMenu.SetItemText(item,$"{Species[item]} · {stalls.Sum(s=>s.Head)} in yards");
            stockMenu.SetItemDisabled(item,stalls.Length==0);
        }
        stockMenu.Select(0);
    }
    private void FindStock(int item)
    {
        var m=explorerMap;
        if(item<=0||item>=Species.Length||m.Valley==null)return;
        var sites=m.Valley.History[m.SeasonIndex].Sites;
        var part=StockPart(item);
        for(int n=1;n<=sites.Length;n++)
        {
            int i=(m.LocalLot+n)%sites.Length;
            if(sites[i] is not {} lot)continue;
            var shelter=lot.Stock.For(part);
            if(shelter.Kind!=Species[item]||shelter.Head==0)continue;
            PlayHistory(0);
            VisitLocal(lot.World(FarmValley.Shape(lot,part).GetCenter()),false);
            m.Frame(lot.World(new(0,4.8f)),new(28,27),.97f);
            return;
        }
    }
    private void DescribeYard(Part part,FarmValley.Lot lot)
    {
        var b=lot.House;
        var outline=FarmValley.Shape(lot,part);
        pickedName.Text=FarmValley.Label(lot,part);
        pickedPlace.Text=$"Built {b.Built} · {FarmValley.LivingArea(lot):0.#} m² · {b.Condition}% condition";
        pickedBody.Text=b.Kind!="Home"?"Farm storage by the lane.":!b.Occupied?
            "Vacant. A new household can repair this cottage.":
            $"{b.Residents.Length} {(b.Residents.Length==1?"resident":"residents")} · age in years\n"+string.Join("\n",b.Residents);
        if(b.Kind=="Home")
            pickedBody.Text+="\n\n48 m² hall"+(lot.Rooms>0?" · rear chamber":"")+(lot.Rooms>1?" · side bay":"");
        if(part!=Part.Hall)
        {
            pickedPlace.Text=$"{b.Label} · {outline.Area:0.#} m²";
            var shelter=lot.Stock.For(part);
            if(!outline.HasArea())
            {
                pickedName.Text="Open ground";
                pickedPlace.Text=b.Label;
                pickedBody.Text="This addition is absent this year.";
            }
            else if(shelter.Exists)
            {
                string use=part==Part.Fold?"Allocated from this year's pasture counts.":
                    "Estimated household stock. No extra food credited.";
                pickedPlace.Text=$"Built {shelter.Since} · {outline.Area:0.#} m² including pen";
                pickedBody.Text=$"{shelter.Kind} · {shelter.Head}\n{b.Label}\n{use}";
            }
            else if(part==Part.Garden) pickedBody.Text="Vegetable beds beside the house.";
            else pickedBody.Text="Two extra sleeping places off the original hall.\n\n"+pickedBody.Text;
        }
        string stock=string.Join("\n",new[]{lot.Stock.Fold,lot.Stock.Coop,lot.Stock.Hutch}
            .Where(a=>a.Exists).Select(a=>$"{a.Label} · {a.Head}"));
        if(stock.Length>0&&part==Part.Hall)pickedBody.Text+="\n\nFarmyard\n"+stock;
    }
}
