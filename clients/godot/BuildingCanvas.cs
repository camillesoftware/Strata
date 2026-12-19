using Godot;
using System;
using System.Linq;
using System.Collections.Generic;
using Strata.Simulation.Millennium;
using Site=Strata.Simulation.Millennium.Building;

internal partial class EmpireCanvas
{
    internal int VillageId=-1,ServiceFilter=-1,Chosen=-1;
    internal Site[] Sites=[];
    internal Action<int>? SelectBuilding,SelectVillage;
    private readonly List<(Vector2 At,float Radius,int Id)> sitePins=[];
    private readonly List<(Rect2 Box,int Id)> siteLabels=[];
    private readonly Dictionary<int,Vector2> buildingPoints=[];
    private readonly List<Site>[] wardSites=Enumerable.Range(0,EmpireHistory.Plots).Select(_=>new List<Site>()).ToArray();
    private bool villageMap;
    private static readonly string[] buildingColor=["AFC588","E9C86D","E88A75","76CABC","AF9BE8","F2A15D","83BADF","BC746C","F1DEB5"];
    internal string VillageName(int j)
    {
        if(j<7)return Villages[j+1];
        string[] start=["Moss","Alder","North","Ash","Grey","Fair","Crow","Green","White","Fallow","Salt","Hazel","High","Wind","Willow","Red","Long","Fox","Holly","West"];
        string[] end=["wick","well","down","hurst","ford","bridge","hall","mere","gate","combe","brook","hill","field","stead","wood","croft"];
        int seed=(j*137+City*53+History.Seed)%320;
        return start[seed%20]+end[seed/20];
    }
    internal string SiteName(Site s)=>s.Kind switch {
        Facility.Church=>History.Society!.Faith switch {
            Worship.Assemblies=>s.Size<3?"Meeting house":"Great hall",
            Worship.HighSee=>s.Size<2?"Chapel":s.Size<4?"Parish church":"Great church",
            Worship.Retreats=>"Retreat",_=>"Temple"},
        Facility.Shop=>s.Size<2?"Shop":s.Size<4?"Market row":"Merchant arcade",
        Facility.Tavern=>s.Size<3?"Tavern":"Coaching inn",
        Facility.School=>s.Size<2?"Schoolhouse":"School",
        Facility.Bank=>s.Size<2?"Counting house":"Bank",
        Facility.Library=>s.Size<2?"Book room":"Library",
        Facility.Hospital=>s.Size<2?"Infirmary":"Hospital",
        Facility.Camp=>s.Size<3?"Military camp":"Garrison",
        _=>s.Size<2?"Burial ground":"Cemetery"};
    internal Site[] Matching()=>ServiceFilter<0?Sites:Sites.Where(s=>(int)s.Kind==ServiceFilter).ToArray();
    internal void LoadBuildings()
    {
        bool local=VillageId>=0 && History.Village(City,VillageId,Date).PartOfCity==0;
        if(local!=villageMap)ResetLens();
        villageMap=local;
        Sites=local?History.Buildings(City,Date,VillageId):History.Buildings(City,Date);
        if(VillageId>=0 && !local)Sites=Sites.Where(b=>b.Village==VillageId).ToArray();
        if(!local)Prepare();
        if(VillageId>=0 && !local && zoom==1 && Sites.Length>0)FocusWard(Sites[0].Plot,4);
    }
    internal void FocusBuilding(Site b)
    {
        if(villageMap){ResetLens();return;}
        FocusWard(b.Plot,6.5f);
    }

    // A ward has a small number of persistent frontage slots. Fill these in
    // founding order and keep the same offsets after expansion and rewind.
    private void PlaceBuildings()
    {
        foreach(var list in wardSites)list.Clear();
        buildingPoints.Clear();
        if(!History.BuildingsEnabled)return;
        if(History.WalkingEnabled)
        {
            var plan=SurveyWalk();
            foreach(var b in plan.Sites)
            {
                buildingPoints.Add(b.Id,V(plan.Venue(b.Id).Point));
                wardSites[b.Plot].Add(b);
            }
            return;
        }
        foreach(var site in History.Buildings(City,Date))
        {
            int p=site.Plot;
            var centre=junctions[p];var poly=outlines[p];
            Vector2 best=centre;float score=-1000;
            for(int k=0;k<poly.Length*4;k++)
            {
                int j=k%poly.Length;
                var q=centre.Lerp(poly[j].Lerp(poly[(j+1)%poly.Length],(k/poly.Length)*.23f),.5f+(k%3)*.1f);
                if(!Geometry2D.IsPointInPolygon(q,poly))continue;
                float gap=q.DistanceTo(centre)*.84f;
                foreach(var earlier in wardSites[p])gap=Math.Min(gap,q.DistanceTo(buildingPoints[earlier.Id]));
                float clearance=Math.Abs(q.Y-valley.River(q.X))-valley.HalfWidth(q.X);
                gap=Math.Min(gap,clearance);
                for(int m=0;m<poly.Length;m++)
                    gap=Math.Min(gap,2*q.DistanceTo(Geometry2D.GetClosestPointToSegment(q,poly[m],poly[(m+1)%poly.Length])));
                float value=Math.Min(17,gap)+(Hash(site.Id,k)%30)*.06f;
                if(value>score){score=value;best=q;}
            }
            buildingPoints.Add(site.Id,best);
            wardSites[p].Add(site);
        }
    }

    private void Facilities(Rect2 face)
    {
        // Keep the selected building visible on crowded former village plots.
        foreach(var group in wardSites)
        foreach(var b in group)if(Layer!=7 || b.Id!=Chosen)DrawSite(b);
        if(Layer==7 && Chosen>=0)
            foreach(var b in Sites)if(b.Id==Chosen)DrawSite(b);

        void DrawSite(Site b)
        {
            var pt=buildingPoints[b.Id];if(!face.HasPoint(pt))return;
            if(History.WalkingEnabled)
            {
                var entrance=SurveyWalk().Venue(b.Id);
                Stroke(pt,V(entrance.Gate),"F0CE96",1.35f);
                LandmarkArt(pt,b,entrance.Radius/8.4f);
                return;
            }
            var gate=junctions[b.Plot];
            foreach(var path in lanes[b.Plot])
            {
                var q=Geometry2D.GetClosestPointToSegment(pt,path.A,path.B);
                if(pt.DistanceSquaredTo(q)<pt.DistanceSquaredTo(gate))gate=q;
            }
            Stroke(gate,pt,"F0CE96",1.35f);
            float scale=.32f+.103f*b.Size;
            foreach(var other in wardSites[b.Plot])
                if(b.Id!=other.Id)scale=Math.Min(scale,pt.DistanceTo(buildingPoints[other.Id])/20);
            LandmarkArt(pt,b,Math.Max(.22f,scale));
        }
    }
    private void BuildingPins()
    {
        siteLabels.Clear();sitePins.Clear();
        var selected=Matching().OrderByDescending(b=>b.Id==Chosen).ThenByDescending(b=>b.Size).ThenBy(b=>b.Id);
        var captions=new List<(Vector2 At,string Text,int Size,string Ink,bool Active)>();
        foreach(var b in selected)
        {
            var p=Screen(villageMap?VillageLot(b.Kind):buildingPoints[b.Id]);
            if(p.X<6 || p.X>Size.X-6 || p.Y<7 || p.Y>Size.Y-6)continue;
            float radius=villageMap?32*MapZoom:Math.Max(6,MapZoom*(5+b.Size));
            bool active=b.Id==Chosen;
            if(!villageMap && !active && (sitePins.Any(a=>a.At.DistanceSquaredTo(p)<(ServiceFilter<0?215:90)) || siteLabels.Any(l=>l.Box.Grow(7).HasPoint(p))))continue;
            sitePins.Add((p,radius,b.Id));
            string color=b.State==ServiceState.Open?buildingColor[(int)b.Kind]:"CABFAC";
            if(!villageMap && zoom<3.8f)
            {
                float size=2.25f+b.Size*.5f;
                Dot(p,size+1.5f,"182B31");Dot(p,size,color);
                if(b.State!=ServiceState.Open)Dot(p,size*.58f,"273235");
            }
            if(active)DrawCircle(p,radius+3,new("FFEA97"),false,2,true);
            if(!active && !villageMap && zoom<1.4f && ServiceFilter<0 && siteLabels.Count>=7)continue;
            string label=SiteName(b);
            int px=active?15:13;
            float width=GetThemeDefaultFont().GetStringSize(label,fontSize:px).X+14;
            var at=p-Vector2.Down*(radius+8);
            var box=new Rect2(at.X-width/2,at.Y-18,width,26);
            if(!new Rect2(Vector2.Zero,Size).Encloses(box) || siteLabels.Any(l=>l.Box.Grow(5).Intersects(box)) ||
                !active && sitePins.Any(a=>a.Id!=b.Id && box.Grow(5).HasPoint(a.At)))continue;
            captions.Add((at,label,px,color,active));siteLabels.Add((box,b.Id));
        }
        foreach(var c in captions)Label(c.At,c.Text,c.Size,c.Ink,c.Active);
        if(villageMap || VillageId>=0)return;
        for(int p=0;p<junctions.Length;p++)
        {
            int village=valley.Wards[p].Soil.Hamlet-1;
            if(village<0 || View.Blocks[p].Founded>0)continue;
            var at=Screen(junctions[p]);
            if(at.X<60 || at.X>Size.X-60 || at.Y<25 || at.Y>Size.Y-15)continue;
            var box=new Rect2(at.X-55,at.Y-18,110,26);
            if(siteLabels.Any(l=>l.Box.Intersects(box)))continue;
            Label(at,VillageName(village),13,"9DE4C9");
            siteLabels.Add((box,-2-village));
        }
    }
    private void PickBuilding(Vector2 point)
    {
        foreach(var (rect,id) in siteLabels)
            if(rect.HasPoint(point))
            {
                if(id<0)SelectVillage?.Invoke(-2-id);else SelectBuilding?.Invoke(id);
                return;
            }
        int choice=-1;float best=float.MaxValue;
        foreach(var (at,r,id) in sitePins)
        {
            float d=at.DistanceTo(point);
            if(d<best && d<r+6){choice=id;best=d;}
        }
        SelectBuilding?.Invoke(choice);
    }
}
