using Godot;
using System;
using Strata.Simulation.Millennium;
using Site=Strata.Simulation.Millennium.Building;

internal partial class EmpireCanvas
{
    // Local plan units scale with the institution, independently of lens zoom.
    private void LandmarkArt(Vector2 centre,Site b,float scale)
    {
        Vector2 P(float x,float y)=>centre+new Vector2(x,y)*scale;
        void Line(float x,float y,float a,float z,string ink,float w)=>Stroke(P(x,y),P(a,z),ink,w*scale);
        void Box(float x,float y,float w,float h,string ink)=>DrawRect(new(P(x,y),new Vector2(w,h)*scale),new Color(ink));
        void House(float x,float y,float w,float h,string ink)=>RoofAt(P(x,y),new(w*scale,0),new(0,h*scale),1.7f*scale,ink,MapZoom*scale>.68f);
        void Fence(float x,float y,float w,float h)
        {
            DrawRect(new(P(x,y),new Vector2(w,h)*scale),new Color("695138"),false,.68f*scale);
            Line(-1,y+h,1,y+h,"E2C596",.95f);
        }
        bool grand=b.Size>=3;
        string trim=b.State==ServiceState.Open?"F5E4B1":"A09A80";
        Box(-8,-6,16,12,b.Kind==Facility.Cemetery?"8F9F68":"CDAF7F");
        if(b.State==ServiceState.Damaged)
        {
            Fence(-8,-6,16,12);
            Box(-6,-5,12,9,"51483D");
            for(int k=0;k<6;k++)Line(-6+k*2,2,-4+k*2,k%2==0?-3:-1,"342F29",.85f);
            return;
        }
        switch(b.Kind)
        {
            case Facility.Cemetery:
                Fence(-8,-6,16,12);
                for(int row=0;row<3;row++)
                for(int col=0;col<6;col++)
                {
                    float x=-6.35f+2.53f*col+(col>=3?.45f:0);
                    float y=-3.8f+row*3.35f;
                    Box(x,y,1.25f,2.05f,"697453");
                    Box(x-.22f,y-.3f,1.3f,1.8f,"D6CEAB");
                    Line(x-.3f,y-.4f,x+1,y-.4f,"75695A",.42f);
                }
                Tree(P(-7,-5),1.6f*scale,b.Id);Tree(P(7,-5),1.7f*scale,b.Id+1);
                if(grand)House(0,-4,2,1.6f,"696D73");
                break;
            case Facility.Church:
                var faith=History.Society!.Faith;
                if(faith is Worship.TempleEstates or Worship.Retreats)
                {
                    Fence(-8,-6,16,12);House(0,-1,6,3.7f,"833F32");
                    House(0,-3,4,2.5f,"AB5843");House(0,-5,2,1.5f,"673D32");
                    Dot(P(0,-6),.65f*scale,"F9D386");
                }
                else
                {
                    House(0,0,6,3,"515E74");
                    if(grand || faith==Worship.HighSee)House(1,0,2.3f,5.5f,"66778A");
                    Box(-5,-5,3.7f,7,trim);Box(-5,-2,3.7f,.9f,"8A7958");
                    DrawColoredPolygon([P(-5.8f,-5),P(-3.2f,-10),P(-.5f,-5)],new("38465A"));
                    Dot(P(-3.2f,-10),.53f*scale,"E8C378");
                }
                break;
            case Facility.Hospital:
                House(0,-3,7,2.2f,"AB4937");House(-5,1,2,4.5f,"AC5946");
                if(grand)House(5,1,2,4.5f,"AC5946");
                for(int r=0;r<3;r++)Box(-1.8f,r*1.4f,4,.82f,r==1?"6A864D":"889954");
                Box(-.4f,-4,1,2.6f,trim);Box(-1.3f,-3.15f,2.8f,.8f,trim);
                break;
            case Facility.Bank:
                Box(-6,0,12,5,"A88D69");House(0,-2,7,3.5f,"487980");
                for(int i=-2;i<=2;i++)Box(i*2.35f-.4f,1,.85f,3.1f,trim);
                Box(-6,4,12,.9f,"F2D699");Dot(P(0,-2),1.3f*scale,"E6BD5C");break;
            case Facility.Library:
                House(0,0,6.8f,4.6f,"534365");
                for(int i=-1;i<=1;i++)House(4*i,-1,1.4f,4.3f,"706289");
                Box(-1.7f,2,3.4f,2,trim);Line(0,2,0,4,"6F5168",.4f);break;
            case Facility.Tavern:
                House(0,-2,7,3,"99492F");House(-5,1,2,4,"B55C38");
                Line(4,1,4,5,"684128",.6f);Box(3,2,2.6f,1.8f,"F4B343");
                for(int i=0;i<3;i++)Dot(P(-1+i*1.4f,3),.66f*scale,"814D2C");break;
            case Facility.Shop:
                House(0,-2,7,3,"724E36");
                for(int i=0;i<8;i++)
                {
                    Box(-7+i*1.75f,0,1.75f,3,i%2==0?"ECE0B2":"347F89");
                    Box(-7+i*1.75f,3,1.75f,.65f,i%2==0?"CCB988":"355960");
                }
                if(grand)Box(-6,4,11,1,"855E38");break;
            case Facility.Camp:
                Fence(-8,-6,16,12);
                for(int y=-1;y<=1;y+=2)for(int x=-5;x<=5;x+=5)
                {
                    var at=P(x,y*2.7f);
                    Vector2 d=new(1.85f*scale,0),u=new(0,1.5f*scale);
                    Fill(at-d-u,at+d-u,at+d+u,at-d+u,trim);
                    Fill(at-d,at+d,at+d+u,at-d+u,"A9855A");
                }
                Line(-7,2,-7,-8,"493C28",.52f);
                DrawColoredPolygon([P(-7,-8),P(-2,-7),P(-7,-5)],new("BE4436"));break;
            case Facility.School:
                House(0,-2,7,3.3f,"AE7442");
                Box(-6,1,12,1.5f,"E7C98A");
                for(int x=-4;x<=4;x+=2)Box(x,1,.75f,1.35f,"554737");
                Tree(P(5,4),1.6f*scale,b.Id);Tree(P(-5,4),1.3f*scale,b.Id+1);
                break;
        }
        if(b.State==ServiceState.Vacant)
        {
            Box(-8,-6,16,12,"30343889");Line(-3,-3,3,3,"E0D0AB",.8f);Line(-3,3,3,-3,"E0D0AB",.8f);
        }
    }
}
