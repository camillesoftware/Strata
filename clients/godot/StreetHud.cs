using System;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

internal partial class StreetHud : Control
{
    internal StreetWorld World=null!;
    public override void _Draw()=>World.Hud(this);
}
internal partial class StreetWorld
{
    private bool showPlants;
    private int plantLabelCount;
    private void PlantLabels(Control canvas)
    {
        var font=canvas.GetThemeDefaultFont();
        var size=canvas.Size;
        var focus=CellAt(position);
        var visible=new System.Collections.Generic.List<(float Distance,Vector2 At,string Name,bool Tree)>();
        for(int x=-1;x<=1;x++)
        for(int y=-1;y<=1;y++)
        {
            if(!cells.TryGetValue(focus+new Vector2I(x,y),out var cell) || !cell.Detailed || cell.Geometry==null)continue;
            foreach(var (pt,name,tree) in cell.Plants)
            {
                float distance=eye.Position.DistanceTo(pt);
                if(distance>(tree?65:24) || eye.IsPositionBehind(pt))continue;
                var at=eye.UnprojectPosition(pt);
                if(at.X<85 || at.X>size.X-95 || at.Y<205 || at.Y>size.Y-110)continue;
                visible.Add((distance,at,name,tree));
            }
        }
        var labels=new System.Collections.Generic.List<Rect2>();
        foreach(var (_,at,name,tree) in visible.OrderBy(v=>v.Distance).DistinctBy(v=>v.Name))
        {
            float width=font.GetStringSize(name,fontSize:15).X+22;
            var box=new Rect2(at.X-width/2,at.Y-63,width,27);
            if(labels.Any(b=>box.Grow(10).Intersects(b)))continue;
            var ink=tree?new Color("A3E1B6"):new Color("FFE6A3");
            canvas.DrawLine(at,at-Vector2.Down*36,ink,1.4f,true);
            canvas.DrawCircle(at,3,ink);
            canvas.DrawRect(box,new Color("0D2028ED"));
            canvas.DrawString(font,box.Position+new Vector2(11,19),name,fontSize:15,modulate:ink);
            labels.Add(box);
            if(labels.Count==5)break;
        }
        plantLabelCount=labels.Count;
        if(plantLabelCount==0)
            canvas.DrawString(font,new(size.X*.5f-111,55),"Plant guide   ·   Look closer",fontSize:16,modulate:new Color("172B32"));
    }

    internal void Hud(Control canvas)
    {
        var size=canvas.Size;var font=canvas.GetThemeDefaultFont();
        if(below!=null){DrawGalleryHud(canvas);return;}
        if(showPlants && inside==null && inspected==null)PlantLabels(canvas);
        var ink=new Color("0E1F28E5");var cream=new Color("F9EAC8");var mint=new Color("86DBCA");
        void Text(Vector2 at,string text,int px,Color color)=>canvas.DrawString(font,at,text,fontSize:px,modulate:color);
        canvas.DrawRect(new(22,22,286,68),ink);
        canvas.DrawRect(new(22,22,3,68),mint);
        Text(new(40,46),$"STRATA    /    YEAR {plan.Year:N0}",13,mint);
        Text(new(40,76),CityName,24,cream);
        if(observed!=null)
        {
            var air=observed.Hours[(int)clock];
            canvas.DrawRect(new(318,22,Math.Min(440,size.X-550),68),ink);
            Text(new(333,47),$"{observed.Season}   ·   Day {SurveyDay}   ·   {TimeText(Minute)}   ·   {air.Temperature:F1} °C",16,mint);
            Text(new(333,74),$"{air.Sky}   ·   {air.WindKph:F0} km/h   ·   R  Climate",16,cream);
            if(air.Events!=Hazard.None && inside==null)
            {
                canvas.DrawRect(new(22,192,342,32),ink);
                Text(new(36,214),air.Events.ToString(),15,new Color("FFD68B"));
            }
        }
        var centre=new Vector2(size.X-111,112);
        const float scale=.76f;
        canvas.DrawCircle(centre,87,ink);
        Vector2 Local(Vector2 p)=>centre+(p-position)*scale;
        void Segment(Vector2 a,Vector2 b,Color color,float width)
        {
            var start=Local(a);var end=Local(b);
            if(Geometry2D.GetClosestPointToSegment(centre,start,end).DistanceTo(centre)>82)return;
            var d=end-start;
            float len=d.Length();
            if(len<.001f)return;
            float u=(centre-start).Dot(d/len);
            float radius=MathF.Sqrt(Math.Max(0,82*82-(start+d/len*u-centre).LengthSquared()));
            float t=Math.Clamp(u-radius,0,len),v=Math.Clamp(u+radius,0,len);
            if(v>t)canvas.DrawLine(start+d/len*t,start+d/len*v,color,width,true);
        }
        var key=CellAt(position);
        for(int i=-2;i<=2;i++)
        for(int j=-2;j<=2;j++)
        {
            if(!cells.TryGetValue(key+new Vector2I(i,j),out var c))continue;
            foreach(var way in c.Paths)
                if(way.Kind!=AccessKind.Private)Segment(way.A,way.B,new("AF9D7B"),Math.Max(1,way.Width*.6f));
            foreach(var l in c.Lots)
            {
                var q=Local(l.At);
                if(q.DistanceTo(centre)<80)canvas.DrawCircle(q,l.Door.Home?1.75f:3,l.Door.Home?new("CAB894"):new("F2BF61"));
            }
        }
        foreach(var portal in portals)
        {
            var q=Local(portal.Mouth);
            if(q.DistanceTo(centre)<80)canvas.DrawCircle(q,4,new Color(portal.Kind==null?"79CCEB":"E99442"));
        }
        if(route!=null)foreach(var e in route.Steps)Segment(V(e.A),V(e.B),new("FFCD62"),2.55f);
        if(directions is {} target && inside==null)
        {
            var blue=new Color("59C6FF");
            var delta=target.Threshold-position;
            var point=centre+(delta*scale).LimitLength(77);
            canvas.DrawCircle(point,7,ink);canvas.DrawCircle(point,5,blue);
            var tag=centre+new Vector2(-93,93);
            canvas.DrawRect(new(tag,new Vector2(186,29)),ink);
            Text(tag+new Vector2(7,20),$"W{target.Door.Plot+1}   ·   {delta.Length():N0} m   ·   B Clear",14,blue);
        }
        var arrow=Vector2.Up.Rotated(-yaw);
        canvas.DrawColoredPolygon([centre+arrow*10,centre-arrow*6+arrow.Orthogonal()*6,centre-arrow*3,centre-arrow*6-arrow.Orthogonal()*6],mint);
        canvas.DrawCircle(centre,86,new("E8D8A6"),false,1.4f,true);
        Text(centre+new Vector2(-5,-65),"N",12,cream);
        var nearest=NearbyLandmark(position);
        if(inside is {} home)
        {
            var room=layout.Rooms[storey];
            string name=room.Partition>0 && feet.Y>room.Partition?room.Rear:room.Front;
            canvas.DrawRect(new(22,146,388,occupants!=null?154:46),ink);
            Text(new(38,176),$"{(stair>=0?"Stairs":name)}   ·   Floor {storey+1} / {layout.Rooms.Length}",19,cream);
            if(occupants is {} house)
            {
                var work=house.Deeds[^1];
                Text(new(38,203),residentLabel,15,mint);
                Text(new(38,224),$"Home {visitAddress}   ·   {house.Residents.Length} residents   ·   Built Y{house.Built}",14,cream);
                Text(new(38,245),$"{work.Action} Y{work.Year}   ·   Condition {house.Condition}%",14,cream);
                Text(new(38,266),$"Master {house.Builder.Master}   ·   {house.Fabric}   ·   {house.Trade}",14,cream);
                Text(new(38,287),"M   Move objects     J   Deeds     T   Time",14,mint);
            }
            if(showJournal && occupants is {} record)
            {
                var events=record.Deeds.Reverse().Skip(journalPage*9).Take(9).ToArray();
                float left=Math.Max(22,(size.X-550)*.5f);
                canvas.DrawRect(new(left,320,550,89+22*events.Length),ink);
                Text(new(left+16,349),$"DEEDS   /   Ward {record.Plot+1}   ·   House {record.Number}     J  Next / close",16,mint);
                for(int i=0;i<events.Length;i++)
                {
                    var entry=events[i];
                    Text(new(left+16,378+i*22),$"Y{entry.Year}   {entry.Action}   ·   {entry.Owner}   ·   {entry.Timber} timber   {entry.Stone} stone",15,cream);
                }
                Text(new(left+16,383+events.Length*22),$"Timber from {plan.History.Sites[record.Builder.WoodSource].Name}   ·   Stone from {plan.History.Sites[record.Builder.StoneSource].Name}",14,mint);
            }
        }
        else if(nearest.Site is {} b)
        {
            string name=b.Kind==Facility.Church && plan.History.Society?.Faith==Worship.Assemblies?"Meeting hall":b.Kind.ToString();
            canvas.DrawRect(new(22,size.Y-105,312,37),ink);
            Text(new(37,size.Y-81),$"{name}   ·   {b.State}   ·   Founded Y{b.Founded}",15,cream);
        }
        if(inspected is {} lot)
        {
            var door=lot.Door;
            string title=door.Home?lot.Style.Name:lot.Site!.Value.Kind.ToString();
            string line1=$"Ward {door.Plot+1}    ·    {lot.Floors} {(lot.Floors==1?"storey":"storeys")}";
            string line2=door.First==door.Last?$"Household {door.First}":$"Households {door.First}–{door.Last}";
            string line3=$"Front {lot.Width*2:F1} m  ·  Rear {lot.BackWidth*2:F1} m  ·  Depth {lot.Depth*2:F1} m";
            if(lot.Site is {} site)
            {
                if(site.Kind==Facility.Church && plan.History.Society?.Faith==Worship.Assemblies)title="Meeting hall";
                if(site.Kind==Facility.Cemetery)line1=$"Ward {door.Plot+1}    ·    Burial ground";
                if(site.Kind==Facility.Camp)line1=$"Ward {door.Plot+1}    ·    Camp";
                line2=$"{site.State}    ·    Founded Y{site.Founded}";
                line3=$"{site.Available:N0} / {site.Capacity:N0} {Building.Unit(site.Kind)}";
            }
            int panelHeight=lot.Design.Active?160:133;
            canvas.DrawRect(new(22,146,350,panelHeight),ink);
            canvas.DrawRect(new(22,146,3,panelHeight),mint);
            if(lot.Design.Active)
                Text(new(40,283),$"{lot.Design.School}   ·   {lot.Design.RoofName}",16,mint);
            Text(new(40,177),title,21,cream);Text(new(40,205),line1,15,mint);
            Text(new(40,231),line2,15,cream);Text(new(40,257),line3,15,cream);
        }
        foreach(var direction in padKeys)
        {
            var box=PadRect(size,direction);
            bool active=Lit(direction);
            canvas.DrawRect(box,active?mint:ink);
            canvas.DrawRect(box,mint,false,1);
            var letter=direction.ToString();
            float half=font.GetStringSize(letter,fontSize:20).X/2;
            Text(box.GetCenter()+new Vector2(-half,7),letter,20,active?ink:cream);
        }
        const string hint="Click or hold to walk";
        canvas.DrawRect(new(size.X-199,size.Y-60,174,38),ink);
        Text(new(size.X-112-font.GetStringSize(hint,fontSize:15).X/2,size.Y-35),hint,15,cream);
        string keys=size.X<1100?"WASD   Walk     Drag   Look     Click   Inspect     Tab   Map":
            "WASD / arrows   Walk      Drag   Look      Click / E   Inspect      Shift   Run      1–9   Locations      T   Light      Tab   Map";
        if(inside!=null)keys="WASD   Walk      Drag   Look      F   Exit"+(layout.Stairs.Length>0?
            (stairWalk.Count>0?"      Esc   Stop stair walk":"      U   Upstairs      L   Downstairs"):"");
        else if(size.X>=1100)keys="WASD   Walk     Drag   Look     Click / E   Inspect     F   Enter     Shift   Run     1–9   Locations     T   Light     Tab   Map";
        if(inside==null && fields.Count>0 && size.X>=1260)keys+="     C   Field gates";
        if(size.X>=1440)keys+="     V   Wildlife";
        if(size.X>=1260 && inside==null)keys+="     P   Plants";
        float width=font.GetStringSize(keys,fontSize:15).X+32;
        canvas.DrawRect(new(22,size.Y-60,width,38),ink);
        Text(new(38,size.Y-35),keys,15,cream);
        if(life!=null)DrawResident(canvas);
        if(inside==null && inspected==null && size.X>=850)
        {
            var site=AtMouth();
            string label=site!=null?$"F   Enter   /   {site.Title}"+(site.Kind==null?"":$"   ·   {site.State}"):
                noMine?"No local deposits   ·   F3   Cave":"F1   Forest     F2   Mines     F3   Cave";
            if(site==null && WoodExtent(position)>.3f)
            {
                var grove=groves.MinBy(g=>g.DistanceSquaredTo(position));
                label+="     |     "+forestNames[grove];
            }
            float w=font.GetStringSize(label,fontSize:15).X+28;
            canvas.DrawRect(new(22,size.Y-146,w,33),ink);
            Text(new(36,size.Y-124),label,15,mint);
        }
    }
    private void DrawGalleryHud(Control canvas)
    {
        var site=below!;
        var font=canvas.GetThemeDefaultFont();
        var ink=new Color("09171BE8");
        float d=-tunnelFeet.Y;
        void Line(float y,string text,string color)=>canvas.DrawString(font,new(39,y),text,fontSize:17,modulate:new Color(color));
        canvas.DrawRect(new(22,22,590,site.Kind==null?76:114),ink);
        Line(50,$"{CityName}   /   {site.Title}   ·   Year {plan.Year}","FFDF9D");
        Line(78,$"Entrance   {Travelled(d):F0} m     ·     {(site.Kind==null?"Chamber end":"Face")}   {Travelled(FaceDepth)-Travelled(d):F0} m","B2DCD8");
        string task=d<=4?"F   Leave":"Return to the entrance to leave";
        if(site.Kind!=null)
        {
            Line(108,$"{site.State}   ·   {site.Account.Remaining:N0} left in seam   ·   Hauled {site.Delivered:N0} / {site.Account.Extracted:N0} this year","F6E6CB");
            if(site.Loaded)task=d<=4?"E   Unload cart":"Bring the cart to the entrance";
            else if(site.Delivered<site.Account.Extracted)task=d>=FaceDepth-3?"E   Load cart at the seam":"Follow the rails to the seam";
        }
        float y=canvas.Size.Y-58;
        canvas.DrawRect(new(22,y,720,37),ink);
        Line(y+25,$"{task}     ·     WASD   Walk      Drag   Look      Esc   Return outside","B2DCD8");
    }
    private Lot NearbyLandmark(Vector2 point)
    {
        float range=32*32;
        Lot nearest=default;
        var heading=Vector2.Up.Rotated(-yaw);
        foreach(var lot in sites.Values)
        {
            var delta=lot.Threshold-point;
            float d=Math.Min(lot.At.DistanceSquaredTo(point),delta.LengthSquared());
            if(d>32*32)continue;
            // Prefer the entrance in view over a closer address behind the player.
            float alignment=heading.Dot(delta.Normalized());
            d*=1-.86f*alignment;
            if(d>=range)continue;
            nearest=lot;range=d;
        }
        return nearest;
    }
}
