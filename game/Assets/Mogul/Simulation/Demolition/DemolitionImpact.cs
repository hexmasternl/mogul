using System.Collections.Generic;
using System.Linq;

namespace Mogul.Simulation.Demolition
{
    /// <summary>A slope between two zones, for the network check.</summary>
    public readonly struct ImpactSlope
    {
        public ImpactSlope(int id, string name, int startZone, int endZone, bool junction = false)
        {
            Id = id;
            Name = name;
            StartZone = startZone;
            EndZone = endZone;
            Junction = junction;
        }

        public int Id { get; }

        public string Name { get; }

        public int StartZone { get; }

        public int EndZone { get; }

        /// <summary>A junction hand-over from a merged slope into its host, not a slope of its own (never reported stranded).</summary>
        public bool Junction { get; }
    }

    /// <summary>A lift with the zones holding its top (exit) and its queue (entrance), for the network check.</summary>
    public sealed class ImpactLift
    {
        public ImpactLift(int id, string name, IEnumerable<int> exitZones, IEnumerable<int> entranceZones)
        {
            Id = id;
            Name = name;
            ExitZones = new HashSet<int>(exitZones ?? Enumerable.Empty<int>());
            EntranceZones = new HashSet<int>(entranceZones ?? Enumerable.Empty<int>());
        }

        public int Id { get; }

        public string Name { get; }

        public HashSet<int> ExitZones { get; }

        public HashSet<int> EntranceZones { get; }
    }

    /// <summary>
    /// What demolishing a lift or slope disconnects (structure-demolition "Network warnings before demolishing",
    /// game-play-demolish-move-structures design §4): the network is checked before and after on copies, and only what
    /// goes from OK to broken is listed, so problems that already existed are not blamed on the demolition.
    /// </summary>
    public static class DemolitionImpact
    {
        public const string LastLoopWarning = "Visitors will no longer ski at the resort: no lift leads to a slope that ends at a lift.";

        public static string StrandedText(string slope) => slope + " can no longer be reached";

        public static string NoWayDownText(string lift) => lift + " has no way down";

        /// <summary>A slope merged into the demolished slope (game-play-slope-merging): "Slope 5 will become a dead end".</summary>
        public static string DeadEndText(string slope) => slope + " will become a dead end";

        /// <summary>The warnings for removing lift <paramref name="liftId"/> or slope <paramref name="slopeId"/> (−1: none).</summary>
        public static List<string> Warnings(IReadOnlyList<ImpactLift> lifts, IReadOnlyList<ImpactSlope> slopes, int liftId, int slopeId)
        {
            var liftsAfter = lifts.Where(l => l.Id != liftId).ToList();
            var slopesAfter = slopes.Where(s => s.Id != slopeId).ToList();
            var warnings = new List<string>();

            var reachedBefore = ReachedZones(lifts, slopes);
            var reachedAfter = ReachedZones(liftsAfter, slopesAfter);
            foreach (var s in slopesAfter)
            {
                if (!s.Junction && reachedBefore.Contains(s.StartZone) && !reachedAfter.Contains(s.StartZone))
                {
                    warnings.Add(StrandedText(s.Name));
                }
            }

            foreach (var l in liftsAfter)
            {
                if (HasWayDown(l, slopes) && !HasWayDown(l, slopesAfter))
                {
                    warnings.Add(NoWayDownText(l.Name));
                }
            }

            if (HasLoop(lifts, slopes) && !HasLoop(liftsAfter, slopesAfter))
            {
                warnings.Add(LastLoopWarning);
            }

            return warnings;
        }

        /// <summary>The zones reached from any lift top, following slopes from start to end.</summary>
        public static HashSet<int> ReachedZones(IReadOnlyList<ImpactLift> lifts, IReadOnlyList<ImpactSlope> slopes)
        {
            var reached = new HashSet<int>();
            var open = new Queue<int>();
            foreach (var l in lifts)
            {
                foreach (var z in l.ExitZones)
                {
                    if (reached.Add(z))
                    {
                        open.Enqueue(z);
                    }
                }
            }

            while (open.Count > 0)
            {
                var z = open.Dequeue();
                foreach (var s in slopes)
                {
                    if (s.StartZone == z && reached.Add(s.EndZone))
                    {
                        open.Enqueue(s.EndZone);
                    }
                }
            }

            return reached;
        }

        /// <summary>Whether at least one slope starts where <paramref name="lift"/> ends.</summary>
        public static bool HasWayDown(ImpactLift lift, IReadOnlyList<ImpactSlope> slopes) => slopes.Any(s => lift.ExitZones.Contains(s.StartZone));

        /// <summary>The visitor-day-routine loop: a lift whose end connects to a slope that ends at a lift's queue.</summary>
        public static bool HasLoop(IReadOnlyList<ImpactLift> lifts, IReadOnlyList<ImpactSlope> slopes) =>
            lifts.Any(l => slopes.Any(s => l.ExitZones.Contains(s.StartZone) && lifts.Any(m => m.EntranceZones.Contains(s.EndZone))));
    }
}
