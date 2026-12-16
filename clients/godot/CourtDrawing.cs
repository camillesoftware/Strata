using Godot;
using System;
using Part=FarmValley.Part;
using Lot=FarmValley.Lot;

public partial class ExploreMap
{
    private void DrawCourt(Lot l)
    {
        bool used=l.House.Occupied;
        var yard=FarmValley.Court.Grow(-.5f);
        DrawColoredPolygon([new(-5,-3.8f),new(6,-3.5f),new(8,1),new(8.8f,13.9f),new(-8,14.5f),new(-8.6f,3)],
            new(used?"B8A16F80":"627A4970"));
        if(!used) {Tree(new(-6,2),2.7f,l.Plan);Tree(new(1,9),3.1f,l.Plan+1);}
        var garden=FarmValley.Shape(l,Part.Garden);
        if(garden.HasArea())
        {
            DrawRect(garden.Grow(.2f),new("4E6032"));
            DrawRect(garden,new("654029"));
            for(float x=garden.Position.X+.5f;x<garden.End.X-.2f;x+=.75f)
            {
                DrawLine(new(x,garden.Position.Y+.22f),new(x,garden.End.Y-.22f),new("879345"),.47f);
                if(Density>4)
                    for(float y=garden.Position.Y+.5f;y<garden.End.Y-.1f;y+=.59f)
                    {
                        DrawCircle(new(x,y),.26f,new("426932"));
                        DrawCircle(new(x-.05f,y-.06f),.17f,new("A5BE63"));
                    }
            }
        }
        if(!l.Stock.Coop.Exists) Tree(new(6,6),2.45f,l.Plan);
        if(!l.Stock.Fold.Exists) Tree(new(-5,11),3.3f,l.Plan+1);
        if(l.Plan%3!=0)
        {
            DrawLine(new(yard.Position.X,0),new(yard.Position.X,yard.End.Y),new("645136"),.22f);
            DrawLine(new(yard.Position.X,yard.End.Y),yard.End,new("645136"),.22f);
        }
        if(used && Density>3)
        {
            var rng=new Random(l.Plan+116);
            for(int i=0;i<74;i++)
                DrawCircle(new((float)rng.NextDouble()*15-7,(float)rng.NextDouble()*11+3),.04f+rng.NextSingle()*.11f,new("70523650"));
        }
        foreach(var part in new[]{Part.Fold,Part.Coop,Part.Hutch})
        {
            var shelter=l.Stock.For(part);
            if(shelter.Exists)DrawShelter(FarmValley.Shape(l,part),shelter,part);
        }
    }

    private void SmallRoof(Rect2 r,string sun,string shade)
    {
        DrawRect(new(r.Position+new Vector2(.17f,.2f),r.Size),new("37261788"));
        DrawRect(r,new("412F23"));
        var box=r.Grow(-.1f);
        DrawRect(box,new(shade));
        bool longWay=box.Size.X>box.Size.Y;
        var ridge=longWay?new Vector2(box.Size.X,0):new Vector2(0,box.Size.Y);
        var split=longWay?new Vector2(0,box.Size.Y*.49f):new Vector2(box.Size.X*.49f,0);
        DrawRect(new(box.Position,ridge+split),new(sun));
        if(Density>4)
            for(int j=1;j<16;j++)
            {
                var p=box.Position+ridge*(j/16f);
                DrawLine(p,p+split*2,new("50341753"),.046f);
            }
        DrawLine(box.Position+split,box.Position+split+ridge,new("F3C17C"),.12f);
    }
    private void DrawShelter(Rect2 r,FarmValley.Shelter stock,Part part)
    {
        bool big=part==Part.Fold;
        DrawRect(r,new(stock.Head>0?"B79562":"81784F"));
        DrawRect(r.Grow(-.1f),new("594629"),false,.18f);
        if(Density>3)
        {
            DrawRect(r.Grow(-.21f),new("DDAD6D"),false,.09f);
            foreach(var dir in new[]{Vector2.Right,Vector2.Down})
            {
                float len=r.Size.Dot(dir);
                for(float s=0;s<len;s+=1.25f)
                {
                    DrawCircle(r.Position+dir*s,.145f,new("4F3822"));
                    DrawCircle(r.End-dir*s,.145f,new("4F3822"));
                }
            }
        }
        var shed=new Rect2(r.Position,big?new(5.3f,r.Size.Y):new(r.Size.X,part==Part.Coop?1.95f:1.42f));
        bool open=RoofsOff && Density>5;
        if(!open)SmallRoof(shed,big?"CE9555":"BA7840",big?"764732":"6B3928");
        else
        {
            DrawRect(shed,new("4B3222"));
            DrawRect(shed.Grow(-.17f),new("D8B269"));
            int stalls=big?4:3;
            for(int i=1;i<stalls;i++)
            {
                float t=(float)i/stalls;
                var start=shed.Position+(big?new Vector2(0,shed.Size.Y*t):new Vector2(shed.Size.X*t,0));
                DrawLine(start,start+(big?new Vector2(3.8f,0):new Vector2(0,shed.Size.Y*.8f)),new("694322"),.13f);
            }
            DrawRect(new(shed.Position+new Vector2(.23f,.21f),big?new(.65f,5.9f):new(3.9f,.34f)),new("876133"));
        }
        if(Density<2)return;
        // Gates, sunlit bedding and a worn track between the run and shelter.
        var gate=big?r.Position+new Vector2(9,0):r.Position+new Vector2(0,3);
        var cross=big?Vector2.Right:Vector2.Down;
        DrawLine(gate-cross*.7f,gate+cross*.7f,new("C99150"),.29f);
        DrawCircle(gate-cross*.7f,.16f,new("50361D"));
        DrawCircle(gate+cross*.7f,.16f,new("50361D"));
        if(open)
        {
            var straw=new Random(227);
            for(int j=0;j<(big?80:25);j++)
            {
                var t=shed.Position+new Vector2(.4f+straw.NextSingle()*(shed.Size.X-.8f),.28f+straw.NextSingle()*(shed.Size.Y-.56f));
                DrawLine(t,t+new Vector2(.24f,0).Rotated(j),new("F1D995"),.035f);
            }
            if(big)DrawLine(shed.End-new Vector2(.1f,.22f),shed.End-new Vector2(.1f,shed.Size.Y-.22f),new("AD8454"),.29f);
            else for(int j=0;j<3;j++)
            {
                var nest=shed.Position+new Vector2(.75f+j*1.45f,.88f);
                DrawCircle(nest,.32f,new("A37238"));
                DrawCircle(nest,.22f,new("CFA355"));
                if(part==Part.Coop && stock.Head>0)
                    DrawCircle(nest,.083f,new("FCF6CD"));
            }
        }
        var trough=r.End-(big?new Vector2(1.1f,3.5f):new Vector2(.73f,1.45f));
        DrawRect(new(trough,big?new(.78f,3):new(.54f,1.1f)),new("583923"));
        DrawRect(new(trough+new Vector2(.1f,.1f),big?new(.58f,2.8f):new(.34f,.9f)),new("7EA5A0"));
        for(int i=0;i<stock.Head;i++)
        {
            int cols=big?2:3;
            var at=r.Position+(big?
                new Vector2(6.8f+2.35f*(i%cols),stock.Kind=="Cattle"?1.85f+i/cols*2.65f:.78f+i/cols*1.15f):
                new Vector2(.78f+1.08f*(i%cols),shed.Size.Y+.51f+(i/cols)*.84f));
            Animal(at,stock.Kind!,i);
        }
    }
    private void Animal(Vector2 p,string kind,int n)
    {
        bool bird=kind=="Chickens",rabbit=kind=="Rabbits",cow=kind=="Cattle";
        float r=cow?.51f:bird?.16f:rabbit?.18f:.30f;
        Vector2 step=new Vector2(r,0).Rotated(n*2.38f+.36f);
        var up=step.Orthogonal();
        var ink=new Color("3F3024");
        var coat=new Color(kind switch{
            "Chickens"=>n%2==0?"E2A552":"F6E1C3","Rabbits"=>n%2==0?"DBC2A6":"A9917E",
            "Sheep"=>"F6EDD4","Goats"=>"AD8257",_=>n%2==0?"DBC299":"9B5734"});
        DrawCircle(p+new Vector2(.12f,.14f),r*1.26f,new("45362273"));
        DrawCircle(p-step*.48f,r*1.05f,ink);
        DrawCircle(p-step*.48f,r*.93f,coat);
        DrawCircle(p+step*.45f,r*.88f,coat);
        if(cow)
        {
            DrawCircle(p-up*.26f,r*.64f,new("603521"));
            DrawLine(p-step,p-step*2.1f+up*.34f,ink,.07f);
            DrawCircle(p-step*2.1f+up*.34f,.08f,ink);
        }
        if(rabbit)DrawCircle(p-step*1.45f,.08f,new("EFDABE"));
        var head=p+step*1.24f;
        DrawCircle(head,r*.65f,bird?new("C54824"):ink);
        if(bird)DrawCircle(head+step*.64f,r*.32f,new("FFD474"));
        else foreach(int sign in new[]{-1,1})
        {
            var start=head+up*.34f*sign;
            DrawLine(start,start+up*.48f*sign-step*(rabbit?1.6f:.46f),rabbit?ink:coat,r*(rabbit?.45f:.28f));
        }
    }
    private void DrawAdditions(Lot l,bool selected)
    {
        bool inside=RoofsOff && l.House.Occupied;
        foreach(var part in new[]{Part.Chamber,Part.Bay})
        {
            var r=FarmValley.Shape(l,part);
            if(!r.HasArea())continue;
            if(!inside)
            {
                if(l.House.Occupied)SmallRoof(r,part==Part.Chamber?"D89556":"E5B46F","8B4932");
                else DrawRect(r,new("766952"));
                continue;
            }
            DrawRect(r,new("352824"));
            DrawRect(r.Grow(-.2f),new("C9945C"));
            for(float x=r.Position.X+.55f;x<r.End.X-.2f;x+=.43f)
                DrawLine(new(x,r.Position.Y+.2f),new(x,r.End.Y-.2f),new("67462755"),.045f);
            // The original hall remains in place, with new doorways through the shared walls.
            var gap=part==Part.Chamber?new Rect2(r.Position+new Vector2(1.45f,-.46f),new(1.1f,.92f)):
                new Rect2(r.Position+new Vector2(-.46f,2.45f),new(.92f,1.1f));
            // A rear chamber opens into the yard, leaving the old hearth and beds intact.
            if(part==Part.Chamber)gap=new Rect2(r.Position+new Vector2(1.45f,r.Size.Y-.32f),new(1.1f,.42f));
            DrawRect(gap,new("D5A665"));
            DrawLine(gap.Position,gap.End,new("87502A"),.095f);
            DrawRect(new(r.GetCenter()-new Vector2(.61f,.75f),new(1.22f,1.5f)),new("A3583B"));
            foreach(float dx in new[]{.35f,2.55f})
            {
                var bed=r.Position+new Vector2(dx,r.Size.Y-2.5f);
                DrawRect(new(bed,new(1.1f,2.18f)),new("573B28"));
                DrawRect(new(bed+new Vector2(.09f,.09f),new(.92f,2)),new("EADAB0"));
                DrawRect(new(bed+new Vector2(.09f,.61f),new(.92f,1.38f)),new("497575"));
            }
            if(part==Part.Bay)
                DrawRect(new(r.Position+new Vector2(1.2f,.38f),new(1.6f,.78f)),new("754624"));
        }
        if(!selected)return;
        foreach(var part in FarmValley.Parts)
        {
            if(part!=SelectedPart && !(SelectedPart==Part.Hall && part is Part.Chamber or Part.Bay))continue;
            if(part==Part.Hall)continue;
            var r=FarmValley.Shape(l,part);
            if(!r.HasArea())continue;
            DrawRect(r.Grow(.06f),new("39271F"),false,4/Density);
            DrawRect(r.Grow(.06f),new("FFF3B2"),false,2/Density);
        }
    }
}
