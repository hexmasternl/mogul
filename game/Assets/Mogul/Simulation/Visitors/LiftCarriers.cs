using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Carriers that take whole cabin loads (cable car design §5): boarding keeps groups together, and a group that
    /// does not fit in the cabin waits, with everyone behind it, for the next one.
    /// </summary>
    public interface IGroupBoarding
    {
    }

    /// <summary>
    /// The carriers of one lift as the visitor simulation sees them (game-play-real-time-motion design §2): which carriers
    /// crossed the loading or unloading point in the last step, their free places and where they are. The session wraps
    /// its tow, chair and detachable lifts; a world without lift models gets a <see cref="VirtualLiftCarriers"/>.
    /// </summary>
    public interface ILiftCarriers
    {
        int CarrierCount { get; }

        /// <summary>Whether the lift boards: switched on and moving.</summary>
        bool Boarding { get; }

        /// <summary>Length of the up side from the loading to the unloading point (m).</summary>
        double UpLength { get; }

        /// <summary>Adds the carriers that crossed the loading point in the last step, in crossing order.</summary>
        void CrossedLoading(List<int> into);

        /// <summary>Whether carrier <paramref name="carrier"/> reached the unloading point in the last step.</summary>
        bool PassedUnloading(int carrier);

        int RidersOn(int carrier);

        int FreePlaces(int carrier);

        /// <summary>Sets a carrier's riders; false (nothing changes) when the lift refuses it there.</summary>
        bool SetRiders(int carrier, int riders);

        /// <summary>
        /// Distance travelled from the loading point along the up side (m); negative or above <see cref="UpLength"/> when
        /// the carrier is not between the loading and unloading points.
        /// </summary>
        double UpDistance(int carrier);

        /// <summary>The carrier's map position (x, z).</summary>
        float2 Position(int carrier);
    }

    /// <summary>
    /// Carriers for a lift the world has no model of (test worlds and tools): a straight line from the lift's entrance
    /// to its exit and back, one place per carrier, spaced so that boarding gives the lift's capacity at its speed. The
    /// carriers follow the visitor system's saved motion clock, so they need no state of their own beyond rider counts,
    /// which are rebuilt from the riders.
    /// </summary>
    public sealed class VirtualLiftCarriers : ILiftCarriers
    {
        private readonly byte[] _riders;
        private readonly float2 _entrance;
        private readonly float2 _exit;
        private double _previous;
        private double _now;

        public VirtualLiftCarriers(NetworkLift lift, float rideLength, VisitorTuning tuning)
        {
            Lift = lift;
            Speed = lift.Speed > 0f ? lift.Speed : tuning.RideSpeed;
            var capacity = lift.CapacityPerHour > 0f ? lift.CapacityPerHour : tuning.DefaultLiftCapacity;
            UpLength = math.max(1f, rideLength);
            Ring = new CarrierRing(2.0 * UpLength, Speed * 3600f / capacity);
            _riders = new byte[Ring.Count];
            _entrance = lift.Entrance;
            _exit = lift.Exit;
        }

        public NetworkLift Lift { get; }

        public float Speed { get; }

        public CarrierRing Ring { get; }

        public int CarrierCount => Ring.Count;

        public bool Boarding => true;

        public double UpLength { get; }

        /// <summary>Moves the carriers to the motion clock: from <paramref name="previous"/> to <paramref name="now"/> seconds.</summary>
        public void SetTime(double previous, double now)
        {
            _previous = previous;
            _now = now;
        }

        private double Offset(double t) => CableDrive.Wrap(Speed * t, Ring.LoopLength);

        private double Moved => math.min(Speed * (_now - _previous), Ring.LoopLength);

        public void CrossedLoading(List<int> into) => Ring.Crossing(Offset(_previous), Moved, 0.0, into);

        public bool PassedUnloading(int carrier) => Ring.Reached(carrier, Offset(_previous), Moved, UpLength);

        public int RidersOn(int carrier) => _riders[carrier];

        public int FreePlaces(int carrier) => 1 - _riders[carrier];

        public bool SetRiders(int carrier, int riders)
        {
            if (riders < 0 || riders > 1)
            {
                return false;
            }

            _riders[carrier] = (byte)riders;
            return true;
        }

        public double UpDistance(int carrier) => Ring.PositionOf(carrier, Offset(_now));

        public float2 Position(int carrier)
        {
            var s = UpDistance(carrier);
            var f = s <= UpLength ? s / UpLength : 1.0 - (s - UpLength) / UpLength;
            return math.lerp(_entrance, _exit, (float)f);
        }
    }
}
