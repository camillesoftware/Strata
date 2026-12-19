using Godot;
using System;
using System.Linq;

internal sealed partial class CityPlan
{
    // Alternative long-term winds for the same town. Directions describe travel.
    internal enum Breeze { East, West, North, South }
    internal enum Housing { Low, Mixed, High }
    internal readonly record struct Location(int Market,int Green,int Road,int Ground,int Yard,int Air)
    {
        internal int Score=>Math.Clamp(39+Market+Green+Road+Ground-Yard-Air,0,100);
        internal Housing Tier=>Score>=68?Housing.High:Score<40?Housing.Low:Housing.Mixed;
        internal string Title=>Tier switch {
            Housing.High=>"Wealthy court",Housing.Low=>"Low-rent court",_=>"Mixed-income court"};
        internal string Breakdown=>$"Land value   {Score}/100\nBase 39   ·   Soil {Ground:+0;-0;0}\n"+
            $"Market +{Market}   ·   Green +{Green}\nMain road +{Road}   ·   Yard noise −{Yard}\nSmoke and odour −{Air}";
    }
    internal Breeze Wind { get; private set; }
    internal Vector2 Flow=>Wind switch { Breeze.West=>Vector2.Left,Breeze.North=>Vector2.Up,
        Breeze.South=>Vector2.Down,_=>Vector2.Right };
    internal int Rich,Middle,Low;
    private static int Near(float distance,int radius,int points)=>
        (int)MathF.Round(points*Math.Max(0,1-distance/radius));
    private float MainRoadDistance(Vector2 at)
    {
        if(Site==Ground.Delta)return Math.Abs(at.X);
        if(Site==Ground.Ridge)return Math.Abs(at.Y-Bend(at.X));
        // The two opposing approaches at the first gate form the main avenue.
        var avenue=Radial(Phase,1).Normalized();
        return Math.Abs(avenue.Cross(at));
    }
    internal static bool Emits(Ward w)=>w.Role is Function.Industry or Function.Tannery;
    private Location Evaluate(Plot p)
    {
        var at=p.At;
        var market=Wards[0].Footprint;
        float To(Rect2 area)=>at.DistanceTo(at.Clamp(area.Position,area.End));
        float shop=To(market),green=float.MaxValue;
        foreach(var w in Wards)
        {
            if(w.Stage==0 || w.Role is not (Function.Common or Function.EastGreen))continue;
            var park=w.Footprint;
            float d=Site==Ground.Delta && at.Y>0?Math.Abs(at.X)+Math.Abs(at.Y-Centre.Y)+Centre.DistanceTo(Centre.Clamp(park.Position,park.End)):To(park);
            green=Math.Min(green,d);
        }
        if(Site==Ground.Delta)
        {
            // Crossing the river means walking to the bridge on the farm road.
            shop=Math.Abs(at.X)+Math.Abs(at.Y-Centre.Y)+Math.Abs(market.End.X);
        }
        if(Wards[0].Stage==0)shop=float.MaxValue;
        foreach(var branch in Boroughs)
        {
            if(branch.Centre.Stage==0)continue;
            var b=branch.Centre.Footprint;
            if(Site!=Ground.Delta || Math.Sign(at.Y)==Math.Sign(b.GetCenter().Y))
                shop=Math.Min(shop,To(b));
        }
        float worst=0,noise=0;
        foreach(var source in Wards)
        {
            if(!Emits(source) || source.Stage==0)continue;
            noise=Math.Max(noise,Near(To(source.Footprint),68,13));
            var delta=at-source.Bounds.GetCenter();
            float along=delta.Dot(Flow);
            if(along<=0)continue;
            float width=(Math.Abs(Flow.X)>.5f?source.Bounds.Size.Y:source.Bounds.Size.X)*.5f;
            // A widening plume dissipates with distance. Upwind streets get no plume.
            float cross=Math.Abs(delta.Cross(Flow));
            float fraction=Math.Clamp(1-Math.Max(0,cross-width*.65f)/(28+along*.34f),0,1);
            float strength=source.Role==Function.Tannery?62:HasBrick?55:43;
            worst=Math.Max(worst,strength*source.Scale*fraction*Math.Max(0,1-along/385));
        }
        int ground=p.Soil switch {"Wet silt" or "Seasonally wet clay"=>-12,"Slope debris"=>-7,_=>4};
        if(Network && Wards[0].Stage>0)shop=Math.Min(shop*1.35f,p.Walk);
        int road=Network?(p.Frontage!.Trunk?RoadGrade*5+4:4):Near(MainRoadDistance(at),105,RoadGrade*5+4);
        return new(Near(shop,345,26),Near(green,195,26),road,
            ground,(int)noise,(int)MathF.Round(worst));
    }
    internal void SetWind(Breeze direction)
    {
        Wind=direction;
        growthRegion=null;
    }
}
