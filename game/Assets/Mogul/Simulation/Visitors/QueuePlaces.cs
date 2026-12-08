using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Where queued visitors stand (game-play-lift-queues design §2, lift-queues spec): lanes across the lift's axis in
    /// front of the base station's loading point, places 1.2 m apart and lanes 1.5 m apart, snaking (boustrophedon) back
    /// away from the loading point. The first place is one spacing behind the loading point and the first lane runs to
    /// the lift's right, so the queue's front is nearest the loading point. Places beyond the lift type's queue area
    /// continue in one line straight back from the area's entrance (its last place).
    /// </summary>
    public static class QueuePlaces
    {
        /// <summary>The map position (x, z) of queue index <paramref name="index"/> (0 = the front) at <paramref name="lift"/>.</summary>
        public static float2 Position(in NetworkLift lift, int index, VisitorTuning tuning)
        {
            var axis = lift.Exit - lift.Entrance;
            var length = math.length(axis);
            var up = length > 1e-3f ? axis / length : new float2(0f, 1f);
            var back = -up;
            var side = new float2(up.y, -up.x);
            var lanePlaces = math.max(1, tuning.QueueLanePlaces);
            var spacing = tuning.QueuePlaceSpacing > 0f ? tuning.QueuePlaceSpacing : 1.2f;
            var laneSpacing = tuning.QueueLaneSpacing > 0f ? tuning.QueueLaneSpacing : 1.5f;
            var area = math.max(1, tuning.QueueAreaPlaces(lift.Kind));
            var front = lift.Entrance + back * spacing;

            float2 InArea(int i)
            {
                var lane = i / lanePlaces;
                var j = i % lanePlaces;
                if ((lane & 1) == 1)
                {
                    j = lanePlaces - 1 - j;
                }

                return front + back * (lane * laneSpacing) + side * (j * spacing);
            }

            index = math.max(0, index);
            return index < area ? InArea(index) : InArea(area - 1) + back * (spacing * (index - area + 1));
        }

        /// <summary>Whether queue index <paramref name="index"/> is inside the lift's queue area (not in the line behind it).</summary>
        public static bool InArea(in NetworkLift lift, int index, VisitorTuning tuning) => index < tuning.QueueAreaPlaces(lift.Kind);
    }

    public sealed partial class VisitorSystem
    {
        /// <summary>
        /// Queued visitors walk to their place in the lanes each step (design §2): when a rider boards, everyone behind
        /// moves up one place at walking speed, so the line shuffles forward smoothly.
        /// </summary>
        private void PlaceQueues(float dt)
        {
            var step = Tuning.WalkSpeed * dt;
            foreach (var pair in Queues)
            {
                if (!_network.Lifts.TryGetValue(pair.Key, out var lift))
                {
                    continue;
                }

                var queue = pair.Value;
                for (var i = 0; i < queue.Count; i++)
                {
                    var v = Registry.Find(queue[i]);
                    if (v == null)
                    {
                        continue;
                    }

                    var place = QueuePlaces.Position(lift, i, Tuning);
                    var to = place - v.Position;
                    var d = math.length(to);
                    v.Position = d <= step || d < 1e-5f ? place : v.Position + to / d * step;
                }
            }
        }
    }
}
