using Strata.Contracts;
using Strata.Core;
using static System.Math;
using static Strata.Core.Geography;

namespace Strata.Simulation;

// Field-by-field v1 compatibility with planet.js. The permutation, draw order,
// interpolation and shore quantile are all part of the saved world's identity.
public sealed class Planet
{
    private readonly int[] p = new int[4096];
    private readonly Body[] cores, plates, ancient;
    private readonly double shore;
    private readonly uint seed;
    private readonly record struct Vec(double X, double Y, double Z);
    private readonly record struct Pair(double Distance, int Type, double Strength);
    private sealed class Body(Vec position, Vec spin, double bias)
    {
        public readonly Vec Point = position, Spin = spin;
        public double Size;
        public Pair[] Pairs = [];
        public double Score(double x, double y, double z) => Point.X * x + Point.Y * y + Point.Z * z + bias;
    }
    internal TerrainRules Rules { get; }
    public Planet(uint seed, TerrainRules? rules = null)
    {
        Rules = rules ?? new TerrainRules();
        this.seed = seed;
        var rng = new WorldRandom(seed);
        for (int i = 0; i < 2048; i++)
        {
            int j = (int)(rng.Next() * (i + 1));
            p[i] = p[j]; p[j] = i;
        }
        Array.Copy(p, 0, p, 2048, 2048);
        cores = Centers(rng, 5 + (int)(rng.Next() * 4));
        foreach (var core in cores) core.Size = .84 + .36 * rng.Next();
        plates = Plates(rng, 10 + (int)(rng.Next() * 7));
        ancient = Plates(rng, 12);
        double[] samples = new double[8192];
        for (int i = 0; i < samples.Length; i++)
        {
            double z = (i + .5) / 4096 - 1, r = Sqrt(1 - z * z), a = i * 2.399963229728653;
            samples[i] = Crust(r * Cos(a), r * Sin(a), z).Field;
        }
        Array.Sort(samples);
        shore = samples[(int)(.67 * samples.Length)];
    }

    static double Mix(double a, double b, double t) => a + (b - a) * t;
    static double Smooth(double t) => t * t * (3 - 2 * t);
    static double Gradient(int h, double x, double y, double z)
    {
        h &= 15;
        double a = h < 8 ? x : y, b = h < 4 ? y : h is 12 or 14 ? x : z;
        return ((h & 1) != 0 ? -a : a) + ((h & 2) != 0 ? -b : b);
    }
    double Noise(double a, double b, double c, double f)
    {
        double x = a * f + 117.63, y = b * f + 75.23, z = c * f + 12.97;
        int ix = (int)Floor(x), iy = (int)Floor(y), iz = (int)Floor(z);
        double u = x - ix, v = y - iy, w = z - iz, U = Smooth(u), V = Smooth(v), W = Smooth(w);
        int l = p[ix & 2047] + (iy & 2047), r = p[(ix & 2047) + 1] + (iy & 2047);
        int A = p[l] + (iz & 2047), B = p[r] + (iz & 2047), C = p[l + 1] + (iz & 2047), D = p[r + 1] + (iz & 2047);
        return Mix(
            Mix(Mix(Gradient(p[A], u, v, w), Gradient(p[B], u - 1, v, w), U),
                Mix(Gradient(p[C], u, v - 1, w), Gradient(p[D], u - 1, v - 1, w), U), V),
            Mix(Mix(Gradient(p[A + 1], u, v, w - 1), Gradient(p[B + 1], u - 1, v, w - 1), U),
                Mix(Gradient(p[C + 1], u, v - 1, w - 1), Gradient(p[D + 1], u - 1, v - 1, w - 1), U), V), W);
    }
    static Vec Direction(WorldRandom rng)
    {
        double z = rng.Next() * 2 - 1, r = Sqrt(1 - z * z), a = rng.Next() * 2 * PI;
        return new(r * Cos(a), r * Sin(a), z);
    }
    static Body[] Centers(WorldRandom rng, int count)
    {
        var list = new List<Body>();
        for (int i = 0; i < count; i++)
        {
            Vec best = default;
            double score = double.NegativeInfinity;
            for (int j = 0; j < 16; j++)
            {
                var v = Direction(rng);
                double gap = 2;
                foreach (var item in list)
                {
                    var q = item.Point;
                    gap = Min(gap, 1 - v.X * q.X - v.Y * q.Y - v.Z * q.Z);
                }
                if (gap > score) { score = gap; best = v; }
            }
            list.Add(new(best, Direction(rng), rng.Next() * .08));
        }
        return list.ToArray();
    }
    static Body[] Plates(WorldRandom rng, int count)
    {
        var items = Centers(rng, count);
        foreach (var plate in items)
        {
            plate.Pairs = new Pair[count];
            for (int j = 0; j < count; j++)
            {
                var other = items[j];
                if (plate == other) continue;
                Vec a = plate.Point, b = other.Point;
                double dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z;
                double d = Sqrt(dx * dx + dy * dy + dz * dz);
                double speed = ((plate.Spin.X - other.Spin.X) * (a.Y * b.Z - a.Z * b.Y)
                    + (plate.Spin.Y - other.Spin.Y) * (a.Z * b.X - a.X * b.Z)
                    + (plate.Spin.Z - other.Spin.Z) * (a.X * b.Y - a.Y * b.X)) / d;
                plate.Pairs[j] = new(d, speed > .23 ? 1 : speed < -.23 ? 2 : 3, Clamp(Abs(speed), .48, 1.3));
            }
        }
        return items;
    }
    static (double Fold, double Rift, double Fault, double Arc) Boundary(Body[] items, double x, double y, double z, bool old)
    {
        double first = double.NegativeInfinity;
        Span<double> scores = stackalloc double[items.Length];
        for (int i = 0; i < items.Length; i++) first = Max(first, scores[i] = items[i].Score(x, y, z));
        double fold = 0, rift = 0, fault = 0, arc = 0;
        for (int i = 0; i < items.Length; i++)
        {
            double u = first - scores[i];
            if (u > .25) continue;
            for (int j = i + 1; j < items.Length; j++)
            {
                var pair = items[i].Pairs[j];
                if (old && pair.Type != 1) continue;
                double v = first - scores[j], d = Max(u, v) / pair.Distance;
                if (d > .125) continue;
                if (pair.Type == 1)
                {
                    fold = Max(fold, Pow(Unit(1 - d / .125), 2) * (old ? 1 : pair.Strength));
                    double offset = (v - u) / pair.Distance;
                    arc = Max(arc, Pow(Unit(1 - Abs(offset - .039) / .035), 2) * Unit(1 - u / (pair.Distance * .045)));
                }
                else if (pair.Type == 2) rift = Max(rift, Pow(Unit(1 - d / .049), 2));
                else fault = Max(fault, Unit(1 - d / .027));
            }
        }
        return (fold, rift, fault, arc);
    }
    (double Field, double Dx, double Dy, double Dz) Crust(double x, double y, double z)
    {
        double dx = .34 * Noise(x, y, z, 3.4) + .13 * Noise(x, y, z, 8.2);
        double dy = .34 * Noise(y, z, x, 3.4) + .13 * Noise(y, z, x, 8.2);
        double dz = .34 * Noise(z, x, y, 3.4) + .13 * Noise(z, x, y, 8.2);
        double best = double.PositiveInfinity;
        foreach (var core in cores)
        {
            double a = x + dx - core.Point.X, b = y + dy - core.Point.Y, d = z + dz - core.Point.Z;
            double stretch = a * core.Spin.X + b * core.Spin.Y + d * core.Spin.Z;
            best = Min(best, (a * a + b * b + d * d + stretch * stretch * 1.65) / (core.Size * core.Size));
        }
        double coast = .24 * Noise(x, y, z, 5.3) + .11 * Noise(x, y, z, 12.1) + .06 * Noise(x, y, z, 25)
            + .032 * Noise(x, y, z, 53) + .017 * Noise(x, y, z, 110) + .009 * Noise(x, y, z, 225);
        return (coast - Sqrt(best), dx, dy, dz);
    }
    public readonly record struct Point(int Height, int Rock, int Setting, int Cover, int Basement,
        int Fracture, int Intrusion, int Prospect, int RangeAgeMa = 0);
    public Point Sample(Position pos)
    {
        double l = Wrap(pos.Lon) * Rad, t = Clamp(pos.Lat, -90, 90) * Rad;
        double r = Abs(pos.Lat) >= 90 ? 0 : Cos(t), x = r * Cos(l), y = r * Sin(l), z = Sin(t);
        var c = Crust(x, y, z);
        double X = x + c.Dx * .52 + .04 * Noise(x, y, z, 19), Y = y + c.Dy * .52 + .04 * Noise(y, z, x, 19), Z = z + c.Dz * .52 + .04 * Noise(z, x, y, 19);
        var (fold, rift, fault, arc) = Boundary(plates, X, Y, Z, false);
        fault *= Rules.Factor(TerrainField.Faults);
        double remnant = Boundary(ancient, X, Y, Z, true).Fold;
        double land = c.Field - shore - .25 * (Rules.Factor(TerrainField.Separation) - 1);
        double shelf = Smooth(Unit((land + .15) / .16));
        double broad = Noise(y, x, z, 7.6), beds = Noise(z, y, x, 15.3) + Noise(x, z, y, 38) * .54;
        double basin = Unit(.46 - broad * 1.6 - .45 * beds - remnant - fold);
        // Model time since the last uplift independently of the simulation calendar.
        // Active folds can rejuvenate an older belt. Avoid a step at the map legend boundary.
        double epoch = Rules.Evolved ? Unit(.5 + Noise(z, x, y, 9)) : 0;
        int young = Nearest(5 + 60 * epoch), old = Nearest(180 + 520 * epoch);
        double wear = Rules.Evolved ? Unit(remnant * 5) * (1 - Unit(fold * 5)) * old / 700d : 0;
        double grain = 0, ridge = 0, amp = 1;
        for (double f = 18; f < 24576; f *= 2.07)
        {
            double n = Noise(x, y, z, f);
            double detail = amp * (1 - wear * .96 * Unit((f - 35) / 160));
            grain += detail * n; ridge += detail * (.32 - Abs(n)); amp *= .62;
        }
        double mass = fold * 3600 + remnant * 1850 * (1 - .38 * wear) + fault * 460;
        double uplift = mass * Clamp(.72 + ridge * 1.38 + grain * .21, .05, 1.85);
        double volcano = arc * Unit(.45 + Noise(x, z, y, 58) * 2.6 + grain * .8) * 4900;
        double elevation = Mix(-4450 + grain * 880 + rift * 2250 - fold * 3400,
            65 + Min(land, .36) * 1770 + broad * 440 + grain * (510 - 305 * basin) + uplift - rift * 790 - basin * 150, shelf) + volcano;
        elevation = elevation * Rules.Factor(TerrainField.Relief) - Rules[TerrainField.Sea];
        int height = Nearest(elevation > 6000 ? 6000 + 2900 * Tanh((elevation - 6000) / 2900) : elevation);
        int setting = volcano > 670 ? 6 : shelf < .45 || height < -250 ? (fold > .32 ? 7 : rift > .22 ? 8 : 0) :
            fold > .2 ? 3 : rift > .14 ? 5 : fault > .48 ? 10 : remnant > .14 ? 4 : height <= 0 ? 1 : basin > .54 ? 9 : 2;
        double local = Noise(x, z, y, 94) + .57 * Noise(y, x, z, 210) + .29 * Noise(z, x, y, 480) + .15 * Noise(x, y, z, 975);
        double banding = Sin(49 * beds + 2.8 * local + grain) * Unit(mass / 1300);
        double cover = basin * 1450 + 340 + beds * 630 + grain * 120 - mass * .81 - rift * 310 + local * 293 + 105 * banding;
        cover *= Rules.Factor(TerrainField.Rock);
        double intrusion = local + .48 * grain + arc;
        int basement = intrusion > .55 ? 1 : mass > 980 ? (beds + banding * .18 + local * .29 > 0 ? 6 : 2) : broad + .28 * local > .08 ? 1 : 2;
        int rock = setting == 6 ? 7 : shelf < .45 || rift > .51 + .23 * local ? 0 : cover <= 0 ? basement :
            cover < 380 ? 3 : cover < 865 ? 4 : cover < 1180 ? 5 : 3;
        bool sediment = rock is >= 3 and <= 5;
        double prospect = Noise(z, x, y, 420) + .62 * Noise(x, y, z, 1290) + .34 * Noise(y, z, x, 2600);
        return new(height, rock, setting, sediment ? Max(1, Nearest(cover)) : 0, sediment ? basement : rock,
            Nearest(Unit(.6 * fold + .6 * rift + fault + .35 * remnant + .55 * arc) * 100),
            Nearest(Unit(.5 + intrusion * .6) * 100), Nearest(Unit(.5 + prospect * .58) * 100),
            !Rules.Evolved || height <= 0 ? 0 : setting switch { 3 => young, 4 => old, _ => 0 });
    }

    public Position Example(int setting)
    {
        if (setting is < 0 or > 10) throw new ArgumentOutOfRangeException(nameof(setting));
        var rng = new WorldRandom(seed ^ 0xc8ef37d);
        for (int i = 0; i < 9000; i++)
        {
            var v = Direction(rng);
            var pos = new Position(Asin(v.Z) / Rad, Atan2(v.Y, v.X) / Rad);
            var point = Sample(pos);
            if (point.Setting == setting && (point.Height > 0 || setting is 0 or 1 or 7 or 8))
                return Normalize(pos);
        }
        throw new ArgumentException("No example for this geological setting on the selected planet.");
    }
}
