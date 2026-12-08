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

        /// <summary>
        /// One leg of a gondola (gondola design §6): cabins crossing the boarding point of <paramref name="from"/> in the
        /// leg's direction, getting off at <paramref name="to"/>. The legs of a gondola share <paramref name="load"/>, so
        /// a cabin's places are shared between riders bound for different stations.
        /// </summary>
        public static ILiftCarriers Of(Mogul.Simulation.Lifts.Gondola.GondolaLift lift, int from, int to, GondolaCabinLoad load) =>
            new GondolaLeg(lift, from, to, load);

        /// <summary>Riders per cabin per leg of one gondola, shared by its legs (rebuilt from the riders after a load).</summary>
        public sealed class GondolaCabinLoad
        {
            private readonly int[] _total;
            private readonly Dictionary<long, int> _legs = new Dictionary<long, int>();

            public GondolaCabinLoad(int cabins, int seats)
            {
                _total = new int[cabins];
                Seats = seats;
            }

            public int Seats { get; }

            public int Cabins => _total.Length;

            public int Total(int cabin) => _total[cabin];

            public int Of(int leg, int cabin) => _legs.TryGetValue(Key(leg, cabin), out var n) ? n : 0;

            public bool Set(int leg, int cabin, int riders)
            {
                var delta = riders - Of(leg, cabin);
                if (riders < 0 || _total[cabin] + delta > Seats)
                {
                    return false;
                }

                _total[cabin] += delta;
                _legs[Key(leg, cabin)] = riders;
                return true;
            }

            private static long Key(int leg, int cabin) => ((long)leg << 32) | (uint)cabin;
        }

        /// <summary>
        /// A cable car (cable car design §5): two cabins; the one at the base with its doors open takes riders in whole
        /// groups, and its riders get off when it stands at the top with its doors open.
        /// </summary>
        public static ILiftCarriers Of(Mogul.Simulation.Lifts.CableCar.CableCar car) => new CableCarCabins(car);

        private sealed class CableCarCabins : ILiftCarriers, IGroupBoarding
        {
            private readonly Mogul.Simulation.Lifts.CableCar.CableCar _car;

            public CableCarCabins(Mogul.Simulation.Lifts.CableCar.CableCar car) => _car = car;

            public int CarrierCount => 2;

            public bool Boarding => _car.State.Running;

            public double UpLength => _car.Length;

            public void CrossedLoading(List<int> into)
            {
                for (var c = 0; c < 2; c++)
                {
                    if (_car.RidesUp(c) && _car.AtBaseWithDoorsOpen(c))
                    {
                        into.Add(c);
                    }
                }
            }

            public bool PassedUnloading(int carrier) => _car.DoorsOpen && _car.CabinDistance(carrier) >= _car.Length - 1e-6;

            public int RidersOn(int carrier) => _car.RidersOn(carrier);

            public int FreePlaces(int carrier) => _car.FreePlaces(carrier);

            public bool SetRiders(int carrier, int riders) => _car.SetRiders(carrier, riders);

            public double UpDistance(int carrier) => _car.RidesUp(carrier) ? _car.CabinDistance(carrier) : -1.0;

            public float2 Position(int carrier) => Xz(_car.CabinPosition(carrier));
        }

        private static float2 Xz(float3 p) => new float2(p.x, p.z);

        private sealed class GondolaLeg : ILiftCarriers
        {
            private readonly Mogul.Simulation.Lifts.Gondola.GondolaLift _lift;
            private readonly GondolaCabinLoad _load;
            private readonly int _leg;
            private readonly double _boardX;
            private readonly double _boardU;
            private readonly double _unloadU;

            public GondolaLeg(Mogul.Simulation.Lifts.Gondola.GondolaLift lift, int from, int to, GondolaCabinLoad load)
            {
                _lift = lift;
                _load = load;
                _leg = from * 4 + to;
                var up = to > from;
                _boardX = lift.BoardX(from, up);
                _boardU = lift.BoardU(from, up);
                _unloadU = lift.UnloadU(to, up);
                UpLength = lift.Track.WrapX(lift.UnloadX(to, up) - _boardX);
            }

            public int CarrierCount => _lift.CabinCount;

            public bool Boarding => _lift.State.Running && _lift.State.Speed > 0f;

            public double UpLength { get; }

            public void CrossedLoading(List<int> into) => _lift.Ring.Crossing(_lift.PreviousOffset, _lift.LastStepMoved, _boardU, into);

            public bool PassedUnloading(int carrier) => _lift.Ring.Reached(carrier, _lift.PreviousOffset, _lift.LastStepMoved, _unloadU);

            public int RidersOn(int carrier) => _load.Of(_leg, carrier);

            public int FreePlaces(int carrier) => _load.Seats - _load.Total(carrier);

            public bool SetRiders(int carrier, int riders) => _load.Set(_leg, carrier, riders);

            public double UpDistance(int carrier) => _lift.Track.WrapX(_lift.CabinX(carrier) - _boardX);

            public float2 Position(int carrier) => Xz(_lift.Loop.Evaluate(_lift.CabinX(carrier)).Position);
        }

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
