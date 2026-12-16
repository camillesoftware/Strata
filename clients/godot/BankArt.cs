using System;
using System.Collections.Generic;
using Godot;
using Strata.Simulation;

// Only local scenery parameters cross into the resident renderer.
internal readonly record struct DistrictScenery(int Seed, int Timber, int Biome);

internal sealed partial class BankArt
{
    public const int Unit = 40, Width = DistrictPlan.Width * Unit, Height = DistrictPlan.Height * Unit;
    private readonly byte[] pixels = new byte[Width * Height * 3];
    private readonly Random rng;
    private readonly DistrictPlan plan;
    private readonly LifeSettings settings;
    private readonly DistrictScenery land;
    private readonly int grass, shade, sun, deep, leaf, light;
    private const int Ink = 0x263339, Bark = 0x694636, Gold = 0xffce75, Foam = 0xafe2cc;
    private int R(int n) => rng.Next(n);
    private static int X(Street p) => p.X * Unit + 20;
    private static int Y(Street p) => p.Y * Unit + 20;
    private void Box(int x, int y, int w, int h, int c)
    {
        int end = Math.Min(Width, x + w);
        for (int j = Math.Max(0, y); j < Math.Min(Height, y + h); j++)
        for (int i = Math.Max(0, x); i < end; i++) {
            int at = (j * Width + i) * 3;
            pixels[at] = (byte)(c >> 16); pixels[at + 1] = (byte)(c >> 8); pixels[at + 2] = (byte)c;
        }
    }
    private void Spot(int x, int y, int a, int b, int c)
    {
        for (int v = -b; v <= b; v++)
        {
            int w = (int)(a * Math.Sqrt(1 - (double)(v * v) / (b * b)));
            Box(x - w, y + v, w * 2 + 1, 1, c);
        }
    }

    public BankArt(LifeSettings rules, DistrictScenery scene)
    {
        settings = rules; plan = new(rules.Layout); land = scene; rng = new(scene.Seed);
        (grass, shade, sun, deep, leaf, light) = rules.Season switch
        {
            LifeSeason.Winter => (0xc1d5d6, 0x94b6bf, 0xe7ece1, 0x274b51, 0x507879, 0xf1f4e8),
            LifeSeason.Autumn => (0xb3a052, 0x8d8248, 0xd2b666, 0x693f34, 0xc45d32, 0xffad48),
            LifeSeason.Summer => (0x7b9c4c, 0x5a813f, 0x96ae56, 0x174741, 0x327347, 0x80ab3f),
            _ => (0x94b65d, 0x779c51, 0xb5cc70, 0x1f5045, 0x418255, 0x91bf51)
        };
        if (rules.Ochre || (scene.Biome is 3 or 4 && rules.Season != LifeSeason.Winter))
            (grass, shade, sun) = (0xc69a5d, 0x9d764c, 0xe1b370);
    }

    public Image Paint(ResidentFrame view)
    {
        if (view.Inside)
        {
            if (view.Position == plan.Home) CottageRoom();
            else if (view.Position == plan.Shop) MarketRoom();
            else Room(view.LocalStock.Length > 0);
            return Image.CreateFromData(Width, Height, false, Image.Format.Rgb8, pixels);
        }
        Meadow();
        Roads();
        Water();
        Trees();
        Garden();
        Bridge();
        Cottage(X(plan.Home), Y(plan.Home), false);
        Cottage(X(plan.Shop), Y(plan.Shop), true);
        if (view.KnowsSite) Sanctuary(X(plan.Chamber), Y(plan.Chamber), view.SeesRuins);
        Lookout(X(plan.Lookout), Y(plan.Lookout));
        Villager(X(plan.Shop) - 16, Y(plan.Shop) - 5, Person.Tavi);
        Villager(X(plan.Landing) + 12, Y(plan.Landing) - 6, Person.Sen);
        Villager(X(plan.Orchard) + 15, Y(plan.Orchard) - 4, Person.Ivo);
        return Image.CreateFromData(Width, Height, false, Image.Format.Rgb8, pixels);
    }

    private void Meadow()
    {
        Box(0, 0, Width, Height, grass);
        for (int i = 0; i < 640; i++) {
            int x = R(Width), y = R(Height), c = R(3) switch { 0 => shade, 1 => sun, _ => grass };
            for (int j = 0; j < 8; j++) Spot(x + R(35), y + R(12), 5 + R(16), 2 + R(7), c);
        }
        for (int i = 0; i < 5100; i++) {
            int x = R(Width), y = R(Height);
            Box(x, y, 1 + R(4), 1, R(3) == 0 ? sun : shade);
            if (R(9) != 0) continue;
            Box(x + 1, y - 2, 1, 2, leaf); Box(x + 3, y - 1, 1, 2, leaf);
            if (R(3) == 0) Box(x, y - 3, 2, 2, R(2) == 0 ? 0xfff4cc : 0xff9962);
        }
    }

    private void Garden()
    {
        int farm = Y(plan.Garden) - 8;
        for (int j = 0; j < 7; j++)
        {
            Box(38, farm + j * 5, 65, 4, 0xa57343);
            for (int i = 40; i < 102; i += 4) {
                Box(i, farm + j * 5, 3, 3, deep);
                Box(i, farm + j * 5 - R(2), 3, 2, j % 3 == 0 ? Gold : light);
            }
        }
        Fence(33, farm - 2, 74); Fence(33, farm + 35, 74);
        for (int i = 0; i < 6; i++)
        {
            int x = 42 + i * 11;
            Box(x, farm + 9, 2, 9, deep);
            Spot(x - 2, farm + 13, 2, 1, light);
            Spot(x + 1, farm + 8, 4, 3, Gold);
            Spot(x + 1, farm + 8, 2, 2, Bark);
        }
        Spot(96, farm - 7, 4, 3, Brick); Spot(103, farm - 7, 4, 3, Brick);
        Box(98, farm - 8, 4, 4, 0xff6947);
        for (int j = 0; j < 10; j++) {
            Box(98 - j / 3, farm - 5 + j, 3, 1, 0xe53c2e);
            Box(101 + j / 3, farm - 5 + j, 3, 1, Brick);
        }
    }

    private void Fence(int x, int y, int length)
    {
        Box(x, y - 4, length, 3, Bark); Box(x, y - 4, length, 1, 0xe3ae67);
        for (int i = x; i <= x + length; i += 9)
        {
            Box(i, y - 7, 3, 9, Bark); Box(i, y - 7, 2, 6, 0xb27d4d); Box(i, y - 7, 3, 1, Gold);
        }
    }

    private int Lane(int x)
    {
        float t = Math.Clamp((x - 60) / 120f, 0, 1);
        float q = Math.Clamp((x - 180) / 47f, 0, 1);
        float a = Math.Clamp((x - 295) / 200f, 0, 1);
        return (int)(Y(plan.Home) + (Y(plan.Shop) - Y(plan.Home)) * t * t * (3 - 2 * t) +
            (Y(plan.Landing) - Y(plan.Shop)) * q + Math.Sin(x * .063) * 4 +
            a * (140 - Y(plan.Landing) + Math.Sin(x * .036) * 35));
    }

    private void Roads()
    {
        for (int x = 0; x < Width; x++)
        {
            int y = Lane(x), w = 7 + R(3);
            Box(x, y - w - 1, 1, 2 * w + 4, 0xb68f56);
            Box(x, y - w, 1, 2 * w, 0xe1bc7d);
            Box(x, y - 4 + R(4), 1, 4, 0xe9c889);
            for (int k = 0; k < 3; k++) Box(x, y - w + R(w * 2), 1, 1, R(2) == 0 ? 0xc49a61 : 0xffda94);
        }
        for (int y = 0; y < Height; y++) {
            int x = 353 + (int)(Math.Sin(y * .033) * 17);
            Box(x - 4, y, 9 + R(4), 1, 0xdebc7e);
            Box(x + R(8) - 2, y, 2, 1, 0xc29a62);
        }
    }

    private int River(int y) => 260 + (int)(Math.Sin((y - Y(plan.Landing)) * .046) * 5 + Math.Sin(y * .091) * 2);
    private void Water()
    {
        for (int y = 0; y < Height; y++) {
            int x = River(y), w = 15 + (int)(3 * Math.Sin(.09 * y)) + R(2);
            Box(x - w - 7, y, 2 * w + 15, 1, shade);
            Box(x - w - 4, y, 2 * w + 9, 1, 0xd4b06d);
            Box(x - w - 1, y, 2 * w + 2, 1, 0x724c3a);
            Box(x - w, y, 2 * w, 1, 0x74c1ac);
            Box(x - w + 2, y, 2 * w - 5, 1, 0x398d99);
            Box(x - w + 5, y, w + 3, 1, 0x276d83);
            if (R(3) == 0) Box(x - w + R(w * 2 - 6), y, R(6) + 2, 1, Foam);
            if (R(4) == 0) {
                int edge = x + (w + 4) * (R(2) == 0 ? 1 : -1);
                Spot(edge, y, 4, 2, 0x556662); Spot(edge - 1, y - 1, 3, 2, 0xadb09a);
                for (int i = 0; i < 5; i++) Box(edge + R(9) - 4, y - R(8), 1, 5, i % 2 == 0 ? deep : leaf);
            }
        }
    }

    private void Bridge()
    {
        int y = Y(plan.Landing);
        Box(228, y - 9, 65, 25, Ink);
        for (int x = 228; x <= 288; x += 5) {
            Box(x, y - 10, 4, 21, R(2) == 0 ? 0xbb7f4e : 0xd89958);
            Box(x, y - 10, 1, 21, 0xefbc79); Box(x + 2, y + 7, 1, 1, Bark);
        }
        Fence(228, y - 6, 65); Fence(228, y + 12, 65);
    }

    private void Trees()
    {
        var grove = new List<(int y, int x, int r)>();
        int density = Math.Clamp(land.Timber, 0, 100);
        for (int i = 0; i < 140 + density * 2; i++)
        {
            int x = R(Width), y = R(Height + 16), r = R(8) + 6;
            if (Math.Abs(x - 260) < 34 || Math.Abs(y - r - 5 - Lane(x)) < r + 13 ||
                Math.Abs(x - 353 - Math.Sin(y * .033) * 17) < 21 ||
                x is > 18 and < 124 && Math.Abs(y - Y(plan.Garden) - 10) < 39) continue;
            if (x > 394 && y < 110) continue;
            if (x > 25 && x < Width - 25 && y > 30 && y < Height - 10 && R(4) != 0) continue;
            grove.Add((y, x, r));
        }
        for (int j = 0; j < 3; j++)
        for (int i = 0; i < 4; i++) {
            int x = 399 + i * 31, y = 31 + 32 * j;
            if (y + 12 < Lane(x)) grove.Add((y, x, 10));
        }
        grove.Sort();
        foreach (var (y, x, r) in grove)
        {
            Spot(x + 4, y, r + 3, r / 2, shade);
            Box(x - 2, y - r, 5, r + 2, Bark);
            Box(x - 1, y - r, 1, r, 0xc08148);
            Spot(x, y - r - 4, r, r, deep);
            bool fruit = x >= 399 && y <= 95 && settings.Season is not LifeSeason.Winter;
            for (int j = 0; j < 14; j++)
            {
                int dx = R(r + 3) - r / 2 - 1, dy = R(r) - r / 2;
                int cy = y - r - 7 + dy;
                Spot(x + dx, cy, r / 2, r / 2, dx + dy < 0 ? leaf : deep);
                Spot(x + dx - 1, cy - 2, r / 3, r / 3, dx + dy < -2 ? light : leaf);
                if (fruit && j % 3 == 0) Box(x + dx, cy, 2, 2, 0xff7345);
            }
        }
    }

    private void Cottage(int x, int y, bool shop)
    {
        Spot(x + 4, y - 7, 28, 8, shade);
        Box(x - 20, y - 31, 41, 23, Ink);
        Box(x - 18, y - 26, 36, 16, 0xf6cf91);
        Box(x + 9, y - 26, 10, 16, 0xc18658);
        for (int k = -18; k <= 18; k += 9) Box(x + k, y - 25, 2, 16, Bark);
        Box(x - 5, y - 22, 10, 14, Bark); Box(x - 3, y - 21, 7, 13, Ink);
        Box(x - 7, y - 9, 14, 2, 0xd8c39a);
        for (int k = -13; k <= 13; k += 26) {
            Box(x + k - 3, y - 21, 7, 8, Bark); Box(x + k - 2, y - 20, 5, 6, Gold);
            Box(x + k, y - 20, 1, 6, Bark); Box(x + k - 2, y - 18, 5, 1, Bark);
        }
        Box(x + 9, y - 47, 6, 14, Bark); Box(x + 8, y - 48, 8, 3, Ink);
        for (int i = 0; i < 17; i++) {
            int w = 16 + i / 2;
            Box(x - w, y - 40 + i, w * 2 + 1, 1, Ink);
            int c = shop ? i % 4 == 0 ? 0x5da59b : 0x2c676e : i % 4 == 0 ? 0xee9053 : 0xaf4f37;
            if (i is > 0 and < 15) Box(x - w + 2, y - 40 + i, w * 2 - 3, 1, c);
        }
        if (shop) {
            for (int i = -4; i <= 4; i++) {
                int c = i % 2 == 0 ? 0xffebbb : 0xe35d43;
                Box(x + 5 * i - 2, y - 25, 5, 6, c); Spot(x + i * 5, y - 19, 2, 2, c);
            }
            for (int i = 0; i < 2; i++) {
                int bx = x + 10 + i * 10;
                Box(bx, y - 11, 10, 8, Bark); Box(bx + 1, y - 7, 8, 3, 0xc38245);
                for (int j = 0; j < 3; j++) Spot(bx + j * 3 + 2, y - 11, 1, 2, i == 0 ? Gold : 0xe95338);
            }
        } else Fence(x - 36, y - 5, 27);
    }

    private void Sanctuary(int x, int y, bool fallen)
    {
        for (int i = 0; i < 5; i++) Box(x - 22 + i, y - 4 - i * 3, 44 - 2 * i, 3, i % 2 == 0 ? 0x999383 : Ink);
        for (int k = -15; k <= 15; k += 30) {
            Box(x + k - 5, y - 32, 11, 21, 0x575655); Box(x + k - 4, y - 32, 6, 20, 0xb4b19d);
            Box(x + k - 6, y - 34, 13, 5, 0xe2d6b9);
        }
        if (fallen) for (int i = 0; i < 24; i++) Spot(x + R(24) - 12, y - R(16) - 6, 6, 4, i % 2 == 0 ? Ink : 0xb4b19d);
        else { Spot(x, y - 27, 11, 11, Ink); Box(x - 10, y - 27, 21, 16, Ink); }
    }

    private void Room(bool stock)
    {
        Box(0, 0, Width, Height, 0x15232d);
        Box(103, 30, 314, 219, 0x746655);
        for (int j = 0; j < 10; j++)
        for (int i = 0; i < 10; i++) Box(110 + i * 30, 42 + j * 20, 29, 19, R(2) == 0 ? 0x525457 : 0x474c52);
        for (int i = 0; i < 6; i++) {
            int x = 120 + i * 48;
            Box(x, 42, 40, 37, Bark);
            for (int j = 0; j < 3; j++) {
                Box(x + 3, 45 + j * 11, 34, 8, Ink);
                Box(x + 3, 53 + j * 11, 34, 2, 0xc08250);
            }
        }
        for (int i = 0; i < 145; i++) Box(175 + i / 4 + (int)(Math.Sin(i * .15) * 5), 94 + i, 3, 1, Ink);
        Spot(260, 103, 22, 7, Ink); Box(245, 92, 30, 10, 0xaba997);
        if (stock) { Spot(260, 90, 9, 6, Bark); Spot(260, 88, 7, 5, Gold); Box(258, 85, 3, 4, 0xfff6c9); }
    }
}
