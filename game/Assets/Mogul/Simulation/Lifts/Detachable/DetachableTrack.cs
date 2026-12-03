using Mogul.Simulation.Lifts.Cable;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Detachable
{
    /// <summary>
    /// The path a detachable chair follows and how fast (design §2). Geometrically it is the cable loop: in each
    /// terminal the rail runs level along the cable line from the attach/detach point 16 m out to the wheel tangent,
    /// round the turnaround at gauge/2, so rail and cable meet exactly. Every point x (arc length of the loop) has a
    /// speed factor f(x): 1 on the cable, <see cref="DetachableLiftCatalogue.StationSpeedFactor"/> in the 4 m slow
    /// zones and the turnarounds, and between them a 12 m ramp with f² linear in distance (constant deceleration,
    /// 1.0 m/s² at 5.0 m/s). Chairs live in virtual coordinates u with du = dx / f; the drive moves u at the line
    /// speed. The x(u) map is exact per zone (closed form), so it is strictly increasing and needs no table.
    /// </summary>
    public sealed class DetachableTrack
    {
        /// <summary>Slow zone at each wheel tangent (m).</summary>
        public const float SlowZone = 4f;

        /// <summary>Speed-up or slow-down ramp after the slow zone (m).</summary>
        public const float RampLength = 12f;

        /// <summary>Wheel tangent to attach/detach point (m).</summary>
        public const float TerminalLength = SlowZone + RampLength;

        /// <summary>The load line, from the base tangent on the up side, and the unloading point before the top tangent (m).</summary>
        public const float StationMark = 2f;

        private enum Kind : byte
        {
            Constant,
            RampUp,
            RampDown,
        }

        private readonly struct Zone
        {
            public Zone(double x0, double x1, double u0, double u1, Kind kind, float factor)
            {
                X0 = x0;
                X1 = x1;
                U0 = u0;
                U1 = u1;
                Kind = kind;
                Factor = factor;
            }

            public double X0 { get; }
            public double X1 { get; }
            public double U0 { get; }
            public double U1 { get; }
            public Kind Kind { get; }
            public float Factor { get; }
        }

        private readonly Zone[] _zones;
        private readonly float _slow;
        private readonly float _a;
        private readonly float _b;

        public DetachableTrack(CableLoopPath loop, float stationFactor = DetachableLiftCatalogue.StationSpeedFactor)
        {
            Loop = loop;
            _slow = stationFactor;
            _a = stationFactor * stationFactor;
            _b = (1f - _a) / RampLength;
            double up = loop.UpEnd, top = loop.TopWheelEnd, down = loop.DownEnd, end = loop.Length;
            var spec = new (double X0, double X1, Kind Kind, float F)[]
            {
                (0.0, SlowZone, Kind.Constant, _slow),
                (SlowZone, TerminalLength, Kind.RampUp, 0f),
                (TerminalLength, up - TerminalLength, Kind.Constant, 1f),
                (up - TerminalLength, up - SlowZone, Kind.RampDown, 0f),
                (up - SlowZone, top + SlowZone, Kind.Constant, _slow),
                (top + SlowZone, top + TerminalLength, Kind.RampUp, 0f),
                (top + TerminalLength, down - TerminalLength, Kind.Constant, 1f),
                (down - TerminalLength, down - SlowZone, Kind.RampDown, 0f),
                (down - SlowZone, end, Kind.Constant, _slow),
            };

            _zones = new Zone[spec.Length];
            var u = 0.0;
            for (var i = 0; i < spec.Length; i++)
            {
                var (x0, x1, kind, f) = spec[i];
                var length = kind == Kind.Constant ? (x1 - x0) / f : 2.0 * (1.0 - _slow) / _b;
                _zones[i] = new Zone(x0, x1, u, u + length, kind, f);
                u += length;
            }

            VirtualLength = u;
            LoadLineX = StationMark;
            UnloadX = up - StationMark;
            TopAttachX = top + TerminalLength;
            BaseDetachX = down - TerminalLength;
            LoadLineU = UOf(LoadLineX);
            UnloadU = UOf(UnloadX);
        }

        public CableLoopPath Loop { get; }

        /// <summary>Length of the loop in virtual coordinates (m of cable travel for one round).</summary>
        public double VirtualLength { get; }

        public double LoadLineX { get; }

        public double UnloadX { get; }

        /// <summary>Where a chair leaving the top terminal clamps onto the down cable.</summary>
        public double TopAttachX { get; }

        /// <summary>Where a chair coming down lets go of the cable in the base terminal.</summary>
        public double BaseDetachX { get; }

        public double LoadLineU { get; }

        public double UnloadU { get; }

        public double WrapX(double x)
        {
            var length = Loop.Length;
            x %= length;
            return x < 0 ? x + length : x;
        }

        public double WrapU(double u)
        {
            u %= VirtualLength;
            return u < 0 ? u + VirtualLength : u;
        }

        private int ZoneOfX(double x)
        {
            for (var i = 0; i < _zones.Length - 1; i++)
            {
                if (x < _zones[i].X1)
                {
                    return i;
                }
            }

            return _zones.Length - 1;
        }

        private int ZoneOfU(double u)
        {
            for (var i = 0; i < _zones.Length - 1; i++)
            {
                if (u < _zones[i].U1)
                {
                    return i;
                }
            }

            return _zones.Length - 1;
        }

        /// <summary>Speed factor at x: the chair's speed is the line speed times this.</summary>
        public float FactorAt(double x)
        {
            x = WrapX(x);
            var z = _zones[ZoneOfX(x)];
            var s = (float)(x - z.X0);
            return z.Kind switch
            {
                Kind.RampUp => math.sqrt(_a + _b * s),
                Kind.RampDown => math.sqrt(math.max(_a, 1f - _b * s)),
                _ => z.Factor,
            };
        }

        /// <summary>Virtual coordinate of the carrier path point x.</summary>
        public double UOf(double x)
        {
            x = WrapX(x);
            var z = _zones[ZoneOfX(x)];
            var s = x - z.X0;
            return z.Kind switch
            {
                Kind.RampUp => z.U0 + 2.0 * (math.sqrt(_a + _b * s) - _slow) / _b,
                Kind.RampDown => z.U0 + 2.0 * (1.0 - math.sqrt(math.max(_a, 1.0 - _b * s))) / _b,
                _ => z.U0 + s / z.Factor,
            };
        }

        /// <summary>Carrier path position (arc length of the loop) of virtual coordinate u; strictly increasing in u.</summary>
        public double XOf(double u)
        {
            u = WrapU(u);
            var z = _zones[ZoneOfU(u)];
            var v = u - z.U0;
            switch (z.Kind)
            {
                case Kind.RampUp:
                {
                    var f = _slow + _b * v / 2.0;
                    return z.X0 + (f * f - _a) / _b;
                }
                case Kind.RampDown:
                {
                    var f = 1.0 - _b * v / 2.0;
                    return z.X0 + (1.0 - f * f) / _b;
                }
                default:
                    return z.X0 + v * z.Factor;
            }
        }

        /// <summary>Whether x is on the station rail (anywhere in a terminal), not clamped to the cable.</summary>
        public bool OnRail(double x)
        {
            x = WrapX(x);
            var kind = _zones[ZoneOfX(x)];
            return !(kind.Kind == Kind.Constant && kind.Factor == 1f);
        }

        /// <summary>
        /// How much a chair at x swings with the cable (design §5): 1 on the cable, 0 in the slow zones and
        /// turnarounds where the rail guides hold it, smoothly in between over the ramps.
        /// </summary>
        public float SwingWeight(double x)
        {
            x = WrapX(x);
            var z = _zones[ZoneOfX(x)];
            var t = (float)((x - z.X0) / (z.X1 - z.X0));
            return z.Kind switch
            {
                Kind.RampUp => math.smoothstep(0f, 1f, t),
                Kind.RampDown => math.smoothstep(0f, 1f, 1f - t),
                _ => z.Factor == 1f ? 1f : 0f,
            };
        }

        public CablePoint Evaluate(double x) => Loop.Evaluate(x);

        /// <summary>Zone boundaries for drawing jobs: (x0, u0, kind 0 = constant / 1 = ramp up / 2 = ramp down, factor).</summary>
        public int ZoneCount => _zones.Length;

        public (double X0, double U0, int Kind, float Factor) ZoneAt(int i) => (_zones[i].X0, _zones[i].U0, (int)_zones[i].Kind, _zones[i].Factor);

        public float RampA => _a;

        public float RampB => _b;
    }
}
