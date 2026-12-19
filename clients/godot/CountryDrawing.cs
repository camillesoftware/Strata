using Godot;
using Strata.Simulation;
using System;
using System.Linq;

public partial class ExploreMap
{
    private void DrawCountry(FarmValley valley)
    {
        var year=valley.National[SeasonIndex];
        var rows=valley.National;
        int active=(int)valley.Country.Role;
        var font=GetThemeDefaultFont();
        float zoom=Math.Min(Size.X/980,Size.Y/650);
        DrawSetTransform((Size-new Vector2(980,650)*zoom)/2,0,Vector2.One*zoom);
        Color ink=new("F3F2E5"),dim=new("A1BDCA"),gold=new("F7CF7A"),mint=new("79E5C5"),rule=new("36505C");
        Color[] shades=[new("6BD1EC"),gold,new("9DD89B")];
        string[] names=["Reedhaven","Highscar","Kilnwick"];
        string[] functions=["Merchant port","Capital","Regional market"];
        void Label(float x,float y,string s,int px,Color color,bool right=false)
        {
            if(right)x-=font.GetStringSize(s,fontSize:px).X;
            DrawString(font,new(x,y),s,fontSize:px,modulate:color);
        }
        void Line(float x,float y,float toX,float toY,Color c,float width=1)=>DrawLine(new(x,y),new(toX,toY),c,width,true);
        Label(24,25,$"YEAR {year.Year}    /    {year.Provinces.Length} PROVINCES",15,mint);
        Label(24,63,"Three cities, one harvest",31,ink);
        Label(953,25,$"{year.Rural:N0} provincial residents",16,dim,true);
        Label(953,60,$"{year.Urban:N0} city residents",24,ink,true);

        for(int i=0;i<3;i++)
        {
            var c=year.At((CityRole)i);
            float x=24+i*314;
            var rect=new Rect2(x,86,300,147);
            DrawRect(rect,new(i==active?"1D3B47":"142D38"));
            if(i==active)DrawRect(rect,shades[i],false,1.5f);
            DrawRect(new(x,86,300,4),shades[i]);
            Label(x+14,116,names[i],19,shades[i]);
            Label(x+286,116,functions[i],14,dim,true);
            Label(x+14,156,c.People.ToString("N0"),31,ink);
            Label(x+285,154,c.People==CountryEconomy.CityLimit?"At limit":$"{c.NextPeople-c.People:+#,0;-#,0;0} next year",15,dim,true);
            Label(x+14,188,$"{c.ProvincialLoad:N0} rations loaded",16,ink);
            Label(x+14,216,c.Shortage>0?$"{c.Shortage:N0} rations short":$"{c.Stock/(float)c.People:0.0} months in reserve",15,c.Shortage>0?new("FFA388"):mint);
        }
        Label(24,269,"Population since founding",20,ink);
        Label(953,268,"City limit   100,000",15,dim,true);
        float X(int i)=>94+853f*i/(rows.Length-1);
        float Y(int n)=>447-153f*n/CountryEconomy.CityLimit;
        for(int t=0;t<=100000;t+=25000)
        {
            Label(81,Y(t)+5,t==0?"0":$"{t/1000}k",14,dim,true);
            Line(94,Y(t),947,Y(t),rule);
        }
        for(int t=0;t<=360;t+=60)Label(X(Math.Max(t-1,0))-9,469,$"{Math.Max(1,t)}",14,dim);
        if(year.Year>=320 && valley.Trade==MarketCase.CountrySiege)
            DrawRect(new(X(319),294,X(Math.Min(327,year.Year))-X(319),153),new("FB7C5940"));
        for(int step=1;step<=3;step++)
        {
            int id=(active+step)%3;
            var role=(CityRole)id;
            var curve=rows.Take(year.Year).Select((r,t)=>new Vector2(X(t),Y(r.At(role).People))).ToArray();
            if(curve.Length>1)DrawPolyline(curve,shades[id],id==active?3.3f:2,true);
            DrawCircle(curve[^1],4,shades[id]);
        }
        Line(X(SeasonIndex),289,X(SeasonIndex),449,new("F5F0D896"));
        Label(24,510,"Where provincial grain goes",20,ink);
        Label(953,510,year.Port.Blocked?"Water routes closed":$"{year.Provinces.Sum(p=>p.Shipped):N0} rations shipped",16,year.Port.Blocked?new("FFA388"):mint,true);
        float total=Math.Max(1,year.Provinces.Sum(p=>p.Harvest-p.Reserved));
        float at=24;
        for(int i=0;i<4;i++)
        {
            float units=i==3?year.Provinces.Sum(p=>p.Remaining):year.At((CityRole)i).ProvincialLoad;
            float w=units/total*928;
            var tint=i==3?new Color("718792"):shades[i];
            if(w>0)DrawRect(new(at,528,w,25),tint);
            at+=w;
            Label(24+i*236,581,(i==3?"Unshipped":names[i])+$"   {units/total:P1}",15,tint);
        }
        Line(24,603,952,603,rule);
        Label(24,629,"Shares exclude local food and seed. The city cards show loads before transport losses.",15,dim);
        DrawSetTransform(Vector2.Zero);
    }
}
