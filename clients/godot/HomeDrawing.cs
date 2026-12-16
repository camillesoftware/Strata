using Godot;
using System;

public partial class VillagePlan
{
    private void DrawInterior(VillageHouse b, Rect2 rect, bool detail)
    {
        if (!CanOpen(b) || rect.Size.X <= 0 || rect.Size.Y <= 0) return;
        new HomeDrawing(this, new Cottage(b), rect, detail).Paint();
    }

    private sealed class HomeDrawing(VillagePlan view, Cottage plan, Rect2 frame, bool detail)
    {
        private const string Ink="392B29", Shadow="24192465", Oak="885030", Honey="CB8A50", Sun="EEBD7B",
            Ivory="FFE9B3", Stone="AE9C84", Ash="6D6561", Linen="FFEDCB";
        private readonly float w = plan.Length, h = plan.Depth, split = plan.Screen, end = plan.Store;
        private readonly string dye = (plan.Style%4) switch { 0=>"357276", 1=>"B4523D", 2=>"5D7855", _=>"4F6982" };
        private readonly float unit = Math.Max(frame.Size.X,frame.Size.Y)/plan.Length;

        private Vector2 At(float x,float y) => plan.Map(new Vector2(x,y),frame);
        private void Box(Rect2 r, string color) => view.DrawRect(plan.Map(r,frame),new Color(color));
        private void Box(float x,float y,float width,float height,string color) => Box(new Rect2(x,y,width,height),color);
        private void Line(float x,float y,float a,float b,string color,float width)
            => view.DrawLine(At(x,y),At(a,b),new Color(color),width*unit);
        private void Spot(float x,float y,float r,string color) => view.DrawCircle(At(x,y),r*unit,new Color(color));
        private void Rim(Rect2 r,string color,float width)
            => view.DrawRect(plan.Map(r,frame),new Color(color),false,width*unit);

        internal void Paint()
        {
            Box(0,0,w,h,Ink);
            Box(.22f,.22f,w-.44f,h-.44f,"C9955D");
            if (detail)
            {
                Floor();
                Mat(1.58f,h/2,1.96f,1.28f,dye);
                Mat(end-1.53f,h/2-1.65f,2.78f,2.41f,"8F4333");
                if (plan.Side) Mat(w-1.06f,plan.Opening,1.4f,1.18f,dye);
                else Mat(plan.Opening,h-1.06f,1.18f,1.4f,dye);
            }
            Walls();
            foreach (var item in plan.Pieces)
            {
                if (item.Room || item.Type == Furnishing.Entry) continue;
                var r = item.Box;
                var p = r.Position;
                float x = p.X, y = p.Y, a = r.Size.X, b = r.Size.Y;
                Box(x+.08f,y+.104f,a,b,Shadow);
                if (!detail)
                {
                    Box(r, Ink);
                    Box(r.Grow(-.09f), item.Type switch
                    {
                        Furnishing.Bed => dye, Furnishing.Hearth => "F28139",
                        Furnishing.Table => Sun, _ => Oak
                    });
                    if (item.Type == Furnishing.Bed) Box(x+.12f,y+.14f,.4f,b-.28f,Linen);
                    continue;
                }
                switch(item.Type)
                {
                    case Furnishing.Hearth: Hearth(x,y); break;
                    case Furnishing.Table: Table(x,y,a,b); break;
                    case Furnishing.Bed: Bed(x,y,a,b); break;
                    case Furnishing.Chest: Chest(x,y,a,b); break;
                    default: Shelf(item.Type,x,y,a,b); break;
                }
            }
            if (detail && (uint)view.InteriorSelection < plan.Pieces.Count)
            {
                var target = plan.Pieces[view.InteriorSelection].Box.Grow(-.025f);
                Rim(target,Ink,.113f);
                Rim(target,view.Contrast ? "FFFFFF" : "FFEA71",.061f);
                foreach (float x in new[]{target.Position.X,target.End.X})
                    foreach (float y in new[]{target.Position.Y,target.End.Y})
                    { Spot(x,y,.079f,Ink); Spot(x,y,.047f,Ivory); }
            }
        }

        private void Floor()
        {
            var rng = new Random(plan.Style);
            float R() => (float)rng.NextDouble();
            string[] boards = ["BD8657","CB925D","D29B65","C58E59","BC8252"];
            // A change in plank direction marks the sleeping chamber.
            for (float y=.22f; y < h-.22f; y+=.29f)
            {
                for (float x=split; x<w-.22f;)
                {
                    float len = Math.Min(w-.22f-x,1.3f+R()*2.5f);
                    Box(x,y,len,.29f,"976137");
                    Box(x,y,Math.Max(.002f,len-.022f),.266f,boards[rng.Next(boards.Length)]);
                    if (len>.6f)
                    {
                        Line(x+.12f,y+.052f,x+len-.09f,y+.052f,"FDD89280",.019f);
                        Spot(x+.09f,y+.14f,.025f,"774633");
                        if(R()>.45f) Line(x+.3f,y+.18f,x+len*.55f,y+.17f,"7B4A3466",.018f);
                    }
                    x+=len;
                }
            }
            for (float x=.22f; x < split-.08f; x+=.27f)
            {
                Box(x,.2f,.27f,h-.4f,"865530");
                Box(x,.2f,.245f,h-.4f,boards[rng.Next(boards.Length)]);
                Line(x+.045f,.24f,x+.045f,h-.21f,"FDE0AB78",.027f);
                float join = 1.4f+R()*(h-2.8f);
                Line(x,join,x+.25f,join,"845637",.029f);
            }
            Rim(new Rect2(.29f,.29f,w-.58f,h-.58f),Shadow,.32f);
        }

        private void Mat(float x,float y,float a,float b,string tone)
        {
            Rect2 r = new(x-a/2,y-b/2,a,b);
            Box(r,"623732");
            Box(r.Grow(-.036f),tone);
            Rim(r.Grow(-.113f),Ivory,.038f);
            Rim(r.Grow(-.185f),Sun,.02f);
            for(float i=x-a/2+.09f;i<x+a/2-.07f;i+=.105f)
                foreach(int s in new[]{-1,1}) Line(i,y+s*b/2,i,y+s*(b/2+.07f),Ivory,.026f);
            float step = Math.Min(a,b)*.19f;
            for(int i=-1;i<=1;i++)
            {
                float u=x+i*step*1.4f;
                Line(u-step*.53f,y,u,y-step*.7f,Ivory,.039f);
                Line(u,y-step*.7f,u+step*.53f,y,Ivory,.039f);
                Line(u+step*.53f,y,u,y+step*.7f,Ivory,.039f);
                Line(u,y+step*.7f,u-step*.53f,y,Ivory,.039f);
            }
        }

        private void Walls()
        {
            void Beam(float x,float y,float a,float b)
            {
                Box(x,y,a,b,Ink);
                if (!detail) return;
                Box(x+.034f,y+.034f,a-.068f,b-.068f,Oak);
                Box(x+.049f,y+.047f,a-.109f,b-.11f,Sun);
                if (a>b) Box(x+.06f,y+.05f,a-.14f,.042f,Ivory);
                else Box(x+.05f,y+.06f,.042f,b-.14f,Ivory);
            }
            void Post(float x,float y)
            {
                Box(x-.153f,y-.153f,.306f,.306f,Ink);
                Box(x-.105f,y-.105f,.21f,.21f,Honey);
                Spot(x,y,.05f,Oak);
            }
            void Window(float x)
            {
                Box(x-.57f,.005f,1.14f,.33f,Ink);
                Box(x-.49f,.065f,.98f,.175f,"71B7BD");
                Box(x-.49f,.175f,.98f,.062f,"CDF3E7");
                for (int i=-1;i<=1;i++) Box(x-.024f+.24f*i,.032f,.048f,.235f,Ink);
                Box(x-.6f,.273f,1.2f,.093f,Sun);
                Box(x-.43f,.39f,.86f,1.35f,"FFF6B528");
            }
            Beam(0,0,w,.3f);
            Beam(0,0,.3f,h);
            float door=plan.Opening;
            if(plan.Side)
            {
                Beam(w-.3f,0,.3f,door-.6f);
                Beam(w-.3f,door+.6f,.3f,h-door-.6f);
                Beam(0,h-.3f,w,.3f);
                Box(w-.33f,door-.61f,.33f,1.22f,Sun);
                if(detail){Post(w-.154f,door-.62f);Post(w-.154f,door+.62f);}
            }
            else
            {
                Beam(0,h-.3f,door-.6f,.3f);
                Beam(door+.6f,h-.3f,w-door-.6f,.3f);
                Beam(w-.3f,0,.3f,h);
                Box(door-.61f,h-.33f,1.22f,.33f,Sun);
                if(detail){Post(door-.62f,h-.154f);Post(door+.62f,h-.154f);}
            }
            Beam(split-.1f,.2f,.2f,h/2-.9f);
            Beam(split-.1f,h/2+.7f,.2f,h/2-.9f);
            if(end<w)
            {
                Beam(end-.1f,.2f,.2f,h/2-.88f);
                Beam(end-.1f,h/2-.77f,1.35f,.2f);
            }
            if(!detail)return;
            foreach(float x in new[]{.155f,split,w-.155f}) { Post(x,.155f); Post(x,h-.155f); }
            Post(split,h/2-.7f); Post(split,h/2+.7f);
            Window(split*.48f); Window(end-1.56f);
            if(end<w) Post(end,.155f);
        }

        private void Bed(float x,float y,float a,float b)
        {
            Box(x,y,a,b,Ink);
            Box(x+.05f,y+.04f,a-.1f,b-.12f,Honey);
            Box(x+.13f,y+.11f,a-.26f,b-.23f,Linen);
            Box(x+.48f,y+.13f,a-.62f,b-.27f,dye);
            Box(x+.5f,y+b-.24f,a-.67f,.11f,Shadow);
            Box(x+.6f,y+.14f,.08f,b-.29f,Ivory);
            Box(x+a-.43f,y+.14f,.04f,b-.29f,Sun);
            for(float yy=y+.24f;yy<y+b-.19f;yy+=.20f)
            {
                Box(x+.77f,yy,.08f,.055f,Sun);
                Box(x+a-.31f,yy,.07f,.055f,Sun);
            }
            Spot(x+a*.6f,y+b*.5f,.186f,"F5C57F");
            Spot(x+a*.6f,y+b*.5f,.136f,dye);
            Spot(x+a*.6f,y+b*.5f,.063f,Ivory);
            int pillows=b>1?2:1;
            for(int i=0;i<pillows;i++)
            {
                float centre=y+b*(i+.5f)/pillows;
                Box(x+.15f,centre-.221f,.36f,.5f,"AE7D58");
                Box(x+.15f,centre-.247f,.33f,.46f,Linen);
                Box(x+.17f,centre-.223f,.29f,.055f,"FFFFEA");
            }
            foreach(float u in new[]{x+.076f,x+a-.076f})
                foreach(float v in new[]{y+.076f,y+b-.076f}) { Spot(u,v,.086f,Ink); Spot(u,v,.055f,Sun); }
        }

        private void Hearth(float x,float y)
        {
            Box(x,y,1.54f,1.43f,Ink);
            for(int i=0;i<4;i++)
            {
                Box(x+.035f+i*.375f,y+.034f,.34f,1.34f,i%2==0?Stone:Ash);
                Box(x+.035f+i*.375f,y+1.094f,.34f,.27f,i%2==0?Ash:Stone);
            }
            float u=x+.77f,v=y+.63f;
            Spot(u,v,.556f,Ink);
            Spot(u,v,.475f,"AC422B");
            Line(u-.38f,v+.17f,u+.33f,v-.27f,Ink,.149f);
            Line(u-.32f,v-.28f,u+.37f,v+.23f,"6F3024",.125f);
            foreach(int s in new[]{-1,1})
            {
                Spot(u+s*.31f,v+.036f,.171f,"F56827");
                Spot(u+s*.33f,v+.028f,.117f,"FFB833");
                Spot(u+s*.33f,v-.03f,.058f,"FFF49F");
            }
            Line(u-.35f,v,u+.35f,v,"201F26",.13f);
            Spot(u,v,.278f,"25292F"); Spot(u,v,.222f,"84908C");
            Spot(u,v,.175f,"88412C"); Spot(u+.05f,v+.05f,.044f,Sun);
            Spot(u-.064f,v-.052f,.037f,"9BAF52");
        }

        private void Table(float x,float y,float a,float b)
        {
            foreach(float v in new[]{y,y+b-.3f})
            {
                Box(x+.1f,v,a-.2f,.3f,Ink);
                Box(x+.145f,v+.041f,a-.29f,.18f,Honey);
                Line(x+.2f,v+.08f,x+a-.2f,v+.08f,Sun,.042f);
            }
            Box(x,y+.363f,a,1.045f,Ink);
            for(int j=0;j<3;j++) Box(x+.05f,y+.413f+.31f*j,a-.1f,.28f,j==1?Honey:Sun);
            Box(x+.80f,y+.405f,.44f,.94f,dye);
            Box(x+.86f,y+.405f,.038f,.94f,Ivory);
            Box(x+1.14f,y+.405f,.038f,.94f,Ivory);
            foreach(float u in new[]{x+.44f,x+a-.44f})
            {
                Spot(u,y+.92f,.206f,Oak); Spot(u,y+.888f,.18f,Linen);
                Spot(u,y+.888f,.12f,"CEA577");
            }
            Spot(x+1.02f,y+.87f,.173f,Ink); Spot(x+1.02f,y+.85f,.14f,"CD7746");
            Spot(x+1.02f,y+.85f,.075f,Oak);
            Spot(x+.21f,y+.53f,.089f,Oak); Spot(x+a-.21f,y+1.2f,.089f,Oak);
        }

        private void Chest(float x,float y,float a,float b)
        {
            Box(x,y,a,b,Ink);
            Box(x+.06f,y+.05f,a-.12f,b-.13f,Honey);
            Box(x+.08f,y+.05f,.1f,b-.13f,Sun);
            Box(x+.48f,y+.05f,.11f,b-.13f,Oak);
            foreach(float v in new[]{y+.2f,y+b-.3f})
            {
                Box(x+.02f,v,a-.04f,.104f,"423B37");
                Spot(x+.115f,v+.05f,.032f,Ivory);
            }
            Box(x+.48f,y+b/2-.12f,.188f,.24f,Ink);
            Spot(x+.56f,y+b/2,.061f,"F1BA57");
        }

        private void Shelf(Furnishing kind,float x,float y,float a,float b)
        {
            Box(x,y,a,b,Ink);
            Box(x+.049f,y+.051f,a-.099f,b-.144f,Honey);
            Box(x+.088f,y+.10f,a-.176f,.062f,Sun);
            float v=y+b/2;
            if(kind==Furnishing.Stores)
            {
                for(float u=x+.36f;u<x+a-.3f;u+=.605f)
                {
                    Spot(u,v+.041f,.294f,Ink);
                    Spot(u,v,.263f,Sun); Spot(u,v,.21f,"A97442");
                    Spot(u,v,.16f,"E9B453");
                    for(int i=-1;i<=1;i++) Spot(u+.08f*i,v+.08f*(i%2),.032f,Ivory);
                }
            }
            else
            {
                Box(x+.15f,v-.243f,.67f,.50f,dye);
                Box(x+.24f,v-.243f,.068f,.5f,Linen);
                Box(x+.63f,v-.243f,.043f,.5f,Linen);
                if(kind==Furnishing.Bench) Box(x+.82f,v-.243f,a-1,.5f,"CF9D63");
                else
                {
                    Spot(x+a-.33f,v,.207f,Oak); Spot(x+a-.33f,v,.17f,"BD6343");
                    Spot(x+a-.33f,v,.09f,Ink);
                }
            }
        }
    }
}
