using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class VillagePlan
{
    internal int InteriorSelection { get; set; } = -1;

    internal static bool CanOpen(VillageHouse b) =>
        b is { Kind: "Home", Occupied: true, Condition: > 0, Door: >= 0 } &&
        Math.Min(b.W,b.H) >= 3 && Math.Max(b.W,b.H) >= 4;

    private enum Furnishing { Entry, Bed, Chest, Hearth, Table, Bench, Stores, Shelf, Chamber, Hall, Pantry }
    private readonly record struct Fixture(Furnishing Type, Rect2 Box, string Note, int Sleeps = 0)
    {
        internal bool Room => Type >= Furnishing.Chamber;
    }

    // Illustration only. The survey gives us a 2 m grid, a doorstep, and a
    // household roster. Use metres inside the shell. Local +X follows the long
    // axis, with the door at the east or south side of the hall. Apply the
    // same reflection and transpose to drawing, outlines and hit testing.
    private sealed class Cottage
    {
        internal readonly float Length, Depth, Screen, Store, Opening;
        internal readonly bool Side;
        internal readonly int Style;
        internal readonly List<Fixture> Pieces = [];
        private readonly bool transpose, flipX, flipY;
        internal Cottage(VillageHouse b)
        {
            transpose = b.H > b.W;
            Length = 2 * Math.Max(b.W,b.H);
            Depth = 2 * Math.Min(b.W,b.H);
            float x = (b.Door%72 - b.X)*2 + 1, y = (b.Door/72 - b.Y)*2 + 1;
            if (transpose) (x,y) = (y,x);
            flipX = x < Length/2;
            flipY = y < Depth/2;
            if (flipX) x = Length - x;
            if (flipY) y = Depth - y;
            Side = x > Length;
            Opening = Side ? y : x;
            foreach (char c in b.Id) Style = unchecked(Style * 31 + c) & 0x7fffffff;
            Screen = Length switch { 8 => 3.06f, 10 => 3.55f, 12 => 4, _ => 4.6f };
            Store = Length >= 12 ? Length - 2.8f : Length;
            int people = b.Residents.Length;

            void Add(Furnishing type, float left, float top, float width, float height, string note, int sleeps = 0)
                => Pieces.Add(new(type, new Rect2(left,top,width,height),note,sleeps));
            Pieces.Add(new(Furnishing.Entry, Side ? new(Length-.74f,y-.62f,.74f,1.24f) : new(x-.62f,Depth-.74f,1.24f,.74f),
                "Threshold · The lane meets the house here. The centre passage stays clear."));
            Add(Furnishing.Hearth, Screen+.34f,.44f,1.54f,1.43f,
                "Stone hearth · A pot hangs above the coals. The stone apron separates the fire from the timber floor.");
            Add(Furnishing.Table, Store-2.51f,Depth/2-2.58f,2.04f,1.77f,
                "Trestle table · Two benches flank a shared surface for meals and daytime work.");
            Add(Furnishing.Bed,.46f,.50f,2.08f,people > 1 ? 1.45f : .96f,
                people > 1 ? "Shared bed · A 2.08 × 1.45 m timber frame with room for two." :
                    "Single bed · A 2.08 × 0.96 m timber frame.", people > 1 ? 2 : 1);
            Add(Furnishing.Chest,.44f,Depth/2-.56f,.69f,1.12f,
                "Linen chest · Folded bedding can be put away when the room is needed for work.");
            if (people > 2)
                Add(Furnishing.Bed,.46f,Depth-1.95f,2.08f,people > 3 ? 1.45f : .96f,
                    people > 3 ? "Second shared bed · Two more places along the chamber wall." :
                        "Second bed · A single sleeping place across the room.", people > 3 ? 2 : 1);
            else
                Add(Furnishing.Shelf,.46f,Depth-1.25f,2.08f,.81f,
                    "Clothes press · Blankets and linens share the inner room with the bed.");
            float start = Math.Max(Length-2.65f, Side ? 0 : x+.76f);
            bool bench = people > 4 && Length-.42f-start >= 1.88f;
            Add(bench ? Furnishing.Bench : Furnishing.Stores,start,Depth-1.22f,Length-.42f-start,.8f,
                bench ? "Wall bench · A wool roll turns the seat into a sleeping place at night." :
                "Food stores · Sacks and covered jars sit against the shaded wall.", bench ? 1 : 0);
            if (Store < Length)
                Add(Furnishing.Stores,Store+.36f,.5f,1.99f,.9f,"Larder · A dry shelf for sacks and jars behind a screen.");
            if ((Side ? start : x-.75f) - Screen >= 1.9f)
                Add(Furnishing.Shelf,Screen+.32f,Depth-1.25f,Math.Min(2.25f,(Side ? start : x-.75f)-Screen-.5f),.8f,
                    "Work bench · A clear surface beside the entrance for mending and sorting.");
            // Room boxes are fallback targets when the user points at bare floor.
            Add(Furnishing.Chamber,.3f,.3f,Screen-.4f,Depth-.6f,
                "Inner chamber · A timber screen gives the sleeping area some privacy.");
            if (Store < Length)
                Add(Furnishing.Pantry,Store+.1f,.3f,Length-Store-.4f,Depth/2-.98f,
                    "Pantry · The short screen divides storage from the heated hall.");
            Add(Furnishing.Hall,Screen+.1f,.3f,Length-Screen-.4f,Depth-.6f,
                "Shared hall · The hearth and table face the open passage to the inner chamber.");
        }

        internal Vector2 Map(Vector2 point, Rect2 frame)
        {
            float x = point.X/Length, y = point.Y/Depth;
            if (flipX) x = 1-x;
            if (flipY) y = 1-y;
            return frame.Position + frame.Size * (transpose ? new Vector2(y,x) : new Vector2(x,y));
        }
        internal Rect2 Map(Rect2 box, Rect2 frame)
            => new Rect2(Map(box.Position,frame),Map(box.End,frame)-Map(box.Position,frame)).Abs();
        internal int Hit(Rect2 frame, Vector2 point) => Pieces.FindIndex(piece => Map(piece.Box,frame).HasPoint(point));
    }

    internal int HitInterior(VillageHouse b, Rect2 rect, Vector2 point)
        => CanOpen(b) ? new Cottage(b).Hit(rect,point) : -1;
    internal static string[] InteriorItems(VillageHouse b)
        => CanOpen(b) ? new Cottage(b).Pieces.Select(p => p.Note).ToArray() : [];
    internal static string InteriorSummary(VillageHouse b)
    {
        if (!CanOpen(b)) return "No occupied home here.";
        var home = new Cottage(b);
        int places = home.Pieces.Sum(p => p.Sleeps);
        int extra = b.Residents.Length - places;
        return $"Illustrative {(home.Store < home.Length ? "three" : "two")}-room plan · {places} sleeping " +
            (places == 1 ? "place" : "places") + $" for {b.Residents.Length} listed" +
            (extra > 0 ? $". {extra} would need other bedding." : ".");
    }
}
