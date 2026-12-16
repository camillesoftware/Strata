using System;
using System.IO;
using System.Linq;
using Godot;
using Strata.Contracts;
using static SurveyChecks;

public partial class SurveyView
{
    private async void FarmPreview(string folder)
    {
        try
        {
            PickMode(SurveyMode.WorldBuilder);
            await OpenExplorer();
            var m=explorerMap;
            Require(m.Page!=null && Directory.Exists(folder),"Missing map or output folder");
            bool render=DisplayServer.GetName()!="headless";
            async System.Threading.Tasks.Task Capture(string name)
            {
                if(!render)return;
                for(int i=0;i<4;i++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var img=GetViewport().GetTexture().GetImage();
                using var file=new FileStream(Path.Combine(folder,name+".png"),FileMode.CreateNew,System.IO.FileAccess.Write);
                file.Write(img.SavePngToBuffer());
            }
            SwitchVillage();
            foreach(int seed in new[]{1,5,9,13})
            {
                NewValley(seed);
                var v=m.Valley!;
                var f=v.Parcels.Where(p=>p.Years[25].Crop!="Wild").OrderBy(p=>
                    (p.Years[25].Irrigation>0?0:300)+p.Centre.Length()).First();
                VisitLocal(f.Centre,false);
                Require(m.LocalField==f.Id && pickedName.Text==f.Years[25].Crop,"Field inspection");
                await Capture("Vale"+seed);
                SeekHistory(1);Require(m.SeasonIndex==0,"Rewind to foundation");
                StepHistory(1);Require(m.SeasonIndex==1,"Advance");
                SeekHistory(160);Require(aheadYear.Disabled,"End of local history");
                if(seed==1)
                {
                    LocalFrame(3);
                    foreach(int year in new[]{1,26,80,160})
                    {
                        SeekHistory(year);
                        await Capture("Aldermead-"+year);
                    }
                    var later=v.History[159];
                    int i=Array.FindIndex(later.Sites,s=>s is {House.Kind:"Home",House.Occupied:true} &&
                        v.History[0].Sites[m.LocalHouseAt(s.Value.At)]==null);
                    Require(i>=0,"Missing new construction");
                    VisitLocal(v.Lots[i].At,false);
                    string body=pickedBody.Text;
                    Require(body.Contains("resident")&&body.Contains("address"),"Missing residents");
                    SeekHistory(1);
                    Require(m.LocalHouseAt(v.Lots[i].At)<0 && !pickedBody.Text.Contains("residents")&&
                        pickedName.Text=="Open ground","Future house leaked");
                    SeekHistory(160);
                    Require(pickedBody.Text==body,"Roster changed after rewind");
                    await Capture("Address");
                    int largest=later.Members.GroupBy(a=>a.Family).OrderByDescending(g=>g.Count())
                        .Select(g=>Array.IndexOf(rollNames,g.Key)+1).First();
                    SelectFamily(largest);Require(m.Following!=""&&pickedBody.Text.Contains("Turquoise"),"Family tracking");
                    await Capture("Family");
                    LocalFrame(3);
                    SeekHistory(1);
                    int gone=Array.FindIndex(rollNames,n=>!later.Members.Any(a=>a.Family==n));
                    Require(gone>=0,"No family turnover");
                    SelectFamily(gone+1);
                    string selected=m.Following;
                    SeekHistory(160);
                    Require(m.Following==selected && pickedBody.Text.Contains("No members remain"),"Lost surname history");
                    SeekHistory(1);
                    Require(pickedBody.Text.Contains("Turquoise"),"Missing historical family");
                    var example=Enumerable.Range(0,160).SelectMany(y=>v.History[y].Sites.Select((l,i)=>(l,i,y)))
                        .Where(e=>e.l is {Rooms:>0,Stock.Fold.Head:>0,House.Occupied:true})
                        .OrderByDescending(e=>(e.l!.Value.Stock.Fold.Kind=="Cattle"?10:0)+e.l.Value.Stock.Buildings*3+e.l.Value.Rooms).First();
                    var yard=example.l!.Value;
                    SeekHistory(example.y+1);VisitLocal(yard.At,true);
                    GD.Print($"YARD_EXAMPLE {example.i+1} year {example.y+1} {yard.Stock} rooms {yard.Rooms}");
                    m.RoofMode=1;m.QueueRedraw();await Capture("Farmstead");
                    m.RoofMode=0;m.QueueRedraw();await Capture("OpenHall");
                    foreach(var part in FarmValley.Parts)
                    {
                        var r=FarmValley.Shape(yard,part);
                        if(!r.HasArea())continue;
                        VisitLocal(yard.World(r.GetCenter()),false);
                        Require(m.LocalLot==example.i && m.SelectedPart==part,"Wrong yard selection "+part);
                    }
                    VisitLocal(yard.World(FarmValley.Shape(yard,FarmValley.Part.Fold).GetCenter()),true);
                    await Capture("Livestock");
                    FindStock(5);
                    Require(m.SelectedPart==FarmValley.Part.Hutch && pickedName.Text=="Rabbit hutch","Missing hutch");
                    await Capture("Rabbits");
                    FindStock(4);Require(m.SelectedPart==FarmValley.Part.Coop,"Missing coop");
                    FindStock(1);Require(pickedName.Text=="Cattle byre","Missing byre");
                    VisitLocal(yard.At,true);
                    SeekHistory(1);
                    Require(m.LocalHouseAt(yard.World(FarmValley.Shape(yard,FarmValley.Part.Chamber).GetCenter()))<0,
                        "Chamber visible before construction");
                    await Capture("OriginalHall");
                    SeekHistory(example.y+1);
                    Require(m.LocalHouseAt(yard.World(FarmValley.Shape(yard,FarmValley.Part.Chamber).GetCenter()))==example.i,
                        "Chamber lost on replay");
                    LocalFrame(3);
                }
                SeekHistory(26);
            }
            VisitLocal(Vector2.Zero,false);LocalFrame(3);await Capture("Hamlet");
            LocalFrame(4);
            Require(m.LocalLot>=0 && m.LocalHouseAt(m.Valley!.Lots[m.LocalLot].At)==m.LocalLot,"House selection");
            await Capture("House");
            SwitchVillage();Require(m.Valley==null && CurrentPage.Year==26 && ActiveTown.Name=="Heatherwood","Edrin restore");
            Navigate(2);await Capture("Recorded");
            GD.Print("FARM_PREVIEW_OK");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e); GetTree().Quit(1);}
    }
}
