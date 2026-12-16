using System;

internal sealed partial class BankArt
{
    private const int Cream = 0xffedc4, Chestnut = 0x915035, Rust = 0xbf5937, Pine = 0x276162,
        Copper = 0xe19951, Brick = 0x983c36, Timber = 0x482e33;
    private enum Person { Mira, Tavi, Sen, Ivo }

    // The coordinates describe the middle of each figure, including hats.
    private void Villager(int x, int y, Person person)
    {
        var (coat, trim, hair, face) = person switch
        {
            Person.Mira => (0xbd4245, 0xff9566, 0x623d41, 0xf2a874),
            Person.Tavi => (0x7f4975, 0xd28ba2, 0x392f3a, 0xc67b52),
            Person.Sen => (0x405d99, 0x96c7de, 0xefe0c6, 0xe3a374),
            _ => (0x2d7252, 0xb4d55b, 0x923c28, 0xe8a36b)
        };
        Spot(x, y + 12, 8, 2, Ink);
        Box(x - 5, y + 7, 4, 6, Ink); Box(x + 1, y + 7, 4, 6, Ink);
        Box(x - 7, y - 3, 14, 13, Ink); Box(x - 6, y - 2, 12, 10, coat);
        Box(x - 4, y - 1, 2, 8, trim); Box(x - 5, y + 4, 10, 2, Bark);
        Box(x - 1, y + 4, 3, 2, Gold);
        Box(x - 7, y + 4, 3, 3, face); Box(x + 4, y + 4, 3, 3, face);
        Box(x - 6, y - 3, 12, 3, trim); Box(x - 4, y - 2, 8, 1, Cream);
        Box(x - 7, y - 12, 14, 9, Ink); Box(x - 5, y - 14, 10, 2, Ink);
        Box(x - 6, y - 11, 12, 7, hair); Box(x - 4, y - 13, 8, 3, hair);
        Box(x - 5, y - 9, 10, 6, face); Box(x - 4, y - 8, 2, 2, Ink); Box(x + 2, y - 8, 2, 2, Ink);
        Box(x - 1, y - 5, 3, 1, Chestnut);
        if (person == Person.Sen)
        {
            Box(x - 5, y - 5, 10, 4, hair); Box(x - 3, y - 2, 6, 2, hair);
            Box(x - 1, y - 4, 3, 1, Chestnut);
        }
        else if (person == Person.Mira)
        {
            Spot(x + 4, y - 14, 4, 3, hair); Box(x + 2, y - 12, 5, 2, Gold);
            Box(x - 4, y + 1, 8, 7, Cream); Box(x - 3, y + 4, 6, 2, Copper);
        }
        else
        {
            Box(x - 7, y - 13, 14, 4, coat); Box(x - 6, y - 12, 12, 2, trim);
            if (person == Person.Ivo)
            {
                Box(x - 10, y - 12, 20, 3, Bark); Box(x - 9, y - 12, 18, 2, Gold);
                Box(x - 5, y - 16, 10, 4, Gold); Box(x - 5, y - 14, 10, 2, Rust);
            }
        }
        // A small three-dot speech bubble, with a silhouette distinct from the player's arrow.
        Box(x - 8, y - 29, 16, 9, Ink); Box(x - 6, y - 30, 12, 11, Ink);
        Box(x - 7, y - 28, 14, 7, Cream); Box(x - 5, y - 29, 10, 9, Cream);
        Box(x - 3, y - 20, 3, 3, Cream);
        for (int i = -5; i <= 3; i += 4) Box(x + i, y - 25, 2, 2, Ink);
    }

    private void Lookout(int x, int y)
    {
        Spot(x + 3, y + 1, 22, 5, shade);
        for (int side = -1; side <= 1; side += 2)
        {
            int post = x + side * 14;
            Box(post - 2, y - 33, 5, 35, Timber);
            Box(post - 1, y - 33, 2, 33, Copper);
            for (int i = 0; i < 27; i++) Box(post - side * i, y - 26 + i, 2, 4, Bark);
        }
        Box(x - 19, y - 29, 39, 5, Timber); Fence(x - 18, y - 29, 36);
        Box(x + 12, y - 55, 2, 24, Bark);
        for (int i = 0; i < 12; i++) Box(x + 14 + i, y - 54 + i / 3, 1, 8 - 2 * (i / 3), Brick);
        Box(x + 15, y - 52, 4, 2, Gold);
        Box(x - 9, y - 26, 2, 27, Bark); Box(x + 4, y - 26, 2, 27, Bark);
        for (int j = 0; j < 6; j++) {
            Box(x - 10, y - 26 + j * 5, 17, 3, Bark);
            Box(x - 9, y - 26 + j * 5, 15, 2, Gold);
        }
    }

    private void Floor(bool shop)
    {
        Box(0, 0, Width, Height, 0x13212b);
        Box(54, 16, 412, 250, 0x0c1720);
        Box(60, 10, 400, 248, Timber);
        Box(67, 17, 386, 232, shop ? Pine : 0xd59057);
        for (int x = 71; x < 450; x += 21)
        {
            Box(x, 20, 4, 59, Timber); Box(x, 20, 1, 58, Copper);
        }
        for (int row = 0; row < 15; row++)
        {
            int y = 78 + row * 11;
            Box(72, y, 376, 11, Timber);
            for (int x = 72; x < 448; )
            {
                int w = Math.Min(448 - x, 40 + R(65));
                int board = shop ? R(2) == 1 ? 0x957458 : 0x876453 : R(2) == 1 ? 0xbb7448 : 0xad603c;
                Box(x, y, w - 1, 10, board); Box(x, y, w - 1, 1, shop ? 0xc49866 : Copper);
                if (w > 11) {
                    Box(x + 3, y + 4, 2, 2, Bark);
                    Box(x + R(w - 10), y + 7, 8, 1, Bark);
                }
                x += w;
            }
        }
        Box(72, 73, 376, 6, Timber);
        Box(72, 74, 376, 2, Copper);
        for (int x = 68; x <= 444; x += 376)
        {
            Box(x, 16, 8, 232, Bark); Box(x, 16, 2, 232, Copper);
        }
        Box(235, 220, 50, 40, Timber);
        for (int y = 221; y < 260; y += 8) {
            Box(237, y, 46, 6, Chestnut); Box(237, y, 46, 2, Gold);
        }
        for (int j = -7; j <= 7; j++) Box(259 + j, 246 - Math.Abs(j), 3, 3, Cream);
    }

    private void Window(int x)
    {
        Box(x - 25, 23, 50, 44, Timber); Box(x - 22, 25, 44, 39, 0x9ddcda);
        Box(x - 22, 44, 44, 20, sun);
        for (int i = -17; i <= 18; i += 7) Spot(x + i, 49, 4, R(8) + 4, leaf);
        Box(x - 2, 24, 4, 40, Bark); Box(x - 22, 40, 44, 3, Bark);
        Box(x - 27, 63, 54, 5, Chestnut); Box(x - 27, 63, 54, 2, Cream);
        for (int j = 0; j < 9; j++) {
            Box(x - 29 + j, 24, 1, 45 - j * 2, j % 3 == 0 ? Rust : Brick);
            Box(x + 29 - j, 24, 1, 45 - j * 2, j % 3 == 0 ? Rust : Brick);
        }
    }

    private void Carpet(int x, int y, int w, int h, int color, int trim)
    {
        for (int j = 2; j < h; j += 4) Box(x - 4, y + j, w + 8, 2, Cream);
        Box(x, y, w, h, color);
        Box(x + 3, y + 3, w - 6, h - 6, trim);
        Box(x + 5, y + 5, w - 10, h - 10, color);
        for (int i = 12; i < w - 8; i += 12)
        for (int j = -3; j <= 3; j++)
        {
            Box(x + i + j, y + 8 + Math.Abs(j), 1, 7 - 2 * Math.Abs(j), trim);
            Box(x + i + j, y + h - 15 + Math.Abs(j), 1, 7 - 2 * Math.Abs(j), trim);
        }
    }

    private void Table(int x, int y, int w)
    {
        for (int i = x + 3; i < x + w; i += w - 11)
        {
            Box(i, y + 12, 6, 26, Timber); Box(i + 1, y + 12, 2, 23, Chestnut);
        }
        Box(x, y, w, 25, Timber); Box(x + 1, y + 1, w - 2, 19, Chestnut);
        for (int j = 0; j < 3; j++) Box(x + 2, y + 1 + j * 6, w - 4, 5, Copper);
    }

    private void Chest(int x, int y)
    {
        Box(x - 24, y - 16, 48, 31, Timber); Box(x - 22, y - 14, 44, 26, Chestnut);
        Box(x - 22, y - 12, 44, 5, Copper); Box(x - 22, y - 3, 44, 3, Timber);
        for (int i = -17; i <= 17; i += 34) Box(x + i - 2, y - 14, 4, 27, Ink);
        Box(x - 5, y - 5, 10, 9, Gold); Box(x - 1, y - 3, 2, 5, Ink);
    }

    private void CottageRoom()
    {
        Floor(false);
        Window(126); Window(390);
        Carpet(202, 109, 117, 105, Brick, Gold);

        // Brick chimney, stone hearth and logs.
        Box(216, 17, 88, 63, Timber);
        for (int j = 0; j < 7; j++)
        for (int i = 0; i < 5; i++) Box(218 + i * 17, 18 + j * 9, 16, 8, R(2) == 0 ? Rust : Brick);
        Box(210, 36, 100, 6, Bark); Box(210, 36, 100, 2, Gold);
        Spot(260, 62, 27, 19, Ink); Box(233, 59, 55, 22, Ink);
        Box(218, 78, 84, 10, 0x645354); Box(218, 78, 84, 3, 0xcbbba4);
        for (int i = -17; i <= 17; i += 6)
        {
            Spot(260 + i, 67, 5, R(8) + 6, Rust); Spot(260 + i, 70, 3, R(6) + 4, Gold);
        }
        Box(238, 74, 43, 4, Chestnut);

        // Bedstead and quilt.
        Box(89, 89, 70, 82, Timber); Box(94, 95, 60, 65, Cream);
        Box(101, 98, 46, 14, 0xd6ab87); Box(102, 97, 44, 12, 0xfff8dc);
        Box(93, 115, 62, 44, Pine);
        for (int i = 0; i < 6; i++)
        for (int j = 0; j < 4; j++) if ((i + j) % 2 == 0) Box(94 + i * 10, 117 + j * 10, 10, 10, 0x55978d);
        Box(90, 158, 68, 5, Copper);

        Table(147, 165, 72);
        Spot(173, 175, 12, 6, Bark); Spot(173, 173, 11, 5, Cream); Spot(173, 172, 8, 3, Rust);
        Box(202, 159, 5, 14, Cream); Spot(204, 156, 3, 5, Gold);
        Chest(371, 192);
        Villager(316, 123, Person.Mira);
    }

    private void MarketRoom()
    {
        Floor(true);
        Window(260);
        Carpet(223, 92, 74, 124, Pine, Foam);
        for (int x = 87; x <= 309; x += 222)
        {
            Box(x, 22, 124, 65, Timber);
            for (int j = 0; j < 3; j++)
            {
                int y = 23 + j * 21;
                Box(x + 3, y, 118, 17, Ink); Box(x, y + 17, 124, 2, Copper);
                for (int i = x + 11; i < x + 118; i += 15)
                {
                    int c = R(4) switch { 0 => Rust, 1 => Foam, 2 => Gold, _ => 0xa75465 };
                    int h = 9 + R(7);
                    Box(i - 3, y + 17 - h, 6, h, c);
                    Box(i - 5, y + 20 - h, 10, h - 3, c);
                    Box(i - 4, y + 11, 8, 3, Cream);
                }
            }
        }

        // The desk still has writing tools when the records have gone.
        Table(116, 128, 112);
        Spot(198, 140, 7, 4, Ink); Box(193, 131, 10, 9, Ink);
        for (int i = 0; i < 21; i++)
        {
            Box(198 + i / 2, 134 - i, 2, 1, Gold);
            if (i > 4) Box(200 + i / 2, 134 - i, 6 - i / 4, 1, Cream);
        }
        Box(145, 109, 4, 30, Gold); Box(125, 113, 44, 2, Gold);
        for (int j = 130; j < 170; j += 33)
        {
            Box(j, 114, 1, 14, Gold); Spot(j, 128, 8, 3, Gold);
        }
        Villager(316, 123, Person.Tavi);
        Table(303, 136, 104);
        for (int j = 0; j < 2; j++)
        for (int i = 0; i < 4; i++)
        {
            int x = 318 + i * 20, y = 139 + j * 7;
            Spot(x, y, 8, 4, j == 0 ? Rust : Cream); Spot(x - 4, y - 1, 3, 1, Gold);
        }
        Chest(390, 184); Chest(153, 198);
    }
}
