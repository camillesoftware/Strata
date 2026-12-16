using Strata.Contracts;
using System.Globalization;
using static System.Math;

namespace Strata.Core;

public static class Geography
{
    public const double Rad = PI / 180;
    public static int Nearest(double n) => (int)Floor(n + 0.5);
    public static double Unit(double x) => Clamp(x, 0, 1);
    public static double Wrap(double lon) => ((lon + 180) % 360 + 360) % 360 - 180;
    public static Position Normalize(Position p)
    {
        if (!(Abs(p.Lat) <= 90 && Abs(p.Lon) <= 180)) throw new ArgumentOutOfRangeException(nameof(p));
        double lon = Fixed(p.Lon);
        return new(Fixed(p.Lat), lon == 180 ? -180 : lon);
    }

    // Number.toFixed(8) rounds the stored binary value. Multiplying it by
    // 10^8 first can turn a near tie into an exact tie. At eight decimal
    // places the only exactly halfway doubles are odd multiples of 1/512.
    private static double Fixed(double value)
    {
        if (Abs(value * 512 % 2) == 1) return Round(value, 8, MidpointRounding.AwayFromZero);
        return double.Parse(value.ToString("F8", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) + 0d;
    }

    public static string Coordinate(double normalized) =>
        normalized != 0 && Abs(normalized) < .000001
        ? normalized.ToString("0.#######e-0", CultureInfo.InvariantCulture)
        : normalized.ToString("0.########", CultureInfo.InvariantCulture);

    public static string Identity(uint seed, Position c) =>
        FormattableString.Invariant($"1/{seed}/{Coordinate(c.Lat)}/{Coordinate(c.Lon)}");

    public static Position Project(Position center, int column, int row) =>
        Project(center, column, row, Grid.Width, Grid.Rows);

    public static Position Project(Position center, int column, int row, int columns, int rows)
    {
        // One kilometre per cell on each axis. Negative indices are valid in the upstream buffer.
        double x = ((column + .5) / columns - .5) * columns / 6371;
        double y = (.5 - (row + .5) / rows) * rows / 6371;
        double a = Sqrt(x * x + y * y), h = a == 0 ? 1 : Sin(a) / a, k = Cos(a);
        double s = Sin(center.Lat * Rad), c = Cos(center.Lat * Rad);
        return new(Asin(Clamp(k * s + y * h * c, -1, 1)) / Rad, Wrap(center.Lon + Atan2(x * h, c * k - y * h * s) / Rad));
    }
}

// Preserve the exact 32-bit sequence consumed by planet.js.
public sealed class WorldRandom(uint seed)
{
    private uint state = seed;
    public double Next()
    {
        unchecked
        {
            uint s = state += 0x6d2b79f5u;
            uint v = (s ^ s >> 15) * (s | 1);
            v ^= v + (v ^ v >> 7) * (v | 61);
            return (v ^ v >> 14) / 4294967296.0;
        }
    }
}
