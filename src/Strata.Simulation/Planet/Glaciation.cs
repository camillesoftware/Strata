using Strata.Contracts;
using static System.Math;
using static Strata.Core.Geography;

namespace Strata.Simulation;

internal sealed partial class Watershed
{
    // One colder epoch. Snow converges down the pre-erosion drainage network.
    // Ice is a proxy for cumulative glacial work, separate from annual runoff.
    private void Glaciate(Geology geo)
    {
        var (down, _, surface, order) = Drain();
        var ice = new double[N];
        for (int k = N - 1; k >= 0; k--)
        {
            int i = order[k], j = down[i];
            if (j < 0) continue;
            double summer = (temp[i] + range[i]) / 10d;
            double snow = rain[i] * Unit((7 - summer) / 6);
            double flux = Max(0, ice[i] + snow - Max(0, summer - 5) * 350);
            if (flux < 1) continue;
            ice[j] += flux * .88;
            double fall = Max(0, surface[i] - surface[j]);
            double work = Log(1 + flux / 650) * Min(48, fall * .32) * (.6 + Softness[rock[i]]);
            int scour = Min(210, Nearest(work));
            if (scour < 3) continue;
            geo.IceCut[i] = Max(geo.IceCut[i], scour);
            // Abrade both valley walls toward a wider trough, leaving high walls intact.
            foreach (int delta in Offsets)
            {
                int b = i + delta, rise = height[b] - height[i];
                if (rise < 0 || rise > 260) continue;
                geo.IceCut[b] = Max(geo.IceCut[b], Min(scour, Nearest((rise + scour) * .55)));
            }
            if (temp[j] + range[j] > 50 && height[j] > 0 && fall < 80)
                geo.Till[j] = Min(24, geo.Till[j] + Max(1, scour / 4));
        }

        // Allow a submerged trough only where it connects to the ocean.
        // Inland depressions remain available to the freshwater lake solver.
        for (int k = 0; k < N; k++)
        {
            int i = order[k], j = down[i];
            if (height[i] <= 0) continue;
            int floor = j >= 0 && height[j] <= 0 ? -160 : 1;
            int loss = geo.IceCut[i] = Min(geo.IceCut[i], height[i] - floor);
            height[i] += geo.Till[i] - loss;
            temp[i] += Nearest(.058 * (loss - geo.Till[i]));
            if (height[i] <= 0) runoff[i] = geo.RangeAgeMa[i] = 0;
            else if (loss > 0 || geo.Till[i] > 0)
                runoff[i] = Runoff(rain[i], temp[i] / 10d, rock[i]);
        }
    }
}
