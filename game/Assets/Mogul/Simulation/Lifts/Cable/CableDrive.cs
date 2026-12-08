using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Cable
{
    /// <summary>
    /// The drive of a cable loop (chair design §2), shared by tow lifts and chairlifts: the cable offset, the speed,
    /// the line speed setting and whether it runs. <see cref="Step"/> eases the speed towards the setting (or 0 when
    /// stopped) by at most <see cref="MaxAcceleration"/>, so starting and stopping are smooth and frame-rate free.
    /// </summary>
    public struct CableDrive
    {
        /// <summary>Most the cable speed changes per second (m/s²).</summary>
        public const float MaxAcceleration = 0.5f;

        /// <summary>Slowest settable line speed (m/s).</summary>
        public const float MinSpeed = 0.5f;

        /// <summary>How far the cable has moved round the loop, wrapped to [0, loop length) (m).</summary>
        public double CableOffset;

        /// <summary>Current cable speed (m/s, never negative).</summary>
        public float Speed;

        /// <summary>The line speed setting, [0.5 m/s, type maximum].</summary>
        public float TargetSpeed;

        /// <summary>Whether the lift is switched on; a stopped lift slows to 0.</summary>
        public bool Running;

        /// <summary>A running drive at its maximum (a new lift).</summary>
        public static CableDrive StartedAt(float maxSpeed) => new CableDrive { Running = true, TargetSpeed = maxSpeed };

        /// <summary>The setting, clamped to [<see cref="MinSpeed"/>, <paramref name="maxSpeed"/>].</summary>
        public void SetTargetSpeed(float speed, float maxSpeed) => TargetSpeed = math.clamp(speed, MinSpeed, maxSpeed);

        /// <summary>Eases the speed over <paramref name="dt"/> and returns the distance the cable moves in it; the offset is not moved.</summary>
        public double StepSpeed(float dt)
        {
            var target = Running ? TargetSpeed : 0f;
            var change = MaxAcceleration * dt;
            Speed = Speed < target ? math.min(target, Speed + change) : math.max(target, Speed - change);
            return (double)Speed * dt;
        }

        /// <summary>Eases the speed and moves the offset round a loop of <paramref name="loopLength"/>; returns the distance moved.</summary>
        public double Step(float dt, double loopLength)
        {
            var moved = StepSpeed(dt);
            CableOffset = Wrap(CableOffset + moved, loopLength);
            return moved;
        }

        public static double Wrap(double s, double length)
        {
            s %= length;
            return s < 0 ? s + length : s;
        }
    }

    /// <summary>
    /// Carriers spread evenly round a loop (chair design §2): as many as fit at the nominal spacing (rounded down,
    /// at least one), the actual spacing the loop divided evenly, so never below the nominal one.
    /// </summary>
    public readonly struct CarrierRing
    {
        public CarrierRing(double loopLength, float nominalSpacing)
        {
            LoopLength = loopLength;
            Count = math.max(1, (int)math.floor(loopLength / nominalSpacing));
            Spacing = loopLength / Count;
        }

        public double LoopLength { get; }

        public int Count { get; }

        public double Spacing { get; }

        /// <summary>Arc length of carrier <paramref name="index"/> when the cable has moved by <paramref name="offset"/>.</summary>
        public double PositionOf(int index, double offset) => CableDrive.Wrap(offset + index * Spacing, LoopLength);

        /// <summary>
        /// Adds the carriers that crossed <paramref name="point"/> while the cable moved <paramref name="moved"/> from
        /// <paramref name="previousOffset"/> (game-play-real-time-motion design §2), in the order they crossed. A carrier
        /// exactly on the point before the step counts in this step, so every carrier is reported once per pass.
        /// </summary>
        public void Crossing(double previousOffset, double moved, double point, System.Collections.Generic.List<int> into)
        {
            if (moved <= 0.0)
            {
                return;
            }

            var first = into.Count;
            for (var i = 0; i < Count; i++)
            {
                var ahead = CableDrive.Wrap(point - PositionOf(i, previousOffset), LoopLength);
                if (ahead < moved)
                {
                    // Insert in crossing order: the carrier with the least way to go crossed first.
                    var at = into.Count;
                    while (at > first && CableDrive.Wrap(point - PositionOf(into[at - 1], previousOffset), LoopLength) > ahead)
                    {
                        at--;
                    }

                    into.Insert(at, i);
                }
            }
        }

        /// <summary>Whether carrier <paramref name="index"/> reached <paramref name="point"/> in a step that moved the cable <paramref name="moved"/>.</summary>
        public bool Reached(int index, double previousOffset, double moved, double point) =>
            moved > 0.0 && CableDrive.Wrap(point - PositionOf(index, previousOffset), LoopLength) <= moved;
    }

    /// <summary>Capacity, carrier interval and ride time for any lift whose carriers ride one cable (chair design §1).</summary>
    public static class CarrierLiftFigures
    {
        /// <summary>Seconds between two carriers passing a point.</summary>
        public static float IntervalSeconds(float spacing, float speed) => speed > 0f ? spacing / speed : float.PositiveInfinity;

        /// <summary>People per hour: people per carrier × 3600 / interval.</summary>
        public static float Capacity(int peoplePerCarrier, float speed, float spacing) =>
            speed > 0f ? peoplePerCarrier * 3600f / IntervalSeconds(spacing, speed) : 0f;

        public static float RideTimeSeconds(float length, float speed) => speed > 0f ? length / speed : float.PositiveInfinity;
    }
}
