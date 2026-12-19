using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    private sealed class Walker
    {
        internal readonly Node3D Body=new();
        internal Node3D[] Limbs=[];
        internal Vector2[] Points=[];
        internal float Distance,Length,Speed,Offset;
        internal Entrance Address;
        internal Resident Member;
        internal PersonDay? Day;
        internal LivingHouse? House;
        internal Errand? Route;
        internal bool Moving;
    }
    private readonly List<Walker> walkers=[];
    private static readonly Color[] Wool=[new("624F42"),new("354961"),new("913A27"),new("A1793F"),new("456348"),new("855D47"),new("2E5860")];

    private void Dress(Walker person,Random r)
    {
        person.Limbs=[new(),new(),new(),new()];
        var cloth=Wool[r.Next(Wool.Length)];
        var skin=new Color("945E41").Lerp(new("E4B18C"),r.NextSingle());
        var tunic=new TownMesh();
        void Piece(Vector3 c,float w,float h,float d,Color color)
            =>tunic.Box(c,Vector3.Right*w,Vector3.Up*h,Vector3.Back*d,color);
        void Ring(float at,float height,float lo,float hi,Color ink,float depth=.73f)
        {
            Vector3 Pin(float j,float h,float rad)=>new(MathF.Cos(j*MathF.Tau/9)*rad,h,MathF.Sin(j*MathF.Tau/9)*rad*depth);
            for(int j=0;j<9;j++)
            {
                var a=Pin(j,at,lo);var b=Pin(j+1,at,lo);var c=Pin(j+1,at+height,hi);var d=Pin(j,at+height,hi);
                tunic.Face(b,a,d,c,ink);
                tunic.Face(c,d,new(0,at+height,0),new(0,at+height,0),ink);
            }
        }
        int style=person.Member.Name!=null?Math.Abs(person.Member.Born%6):walkers.Count%6;
        var trim=style%2==0?new Color("C89D5A"):Cream;
        float hem=style is 2 or 5?.35f:.62f;
        Ring(hem,1-hem,.254f,.175f,cloth);
        Ring(hem,.035f,.258f,.254f,trim);
        Ring(.98f,.37f,.174f,.216f,cloth);
        Ring(1.34f,.1f,.218f,.081f,cloth);
        Ring(.98f,.055f,.19f,.19f,new("45291D"));
        Piece(new(.142f,.921f,-.096f),.059f,.084f,.045f,new("794F33"));
        Piece(new(0,1.008f,-.14f),.041f,.033f,.012f,new("CA974F"));
        Piece(new(0,1.197f,-.149f),.012f,.16f,.009f,trim);
        Ring(1.325f,.107f,.254f,.125f,cloth.Darkened(.24f));
        Ring(1.42f,.05f,.126f,.113f,trim);
        if(style is 0 or 3)
        {
            Piece(new(0,1.176f,.239f),.167f,.209f,.11f,new("704931"));
            Piece(new(0,1.296f,.258f),.181f,.076f,.124f,new("A3673C"));
            for(int i=-1;i<=1;i+=2)
            {
                Piece(new(i*.098f,1.194f,.375f),.017f,.181f,.012f,new("483122"));
                Piece(new(i*.098f,1.153f,.39f),.025f,.021f,.008f,trim);
            }
        }
        Ring(1.42f,.1f,.08f,.111f,skin,1);
        Ring(1.51f,.153f,.108f,.123f,skin,1.03f);
        Piece(new(0,1.555f,-.117f),.022f,.035f,.021f,skin);
        for(int i=-1;i<=1;i+=2)
        {
            Piece(new(i*.048f,1.582f,-.112f),.012f,.011f,.009f,Iron);
            Piece(new(i*.052f,1.607f,-.112f),.03f,.005f,.008f,DarkWood);
        }
        var cap=r.Next(3)==0?Cream:cloth.Darkened(.26f);
        if(observed is {Mean:<6})
        {
            Ring(1.36f,.17f,.253f,.17f,cloth.Darkened(.36f),1.24f);
            Ring(1.45f,.075f,.137f,.14f,cap,1);
        }
        Ring(1.61f,.105f,.135f,.145f,cap,1.08f);
        Ring(1.715f,.078f,.146f,.062f,cap,1.1f);
        if(r.Next(2)==0)Ring(1.627f,.026f,.223f,.212f,cap,1);
        else Piece(new(0,1.563f,.08f),.1f,.1f,.058f,cap);
        if(r.Next(2)==0 && style is not (2 or 5))
            Piece(new(0,1.485f,-.08f),.081f,.06f,.05f,new("663C2C"));
        Piece(new(0,1.526f,-.116f),.033f,.005f,.008f,new("854338"));
        Piece(new(0,1.569f,.076f),.109f,.065f,.05f,new("4C3126"));
        person.Body.AddChild(tunic.Bake(paints));
        for(int i=0;i<4;i++)
        {
            var limb=person.Limbs[i];
            float sign=i%2==0?1:-1;
            bool leg=i<2;
            limb.Position=leg?new(sign*.102f,.79f,0):new(sign*.214f,1.32f,0);
            var mesh=new TownMesh();
            if(leg)
            {
                mesh.Beam(Vector3.Zero,new(0,-.44f,-.035f),.073f,new("493D33"),Finish.Plain);
                mesh.Beam(new(0,-.39f,-.035f),new(0,-.711f,0),.065f,new("614231"),Finish.Plain);
                mesh.Box(new(0,-.727f,-.041f),Vector3.Right*.075f,Vector3.Up*.064f,Vector3.Back*.127f,new("412821"));
            }
            else
            {
                mesh.Beam(Vector3.Zero,new(sign*.032f,-.30f,.04f),.073f,cloth,Finish.Plain);
                mesh.Beam(new(sign*.032f,-.28f,.04f),new(0,-.52f,-.069f),.062f,cloth,Finish.Plain);
                mesh.Beam(new(0,-.50f,-.066f),new(0,-.54f,-.069f),.066f,trim,Finish.Plain);
                mesh.Beam(new(0,-.52f,-.069f),new(0,-.637f,-.067f),.049f,skin,Finish.Plain);
            }
            limb.AddChild(mesh.Bake(paints));person.Body.AddChild(limb);
        }
        person.Body.Scale=Vector3.One*(.89f+r.NextSingle()*.147f);
        if(person.Body.GetParent()==null)AddChild(person.Body);
    }
    private void Journeys()
    {
        if(homeLots.Count==0)return;
        var r=new Random(plan.History.Seed+plan.Year);
        var destinations=sites.Values.Where(l=>l.Site?.State==ServiceState.Open)
            .OrderBy(l=>l.At.DistanceSquaredTo(market.At)).Take(50).ToList();
        if(destinations.Count==0)destinations.Add(homeLots[0]);
        var homes=homeLots.OrderBy(l=>l.At.DistanceSquaredTo(market.At)).Take(350).OrderBy(_=>r.Next()).ToArray();
        int count=Math.Min(homes.Length,68);
        for(int i=0;i<count;i++)
        {
            var home=homes[i];
            var member=properties[home.Door].Residents[0];
            var service=member.Job switch {Occupation.Scholar=>Facility.Library,Occupation.Merchant=>Facility.Bank,
                Occupation.Carrier=>Facility.Tavern,_=>Facility.Shop};
            var dest=i%7==0?market:i%5==0?church:destinations.FirstOrDefault(l=>l.Site?.Kind==service,
                destinations[r.Next(destinations.Count)]);
            if(home.Door==dest.Door)continue;
            var route=plan.Route(home.Door,dest.Door);
            var pts=new List<Vector2>{V(home.Door.Gate)};
            foreach(var step in route.Steps)
            {
                if(step.Kind is AccessKind.Private or AccessKind.Forecourt)continue;
                var q=V(step.B);
                if(q.DistanceSquaredTo(pts[^1])>.0001f)pts.Add(q);
            }
            if(dest.Door.Gate!=dest.Door.Point)pts.Add(dest.Threshold+dest.Front*1.8f);
            if(pts.Count<2)continue;
            float length=0;
            for(int j=1;j<pts.Count;j++)length+=pts[j].DistanceTo(pts[j-1]);
            if(length<4)continue;
            var walker=new Walker{Points=pts.ToArray(),Member=member,Address=home.Door,Length=length,
                Speed=1.1f+r.NextSingle()*.54f,Offset=r.NextSingle()*.86f-.43f};
            walker.Distance=i%7==0?walker.Length-(.08f+.87f*r.NextSingle())*Math.Min(30,walker.Length):r.NextSingle()*walker.Length*2;
            Dress(walker,new Random(unchecked(home.Door.First*117+member.Born*23)));walkers.Add(walker);
        }
        TickPeople(0);
        // Stagger arrival times so the initial view opens onto the stall.
        foreach(var w in walkers)
            if(w.Body.Visible && w.Body.Position.DistanceTo(eye.Position)<4.7f)
                w.Distance=(w.Distance+w.Length*.44f)%(2*w.Length);
        TickPeople(0);
    }
    private void TickPeople(float dt)
    {
        if(life!=null)
        {
            clock+=dt/600;
            if(clock>=24)NextDate(0);
            WeatherTick(dt);
            if(inside!=null)HouseholdDay(dt);
            TickSchedules();
            return;
        }
        clock=(clock+dt/26)%24;
        if(observed!=null)WeatherTick(dt);
        if(inside!=null)HouseholdDay(dt);
        foreach(var w in walkers)
        {
            w.Distance=(w.Distance+dt*w.Speed*(observed!=null && (raining || observed.Snow>10)?.75f:1))%(2*w.Length);
            bool returning=w.Distance>w.Length;
            float left=returning?2*w.Length-w.Distance:w.Distance;
            int j=1;
            for(;j<w.Points.Length-1;j++)
            {
                float length=w.Points[j].DistanceTo(w.Points[j-1]);
                if(left<=length)break;
                left-=length;
            }
            var dir=(w.Points[j]-w.Points[j-1]).Normalized();
            var foot=w.Points[j-1]+dir*left+dir.Orthogonal()*w.Offset;
            float distance=foot.DistanceSquaredTo(position);
            w.Body.Visible=distance<160*160 && distance>.48f && clock is >=6 and <21 &&
                inside?.Door!=w.Address &&
                !(inside is {} host && Math.Abs((foot-host.At).Dot(host.Right))<host.Width &&
                 Math.Abs((foot-host.At).Dot(host.Front))<host.Depth);
            if(!w.Body.Visible)continue;
            if(returning)dir=-dir;
            float wave=w.Distance*4.55f;
            float height=Deck(foot)?1.73f:Height(foot)+.09f;
            w.Body.Position=Flat(foot)+Vector3.Up*(height+Mathf.Abs(Mathf.Sin(wave))*.032f);
            w.Body.Rotation=new(0,MathF.Atan2(-dir.X,-dir.Y),0);
            if(distance>75*75)continue;
            for(int k=0;k<4;k++)
            {
                float swing=MathF.Sin(wave)*(k%2==0?1:-1)*(k<2?.43f:-.32f);
                w.Limbs[k].Rotation=new(swing,0,0);
            }
        }
    }
}
