using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>One drawn visitor as the picker sees them: id, the body centre on screen (px, origin bottom left) and its depth from the camera.</summary>
    public readonly struct PickCandidate
    {
        public PickCandidate(int id, float2 screen, float depth)
        {
            Id = id;
            Screen = screen;
            Depth = depth;
        }

        public int Id { get; }
        public float2 Screen { get; }
        public float Depth { get; }
    }

    /// <summary>
    /// Choosing a visitor from a tap (visitor-inspection "Selecting a visitor", design §5): visitors are GPU-instanced
    /// and have no colliders, so the presentation projects every drawn visitor and this picks among them. A visitor
    /// qualifies when the tap lies within the square of <c>2 × halfSize</c> px around their body; the nearest to the
    /// tap wins, ties by nearer to the camera, then by lower id.
    /// </summary>
    public static class VisitorPicking
    {
        /// <summary>The half size of the 44×44 px target at the reference UI scale (px).</summary>
        public const float HalfTargetPx = 22f;

        /// <summary>The half size at <paramref name="screenHeight"/>: 22 px at 720 px high or lower, scaled up like the UI above that.</summary>
        public static float HalfTarget(float screenHeight) => HalfTargetPx * math.max(1f, screenHeight / 720f);

        /// <summary>The id of the visitor picked by a tap at <paramref name="tap"/>; 0 when none qualifies.</summary>
        public static int Pick(IReadOnlyList<PickCandidate> candidates, float2 tap, float halfSize)
        {
            var best = 0;
            var bestDistance = float.MaxValue;
            var bestDepth = float.MaxValue;
            for (var i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                var d = c.Screen - tap;
                if (math.abs(d.x) > halfSize || math.abs(d.y) > halfSize)
                {
                    continue;
                }

                var distance = math.length(d);
                var better = best == 0 || distance < bestDistance
                             || (distance == bestDistance && (c.Depth < bestDepth || (c.Depth == bestDepth && c.Id < best)));
                if (better)
                {
                    best = c.Id;
                    bestDistance = distance;
                    bestDepth = c.Depth;
                }
            }

            return best;
        }
    }
}
