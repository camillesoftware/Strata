using Godot;
using System;

public partial class ExploreMap
{
    private void DrawCourtyards(CityPlan plan,Action<Vector2,float> tree,Rect2 view)
    {
        void Beam(Vector2 a,Vector2 b,string ink,float width)=>DrawLine(a,b,new(ink),width,true);
        void Circle(Vector2 a,float r,string ink)=>DrawCircle(a,r,new(ink));
        void Roof(Vector2 centre,Vector2 direction,float length,float width,string light,string dark)
        {
            var normal=direction.Orthogonal()*width*.5f;
            var a=centre-direction*length*.5f;var b=centre+direction*length*.5f;
            Beam(a+new Vector2(2,4),b+new Vector2(2,4),"402F2590",width+2);
            Beam(a,b,"402D25",width+1.6f);
            Beam(a,b,dark,width);
            Beam(a+normal*.5f,b+normal*.5f,light,width*.5f);
            Beam(a,b,"503B33",.8f);
        }
        foreach(var yard in plan.Yards)
        {
            var p=yard.At;
            if(yard.First>plan.Year || !view.HasPoint(p) || yard.Space<3)continue;
            bool green=yard.Id%6==1;
            float r=Math.Min(yard.Space,19);
            var u=Vector2.Right.Rotated(yard.Plots[0].Angle);var v=u.Orthogonal();
            Circle(p,r+1,"8F815C");
            Circle(p,r,green?"899B54":"C4AB80");
            if(yard.Chapel<=plan.Year)
            {
                Roof(p,u,1.61f*r,10,"919BA0","414F5B");
                Roof(p+u*2,v,1.32f*r,8,"ADB0A8","495565");
                var tower=p-u*(r*.63f);
                Circle(tower,6,"453733");
                Circle(tower,5,"EFDBB5");
                DrawColoredPolygon([tower-u*5,tower-v*11,tower+u*5,tower+v*4],new("435465"));
                Beam(tower-v*10,tower-v*16,"D8B24F",1.6f);
            }
            else if(yard.Trade<=plan.Year && r>7 && !green)
            {
                bool craft=yard.Id%3==2;
                Roof(p+v*r*.43f,u,r*1.45f,6,craft?"B57443":"B76142","773F30");
                if(craft)
                {
                    Circle(p-u*3-v*4,3.6f,"765338");Circle(p-u*3-v*4,2.7f,"473B36");
                    Beam(p+u*5-v*6,p+u*5,"E0B776",4);
                }
                else for(int k=-1;k<=1;k++)Beam(p+u*k*5-v*5,p+u*k*5-v*1.4f,k==0?"F6DA93":"A2452B",3.5f);
            }
            else
            {
                tree(p-u*r*.55f,Math.Min(r*.54f,6));
                if(r>7)tree(p+u*r*.28f+v*4,4.5f);
                if(r>11)tree(p-v*7+u*6,5.3f);
            }
            if(yard.Well<=plan.Year)
            {
                var well=p+u*(r*.53f)-v*(r*.38f);
                Circle(well,3.4f,"735D40");Circle(well,2.8f,"E8D4AD");Circle(well,1.9f,"438084");
                if(HousingLayer==6)DrawCircle(well,5,new("B5F3FF"),false,1.9f,true);
            }
        }
        if(plan.Site!=CityPlan.Ground.Delta)return;
        // Piers and moored boats occupy the shore alongside active wharves.
        foreach(var ward in plan.Wards)
        {
            if(ward.Stage==0 || ward.Role is not (CityPlan.Function.Harbour or CityPlan.Function.Industry or CityPlan.Function.Mills))continue;
            var p=ward.Bounds.GetCenter();
            int side=Math.Sign(p.Y);
            int count=ward.Stage==1?2:5;
            for(int i=0;i<count;i++)
            {
                var end=plan.Shore(p.X+(i-count/2)*17,side);
                var tip=end-Vector2.Down*side*(13+7*(i%2));
                Beam(end+Vector2.Down*side*6,tip,"5B4332",7);
                Beam(end+Vector2.Down*side*6,tip,"BA925E",5);
                if(plan.SupplyYear.River>0 && i%2==1)
                {
                    var boat=tip+Vector2.Right*6;
                    Beam(boat-Vector2.Down*9,boat+Vector2.Down*9,"423325",5.5f);
                    Beam(boat-Vector2.Down*7,boat+Vector2.Down*7,"E1BA75",3.5f);
                }
            }
        }
    }
}
