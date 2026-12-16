using System;
using System.Linq;
using Godot;

public partial class VillagePlan
{
    internal static void CheckInteriors(VillageBook book)
    {
        int homes=0, crowded=0;
        var sides = new bool[4];
        foreach (var b in book.Years.SelectMany(y=>y.Towns).SelectMany(t=>t.Districts).SelectMany(d=>d.Buildings))
        {
            void Check(bool pass,string message)
            {
                if (!pass) throw new InvalidOperationException($"{b.Id} · {message}");
            }
            if (b.Kind!="Home" || b.Condition<=0 || !b.Occupied)
            {
                Check(!CanOpen(b) && InteriorItems(b).Length==0,"Non-home supplied a furnished plan");
                continue;
            }
            homes++;
            Check(CanOpen(b),"Occupied house has no interior");
            var plan = new Cottage(b);
            var pieces = plan.Pieces;
            int places=pieces.Sum(p=>p.Sleeps);
            if (places<b.Residents.Length) crowded++;
            Check(places>0 && InteriorSummary(b).Contains("other bedding")== (places<b.Residents.Length),
                "Sleeping pressure missing");
            Check(pieces.SequenceEqual(new Cottage(b).Pieces) && InteriorItems(b).SequenceEqual(pieces.Select(p=>p.Note)),
                "Plan changed between inspections");
            var entry=plan.Map(pieces[0].Box,b.Area).GetCenter();
            var door=Tile(b.Door);
            Check(Math.Min(Math.Abs(entry.X-door.X),Math.Abs(entry.Y-door.Y)) < .001f &&
                entry.DistanceTo(door) < .71f && !b.Area.HasPoint(door),"Threshold misses path");
            sides[door.X<b.X ? 0 : door.X>b.X+b.W ? 1 : door.Y<b.Y ? 2 : 3]=true;
            // The 1 m central walk meets the threshold via a 0.9 m turn.
            float x = plan.Side ? plan.Length-1 : plan.Opening;
            var aisle = new Rect2(1.21f,plan.Depth/2-.5f,plan.Length-1.52f,1);
            var turn = plan.Side ? new Rect2(plan.Length-1.38f,plan.Depth/2-.38f,1.38f,plan.Opening-plan.Depth/2+.84f)
                : new Rect2(x-.45f,plan.Depth/2-.36f,.90f,plan.Depth/2+.36f);
            Check(turn.Intersects(pieces[0].Box) && turn.Intersects(aisle),"Door passage does not meet centre");
            for(int i=0;i<pieces.Count;i++)
            {
                var piece=pieces[i];
                var mapped=plan.Map(piece.Box,b.Area);
                Check(mapped.HasArea() && b.Area.Grow(.0001f).Encloses(mapped),"Outside shell · "+piece.Note);
                if (piece.Room)
                {
                    bool found=false;
                    for(float u=mapped.Position.X+.16f;u<mapped.End.X && !found;u+=.2f)
                        for(float v=mapped.Position.Y+.16f;v<mapped.End.Y;v+=.2f)
                            if (plan.Hit(b.Area,new(u,v))==i) {found=true;break;}
                    Check(found,"No selectable floor · "+piece.Note);
                    continue;
                }
                Check(plan.Hit(b.Area,mapped.GetCenter())==i,"Furniture picking failed · "+piece.Note);
                if (i==0) continue;
                Check(!piece.Box.Intersects(aisle) && !piece.Box.Intersects(turn),"Blocked passage · "+piece.Note);
                for(int j=0;j<i;j++)
                    Check(!piece.Box.Intersects(pieces[j].Box),"Overlap · "+piece.Note+" / "+pieces[j].Note);
            }
        }
        if (homes==0 || crowded==0 || sides.Any(s=>!s))
            throw new InvalidOperationException("Missing home, door orientation or crowded household coverage");
        GD.Print($"INTERIORS_OK {homes} plans · {crowded} need extra bedding · all four entrance sides");
    }
}
