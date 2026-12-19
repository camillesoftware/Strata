using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    // Data lives beside the executable and is only valid for this particular survey.
    internal string? ArtFolder {get;init;}
    private bool ArtEnabled=>ArtFolder!=null && plan.History.Seed==7 && plan.City==6 && plan.Year==100;
    private sealed record ArtRecord(string id,string title,int year,int site,int ward,string venue,string kind,
        string medium,string maker,string patronName,int condition,int days,int cost,string? passage,string sha256);
    private sealed record ArtBook(ArtRecord[] objects);
    private sealed record DisplaySpot(ArtRecord Work,Vector3 Centre,Vector3 Normal,Vector2 Size,Vector2 Stand);
    private ArtRecord[] works=[];
    private readonly Dictionary<string,Texture2D> plates=[];
    private readonly Dictionary<string,DisplaySpot> mounted=[];
    private Node3D streetArt=null!;
    private static bool Outside(ArtRecord r)=>r.venue=="Cemetery" || r.kind is "sign" or "badge";
    private bool ArtWall(Lot lot)=>ArtEnabled && !lot.Door.Home && works.Any(r=>r.site==lot.Door.Site && !Outside(r));
    private Texture2D Plate(ArtRecord r)
    {
        if(plates.TryGetValue(r.id,out var cached))return cached;
        var bytes=File.ReadAllBytes(System.IO.Path.Combine(ArtFolder!,r.year==100?"works":"collection",r.id+".png"));
        var digest=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        if(!String.Equals(digest,r.sha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException(r.id);
        using var image=new Image();
        if(image.LoadPngFromBuffer(bytes)!=Error.Ok)throw new InvalidDataException("Unreadable artwork "+r.id);
        image.GenerateMipmaps();
        var texture=ImageTexture.CreateFromImage(image);
        plates.Add(r.id,texture);return texture;
    }
    private void InstallArt()
    {
        if(!ArtEnabled)return;
        var json=File.ReadAllText(System.IO.Path.Combine(ArtFolder!,"collection.json"));
        var entries=JsonSerializer.Deserialize<ArtBook>(json)!.objects;
        if(entries.Length!=100 || entries.Select(r=>r.id).Distinct().Count()!=100)
            throw new InvalidDataException("Expected the complete Skelwick collection");
        foreach(var r in entries)
        {
            if(!sites.TryGetValue(r.site,out var l) || l.Site is not {} b || b.Kind.ToString()!=r.venue ||
               b.Founded>r.year || r.year>100 || l.Door.Plot+1!=r.ward ||
               !Outside(r) && !layouts.ContainsKey(l.Door) || r.id!=$"6-{r.year}-{r.site}-{r.kind}" ||
               !r.kind.All(char.IsAsciiLetter))
                throw new InvalidDataException("Work does not match this city "+r.id);
        }
        // Put the market first and keep each venue together for the walking tour.
        works=entries.OrderBy(r=>r.site==1073?0:1).ThenBy(r=>r.ward).ThenBy(r=>r.site)
            .ThenByDescending(r=>r.year).ToArray();
        streetArt=new Node3D{Name="SkelwickOutdoorWorks"};AddChild(streetArt);
        foreach(var group in works.Where(Outside).GroupBy(r=>r.site))
        {
            var lot=sites[group.Key];
            var items=group.ToArray();
            if(lot.Yard)BurialArt(lot,items);
            else for(int i=0;i<items.Length;i++)
            {
                var sign=items[i];
                float u=(i==0?-1:1)*Math.Min(1.84f,.36f*lot.Width);
                var basePoint=lot.Threshold+lot.Right*u;
                var centre=Flat(basePoint+lot.Front*.21f)+Vector3.Up*(Height(lot.At)+1.76f);
                var stand=basePoint+lot.Front*2.6f;
                if(!Clear(stand))stand=NearestOpen(stand);
                Mount(streetArt,sign,centre,Flat(lot.Front),1.04f,stand);
            }
        }
        CreateArtGuide();
    }
    private void BurialArt(Lot lot,ArtRecord[] items)
    {
        // Follow the course of the three solid walls, leaving the gate and central aisle clear.
        int count=items.Length;
        int end=Math.Clamp((int)MathF.Round(count*lot.Width/(lot.Width+2*lot.Depth)),2,count-2);
        int side=(count-end)/2;
        for(int i=0;i<count;i++)
        {
            bool back=i<end,left=i<end+side;
            int n=back?end:left?side:count-end-side;
            int j=back?i:left?i-end:i-end-side;
            float length=2*(back?lot.Width:lot.Depth)-.58f;
            float along=length*((j+.5f)/n-.5f);
            float dir=left?-1:1;
            var p=back?lot.GroundPoint(along,-lot.Depth):lot.GroundPoint(dir*lot.Width,along);
            var facing=back?lot.Front:-dir*lot.Right;
            var stand=lot.GroundPoint(0,back?-lot.Depth+Math.Min(lot.Depth,2.1f):along);
            if(!Clear(stand))stand=NearestOpen(stand);
            Mount(streetArt,items[i],Ground(p)+Vector3.Up*1.17f+Flat(facing)*.266f,Flat(facing),
                Math.Min(.65f,length/n-.13f),stand);
        }
    }
    private void FurnishArt(Lot lot)
    {
        if(!ArtEnabled)return;
        streetArt.Visible=false;
        var pieces=works.Where(r=>r.site==lot.Door.Site && !Outside(r)).ToArray();
        if(pieces.Length==0)return;
        var normal=Flat(lot.Right);
        int bays=layout.Rooms[0].Posts;
        float span=(layout.Depth-.16f)/bays;
        int cursor=0;
        // Divide the wall between structural posts. Furniture occupies the lower metre.
        for(int b=0;b<bays;b++)
        {
            int slots=(pieces.Length+bays-1-b)/bays;
            for(int j=0;j<slots;j++)
            {
                var r=pieces[cursor++];
                float z=.08f+b*span+.16f+(j+.5f)*(span-.32f)/slots;
                float size=Math.Min((span-.32f)/slots-.10f,r.kind switch {
                    "hanging" or "cloth" or "panel" or "board"=>1.47f,
                    "tile" or "vessel"=>.78f,_=>1.04f});
                float x=-layout.Width*.5f;
                var stand=new Vector2(x+Math.Min(2.25f,layout.Width*.45f),z);
                if(!layout.Free(stand.X,stand.Y,0))stand=new Vector2(0,z);
                if(size<=0 || !layout.Free(stand.X,stand.Y,0))throw new InvalidDataException("No viewing space for "+r.id);
                Mount(rooms,r,IndoorPoint(x+.122f,1.82f,z),normal,size,stand);
            }
        }
    }
    private void LeaveArtRoom()
    {
        if(!ArtEnabled)return;
        foreach(var key in mounted.Values.Where(p=>!Outside(p.Work)).Select(p=>p.Work.id).ToArray())mounted.Remove(key);
        streetArt.Visible=true;
    }
    private void Mount(Node3D parent,ArtRecord r,Vector3 centre,Vector3 normal,float size,Vector2 stand)
    {
        var tex=Plate(r);
        float ratio=(float)tex.GetWidth()/tex.GetHeight();
        var face=new Vector2(size*Math.Min(1,ratio),size/Math.Max(1,ratio));
        var holder=new Node3D{Name=r.id,Transform=new Transform3D(
            new Basis(Vector3.Up.Cross(normal),Vector3.Up,normal),centre)};
        parent.AddChild(holder);
        void Block(float w,float h,float depth,float y,float z,string colour)
        {
            var box=new BoxMesh{Size=new(w,h,depth)};
            box.Material=new StandardMaterial3D{AlbedoColor=new Color(colour),Roughness=.83f};
            holder.AddChild(new MeshInstance3D{Mesh=box,Position=new Vector3(0,y,z)});
        }
        var surface=new StandardMaterial3D{AlbedoTexture=tex,Roughness=1,MetallicSpecular=0,
            AlbedoColor=parent==streetArt?new Color(.76f,.74f,.71f):new Color(.96f,.93f,.88f),
            TextureFilter=BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic};
        if(r.kind is "figure" or "casket" or "vessel")
        {
            float shelf=r.kind=="vessel"?.65f:r.kind=="casket"?.85f:1f;
            Block(size*shelf,.068f,.48f,-size*.5f-.034f,.119f,r.venue=="Cemetery"?"907E66":"67432B");
            SolidArt(holder,r,surface,size);
            centre+=normal*(r.kind=="casket"?.29f:.13f);
        }
        else if(r.kind is "cloth" or "runner" or "hanging")
        {
            foreach(int s in new[]{-1,1})
                Block(face.X+.15f,.043f,.053f,s*(face.Y/2+.012f),-.028f,"714526");
        }
        else
        {
            bool stone=r.venue=="Cemetery";
            Block(face.X+.084f,face.Y+.084f,.124f,0,-.071f,stone?"796C5B":"442919");
            Block(face.X+.031f,face.Y+.031f,.017f,0,-.009f,stone?"B8A988":"B78A43");
            if(r.kind is "primer" or "book")
                Block(face.X+.17f,.052f,.26f,-face.Y/2-.069f,-.012f,stone?"897B68":"614127");
        }
        if(r.kind is not ("figure" or "casket" or "vessel"))
            holder.AddChild(new MeshInstance3D{Mesh=new QuadMesh{Size=face,Material=surface},
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        mounted.Add(r.id,new DisplaySpot(r,centre,normal,face,stand));
    }
    private void VisitArt(ArtRecord r)
    {
        CloseArt();
        if(inside!=null && (Outside(r) || inside.Value.Door.Site!=r.site))ExitHouse();
        ResetControls();ShowDetails(null);hud.Visible=true;
        var lot=sites[r.site];
        if(Outside(r))position=mounted[r.id].Stand;
        else
        {
            if(inside==null)
            {
                position=V(lot.Door.Gate);
                ShowDetails(lot);DoorAction();
            }
            altitude=storey=0;stair=-1;
            feet=mounted[r.id].Stand;
            position=lot.Threshold+lot.Right*feet.X-lot.Front*feet.Y;
        }
        pending=true;Stream(true);stride=0;SetEye();
        var direction=mounted[r.id].Centre-eye.Position;
        yaw=MathF.Atan2(-direction.X,-direction.Z);
        pitch=MathF.Atan2(direction.Y,new Vector2(direction.X,direction.Z).Length());
        SetEye();TickPeople(0);
        selectedWork=Array.IndexOf(works,r);
    }
    internal void StartArtVisit()
    {
        VisitArt(works.First(r=>r.kind=="cloth"));
        GD.Print($"SKELWICK_READY {works.Length} works, {works.Select(r=>r.site).Distinct().Count()} venues, year {plan.Year}");
    }
}
