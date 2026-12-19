using System;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

public partial class SurveyView
{
    private VBoxContainer climateTools=null!;
    private HSlider dayControl=null!,hourControl=null!;
    private Label weatherLabel=null!;
    private OptionButton findWeather=null!;
    private Button visitWeather=null!;
    private static readonly Hazard[] weatherFlags=Enum.GetValues<Hazard>().Skip(1).ToArray();

    private void ClimateControls(Control side)
    {
        climateTools=Add(side,new VBoxContainer{Visible=false});
        weatherLabel=Add(climateTools,new Label());
        dayControl=Add(climateTools,new HSlider{MinValue=1,MaxValue=360,Step=1,TickCount=13,AccessibilityName="Day of year",CustomMinimumSize=new(0,23)});
        hourControl=Add(climateTools,new HSlider{MinValue=0,MaxValue=23,Step=1,TickCount=24,AccessibilityName="Hour",CustomMinimumSize=new(0,23)});
        dayControl.ValueChanged+=v=>SelectWeather((int)v,em.WeatherTime);
        hourControl.ValueChanged+=v=>SelectWeather(em.WeatherDate,(int)v);
        var row=Add(climateTools,new HBoxContainer());
        findWeather=Add(row,new OptionButton{FitToLongestItem=false,CustomMinimumSize=new(168,38)});
        findWeather.AddItem("Find event…");
        foreach(var flag in weatherFlags)findWeather.AddItem(EventName(flag));
        findWeather.AddItem("Snowfall");findWeather.AddItem("Fog");
        findWeather.ItemSelected+=v=>{findWeather.Select(0);if(v>0)SeekWeather((int)v);};
        visitWeather=ActionButton(row,"Visit in 3D",OpenStreet);
        em.PickWeather=SelectWeather;
        em.PickWeatherYear=SeekEmpire;
    }

    private static string EventName(Hazard f)=>f switch {
        Hazard.Quake=>"Earthquake",Hazard.ColdSnap=>"Cold snap",Hazard.LightningFire=>"Lightning fire",
        Hazard.DamBreak=>"Dam break",Hazard.Eruption=>"Volcanic eruption",_=>f.ToString()};
    private void SelectWeather(int day,int hour)
    {
        emClock.Stop();em.WeatherDate=day;em.WeatherTime=hour;RefreshEmpire();
    }
    private void SeekWeather(int choice)
    {
        emClock.Stop();var history=em.History;
        bool extra=choice>weatherFlags.Length;
        var hazard=extra?Hazard.None:weatherFlags[choice-1];
        bool Matches(WeatherHour h)=>extra?(choice==weatherFlags.Length+1?h.Sky=="Snow":h.Fog):h.Events.HasFlag(hazard);
        for(int pass=0;pass<2;pass++)
        for(int step=0;step<=(extra?16:1000);step++)
        {
            int y=(em.Date-1+step)%1000+1;
            for(int i=0;i<(pass==0?1:EmpireHistory.Count);i++)
            {
                int city=pass==0?em.City:i;
                if(pass==1 && city==em.City)continue;
                var c=history.Years[y-1].Cities[city].Climate!;
                if(!extra && !c.Events.HasFlag(hazard))continue;
                if(extra && choice==weatherFlags.Length+1 && c.Season?.Ecology.Snowfall==0)continue;
                var days=history.Calendar(city,y);
                int start=pass==0 && step==0?em.WeatherDate:0;
                for(int d=start;d<days.Length;d++)
                {
                    if(!extra && !days[d].Events.HasFlag(hazard))continue;
                    int hour=Enumerable.Range(0,24).Where(h=>Matches(days[d].Hours[h])).OrderBy(h=>Math.Abs(h-12)).FirstOrDefault(-1);
                    if(hour<0)continue;
                    if(city!=em.City){em.City=city;emCity.Select(city);em.ResetLens();}
                    em.Date=y;SelectWeather(d+1,hour);return;
                }
            }
        }
        emGuide.Text="No matching weather in this search.";
    }

    private string ClimateReport(CityLedger row)
    {
        var c=row.Climate!;
        if(em.WeatherYear!=c)
        {
            em.WeatherYear=c;em.WeatherDays=em.History.Calendar(em.City,em.Date);
        }
        int day=em.WeatherDate,hour=em.WeatherTime;
        var d=em.WeatherDays[day-1];var air=d.Hours[hour];
        dayControl.SetValueNoSignal(day);hourControl.SetValueNoSignal(hour);
        weatherLabel.Text=$"{d.Season}    ·    Day {day}    ·    {hour:00}:00";
        emRank.Text=$"CLIMATE     /     Y{em.Date}     /     {d.Season.ToUpperInvariant()}";
        emStat.Text=$"{air.Temperature:F1} °C   ·   {air.Sky}";
        emMessage.Text=$"   {row.Next:N0} residents     ·     Harvest index {c.Season?.GrainIndex??c.CropIndex}     ·     Pasture {c.Season?.PastureIndex??c.HayIndex}     ·     Housing lost {row.Damage:N0}     ·     {c.GrowingDays} growing days     ·     {c.IceDays} ice days";
        string events=string.Join(" · ",weatherFlags.Where(f=>air.Events.HasFlag(f)).Select(EventName));
        string risks=string.Join("\n",weatherFlags.Where(f=>c.Events.HasFlag(f)).Select(f=>$"D{c.First(f)}   {EventName(f)}"));
        return (events==""?"":events+"\n\n")+
            $"NOW    /    {air.Mm:F1} mm this hour\nWind  {air.WindKph:F0} km/h from {air.Direction:F0}°\nHumidity  {air.Humidity:F0}%    ·    {air.Pressure:F0} hPa\nCloud  {air.Cloud:P0}    ·    Soil water  {d.Soil:F0} mm\nSnow water  {d.Snow:F0} mm    ·    Ice  {d.Ice:F0} cm\nRiver outflow  {d.Flow:F1} mm/day\n\n"+
            $"YEAR {em.Date}    /    {c.Mean:F1} °C\nPrecipitation  {c.Precipitation:N0} mm\nFrost risk  {c.Frost} days    ·    Hail  {c.HailDays}\nThunder  {c.ThunderDays} days    ·    Flood  {c.FloodDays}\nDry soil  {c.DryDays} days    ·    Run  {c.Closing.DroughtYears} yr\nSnowline  {c.Snowline:N0} m\nIce reserve  {c.Closing.Glacier:N0} mm\nVolcanic cooling  {c.Aerosol:F2} °C\n"+
            (c.Season?.Ecology is {} e?$"Snowfall   {e.Snowfall:N1} mm water\nFrost nights   {e.FrostNights}\nDays above freezing all day   {360-e.FrostNights}\nDays reaching 30 °C   {e.HotAfternoons}\nLongest dry spell   {e.LongestDrySpell} days\nWarm low-flow days   {e.LowFlowDays}\n":"")+
            (c.QuakeStrength>0?$"Local shaking  {c.QuakeStrength:F1} / 10\n":"")+(c.WaveMetres>0?$"Coastal wave  {c.WaveMetres:F1} m\n":"")+
            $"\nFIRST OCCURRENCES\n{risks}";
    }
}

internal partial class EmpireCanvas
{
    internal int WeatherDate=145,WeatherTime=12;
    internal ClimateYear? WeatherYear;
    internal WeatherDay[] WeatherDays=[];
    internal Action<int,int>? PickWeather;
    internal Action<int>? PickWeatherYear;
    private readonly Rect2[] weatherCharts=new Rect2[3];
    private void ClimateInput(InputEvent input)
    {
        if(input is not InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} b)return;
        for(int j=0;j<3;j++)
        {
            var chart=weatherCharts[j];
            if(!chart.HasPoint(b.Position))continue;
            float f=Math.Clamp((b.Position.X-chart.Position.X)/chart.Size.X,0,.999999f);
            if(j==0)PickWeather?.Invoke((int)(f*360)+1,WeatherTime);
            if(j==1)PickWeather?.Invoke(WeatherDate,(int)(f*24));
            if(j==2)PickWeatherYear?.Invoke((int)(f*1000)+1);
        }
    }
    private void DrawClimate()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),new Color("0C1921"));
        if(WeatherYear==null || WeatherDays.Length!=360)return;
        var font=GetThemeDefaultFont();
        var ivory=new Color("F6E8C8");var mint=new Color("8AD7BE");var gold=new Color("F4C475");
        var blue=new Color("62B9E7");var dim=new Color("A0B9C1");var grid=new Color("28434A");
        void Text(float x,float y,string s,int px,Color c)=>DrawString(font,new(x,y),s,fontSize:px,modulate:c);
        float w=Size.X,h=Size.Y,top=h*.425f,bottom=h*.677f;
        Rect2 Chart(int j,float y,float end,string title,string key)
        {
            DrawRect(new Rect2(0,y,w,end-y-7),new Color("122731"));
            Text(18,y+25,title,16,ivory);
            float len=font.GetStringSize(key,fontSize:14).X;
            if(len<w*.57f)Text(w-18-len,y+25,key,14,dim);
            var r=weatherCharts[j]=new Rect2(54,y+42,Math.Max(20,w-74),Math.Max(25,end-y-77));
            return r;
        }
        void Cursor(Rect2 r,float f)
        {
            float x=r.Position.X+r.Size.X*f;
            DrawLine(new(x,r.Position.Y-4),new(x,r.End.Y+3),ivory,1.8f);
        }
        void Axis(Rect2 r,float y,string label)
        {
            Text(10,y+5,label,12,dim);DrawLine(new(r.Position.X,y),new(r.End.X,y),grid);
        }
        var year=Chart(0,0,top,$"YEAR {Date}    /    {Site.Name}","Gold   daily °C      Blue   precipitation      White   snow cover");
        float Temp(double value)=>year.End.Y-year.Size.Y*(float)Math.Clamp((value+20)/60,0,1);
        for(int m=0;m<12;m++)
        {
            float x=year.Position.X+year.Size.X*m/12;
            if(m%2==0)DrawRect(new Rect2(x,year.Position.Y,year.Size.X/12,year.Size.Y),new Color("FFFFFF06"));
            Text(x+3,year.End.Y+20,new[]{"Jan","Feb","Mar","Apr","May","Jun","Jul","Aug","Sep","Oct","Nov","Dec"}[m],12,dim);
        }
        for(int t=-20;t<=40;t+=20)Axis(year,Temp(t),t+"°");
        var line=new Vector2[360];float dx=year.Size.X/360;
        for(int i=0;i<360;i++)
        {
            var d=WeatherDays[i];float x=year.Position.X+(i+.5f)*dx;
            float mm=year.Size.Y*(float)Math.Min(.88,d.Precipitation/60);
            if(mm>0)DrawLine(new(x,year.End.Y),new(x,year.End.Y-mm),blue,Math.Max(1,dx*.76f));
            if(d.Snow>=2)DrawRect(new Rect2(x-dx/2,year.Position.Y,dx+1,4),new Color("D6F0F7"));
            if((d.Events&(Hazard.Tsunami|Hazard.Eruption|Hazard.Quake|Hazard.DamBreak|Hazard.Landslide))!=0)
                DrawCircle(new(x,year.Position.Y+9),4,new Color("FC8C69"));
            line[i]=new(x,Temp(d.Mean));
        }
        DrawPolyline(line,gold,1.85f,true);Cursor(year,(WeatherDate-.5f)/360);
        var today=WeatherDays[WeatherDate-1];
        var hours=Chart(1,top,bottom,$"{today.Season.ToUpperInvariant()}    /    DAY {WeatherDate}",$"{today.Precipitation:F1} mm today    ·    {today.Hours.Min(a=>a.Temperature):F1}° to {today.Hours.Max(a=>a.Temperature):F1}°C");
        float width=hours.Size.X/24;
        double low=today.Hours.Min(a=>a.Temperature)-2,high=today.Hours.Max(a=>a.Temperature)+2;
        var profile=new Vector2[24];
        for(int i=0;i<24;i++)
        {
            float x=hours.Position.X+i*width;
            var a=today.Hours[i];
            DrawRect(new Rect2(x,hours.Position.Y,width-1,hours.Size.Y),new Color(i<6 || i>=19?"16242F":"24424A"));
            float rain=(float)Math.Min(1,a.Mm/6)*hours.Size.Y;
            if(rain>0)DrawRect(new Rect2(x,hours.End.Y-rain,width-1,rain),a.Temperature<=0?ivory:blue);
            if(a.Events.HasFlag(Hazard.Thunder))DrawCircle(new(x+width/2,hours.Position.Y+4),3,gold);
            if(i%2==0)Text(x+3,hours.End.Y+18,i.ToString("00"),12,dim);
            profile[i]=new(x+width/2,hours.End.Y-hours.Size.Y*(float)((a.Temperature-low)/(high-low)));
        }
        DrawPolyline(profile,gold,2,true);Cursor(hours,(WeatherTime+.5f)/24);
        DrawCircle(profile[WeatherTime],4,ivory);
        var trend=Chart(2,bottom,h,"TEMPERATURE ANOMALY","Grey   annual °C      Green   30-year mean      Coral   eruptions");
        float Anomaly(double value)=>trend.GetCenter().Y-(float)Math.Clamp(value/10,-.5,.5)*trend.Size.Y;
        for(int t=-4;t<=4;t+=4)Axis(trend,Anomaly(t),t+"°");
        var annual=new Vector2[1000];var avg=new Vector2[1000];
        double sum=0;
        for(int y=0;y<1000;y++)
        {
            float x=trend.Position.X+trend.Size.X*(y+.5f)/1000;
            var row=History.Years[y].Cities[City].Climate!;
            sum+=row.Anomaly;
            if(y>=30)sum-=History.Years[y-30].Cities[City].Climate!.Anomaly;
            annual[y]=new(x,Anomaly(row.Anomaly));avg[y]=new(x,Anomaly(sum/Math.Min(30,y+1)));
            if(y%100==0)Text(x,trend.End.Y+19,$"Y{y+1}",12,dim);
            if(History.Years[y].Cities.Any(c=>c.Climate!.Events.HasFlag(Hazard.Eruption)))
                DrawCircle(new(x,trend.Position.Y),3,new Color("F58F6E"));
        }
        DrawPolyline(annual,new Color("8DA6B576"),1,true);DrawPolyline(avg,mint,2.2f,true);
        Cursor(trend,(Date-.5f)/1000);
    }
}
