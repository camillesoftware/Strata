using Strata.Contracts;

namespace Strata.Diagnostics;

public static class WaterBudget
{
    public static long Check(Grid d)
    {
        long[] incoming = new long[d.Length];
        long input = 0, output = 0;
        for (int i = 0; i < d.Length; i++)
        {
            int j = d.Down[i];
            if (j < -2 || j >= d.Length || j == i || (j == -1) != (d.Height[i] <= 0) ||
               d.Runoff[i] < 0 || d.Flow[i] < 0 || d.Inflow[i] < 0 ||
               j >= 0 && (Math.Abs(i % d.Columns - j % d.Columns) > 1 || Math.Abs(i / d.Columns - j / d.Columns) > 1 || d.Surface[j] > d.Surface[i]))
                throw new InvalidDataException($"Invalid drainage at {i}.");
            input += (long)d.Runoff[i] + d.Inflow[i];
            if (j < 0) output += d.Flow[i];
            else incoming[j] += d.Flow[i];
        }
        for (int i = 0; i < d.Length; i++)
            if (incoming[i] + d.Runoff[i] + d.Inflow[i] != d.Flow[i]) throw new InvalidDataException($"Flow mismatch at {i}.");
        if (input != output) throw new InvalidDataException("Water budget mismatch.");
        return input;
    }
}
