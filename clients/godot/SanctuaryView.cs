using System;
using Godot;
using Strata.Simulation.Millennium;

internal partial class EmpireCanvas
{
    private static readonly string[] Seals=["B63F39","2B6E88","C38A2D","437752","834988","BE6031","367F79","6C699C"];
    private string PatronInk(int plot)
    {
        var who=History.OriginsOf(City,plot,Date);
        return who.Since==0?"94745D":Seals[who.House];
    }
    private void Foundations(Rect2 view)
    {
        if(History.Society is not {} law)return;
        foreach(var church in History.Sanctuaries(City))
        {
            if(church.Year>Date)break;
            int i=church.Plot;
            var p=junctions[i];
            if(!view.HasPoint(p))continue;
            p+=new Vector2((i%2==0?1:-1)*7,-6);
            if(law.Faith==Worship.HighSee)
            {
                Dot(p,12,"9A8158");
                Dot(p,10.5f,"DBC692");
                RoofAt(p,new Vector2(9,0),new Vector2(0,3.5f),4,"564B60",true);
                RoofAt(p+new Vector2(3,0),new Vector2(0,7),new Vector2(-3,0),3,"564B60",true);
                foreach(float dx in new[]{-6f,3f})
                {
                    var foot=p+new Vector2(dx,0);
                    var roof=foot-Vector2.Down*(dx>0?11:8);
                    Stroke(foot,roof,"F3E0AB",5);
                    Stroke(foot+Vector2.Right*2,roof+Vector2.Right*2,"A78563",1.4f);
                    DrawColoredPolygon([roof-new Vector2(4,0),roof+new Vector2(4,0),roof-new Vector2(0,8)],new Color("384359"));
                    Dot(roof-Vector2.Down*8,1.45f,"FFD665");
                }
            }
            else if(law.Faith==Worship.Assemblies)
            {
                RoofAt(p,new(5,0),new(0,3),2,"315565",true);
                Stroke(p-Vector2.Right*3,p-new Vector2(3,6),"F7DB99",2.6f);
                Dot(p-new Vector2(3,6),1.7f,"275664");
            }
            else
            {
                bool estate=law.Faith==Worship.TempleEstates;
                float size=estate?11:8;
                var court=new Rect2(p-Vector2.One*size,Vector2.One*(size*2));
                DrawRect(court,new Color("A4A565"));
                DrawRect(court,new Color(estate?"604439":"6F783F"),false,2);
                for(int j=0;j<(estate?3:2);j++)
                {
                    float r=size-2*j;
                    var at=p-new Vector2(0,j*5);
                    Stroke(at,at+new Vector2(0,3),"E0A455",r);
                    Fill(at+new Vector2(-r,0),at+new Vector2(-r*.45f,-3.5f),
                        at+new Vector2(r*.45f,-3.5f),at+new Vector2(r,0),"703E31");
                }
                if(!estate)Tree(p+new Vector2(6,4),3,i);
            }
        }
    }
}
