using Godot;
using System;

public partial class ExploreMap
{
    private static readonly string[] HousingInks=["138879","D9B576","B4472A"];
    private static readonly string[] QuarterInks=["A0392D","356480","548239"];
    private static readonly string[] AirInks=["7398A0","D69739","932F53"];
    private Color HousingColour(CityPlan.Location value)
    {
        if(HousingLayer==1)return new Color(AirInks[value.Air==0?0:value.Air<20?1:2]);
        return new Color(HousingInks[value.Tier==CityPlan.Housing.High?0:value.Tier==CityPlan.Housing.Low?2:1]);
    }
    private void DrawPlumes(CityPlan plan)
    {
        var d=plan.Flow;
        var n=d.Orthogonal();
        foreach(var w in plan.Wards)
        {
            if(!CityPlan.Emits(w) || w.Stage==0)continue;
            var start=w.Bounds.GetCenter();
            float half=(Math.Abs(d.X)>.5f?w.Bounds.Size.Y:w.Bounds.Size.X)*.5f;
            for(int i=0;i<8;i++)
            {
                float width=(half*.65f+28)*(1-i*.09f);
                var tip=start+d*(385-i*34);
                float end=width+(385-i*34)*.34f*(1-i*.09f);
                DrawColoredPolygon([start-n*width,start+n*width,tip+n*end,tip-n*end],new("721E4A0A"));
            }
            for(int i=0;i<3;i++)
            {
                var from=start+d*(45+i*61);
                var to=from+d*39;
                DrawLine(from,to,new("FFF4CF"),2,true);
                DrawColoredPolygon([to+d*5,to-d*4+n*5,to-d*4-n*5],new("FFF4CF"));
            }
        }
    }
    private void DrawHousingKey(CityPlan plan)
    {
        if(Size.X<550 || HousingLayer==2)return;
        var font=GetThemeDefaultFont();
        bool air=HousingLayer==1;
        string[] inks=air?AirInks:HousingInks;
        string[] labels=air?["Clear","Light","Heavy"]:["Wealthy","Mixed","Low rent"];
        if(SocietyVisible)labels=["250+","0–249","Debt"];
        if(HousingLayer==4)
        {
            inks=["007E74","824A9E","F0CE54"];
            labels=["New","Enlarged","Fields"];
        }
        if(HousingLayer==5)
        {
            inks=QuarterInks;
            labels=[plan.Peak<900?"Village":"Old town","Inner","Suburbs"];
        }
        if(HousingLayer==6)
        {
            inks=["257F94","CB8640","972D35"];labels=["Served","Gap","Fire"];
        }
        if(HousingLayer==7)
        {
            inks=["AA925F","E88A43","AC4231"];labels=["Local","650+","2,000+"];
        }
        if(FreightVisible)
        {
            inks=JobInks[1..];labels=["Local","Changed","Away"];
        }
        string wind=plan.Wind switch {CityPlan.Breeze.East=>"West → East",CityPlan.Breeze.West=>"East → West",
            CityPlan.Breeze.North=>"South → North",_=>"North → South"};
        var corner=new Vector2(Size.X-290,12);
        DrawRect(new(corner,new Vector2(278,62)),new("112731F2"));
        DrawString(font,corner+new Vector2(12,23),FreightVisible?"Carrier households":HousingLayer==6?"Water, drainage and fire":HousingLayer==7?"Residents using each street":HousingLayer==5?"Residential quarters":HousingLayer==4?"Changes in the last 3 years":SocietyVisible?"Mean family balance · coins":$"Prevailing wind     {wind}",fontSize:15,modulate:new("FAE9BD"));
        for(int i=0;i<3;i++)
        {
            var spot=corner+new Vector2(12+i*89,36);
            DrawRect(new(spot,new Vector2(13,13)),new(inks[i]));
            DrawString(font,spot+new Vector2(18,12),labels[i],fontSize:13,modulate:new("F3EFDB"));
        }
    }
}
