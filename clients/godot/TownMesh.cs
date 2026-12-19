using System;
using System.Collections.Generic;
using Godot;

// Per-cell mesh batches. Coordinates are in metres, +Z points south.
internal enum Finish { Plain, Lime, Oak, Slate, Stone, Earth, Turf, Setts, Water, LitPane, Canvas, Bedrock, Mote, Foliage }
internal sealed class TownMesh
{
    private sealed class Surface
    {
        internal readonly List<Vector3> Points=[],Normals=[];
        internal readonly List<Vector2> UV=[];
        internal readonly List<float> Tangents=[];
        internal readonly List<Color> Colors=[];
        internal readonly List<int> Indices=[];
    }
    private readonly Dictionary<Finish,Surface> batches=[];
    public static readonly Vector3 Up=Vector3.Up;
    public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,Finish material=Finish.Plain,
        float scale=2,Vector2 offset=default,Color? farTint=null)
    {
        var normal=(b-a).Cross(c-a).Normalized();
        if(normal==Vector3.Zero)return;
        if(!batches.TryGetValue(material,out var f))batches[material]=f=new();
        int id=f.Points.Count;
        var x=(b-a).Normalized();var y=normal.Cross(x);
        bool textured=material is >=Finish.Lime and <=Finish.Setts;
        // Keep one cobble pattern across overlapping streets and forecourts.
        // Project the same east/north axes onto each slope for the normal map.
        if(material==Finish.Setts)
        {
            x=Vector3.Right.Slide(normal).Normalized();
            y=Vector3.Forward.Slide(normal).Normalized();
        }
        // Keep timber grain parallel to the long axis and tile courses below the ridge.
        if(material==Finish.Oak && a.DistanceSquaredTo(b)>a.DistanceSquaredTo(d)) (x,y)=(y,-x);
        if(material is Finish.Lime or Finish.Stone or Finish.Slate && y.Y>0)y=-y;
        float sign=normal.Cross(x).Dot(y)<0?-1:1;
        void Add(Vector3 v,Color tint)
        {
            f.Points.Add(v);f.Normals.Add(normal);f.Colors.Add(tint);
            if(textured)
            {
                f.Tangents.Add(x.X);f.Tangents.Add(x.Y);f.Tangents.Add(x.Z);f.Tangents.Add(sign);
            }
            f.UV.Add(material==Finish.Setts ? new Vector2(v.X,-v.Z)/scale :
                offset+new Vector2((v-a).Dot(x),(v-a).Dot(y))/scale);
        }
        Add(a,color);Add(b,color);Add(c,farTint??color);f.Indices.Add(id);f.Indices.Add(id+2);f.Indices.Add(id+1);
        if(c!=d)
        {
            Add(d,farTint??color);f.Indices.Add(id);f.Indices.Add(id+3);f.Indices.Add(id+2);
        }
    }
    public void Box(Vector3 p,Vector3 x,Vector3 y,Vector3 z,Color tint,Finish finish=Finish.Plain)
    {
        void Side(Vector3 centre,Vector3 a,Vector3 b)
            =>Face(centre-a-b,centre+a-b,centre+a+b,centre-a+b,tint,finish);
        Side(p+z,x,y);Side(p-z,-x,y);Side(p+x,-z,y);Side(p-x,z,y);
        Side(p+y,x,-z);Side(p-y,x,z);
    }
    public void Beam(Vector3 a,Vector3 b,float width,Color tint,Finish finish=Finish.Oak)
    {
        var axis=(b-a).Normalized();
        if(axis==Vector3.Zero)return;
        var x=axis.Cross(MathF.Abs(axis.Y)>.9f?Vector3.Right:Up).Normalized();
        Box((a+b)/2,x*width,(b-a)/2,x.Cross(axis)*width,tint,finish);
    }
    public void Crown(Vector3 at,float radius,float height,Color color,int n=7,Finish finish=Finish.Plain)
    {
        Vector3 P(int i,float phase,float size)=>at+new Vector3(MathF.Cos(i*MathF.Tau/n+phase),0,MathF.Sin(i*MathF.Tau/n+phase))*size;
        for(int i=0;i<n;i++)
        {
            var a=P(i,0,radius);var b=P(i+1,0,radius);
            var c=P(i+1,.21f,radius*.66f)+Up*height*.63f;var d=P(i,.21f,radius*.66f)+Up*height*.63f;
            var top=at+Up*height;
            Face(b,a,d,c,color,finish);Face(c,d,top,top,color.Lightened(.04f),finish);
            Face(a,b,at-Up*height*.39f,at-Up*height*.39f,color.Darkened(.21f),finish);
        }
    }
    public MeshInstance3D Bake(Material[] paints)
    {
        var mesh=new ArrayMesh();
        foreach(var (finish,s) in batches)
        {
            if(s.Points.Count==0)continue;
            using var arrays=new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=s.Points.ToArray();
            arrays[(int)Mesh.ArrayType.Normal]=s.Normals.ToArray();
            if(s.Tangents.Count>0)arrays[(int)Mesh.ArrayType.Tangent]=s.Tangents.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV]=s.UV.ToArray();
            arrays[(int)Mesh.ArrayType.Color]=s.Colors.ToArray();
            arrays[(int)Mesh.ArrayType.Index]=s.Indices.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount()-1,paints[(int)finish]);
        }
        return new MeshInstance3D{Mesh=mesh};
    }
    private static ImageTexture Map(string name,string channel)
    {
        string id=$"Strata.Surface.{name}_{channel}_1k.jpg";
        using var stream=typeof(TownMesh).Assembly.GetManifestResourceStream(id)
            ??throw new InvalidOperationException($"Missing surface {id}");
        var bytes=new byte[stream.Length];stream.ReadExactly(bytes);
        using var image=new Image();
        if(image.LoadJpgFromBuffer(bytes)!=Error.Ok || image.GetWidth()!=1024 || image.GetHeight()!=1024)
            throw new InvalidOperationException($"Invalid surface {id}");
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
    // Generate a feathered spray of small leaves. Preserve holes between sprays
    // so the crown breaks up against the sky and casts a patterned shadow.
    private static ImageTexture LeafSpray()
    {
        const int side=192;
        using var img=Image.CreateEmpty(side,side,false,Image.Format.Rgba8);
        var rng=new Random(219);
        float Rand()=>rng.NextSingle()*2-1;
        for(int cluster=0;cluster<49;cluster++)
        {
            var centre=Vector2.One*96+Vector2.FromAngle(Rand()*MathF.PI)*MathF.Pow(rng.NextSingle(),.62f)*70;
            for(int j=0;j<33;j++)
            {
                var pos=centre+new Vector2(Rand(),Rand())*15;
                float a=Rand()*3.14f;
                var axis=Vector2.FromAngle(a);
                var tint=Colors.White.Darkened(.1f+.23f*Rand());
                for(int u=-6;u<=6;u++)for(int v=-3;v<=3;v++)
                {
                    if(u*u+4*v*v>36)continue;
                    var p=pos+axis*u+axis.Orthogonal()*v;
                    if(p.X>=0 && p.Y>=0 && p.X<side && p.Y<side)img.SetPixel((int)p.X,(int)p.Y,tint);
                }
            }
        }
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }
    public static Material[] Paints()
    {
        var mats=new Material[Enum.GetValues<Finish>().Length];
        foreach(var finish in Enum.GetValues<Finish>())
        {
            var mat=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled,Roughness=.9f,MetallicSpecular=.18f,
                TextureFilter=BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic};
            mats[(int)finish]=mat;
            if(finish==Finish.Foliage)
            {
                mat.AlbedoTexture=LeafSpray();
                mat.Transparency=BaseMaterial3D.TransparencyEnum.AlphaScissor;
                mat.AlphaScissorThreshold=.36f;
                continue;
            }
            if(finish==Finish.Bedrock)
            {
                // Project the existing stony earth relief across adjoining faces.
                var dirt=(StandardMaterial3D)mats[(int)Finish.Earth];
                mat.AlbedoTexture=dirt.AlbedoTexture;mat.NormalTexture=dirt.NormalTexture;
                mat.NormalEnabled=true;mat.NormalScale=1.4f;
                mat.Uv1Triplanar=true;mat.Uv1Scale=new(.32f,.65f,.32f);
                continue;
            }
            if(finish==Finish.Mote)
            {
                mats[(int)finish]=new ShaderMaterial{Shader=new Shader{Code="""
                    shader_type spatial;
                    render_mode unshaded, cull_disabled, blend_add, shadows_disabled;
                    varying float pulse;
                    void vertex(){
                        float a=TIME*1.3+floor(VERTEX.x*0.25)+floor(VERTEX.z*0.25);
                        VERTEX.y+=sin(a)*0.14;
                        pulse=0.45+0.45*sin(a*1.7);
                    }
                    void fragment(){
                        float r=length(UV-vec2(0.5));
                        ALBEDO=vec3(1.0,0.85,0.31);
                        ALPHA=pulse*(1.0-smoothstep(0.0,0.09,r)+0.25*pow(max(0.0,1.0-2.0*r),2.0));
                    }
                    """}};
                continue;
            }
            if(finish==Finish.Water)
            {
                mats[(int)finish]=new ShaderMaterial{Shader=new Shader{Code="""
                    shader_type spatial;
                    render_mode cull_disabled;
                    varying vec2 world;
                    uniform float ice=0.;
                    void vertex(){world=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;}
                    void fragment(){
                        float x=world.x+TIME*.58, z=world.y;
                        float w=sin(x*.87+sin(z*2.4+TIME))*cos(4.7*z+x*.38);
                        float k=sin(x*2.7+z+sin(5.*z+TIME))*cos(11.*z-TIME+x*.8);
                        float v=sin(x*4.7-z*19.+w*2.3)*cos(z*13.+x+TIME*.6);
                        float fresnel=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),3.);
                        ALBEDO=mix(vec3(.045,.215,.21),vec3(.31,.52,.61),clamp(fresnel+.11*w+.08*k,0.,1.));
                        vec3 n=normalize(vec3(.052*k,1.,.09*w+.055*k+.045*v));
                        NORMAL=mat3(VIEW_MATRIX)*n;
                        ALBEDO=mix(ALBEDO,vec3(.58,.76,.84)+.045*sin(world.x+sin(world.y*2.)),ice);
                        NORMAL=normalize(mix(NORMAL,mat3(VIEW_MATRIX)*vec3(0.,1.,0.),ice));
                        ROUGHNESS=.34+ice*.44;
                        SPECULAR=.20;
                    }
                    """}};
                continue;
            }
            if(finish==Finish.LitPane)
            {
                mat.EmissionEnabled=true;mat.Emission=new Color("FFAA48");mat.EmissionEnergyMultiplier=0;
                mat.Roughness=.26f;
            }
            if(finish is Finish.Plain or Finish.Canvas or Finish.LitPane)continue;
            var (name,relief)=finish switch
            {
                Finish.Lime=>("medieval_wall_01",.44f),Finish.Oak=>("rough_wood",.62f),
                Finish.Slate=>("roof_07",.91f),Finish.Stone=>("castle_wall_slates",.85f),
                Finish.Earth=>("grass_path_2",.64f),Finish.Turf=>("grass_ground",.68f),
                Finish.Setts=>("cobblestone_floor_001",.9f),_=>throw new ArgumentOutOfRangeException()
            };
            mat.AlbedoTexture=Map(name,"diff");
            mat.NormalEnabled=true;mat.NormalScale=relief;mat.NormalTexture=Map(name,"nor_gl");
            if(finish==Finish.Setts)mat.Roughness=.69f;
        }
        return mats;
    }
}
