using System;
using System.Collections.Generic;
using Mogul.Simulation.Session;

namespace Mogul.Simulation.Milestones
{
    /// <summary>One built lift's top station for <see cref="MilestoneMetric.HighestTopStation"/>.</summary>
    public readonly struct MilestoneLiftTop
    {
        public MilestoneLiftTop(MilestoneLiftKind kind, float altitude)
        {
            Kind = kind;
            Altitude = altitude;
        }

        public MilestoneLiftKind Kind { get; }

        /// <summary>The top station's ground altitude (m).</summary>
        public float Altitude { get; }
    }

    /// <summary>
    /// Read-only access to what the metrics measure (game-play-milestones design §2): lifts, slopes, the resort value
    /// stars and the daily visitor count. <see cref="Of"/> reads a session; tests pass their own values.
    /// </summary>
    public sealed class MilestoneContext
    {
        private readonly Func<int> _lifts;
        private readonly Func<int> _slopes;
        private readonly Func<IEnumerable<MilestoneLiftTop>> _tops;
        private readonly Func<int> _stars;
        private readonly Func<int> _dailyVisitors;

        public MilestoneContext(Func<int> lifts, Func<int> slopes, Func<IEnumerable<MilestoneLiftTop>> tops, Func<int> stars, Func<int> dailyVisitors)
        {
            _lifts = lifts ?? (() => 0);
            _slopes = slopes ?? (() => 0);
            _tops = tops ?? (() => Array.Empty<MilestoneLiftTop>());
            _stars = stars ?? (() => 0);
            _dailyVisitors = dailyVisitors ?? (() => 0);
        }

        public int Lifts => _lifts();

        public int Slopes => _slopes();

        public IEnumerable<MilestoneLiftTop> TopStations => _tops();

        public int ResortValueStars => _stars();

        /// <summary>Distinct visitors in the resort during the game day that just ended.</summary>
        public int DailyVisitors => _dailyVisitors();

        /// <summary>A context over a game session: every built lift kind, the slope network, the resort value and the visitor day count.</summary>
        public static MilestoneContext Of(GameSession session) => new MilestoneContext(
            () => session.Lifts.Count,
            () => session.SlopeNetwork.Slopes.Count,
            () => TopsOf(session),
            () => session.ResortValue.Result.Stars,
            () => 0); // the visitor day count follows with the visitor system counter

        private static IEnumerable<MilestoneLiftTop> TopsOf(GameSession session)
        {
            foreach (var lift in session.Lifts.TowLifts)
            {
                yield return new MilestoneLiftTop(MilestoneLiftKind.TowLift, lift.Plan.TopAltitude);
            }

            foreach (var lift in session.Lifts.ChairLifts)
            {
                yield return new MilestoneLiftTop(MilestoneLiftKind.Chairlift, lift.Path.TopGroundAltitude);
            }

            foreach (var lift in session.Lifts.DetachableLifts)
            {
                yield return new MilestoneLiftTop(MilestoneLiftKind.Chairlift, lift.Path.TopGroundAltitude);
            }

            foreach (var lift in session.Lifts.GondolaLifts)
            {
                yield return new MilestoneLiftTop(MilestoneLiftKind.Other, lift.Path.TopGroundAltitude);
            }

            foreach (var lift in session.Lifts.CableCars)
            {
                yield return new MilestoneLiftTop(MilestoneLiftKind.Other, lift.Path.TopGroundAltitude);
            }
        }
    }

    /// <summary>A measured value of the game (design §2).</summary>
    public interface IMilestoneMetric
    {
        long Measure(MilestoneContext context);
    }

    /// <summary>The five metrics of this change; <see cref="For"/> picks the one a definition uses.</summary>
    public static class MilestoneMetrics
    {
        public sealed class DailyVisitors : IMilestoneMetric
        {
            public long Measure(MilestoneContext context) => context.DailyVisitors;
        }

        public sealed class Lifts : IMilestoneMetric
        {
            public long Measure(MilestoneContext context) => context.Lifts;
        }

        public sealed class Slopes : IMilestoneMetric
        {
            public long Measure(MilestoneContext context) => context.Slopes;
        }

        /// <summary>The highest top station (m, rounded down) of the built lifts of a kind; 0 when there is none.</summary>
        public sealed class HighestTopStation : IMilestoneMetric
        {
            public HighestTopStation(MilestoneLiftKind kind) => Kind = kind;

            public MilestoneLiftKind Kind { get; }

            public long Measure(MilestoneContext context)
            {
                long best = 0;
                foreach (var top in context.TopStations)
                {
                    if (Kind == MilestoneLiftKind.Any || top.Kind == Kind)
                    {
                        best = Math.Max(best, (long)Math.Floor(top.Altitude));
                    }
                }

                return best;
            }
        }

        public sealed class ResortValueStars : IMilestoneMetric
        {
            public long Measure(MilestoneContext context) => context.ResortValueStars;
        }

        /// <summary>The metric of a definition.</summary>
        public static IMilestoneMetric For(MilestoneDefinition definition) => definition.Metric switch
        {
            MilestoneMetric.DailyVisitors => new DailyVisitors(),
            MilestoneMetric.Lifts => new Lifts(),
            MilestoneMetric.Slopes => new Slopes(),
            MilestoneMetric.HighestTopStation => new HighestTopStation(definition.LiftKind),
            MilestoneMetric.ResortValueStars => new ResortValueStars(),
            _ => throw new ArgumentOutOfRangeException(nameof(definition), definition.Metric, "Unknown milestone metric."),
        };

        /// <summary>The shown progress share: min(measure, target) / target.</summary>
        public static float Progress(long measure, long target) => target <= 0 ? 1f : (float)Math.Min(measure, target) / target;
    }
}
