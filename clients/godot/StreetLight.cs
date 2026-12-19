using Godot;
using System;
using System.Linq;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    private ShaderMaterial skyPaint=null!;
    private readonly OmniLight3D[] lamps=new OmniLight3D[4];
    private Vector2 lampCentre=new(float.PositiveInfinity,0);
    private float ambientBase,fogBase;
    private Color hazeBase;
    // Integrate nearby crowns rather than dimming the entire stand equally.
    private float Shelter(Vector2 p)
    {
        float extent=WoodDepth(p);
        if(extent==0)return 0;
        float foliage=0;
        var key=CellAt(p);
        for(int x=-1;x<=1;x++)
        for(int y=-1;y<=1;y++)
        {
            if(!stands.TryGetValue(key+new Vector2I(x,y),out var stems))continue;
            foreach(var tree in stems)
            {
                float d=(tree.At+tree.Escape).DistanceSquaredTo(p);
                if(d>=26*26 || tree.Height<5)continue;
                float opacity=tree.Species switch {
                    "European beech" or "Norway spruce"=>1.25f,
                    "Scots pine" or "Silver birch" or "Aspen"=>.55f,_=>.92f};
                if(observed?.Season=="Winter" && Form(tree.Species)!=Habit.Conifer)opacity*=.27f;
                foliage+=(1-d/(26*26))*Unit((tree.Height-5)/22)*opacity;
            }
        }
        return extent*(.12f+.88f*Unit(foliage/14));
    }
    private void ForestLight()
    {
        float depth=inside==null?Shelter(position):0;
        GladeLight(depth);
        sky.AmbientLightEnergy=ambientBase*(1-.51f*depth);
        sky.FogSkyAffect=.07f+.91f*depth;
        sky.FogDensity=fogBase+.012f*depth;
        sky.FogLightColor=hazeBase.Lerp(new("1D3936"),depth*.96f);
    }
    private void Daylight()
    {
        skyPaint=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type sky;
            uniform float dusk=0.;
            uniform float rain=0.;
            uniform float night=0.;
            uniform float cover=.5;
            float hash(vec2 p){
                vec3 v=fract(p.xyx*vec3(.1031,.1030,.0973));
                v+=dot(v,v.yzx+33.33);
                return fract((v.x+v.y)*v.z);
            }
            float noise(vec2 p){
                vec2 f=fract(p); p=floor(p);
                f=f*f*(3.-2.*f);
                return mix(mix(hash(p),hash(p+vec2(1.,0.)),f.x),
                           mix(hash(p+vec2(0.,1.)),hash(p+1.),f.x),f.y);
            }
            void sky(){
                vec3 dir=EYEDIR;
                float h=max(dir.y,0.);
                vec3 haze=mix(vec3(.93,.83,.67),vec3(1.,.51,.26),dusk);
                vec3 blue=mix(vec3(.16,.44,.66),vec3(.09,.14,.31),dusk);
                vec3 base=mix(haze,blue,1.-exp(-h*4.2));
                if(h>.012){
                    vec2 p=dir.xz/(h+.055)*1.2+vec2(-4.,9.);
                    float n=0., a=.55;
                    for(int i=0;i<5;i++){
                        n+=a*noise(p);
                        p=mat2(vec2(1.76,1.07),vec2(-1.07,1.76))*p;
                        a*=.5;
                    }
                    vec3 light=mix(vec3(1.,.97,.87),vec3(1.,.66,.40),dusk);
                    vec3 shade=mix(vec3(.64,.74,.80),vec3(.31,.22,.38),dusk);
                    vec3 cloud=mix(light,shade,smoothstep(.51,.87,n));
                    base=mix(base,cloud,smoothstep(.47,.65,n+(cover-.5)*.54)*smoothstep(.015,.12,h));
                }
                if(LIGHT0_ENABLED){
                    float d=max(0.,dot(dir,LIGHT0_DIRECTION));
                    base+=vec3(1.,.75,.43)*(.26*pow(d,21.)+1.1*pow(d,830.)+2.*smoothstep(.99987,.99994,d));
                }
                base=mix(base,vec3(.37,.43,.51)*(1.-.45*dusk)+base*.21,rain);
                COLOR=mix(vec3(.24,.22,.18),base,smoothstep(-.18,.01,dir.y))*(1.-night*.89);
            }
            """}};
        sky=new Godot.Environment{BackgroundMode=Godot.Environment.BGMode.Sky,Sky=new Sky{SkyMaterial=skyPaint},
            AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new("C6D9F8"),
            AmbientLightSkyContribution=0,FogEnabled=true,FogSkyAffect=.07f,FogDensity=.0026f,
            FogSunScatter=.035f,TonemapMode=Godot.Environment.ToneMapper.Filmic,TonemapExposure=.93f};
        AddChild(new WorldEnvironment{Environment=sky});
        sun=new DirectionalLight3D{ShadowEnabled=true,DirectionalShadowMaxDistance=94,
            ShadowBlur=1.3f,ShadowBias=.035f,ShadowNormalBias=.75f};
        AddChild(sun);
        for(int i=0;i<lamps.Length;i++)
        {
            lamps[i]=new OmniLight3D{OmniRange=5,LightColor=new("FFA341"),LightEnergy=.58f,Visible=false};
            AddChild(lamps[i]);
        }
        SetLight();
    }
    private void TimeOfDay(){sunset=!sunset;clock=sunset?19:10;hourButton.Text=sunset?"Day  ·  T":"Dusk  ·  T";SetLight();}
    private void SetLight()
    {
        skyPaint.SetShaderParameter("dusk",sunset?1f:0f);
        skyPaint.SetShaderParameter("rain",raining?1f:0f);
        sun.RotationDegrees=sunset?new(-9,62,0):new(-32,-39,0);
        sun.LightColor=new(sunset?"FF9954":"FFE2B9");sun.LightEnergy=sunset?.18f:.32f;
        sky.FogLightColor=new(sunset?"AF8182":"A4B9C4");sky.AmbientLightEnergy=sunset?.22f:.53f;
        sky.FogDensity=raining?.009f:.0026f;
        if(raining){sun.LightEnergy*=.23f;sky.FogLightColor=new(sunset?"776E7C":"8D9EA8");}
        ((StandardMaterial3D)paints[(int)Finish.LitPane]).EmissionEnergyMultiplier=sunset?.63f:raining?.22f:.015f;
        if(observed!=null)HistoricalLight();
        ambientBase=sky.AmbientLightEnergy;fogBase=sky.FogDensity;hazeBase=sky.FogLightColor;
        ForestLight();
        lampCentre=new(float.PositiveInfinity,0);
        NearbyLights();
    }
    private static bool HasLantern(Lot lot)=>lot.Site is {State:ServiceState.Open,Kind:not (Facility.Cemetery or Facility.Camp)} && lot.Width>=1.6f;
    private static float LampSide(Lot lot)=>Math.Min(lot.Width-.25f,lot.Site?.Kind==Facility.Church?2.02f:1.07f);
    private void NearbyLights()
    {
        if(lampCentre.DistanceSquaredTo(position)<36)return;
        lampCentre=position;
        foreach(var lamp in lamps)lamp.Visible=false;
        if(!sunset && !raining)return;
        int i=0;
        foreach(var lot in sites.Values.Where(l=>HasLantern(l) && l.Threshold.DistanceSquaredTo(position)<900)
            .OrderBy(l=>l.Threshold.DistanceSquaredTo(position)).Take(lamps.Length))
        {
            lamps[i].Position=Ground(lot.At)+Flat(lot.Front)*(lot.Depth+.68f)+Flat(lot.Right)*LampSide(lot)+Vector3.Up*1.84f;
            lamps[i++].Visible=true;
        }
    }
}
