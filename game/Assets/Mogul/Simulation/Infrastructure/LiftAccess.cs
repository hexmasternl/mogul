using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Infrastructure
{
    /// <summary>
    /// The Lift access item of the Services checklist (game-play-parking-roads-shuttle design D8): the share of beds and
    /// parking spaces within 300 m (straight line) of a lift base, or within 150 m of a stop on a shuttle line that also
    /// stops within 150 m of a lift base, times 100. Null (left out of the checklist) with no beds and no spaces.
    /// </summary>
    public static class LiftAccess
    {
        public static float? Percent(IReadOnlyList<float2> liftBases, IReadOnlyList<IReadOnlyList<float2>> lineStops,
            IReadOnlyList<(float2 At, int Count)> homes)
        {
            bool NearBase(float2 p, float within)
            {
                foreach (var b in liftBases)
                {
                    if (math.distance(p, b) <= within)
                    {
                        return true;
                    }
                }

                return false;
            }

            var linked = new List<float2>();
            foreach (var stops in lineStops)
            {
                var reaches = false;
                foreach (var s in stops)
                {
                    reaches |= NearBase(s, InfrastructureTuning.StopWalkM);
                }

                if (reaches)
                {
                    linked.AddRange(stops);
                }
            }

            long all = 0, near = 0;
            foreach (var (at, count) in homes)
            {
                all += count;
                var ok = NearBase(at, InfrastructureTuning.LiftAccessM);
                foreach (var s in linked)
                {
                    ok |= math.distance(at, s) <= InfrastructureTuning.StopWalkM;
                }

                near += ok ? count : 0;
            }

            return all == 0 ? (float?)null : 100f * near / all;
        }
    }
}
