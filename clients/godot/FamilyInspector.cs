using System;
using System.Linq;
using Godot;

public partial class SurveyView
{
    private string[] rollNames=[];
    private void SelectFamily(int item)
    {
        var m=explorerMap;
        if(m.Valley==null||item<0||item>rollNames.Length)return;
        if(item==0){LocalFrame(3);return;}
        m.LocalLot=m.LocalField=m.LocalFixture=-1;
        m.Following=rollNames[item-1];
        scrollInfo.ScrollVertical=0;
        DescribeLocal();
        FocusLocal();
    }
    private void RefreshFamilies(FarmValley.Roll roll)
    {
        var list=roll.Members.Select(a=>a.Family).Distinct().OrderBy(n=>n,StringComparer.Ordinal).ToArray();
        if(!list.SequenceEqual(rollNames)||familyMenu.ItemCount==0)
        {
            rollNames=list;
            familyMenu.Clear();familyMenu.AddItem("Village & families");
            foreach(var name in list)familyMenu.AddItem(name+" family");
        }
        familyMenu.Select(Array.IndexOf(list,explorerMap.Following)+1);
    }
    private void DescribeFamily(FarmValley v,FarmValley.Roll roll,int y)
    {
        string family=explorerMap.Following;
        var members=roll.Members.Where(a=>a.Family==family).GroupBy(a=>a.Site).OrderBy(g=>g.Key).ToArray();
        int count=members.Sum(g=>g.Count());
        pickedKind.Text="FAMILY REGISTER   /   "+(y+1);
        pickedName.Text=family+" family";
        pickedPlace.Text=$"{count} {(count==1?"resident":"residents")} · {members.Length} {(members.Length==1?"home":"homes")}";
        int first=-1,last=-1,peak=0,best=0;
        for(int t=0;t<=y;t++)
        {
            int n=v.History[t].Members.Count(a=>a.Family==family);
            if(n==0)continue;
            if(first<0)first=t+1;
            last=t+1;
            if(n>peak){peak=n;best=t+1;}
        }
        if(first<0)
        {
            pickedBody.Text="This name has no local record by this year.";
            return;
        }
        string note=count>0?"Turquoise outlines mark homes with this family name.":
            $"No members remain. Last recorded in year {last}.";
        pickedBody.Text=$"First recorded in year {first}\nLargest count so far · {peak} in year {best}\n\n"+note;
        foreach(var group in members)
            pickedBody.Text+=$"\n\nHome {group.Key+1}\n"+string.Join("\n",group.Select(a=>a.Description));
        focusPick.Text=focusPick.AccessibilityName="Show family homes";
    }
}
