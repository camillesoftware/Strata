using Godot;
using System;
using System.IO;
using System.Linq;

internal partial class StreetWorld
{
    // Hand-traced silhouettes on a 120-unit reference grid for this edition's woodcuts.
    // The cut sides are solid timber. No background or rectangular picture frame.
    private static int[] Carving(string id)=>id switch
    {
        "6-39-1342-figure"=>[39,10,57,15,80,9,76,18,81,39,84,61,77,93,78,114,43,114,44,95,37,76,39,42,42,20],
        "6-40-1430-figure"=>[54,6,67,5,71,16,66,26,76,34,79,55,71,64,75,88,69,89,66,104,73,105,73,114,44,114,44,104,49,103,50,88,45,85,49,55,43,53,44,34,53,28,50,18],
        "6-47-1342-figure"=>[47,8,56,11,75,10,79,20,75,34,83,53,79,74,81,85,77,102,83,104,82,113,39,113,40,102,45,100,41,84,45,64,40,53,44,40,49,33,43,19],
        "6-56-19-figure"=>[54,11,64,10,68,25,78,30,86,44,79,54,87,61,90,78,82,99,89,103,87,114,42,114,41,104,49,101,49,86,40,76,43,46,31,44,27,35,34,25,41,29,49,33,55,24],
        "6-69-1073-figure"=>[15,99,17,58,28,33,48,20,78,22,97,39,105,65,103,98,110,106,108,110,10,110,9,105],
        "6-73-20-figure"=>[34,7,86,7,86,113,34,113],
        "6-74-18-figure"=>[37,9,82,9,83,113,37,113],
        "6-79-1808-figure"=>[22,12,31,19,43,26,54,42,76,44,96,43,108,53,107,85,101,77,99,99,106,105,105,111,29,111,31,103,38,101,40,76,31,60,31,41,20,47,14,41,22,24],
        "6-81-1146-figure"=>[55,11,66,10,72,20,66,30,80,39,82,58,75,64,79,78,72,81,68,100,80,102,81,114,41,114,40,102,49,97,45,79,41,75,45,54,38,31,45,27,51,34,54,29],
        "6-83-1073-figure"=>[69,14,77,11,82,14,94,17,77,21,77,36,87,67,83,81,70,89,70,107,76,111,74,114,60,113,60,99,54,90,33,85,23,77,24,70,51,59,68,52,70,43,67,24],
        "6-87-1808-figure"=>[19,14,33,20,52,18,87,17,98,22,101,110,18,110],
        "6-89-19-figure"=>[31,23,54,9,72,11,89,18,84,29,76,42,74,61,79,77,71,100,84,105,84,114,40,114,40,104,49,102,52,79,45,77,51,46,54,32,36,35],
        "6-91-19-figure"=>[17,24,34,18,46,22,51,40,89,47,104,55,103,79,96,71,96,100,104,104,104,111,25,111,26,103,35,99,38,74,35,50,23,33],
        "6-95-19-figure"=>[60,17,69,7,73,21,68,32,81,43,83,55,74,60,77,78,70,84,74,103,84,108,79,114,39,114,38,108,47,103,54,82,45,78,48,52,39,49,40,32,29,29,30,25,52,30],
        "6-98-1073-figure"=>[50,10,60,10,78,26,80,50,84,76,90,91,86,111,30,111,34,95,46,80,49,57,48,40,57,36,54,23,42,20],
        _=>throw new InvalidOperationException(id)
    };
    private static void SolidArt(Node3D parent,ArtRecord r,StandardMaterial3D pigment,float size)
    {
        var wood=new StandardMaterial3D{AlbedoColor=new("71492B"),Roughness=.94f,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        pigment.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        var mesh=new ImmediateMesh();
        parent.AddChild(new MeshInstance3D{Mesh=mesh});
        void Start(Material mat)=>mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,mat);
        void V(Vector3 p,Vector2 uv,Vector3 normal)
        {
            mesh.SurfaceSetNormal(normal);mesh.SurfaceSetUV(uv);mesh.SurfaceAddVertex(p);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            var n=(b-a).Cross(c-a).Normalized();
            V(a,default,n);V(b,default,n);V(c,default,n);V(a,default,n);V(c,default,n);V(d,default,n);
        }
        if(r.kind=="vessel")
        {
            // Turn a hollow jug around the vertical axis. Project the decorated
            // face around the belly and build the loop handle as a separate tube.
            float[] widths=r.year switch {
                26=>[16,10,10,24,28,25,16,11,14],
                29=>[17,11,11,23,28,25,18,13,15],
                69=>[14,10,11,24,29,25,19,13,13],
                78=>[19,12,13,27,31,26,23,14,15],
                80=>[18,10,10,24,29,26,18,12,13],
                93=>[15,10,11,23,27,24,19,13,13],
                94=>[17,11,11,24,30,27,16,12,14],
                _=>[16,10,11,24,30,27,19,12,13]};
            float[] levels=[17,23,42,52,69,87,98,104,110];
            float scale=size/157;
            const int steps=36;
            Vector3 Ring(int i,int j,float inset=0)
            {
                float angle=i*MathF.Tau/steps,rad=widths[j]-inset;
                return new Vector3(rad*MathF.Sin(angle),110-levels[j],rad*MathF.Cos(angle))*scale+
                    new Vector3(0,-size*.5f,.135f);
            }
            void Sample(int i,int j)
            {
                float angle=i*MathF.Tau/steps;
                V(Ring(i,j),new Vector2((60+widths[j]*.91f*MathF.Sin(angle))/120,levels[j]/120),
                    new Vector3(MathF.Sin(angle),0,MathF.Cos(angle)));
            }
            Start(pigment);
            for(int i=0;i<steps;i++)for(int j=0;j<levels.Length-1;j++){
                Sample(i,j);Sample(i+1,j);Sample(i+1,j+1);Sample(i,j);Sample(i+1,j+1);Sample(i,j+1);
            }
            mesh.SurfaceEnd();Start(wood);
            for(int i=0;i<steps;i++){
                Quad(Ring(i,0),Ring(i+1,0),Ring(i+1,0,2),Ring(i,0,2));
                Quad(Ring(i,0,2),Ring(i+1,0,2),Ring(i+1,2,3),Ring(i,2,3));
            }
            Vector3 Handle(int j,int k)
            {
                float a=j*MathF.PI/18,b=k*MathF.Tau/8;
                float rad=17+1.8f*MathF.Cos(b);
                return new Vector3(10+7*j/18f+rad*MathF.Sin(a),70+rad*MathF.Cos(a),1.8f*MathF.Sin(b))*scale+
                    new Vector3(0,-size*.5f,.135f);
            }
            for(int j=0;j<18;j++)for(int k=0;k<8;k++)Quad(Handle(j,k),Handle(j+1,k),Handle(j+1,k+1),Handle(j,k+1));
            mesh.SurfaceEnd();return;
        }
        int[] outline=r.kind=="casket"?r.year switch {
            6=>[23,41,107,37,106,96,24,102],
            15=>[30,60,108,55,108,93,30,101],
            56=>[34,37,106,30,106,96,34,109],
            70=>[30,45,107,44,107,97,30,104],
            _=>[31,40,110,32,110,91,31,106]}:Carving(r.id);
        var uv=Enumerable.Range(0,outline.Length/2).Select(i=>new Vector2(outline[2*i],outline[2*i+1])/120).ToArray();
        float bottom=uv.Max(p=>p.Y),scaleY=size*(r.kind=="casket"?.69f:1);
        var pts=uv.Select((v,i)=>new Vector2(r.kind=="casket"?(i==1||i==2?.39f:-.39f)*size:(v.X-.5f)*size,
            r.kind=="casket"?(i<2?-.04f:-.5f)*size:(bottom-v.Y)*scaleY-size*.5f)).ToArray();
        var triangles=Geometry2D.TriangulatePolygon(pts);
        if(triangles.Length==0)throw new InvalidDataException("Bad outline "+r.id);
        Vector3 Point(int i,float t)=>new(pts[i].X,pts[i].Y,t);
        float front=r.kind=="casket"?.29f:.13f;
        Start(pigment);
        foreach(int i in triangles)V(Point(i,front),uv[i],Vector3.Back);
        mesh.SurfaceEnd();Start(wood);
        for(int i=0;i<pts.Length;i++)
        {
            int j=(i+1)%pts.Length;
            Quad(Point(i,-.06f),Point(j,-.06f),Point(j,front),Point(i,front));
        }
        foreach(int i in triangles)V(Point(i,-.06f),default,Vector3.Forward);
        mesh.SurfaceEnd();
    }
}
