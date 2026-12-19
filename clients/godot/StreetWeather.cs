using System;
using Godot;

internal partial class StreetWorld
{
    private MultiMeshInstance3D rain=null!;
    private bool raining;

    private void Weather()
    {
        if(observed!=null){SurveyHour=(int)clock;ClimateRequested=true;Leave(false);return;}
        raining=!raining;
        rain.Visible=raining;
        rainButton.Text=raining?"Clear  ·  R":"Rain  ·  R";
        SetLight();
        foreach(var finish in new[]{Finish.Setts,Finish.Earth,Finish.Slate,Finish.Stone,Finish.Oak})
        {
            var material=(StandardMaterial3D)paints[(int)finish];
            material.AlbedoColor=raining?new Color("BBBEC4"):Colors.White;
            material.Roughness=finish==Finish.Setts?(raining?.24f:.69f):(raining?.49f:.9f);
            material.MetallicSpecular=raining?.49f:.18f;
        }
    }

    private void BuildRain()
    {
        // One instanced draw. The drops wrap in world space around the camera,
        // so turning does not rotate the storm or require CPU particle updates.
        var streak=new QuadMesh{Size=new(.014f,.34f),Material=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded, cull_disabled, shadows_disabled;
            uniform vec3 drift=vec3(1.8,-12.,.6);
            uniform vec2 shape=vec2(1.);
            uniform float opacity=.33;
            varying float fade;
            void vertex(){
                vec3 centre=INV_VIEW_MATRIX[3].xyz;
                vec3 start=MODEL_MATRIX[3].xyz;
                vec3 box=vec3(30.,14.,30.);
                vec3 p=centre+mod(start+TIME*drift-centre,box)-box*.5;
                fade=smoothstep(.8,2.7,length(p-centre));
                vec3 world=p+INV_VIEW_MATRIX[0].xyz*VERTEX.x*shape.x+vec3(drift.x/drift.y,1.,drift.z/drift.y)*VERTEX.y*shape.y;
                POSITION=PROJECTION_MATRIX*VIEW_MATRIX*vec4(world,1.);
            }
            void fragment(){
                ALBEDO=vec3(.69,.79,.87);
                ALPHA=fade*opacity*(1.-abs(UV.y*2.-1.));
            }
            """}}};
        var batch=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=streak,InstanceCount=4700};
        var rng=new Random(1024);
        for(int i=0;i<batch.InstanceCount;i++)
            batch.SetInstanceTransform(i,new Transform3D(Basis.Identity,new Vector3(rng.NextSingle()*30,rng.NextSingle()*14,rng.NextSingle()*30)));
        rain=new MultiMeshInstance3D{Multimesh=batch,Visible=false,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb=new Aabb(-Vector3.One*3500,Vector3.One*7000)};
        AddChild(rain);
    }
}
