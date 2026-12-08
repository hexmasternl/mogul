using System.Collections.Generic;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// The session's lifts as the visitor simulation's carriers (game-play-real-time-motion design §2): thin views over
    /// a tow lift, a fixed-grip chairlift or a detachable chairlift, read after the lift systems moved in the step.
    /// </summary>
    public static class SessionLiftCarriers
    {
        public static ILiftCarriers Of(TowLift lift) => new Tow(lift);

        public static ILiftCarriers Of(ChairLift lift) => new Chair(lift);

        public static ILiftCarriers Of(DetachableLift lift) => new Detachable(lift);

        private static float2 Xz(float3 p) => new float2(p.x, p.z);

        private sealed class Tow : ILiftCarriers
        {
            private readonly TowLift _lift;

            public Tow(TowLift lift) => _lift = lift;

            public int CarrierCount => _lift.CarrierCount;

            public bool Boarding => _lift.State.Running && _lift.State.Speed > 0f;

            public double UpLength => _lift.UnloadPoint - _lift.LoadPoint;

            public void CrossedLoading(List<int> into) => _lift.CarriersCrossingLoad(into);

            public bool PassedUnloading(int carrier) => _lift.PassedUnloading(carrier);

            public int RidersOn(int carrier) => _lift.RidersOn(carrier);

            public int FreePlaces(int carrier) => _lift.FreePlaces(carrier);

            public bool SetRiders(int carrier, int riders) => _lift.SetRiders(carrier, riders);

            public double UpDistance(int carrier) => _lift.CarrierArcLength(carrier) - _lift.LoadPoint;

            public float2 Position(int carrier) => Xz(_lift.Path.Evaluate(_lift.CarrierArcLength(carrier)).Position);
        }

        private sealed class Chair : ILiftCarriers
        {
            private readonly ChairLift _lift;

            public Chair(ChairLift lift) => _lift = lift;

            public int CarrierCount => _lift.ChairCount;

            public bool Boarding => _lift.State.Running && _lift.State.Speed > 0f;

            public double UpLength => _lift.Path.UnloadPoint - _lift.Path.LoadLine;

            public void CrossedLoading(List<int> into) => _lift.ChairsCrossingLoad(into);

            public bool PassedUnloading(int carrier) => _lift.PassedUnloading(carrier);

            public int RidersOn(int carrier) => _lift.RidersOn(carrier);

            public int FreePlaces(int carrier) => _lift.FreePlaces(carrier);

            public bool SetRiders(int carrier, int riders) => _lift.SetRiders(carrier, riders);

            public double UpDistance(int carrier) => _lift.ChairArcLength(carrier) - _lift.Path.LoadLine;

            public float2 Position(int carrier) => Xz(_lift.Loop.Evaluate(_lift.ChairArcLength(carrier)).Position);
        }

        private sealed class Detachable : ILiftCarriers
        {
            private readonly DetachableLift _lift;

            public Detachable(DetachableLift lift) => _lift = lift;

            public int CarrierCount => _lift.ChairCount;

            public bool Boarding => _lift.State.Running && _lift.State.Speed > 0f;

            public double UpLength => _lift.Track.UnloadX - _lift.Track.LoadLineX;

            public void CrossedLoading(List<int> into) => _lift.ChairsCrossingLoad(into);

            public bool PassedUnloading(int carrier) => _lift.PassedUnloading(carrier);

            public int RidersOn(int carrier) => _lift.RidersOn(carrier);

            public int FreePlaces(int carrier) => _lift.FreePlaces(carrier);

            public bool SetRiders(int carrier, int riders) => _lift.SetRiders(carrier, riders);

            public double UpDistance(int carrier) => _lift.ChairX(carrier) - _lift.Track.LoadLineX;

            public float2 Position(int carrier) => Xz(_lift.Loop.Evaluate(_lift.ChairX(carrier)).Position);
        }
    }
}
