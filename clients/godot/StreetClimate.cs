using System;
using Godot;
using Strata.Simulation.Millennium;
using static TownMesh;

internal partial class StreetWorld
{
    internal int SurveyDay=145,SurveyHour=12;
    internal bool ClimateRequested;
    private WeatherDay? observed;
    private bool burnScar,struckCrops;
    private int airHour=-1;
    private float riverLift,thunderTimer,normalSun;
    private AudioStreamPlayer? thunder;
    private bool InBloom(string name)
    {
        if(observed==null)return true;
        if(observed.Snow>1 || observed.Mean<4)return false;
        return name switch {
            "Bluebell" or "Wood anemone"=>SurveyDay is >=65 and <150,
            "Yellow flag iris" or "Meadow buttercup"=>SurveyDay is >=112 and <211,
            "Cornflower" or "Corn poppy" or "Lavender"=>SurveyDay is >=142 and <=244,
            _=>SurveyDay is >=92 and <=271};
    }
    private void HistoricalLight()
    {
        var a=observed!.Hours[(int)clock];
        float light=Math.Clamp(MathF.Sin(MathF.PI*(clock-6)/12),0,1);
        bool ash=a.Events.HasFlag(Hazard.Ashfall);
        skyPaint.SetShaderParameter("cover",(float)a.Cloud);
        skyPaint.SetShaderParameter("night",1-light);
        skyPaint.SetShaderParameter("dusk",Math.Clamp(1-light*1.55f,0,1));
        skyPaint.SetShaderParameter("rain",ash?.96f:raining?.83f:(float)a.Cloud*.25f);
        sun.RotationDegrees=new(-Math.Max(4,light*54),-94+(clock-6)*14,0);
        normalSun=sun.LightEnergy=(.025f+.36f*light)*(1-(float)a.Cloud*.47f)*(raining?.47f:1);
        sky.AmbientLightEnergy=.17f+.42f*light*(raining?.71f:1);
        sky.FogDensity=a.Fog?.034f:ash?.025f:raining?.009f:.0028f;
        sky.FogLightColor=ash?new("827568"):new Color("B4CCDC").Darkened((1-light)*.62f);
    }
    private void ReadWeather()
    {
        airHour=(int)clock;
        var day=observed!;
        var a=day.Hours[airHour];
        sunset=airHour<6 || airHour>=18;
        rainButton.Text="Climate  ·  R";
        hourButton.Text=sunset?"Day  ·  T":"Dusk  ·  T";
        bool ash=a.Events.HasFlag(Hazard.Ashfall);
        raining=a.Mm>0 || ash;
        rain.Visible=raining && inside==null;
        bool hail=a.Events.HasFlag(Hazard.Hail),snow=a.Temperature<=0 && !hail;
        var drops=(ShaderMaterial)rain.Multimesh.Mesh.SurfaceGetMaterial(0);
        float speed=(float)a.WindKph*(snow?.036f:.096f);
        float az=Mathf.DegToRad((float)a.Direction);
        drops.SetShaderParameter("drift",new Vector3(-MathF.Sin(az)*speed,ash?-1.1f:snow?-2.2f:hail?-19:-12,MathF.Cos(az)*speed));
        drops.SetShaderParameter("shape",snow || ash?new Vector2(3.5f,.16f):hail?new Vector2(3,.2f):Vector2.One);
        drops.SetShaderParameter("opacity",snow || hail?.83f:.42f);
        rain.Multimesh.VisibleInstanceCount=ash?3300:Math.Clamp(550+(int)(a.Mm*770),550,4700);
        riverLift=day.Events.HasFlag(Hazard.Tsunami)?1.48f:day.Events.HasFlag(Hazard.DamBreak)?1.2f:
            day.Events.HasFlag(Hazard.Flood)?.9f:day.Flow<.25?-.23f:0;
        ((ShaderMaterial)paints[(int)Finish.Water]).SetShaderParameter("ice",Math.Clamp((float)day.Ice/8,0,1));
        foreach(var finish in new[]{Finish.Earth,Finish.Setts,Finish.Turf,Finish.Slate})
        {
            var mat=(StandardMaterial3D)paints[(int)finish];
            bool covered=day.Snow>3 && finish is Finish.Slate or Finish.Turf;
            bool mud=finish==Finish.Earth && (day.Soil>=114 || day.Precipitation>9);
            if(covered)mat.AlbedoTexture=null;
            mat.AlbedoColor=covered?Colors.White:mud?new("73563B"):raining?new("B5BAC0"):Colors.White;
            mat.Roughness=covered?.93f:mud?.39f:raining?.55f:.9f;
        }
        thunderTimer=0;
        SetLight();hud.QueueRedraw();
    }
    private void WeatherTick(float dt)
    {
        if((int)clock!=airHour)ReadWeather();
        if(!observed!.Hours[airHour].Events.HasFlag(Hazard.Thunder))return;
        float previous=thunderTimer;
        thunderTimer=(thunderTimer+dt)%13;
        float pulse=Math.Max(0,1-Math.Abs(thunderTimer-2)*2.8f);
        sun.LightEnergy=normalSun+pulse*.25f;
        if(previous<3.4f && thunderTimer>=3.4f)
        {
            if(thunder==null)
            {
                const int rate=22050;
                byte[] pcm=new byte[rate*6];
                var random=new Random(LocalSeed^SurveyDay);
                float bass=0;
                for(int i=0;i<pcm.Length/2;i++)
                {
                    float t=i/(float)rate;
                    bass=bass*.975f+(random.NextSingle()-.5f)*.12f;
                    float envelope=Math.Min(1,t*35)*MathF.Exp(-1.35f*t)*(.78f+.22f*MathF.Sin(t*17));
                    short sample=(short)(Math.Clamp(bass*2,-1,1)*envelope*30000);
                    pcm[2*i]=(byte)sample;pcm[2*i+1]=(byte)(sample>>8);
                }
                thunder=new AudioStreamPlayer{Stream=new AudioStreamWav{MixRate=rate,Format=AudioStreamWav.FormatEnum.Format16Bits,Data=pcm}};
                AddChild(thunder);
            }
            thunder.VolumeDb=inside==null?-10:-19;thunder.Play();
        }
    }
}
