using System;
using System.Linq;
using Godot;
using Strata.Simulation;

public partial class ExploreMap
{
    private void DrawCity(FarmValley v)
    {
        if(Report==13){DrawFood(v);return;}
        if(v.Country.Shared && Report is 9 or 10 or 11){DrawCountry(v);return;}
        var c=v.Market[SeasonIndex];
        var font=GetThemeDefaultFont();
        var paper=new Color("F1F3E5");var mint=new Color("78E3C4");
        var gold=new Color("F5CC79");var dim=new Color("A0B8C3");var alert=new Color("FA997A");
        float scale=Math.Min(Size.X/960,Size.Y/590);
        DrawSetTransform((Size-new Vector2(960,590)*scale)/2,0,Vector2.One*scale);
        void Line(float x,float y,float toX,float toY,Color ink,float weight=1)=>
            DrawLine(new(x,y),new(toX,toY),ink,weight,true);
        void Label(float x,float y,string text,int size,Color ink,bool centre=false)
        {
            float w=centre?font.GetStringSize(text,fontSize:size).X*.5f:0;
            DrawString(font,new(x-w,y),text,fontSize:size,modulate:ink);
        }
        void Arrow(float start,float end,float y,Color color,bool open)
        {
            if(!open){DrawDashedLine(new(start,y),new(end,y),alert,2,8);return;}
            Line(start,y,end,y,color,2);
            int d=Math.Sign(end-start);
            DrawColoredPolygon([new(end,y),new(end-d*10,y-5),new(end-d*10,y+5)],color);
        }
        void House(float x,float y,float w,float h,Color wall,Color roof)
        {
            DrawRect(new(x-w/2,y-h,w,h),wall);
            DrawColoredPolygon([new(x-w*.63f,y-h),new(x,y-h-w*.55f),new(x+w*.63f,y-h)],roof);
            DrawRect(new(x-2,y-7,4,7),new("233B42"));
            if(h>20)for(int i=-1;i<=1;i+=2)DrawRect(new(x+i*w*.22f-1.5f,y-h+5,3,5),gold);
        }
        Label(26,29,"REGIONAL MARKET    /    YEAR "+(SeasonIndex+1),16,mint);
        Label(26,65,"Who feeds the scholars?",29,paper);
        Label(718,33,"NEXT YEAR’S POPULATION",14,dim);
        Label(718,64,$"{c.NextPeople:N0}   ({c.NextPeople-c.People:+#,0;-#,0;0})",23,paper);
        Line(26,85,934,85,new("33505C"));

        Label(122,119,"FARMS & VILLAGES",15,dim,true);
        for(int i=0;i<5;i++)
        {
            var roof=i%2==0?new Color("B3754C"):new Color("AC553D");
            House(56+i*33,180,25,i%2==0?16:23,new("D4BC8C"),roof);
        }
        Line(31,181,213,181,new("87AD73"),3);
        Label(122,214,$"{c.Villages-(c.LocalSent>0?1:0)} suppliers",20,paper,true);
        Label(122,241,$"{c.Sent-c.LocalSent:N0} sent",16,dim,true);
        Label(122,265,$"{c.TransitLoss-c.LocalSent+c.LocalArrived:N0} lost",16,dim,true);
        Label(301,139,$"Road   {c.Road-c.LocalArrived:N0}",16,paper,true);
        Arrow(219,380,155,gold,c.Road>c.LocalArrived);
        Label(301,207,c.Blocked?"River blocked":$"River   {c.River:N0}",16,c.Blocked?alert:paper,true);
        Arrow(219,380,223,new Color("6CBBD8"),c.River>0);

        Label(480,119,c.People>=CitySupply.LargeCity?"RESEARCH CITY":c.People>=900?"MARKET TOWN":"VILLAGE",15,dim,true);
        int extent=Math.Clamp(c.People/1100+1,1,5);
        for(int i=-extent;i<=extent;i++)
            House(480+i*16,180,15,i==0?48:i%2==0?21:31,new("86A8A8"),new("A46346"));
        Line(390,181,570,181,mint,3);
        Label(480,214,$"{c.People:N0} residents",20,paper,true);
        Label(480,241,$"{(float)c.Stock/Math.Max(1,c.People):N1} months stored",16,c.Stock>=c.People*2?mint:alert,true);
        Label(480,265,c.Shortage>0?$"{c.Shortage:N0} short":"All seasons fed",16,c.Shortage>0?alert:dim,true);

        Label(658,139,c.Link?"Teaching route":"Route closed",16,c.Link?mint:alert,true);
        Arrow(580,736,155,mint,c.Link);
        Label(658,207,c.ToValley>0?$"Sent back   {c.ToValley:N0}":$"Delivered   {c.LocalArrived:N0}",16,paper,true);
        if(c.ToValley>0)Arrow(580,736,223,gold,c.Link);
        else Arrow(736,580,223,gold,c.Link);
        Label(837,119,"YOUR VALLEY",15,dim,true);
        House(814,180,31,20,new("C6B68C"),new("9D7358"));
        House(852,180,39,26,new("F1D29F"),new("C86C46"));
        Line(767,181,907,181,new("87AD73"),3);
        Label(837,214,v.Name,20,paper,true);
        int known=FarmValley.Plans.Count(p=>c.Received>=p.Research);
        Label(837,241,$"{known} designs received",16,mint,true);
        Label(837,265,$"{v.Works[SeasonIndex].Stage} built",16,dim,true);

        DrawRect(new(26,289,908,62),new("152F3B"));
        Label(42,327,$"{c.Scholars} scholars",21,gold);
        Label(192,326,c.Reason!=""?c.Reason:c.Research>=FarmValley.Plans[^1].Research?
            "All five designs known":"Study funded",18,c.Scholars==0?alert:mint);
        Label(713,326,$"Research   {c.Research} / {FarmValley.Plans[^1].Research}",18,paper);

        int first=Math.Max(0,SeasonIndex-59);
        int peak=Math.Max(6000,v.Market.Skip(first).Take(SeasonIndex-first+1).Max(t=>t.People));
        float Y(int n)=>514-108f*n/peak;
        float X(int i)=>34+(i-first)*15;
        Label(26,389,"City population",18,paper);
        Label(235,389,"—  5,000 residents",15,dim);
        Label(468,389,"■  Funded study",15,gold);
        Label(668,389,"■  Food shortage",15,alert);
        DrawDashedLine(new(26,Y(5000)),new(934,Y(5000)),dim,1,6);
        for(int i=first;i<=SeasonIndex;i++)
        {
            var a=v.Market[i];
            if(i>first)Line(X(i-1),Y(v.Market[i-1].People),X(i),Y(a.People),mint,2);
            if(a.Scholars>0||a.Shortage>0)
                DrawRect(new(X(i)-6,524,12,9),a.Scholars>0?gold:alert);
            if(i==first || (i-first)%10==0)Label(X(i),558,$"Y{i+1}",14,dim);
        }
        DrawCircle(new(X(SeasonIndex),Y(c.People)),4,gold);
        DrawSetTransform(Vector2.Zero);
    }
}
