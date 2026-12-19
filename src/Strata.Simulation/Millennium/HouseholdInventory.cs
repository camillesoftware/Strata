namespace Strata.Simulation.Millennium;

public enum Handling { Fixed, Furniture, Portable }
public sealed record Belonging(string Id,Furnishing Position,string? Support,string Owner,int Condition)
{
    public Fitting Kind=>Position.Kind;
    public Handling Handling=>Kind switch {
        Fitting.Hearth or Fitting.Oven=>Handling.Fixed,
        Fitting.Jug or Fitting.Bowl or Fitting.Cup or Fitting.Book or Fitting.Hammer or Fitting.Loaf or Fitting.Candle=>Handling.Portable,
        _=>Handling.Furniture};
    public float Kg=>Kind switch {
        Fitting.Hearth or Fitting.Oven=>0,Fitting.Bed=>55,Fitting.Loom=>70,Fitting.Workbench=>75,
        Fitting.Bookcase=>65,Fitting.Counter=>50,Fitting.PottersWheel=>38,Fitting.Table=>28,
        Fitting.Chest=>21,Fitting.Crate=>12,Fitting.Bench=>10,Fitting.Stool=>4,
        Fitting.Hammer=>1.5f,Fitting.Jug=>1.2f,Fitting.Book=>.8f,Fitting.Candle=>.15f,_=>.4f};
    public float Top=>Kind switch {
        Fitting.Table or Fitting.Counter or Fitting.Workbench=>.846f,
        Fitting.Chest or Fitting.Crate=>.63f,Fitting.Bench or Fitting.Stool=>.53f,
        Fitting.Oven or Fitting.Hearth=>1.255f,_=>0};
}
public readonly record struct ObjectMove(int Year,string Id,int Level,float X,float Z,int Turns);
public sealed record ObjectEvent(ObjectMove Move,string Actor,string Reason,int Minutes,
    Furnishing From,string? PreviousSupport,string? NewSupport,string[] Carried);
public sealed record Placement(Furnishing Position,string? Support,int Minutes,string? Error)
{
    public bool Valid=>Error==null;
}

// A visited property materialises its inventory on demand, just like its deed
// register. Neither previewing nor replaying a move mutates the building survey.
public sealed class HouseholdInventory
{
    private readonly Dictionary<string,Belonging> goods=[];
    private readonly List<ObjectEvent> events=[];
    private readonly Func<Furnishing,bool> clearsWindows;
    public IReadOnlyDictionary<string,Belonging> Items=>goods;
    public IReadOnlyList<ObjectEvent> History=>events;
    public HousePlan Plan {get;private set;}
    public int Year {get;}
    public int Epoch {get;}
    public int Skipped {get;private set;}
    public string Owner {get;}
    public HouseholdInventory(HousePlan shell,Property home,int year,Func<Furnishing,bool> windowCheck,
        IEnumerable<ObjectMove>? changes=null)
    {
        Year=year;Owner=home.Owner;clearsWindows=windowCheck;
        Epoch=home.Deeds.Last(d=>d.Action is DeedKind.Built or DeedKind.Sale or DeedKind.Rebuilt).Year;
        Plan=shell with {Contents=[..shell.Contents]};
        var ordinals=new Dictionary<(Fitting,int),int>();
        foreach(var item in shell.Contents)
        {
            var key=(item.Kind,item.Level);
            int n=ordinals.GetValueOrDefault(key);ordinals[key]=n+1;
            string id=$"{item.Kind}-{item.Level}-{n}";
            int condition=Math.Clamp((home.Condition+home.Means+100)/3,15,100);
            var piece=new Belonging(id,item,null,Owner,condition);
            goods.Add(id,piece);
            void Place(Fitting kind,float dx,float dz,float w,float d)
            {
                var f=new Furnishing(item.Level,kind,item.X+dx,item.Z+dz,w,d){Elevation=piece.Top};
                goods.Add(id+"-"+kind,new(id+"-"+kind,f,id,Owner,condition));
            }
            switch(item.Kind)
            {
                case Fitting.Hearth:case Fitting.Oven:
                    float x=-Math.Sign(item.X)*item.HalfX*.57f;
                    Place(Fitting.Jug,x,-.24f,.083f,.105f);
                    Place(Fitting.Bowl,x,.23f,.10f,.10f);break;
                case Fitting.Table:
                    Place(Fitting.Jug,0,.39f,.120f,.15f);
                    Place(Fitting.Bowl,0,0,.17f,.17f);
                    Place(Fitting.Loaf,0,-.39f,.15f,.14f);break;
                case Fitting.Workbench:
                    Place(Fitting.Hammer,0,0,.105f,.22f);
                    Place(Fitting.Cup,0,.34f,.074f,.084f);break;
                case Fitting.Chest:
                    Place(Fitting.Jug,0,item.HalfZ*.55f,.094f,.116f);
                    Place(Fitting.Book,0,-item.HalfZ*.46f,.106f,.147f);break;
                case Fitting.Counter:case Fitting.Crate:
                    Place(Fitting.Book,0,0,.106f,.147f);break;
                case Fitting.Stool:case Fitting.Bench:
                    Place(Fitting.Candle,0,0,.071f,.071f);break;
            }
        }
        // Deeds are processed before player actions within each year. Replaying
        // an earlier date never applies a command from the future.
        var actions=(changes??[]).Where(m=>m.Year>=Epoch && m.Year<=year).OrderBy(m=>m.Year).ToArray();
        int next=0;
        foreach(var deed in home.Deeds.Where(d=>d.Year>=Epoch && d.Year<=year &&
            d.Action is DeedKind.Inherited or DeedKind.Divided or DeedKind.Extended))
        {
            while(next<actions.Length && actions[next].Year<deed.Year)Replay(actions[next++]);
            Arrange(deed,home);
        }
        while(next<actions.Length)Replay(actions[next++]);
        Refresh();
        void Replay(ObjectMove move)
        {
            if(!Apply(move,"Player","Placed").Valid)Skipped++;
        }
    }

    private static bool Overlap(Furnishing a,Furnishing b,float margin)=>a.Level==b.Level &&
        Math.Abs(a.X-b.X)<a.HalfX+b.HalfX+margin && Math.Abs(a.Z-b.Z)<a.HalfZ+b.HalfZ+margin;
    public Placement Preview(ObjectMove move)
    {
        Placement Reject(string message)=>new(default,null,0,message);
        if(move.Id==null || !goods.TryGetValue(move.Id,out var piece))return Reject("Item unavailable");
        if(piece.Handling==Handling.Fixed)return Reject("Built into the house");
        var source=piece.Position;
        if(move.Level<0 || move.Level>=Plan.Rooms.Length || move.Turns is <0 or >3 ||
            !float.IsFinite(move.X) || !float.IsFinite(move.Z))return Reject("Invalid destination");
        bool turn=(move.Turns-source.Turns)%2!=0;
        var q=source with {Level=move.Level,X=move.X,Z=move.Z,Turns=move.Turns,Elevation=0,
            HalfX=turn?source.HalfZ:source.HalfX,HalfZ=turn?source.HalfX:source.HalfZ};
        if(move.Level!=source.Level && piece.Kg>25)return Reject("Too heavy for the stairs");
        string? support=null;
        if(piece.Handling==Handling.Portable)
        {
            foreach(var host in goods.Values)
            {
                var t=host.Position;
                if(host.Handling==Handling.Portable || !Overlap(t,q,0))continue;
                if(host.Top==0 || Math.Abs(t.X-q.X)+q.HalfX>t.HalfX || Math.Abs(t.Z-q.Z)+q.HalfZ>t.HalfZ)
                    return Reject("Needs a clear, flat surface");
                if(host.Handling==Handling.Fixed && Math.Sign(t.X)*(q.X-t.X)+q.HalfX>-.19f*t.HalfX)
                    return Reject("Keep clear of the chimney");
                support=host.Id;q=q with {Elevation=host.Top};break;
            }
        }
        Placement Block(string message)=>new(q,support,0,message);
        if(support==null)
        {
            if(Math.Abs(q.X)+q.HalfX>Plan.Width*.5f-.055f || q.Z-q.HalfZ<.065f || q.Z+q.HalfZ>Plan.Depth-.05f)return Block("Outside the walls");
            if(Math.Abs(q.X)-q.HalfX<.51f)return Block("Keep the central path open");
            if(q.Level==0 && q.Z-q.HalfZ<.74f && Math.Abs(q.X)-q.HalfX<.77f)return Block("Doorway");
            float part=Plan.Rooms[q.Level].Partition;
            if(part>0 && Math.Abs(q.Z-part)<q.HalfZ+.19f)return Block("Room divider");
            foreach(var s in Plan.Stairs)
            {
                if(!s.Serves(q.Level) || q.X*s.X<=0)continue;
                if(Math.Abs(q.X)+q.HalfX>s.Inner-.13f || q.Z-q.HalfZ<s.Start+.19f || q.Z+q.HalfZ>s.End-.19f)
                    return Block("Stairs or landing");
            }
            if(piece.Handling!=Handling.Portable && !clearsWindows(q))return Block("Keep the window clear");
        }
        foreach(var other in goods.Values)
        {
            if(other.Id==move.Id || other.Support==move.Id || other.Support!=support)continue;
            if(Overlap(q,other.Position,support==null?.055f:.009f))return Block("Occupied by "+other.Kind);
        }
        float mass=piece.Kg+goods.Values.Where(i=>i.Support==move.Id).Sum(i=>i.Kg);
        float distance=MathF.Sqrt(MathF.Pow(q.X-source.X,2)+MathF.Pow(q.Z-source.Z,2))+Math.Abs(q.Level-source.Level)*4;
        return new(q,support,Math.Max(1,(int)Math.Ceiling(mass*(distance+1)/16)),null);
    }

    public Placement Move(ObjectMove move)
    {
        if(move.Year!=Year)return new(default,null,0,"Wrong year");
        var result=Apply(move,"Player","Placed");
        if(result.Valid)Refresh();
        return result;
    }
    private void Refresh()=>Plan=Plan with {Contents=goods.Values.Where(b=>b.Handling!=Handling.Portable).Select(b=>b.Position).ToArray()};
    private Placement Apply(ObjectMove move,string actor,string reason)
    {
        var result=Preview(move);
        if(!result.Valid)return result;
        var old=goods[move.Id];var src=old.Position;var dst=result.Position;
        if(src==dst && old.Support==result.Support)return result with {Error="Already here"};
        var carried=goods.Values.Where(b=>b.Support==move.Id).ToArray();
        foreach(var child in carried)
        {
            var t=child.Position;float x=t.X-src.X,z=t.Z-src.Z;
            int turns=(dst.Turns-src.Turns+4)%4;
            for(int i=0;i<turns;i++){(x,z)=(-z,x);t=t with {HalfX=t.HalfZ,HalfZ=t.HalfX};}
            goods[child.Id]=child with {Position=t with {Level=dst.Level,X=dst.X+x,Z=dst.Z+z,Turns=(t.Turns+turns)%4}};
        }
        goods[move.Id]=old with {Position=dst,Support=result.Support};
        events.Add(new(move,actor,reason,result.Minutes,src,old.Support,result.Support,carried.Select(b=>b.Id).ToArray()));
        return result;
    }

    // Transitions affect storage and work space. Each household tries one
    // legal move, leaving the current arrangement alone if no bay is free.
    private void Arrange(Deed deed,Property home)
    {
        bool family=deed.Action==DeedKind.Divided || home.Residents.Length>=4;
        var piece=goods.Values.Where(b=>b.Handling==Handling.Furniture && b.Kg<=30)
            .OrderByDescending(b=>family?b.Kind is Fitting.Chest or Fitting.Crate:b.Kind is Fitting.Table or Fitting.Bench)
            .FirstOrDefault();
        if(piece==null)return;
        var src=piece.Position;
        foreach(float sign in new[]{-Math.Sign(src.X),Math.Sign(src.X)})
        for(float z=Plan.Depth-src.HalfZ-.14f;z>src.HalfZ+.1f;z-=.24f)
        {
            float x=sign*(Plan.Width*.5f-src.HalfX-.12f);
            if(Math.Abs(x-src.X)+Math.Abs(z-src.Z)<.38f)continue;
            if(Apply(new(deed.Year,piece.Id,src.Level,x,z,src.Turns),deed.Owner,deed.Action.ToString()).Valid)return;
        }
    }
}
