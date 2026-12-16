using System;
using System.Globalization;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Progression;

namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>The uphill capacity of the running lifts and their capacity-weighted comfort (0–1).</summary>
    public readonly struct LiftSupply
    {
        public LiftSupply(float peoplePerHour, float comfort, int lifts)
        {
            PeoplePerHour = peoplePerHour;
            Comfort = comfort;
            Lifts = lifts;
        }

        public float PeoplePerHour { get; }

        /// <summary>Capacity-weighted mean comfort; 0 without capacity.</summary>
        public float Comfort { get; }

        /// <summary>Running lifts counted.</summary>
        public int Lifts { get; }
    }

    /// <summary>Where Lift service and Value for money read the lifts.</summary>
    public interface ILiftSupplySource
    {
        LiftSupply Supply(ResortValueTuning tuning);
    }

    /// <summary>
    /// The session's lifts (<see cref="LiftRegistry"/>): every running lift's current capacity, with comfort drag
    /// (tow lifts), fixed chair or detachable (resort-value.md §3).
    /// </summary>
    public sealed class LiftRegistrySupply : ILiftSupplySource
    {
        private readonly LiftRegistry _lifts;
        private readonly Func<int, bool> _closedForHours;

        /// <param name="closedForHours">
        /// Whether a lift only stands still because it is outside the lift hours (game-play-lift-opening-hours):
        /// such a lift still counts with its capacity, so the value does not drop every evening.
        /// </param>
        public LiftRegistrySupply(LiftRegistry lifts, Func<int, bool> closedForHours = null)
        {
            _lifts = lifts;
            _closedForHours = closedForHours;
        }

        /// <summary>Whether the lift counts: running, or only closed for the lift hours.</summary>
        public bool Counts(int liftId, bool running) => running || _closedForHours != null && _closedForHours(liftId);

        public LiftSupply Supply(ResortValueTuning tuning)
        {
            var pph = 0f;
            var weighted = 0f;
            var count = 0;
            foreach (var lift in _lifts.TowLifts)
            {
                Add(Counts(lift.Id, lift.State.Running) ? lift.Capacity : 0f, tuning.ComfortDrag, ref pph, ref weighted, ref count);
            }

            foreach (var lift in _lifts.ChairLifts)
            {
                Add(Counts(lift.Id, lift.State.Running) ? lift.Capacity : 0f, tuning.ComfortFixedChair, ref pph, ref weighted, ref count);
            }

            foreach (var lift in _lifts.DetachableLifts)
            {
                Add(Counts(lift.Id, lift.State.Running) ? lift.Capacity : 0f, tuning.ComfortDetachable, ref pph, ref weighted, ref count);
            }

            return new LiftSupply(pph, pph > 0f ? weighted / pph : 0f, count);
        }

        private static void Add(float capacity, float comfort, ref float pph, ref float weighted, ref int count)
        {
            if (capacity <= 0f)
            {
                return;
            }

            pph += capacity;
            weighted += capacity * comfort;
            count++;
        }
    }

    /// <summary>
    /// Lift comfort relative to the most comfortable available lift type (game-visitor-park-evaluation design §4):
    /// a resort that can only build drag lifts gets full comfort marks for them.
    /// </summary>
    public static class LiftComfort
    {
        /// <summary>
        /// The highest comfort among the available lift types: drag (Button, T-bar), fixed chair, detachable, gondola
        /// and cable car. Without an availability (null) every type counts; 0 when no lift type is available.
        /// </summary>
        public static float Best(ResortValueTuning tuning, IFeatureAvailability features)
        {
            var best = 0f;
            Consider(ref best, tuning.ComfortDrag, FeatureGate.Any(features, Features.DragLifts));
            Consider(ref best, tuning.ComfortFixedChair, FeatureGate.Is(features, Features.FixedChairLift));
            Consider(ref best, tuning.ComfortDetachable, FeatureGate.Is(features, Features.DetachableChairLift));
            Consider(ref best, tuning.ComfortGondola, FeatureGate.Any(features, Features.Gondola, Features.CableCar));
            return best;
        }

        /// <summary>min(1, comfort ÷ best); 1 when no lift type is available.</summary>
        public static float Relative(float comfort, float best) => best > 0f ? Math.Min(1f, comfort / best) : 1f;

        /// <summary>The comfort multiplier LiftComfortBase + (1 − LiftComfortBase) × relative comfort.</summary>
        public static float Multiplier(ResortValueTuning tuning, float relative) => tuning.LiftComfortBase + (1f - tuning.LiftComfortBase) * relative;

        private static void Consider(ref float best, float comfort, bool available)
        {
            if (available && comfort > best)
            {
                best = comfort;
            }
        }
    }

    /// <summary>
    /// Lift service (resort-value.md §3): ratio curve of uphill capacity ÷ (D × on-slopes share × rides per hour),
    /// times (0.8 + 0.2 × relative comfort), times the queue multiplier from the previous complete day's average wait
    /// (game-play-lift-queues; 1.0 before the first complete day). The same for every segment; no lifts scores 0.
    /// </summary>
    public sealed class LiftServiceProvider : IResortFactorProvider
    {
        private readonly ILiftSupplySource _source;
        private readonly Func<double?> _averageWait;
        private readonly IFeatureAvailability _features;
        private LiftSupply _supply;
        private float _needed;
        private float _score;

        /// <param name="averageWait">The previous complete day's average wait in minutes; null (or no source) before the first complete day.</param>
        /// <param name="features">The game's available features; null treats every feature as available.</param>
        public LiftServiceProvider(ILiftSupplySource source, Func<double?> averageWait = null, IFeatureAvailability features = null)
        {
            _source = source;
            _averageWait = averageWait;
            _features = features;
        }

        public ResortFactor Factor => ResortFactor.LiftService;

        /// <summary>The lift system exists and at least one lift type is available.</summary>
        public bool IsAvailable => _source != null && FeatureGate.Any(_features, FeatureGroup.Lifts);

        /// <summary>Capacity ÷ what the expected peak needs, after <see cref="Prepare"/>.</summary>
        public float CapacityRatio { get; private set; }

        /// <summary>The capacity-weighted comfort ÷ the most comfortable available lift type's, capped at 1 (design §4).</summary>
        public float RelativeComfort { get; private set; }

        /// <summary>The comfort of the most comfortable available lift type.</summary>
        public float BestComfort { get; private set; }

        /// <summary>Whether a more comfortable lift type than the running mix is available (so the texts may suggest one).</summary>
        public bool CanBeMoreComfortable => RelativeComfort < 0.999f;

        /// <summary>The score from capacity and comfort alone, before the queue multiplier.</summary>
        public float BaseScore { get; private set; }

        /// <summary>The queue multiplier applied (1 before the first complete day).</summary>
        public float QueueMultiplier { get; private set; } = 1f;

        /// <summary>The previous complete day's average wait (minutes) the multiplier came from; null before the first.</summary>
        public double? AverageWait { get; private set; }

        /// <summary>Whether the queue multiplier costs Lift service more than capacity and comfort do (the long-queue reason).</summary>
        public bool QueuesCostMost => BaseScore * (1f - QueueMultiplier) > 100f - BaseScore;

        /// <summary>The multiplier for an average wait of <paramref name="minutes"/>; 1 for none.</summary>
        public static float QueueMultiplierFor(double? minutes, ResortValueTuning tuning) =>
            minutes.HasValue ? PiecewiseLinear.Evaluate(tuning.QueueCurve ?? ResortValueTuning.DefaultQueueCurve(), (float)minutes.Value) : 1f;

        public void Prepare(in FactorContext context)
        {
            var t = context.Tuning;
            _supply = _source.Supply(t);
            _needed = context.PeakDemand * t.OnSlopesShare * t.RidesPerHour;
            CapacityRatio = _needed > 0f ? _supply.PeoplePerHour / _needed : _supply.PeoplePerHour > 0f ? float.MaxValue : 0f;
            BestComfort = LiftComfort.Best(t, _features);
            RelativeComfort = LiftComfort.Relative(_supply.Comfort, BestComfort);
            BaseScore = _supply.PeoplePerHour <= 0f
                ? 0f
                : PiecewiseLinear.ClampScore(PiecewiseLinear.Evaluate(t.RatioCurve, CapacityRatio) * LiftComfort.Multiplier(t, RelativeComfort));
            AverageWait = _averageWait?.Invoke();
            QueueMultiplier = QueueMultiplierFor(AverageWait, t);
            _score = PiecewiseLinear.ClampScore(BaseScore * QueueMultiplier);
        }

        public float Score(in VisitorSegment segment) => _score;

        public string Describe() => _supply.PeoplePerHour <= 0f
            ? "No lift is running, so nobody can get up the mountain. Build a lift to raise this score."
            : string.Format(CultureInfo.InvariantCulture,
                "{0} running lift(s) carry {1:0} people per hour; the expected peak needs {2:0} ({3:0.00}× of that). Comfort {4:0}% of the most comfortable lift type you can build. {5}",
                _supply.Lifts, _supply.PeoplePerHour, _needed, CapacityRatio, RelativeComfort * 100f,
                CanBeMoreComfortable ? "More capacity and more comfortable lifts raise the score." : "More capacity raises the score.")
              + (AverageWait.HasValue && QueueMultiplier < 1f
                  ? string.Format(CultureInfo.InvariantCulture, " Yesterday's average wait of {0:0} min cuts it to {1:0}%.", AverageWait.Value, QueueMultiplier * 100f)
                  : string.Empty);
    }
}
