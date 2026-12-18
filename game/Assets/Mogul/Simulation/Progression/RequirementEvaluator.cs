using System;
using System.Collections.Generic;
using Mogul.Simulation.Session;

namespace Mogul.Simulation.Progression
{
    /// <summary>One requirement's progress: its current value, its target and whether it is met (current ≥ target).</summary>
    public readonly struct RequirementProgress
    {
        public RequirementProgress(AreaRequirement requirement, int current)
        {
            Requirement = requirement;
            Current = current;
        }

        public AreaRequirement Requirement { get; }

        public int Current { get; }

        public int Target => Requirement.Target;

        public bool IsMet => Current >= Target;

        /// <summary>"current / target", e.g. "1 / 2".</summary>
        public string Text => $"{Current:N0} / {Target:N0}";

        /// <summary>What is still missing, e.g. "1 more slope" or "reputation +9"; null when met (area-unlocks "Missing amount phrase").</summary>
        public string Missing => Requirement.MissingPhrase(Current);

        public override string ToString() => $"{Requirement.Label} {Text}";
    }

    /// <summary>
    /// Reads a requirement's current value from the session (game-play-area-unlocks design §2). Pure: changes nothing,
    /// so the milestones panel (#37) can reuse it.
    /// </summary>
    public static class RequirementEvaluator
    {
        public static RequirementProgress Evaluate(GameSession session, AreaRequirement requirement) =>
            new RequirementProgress(requirement, Current(session, requirement));

        public static List<RequirementProgress> EvaluateAll(GameSession session, AreaOffer offer)
        {
            var list = new List<RequirementProgress>();
            if (offer != null)
            {
                foreach (var r in offer.Requirements)
                {
                    list.Add(Evaluate(session, r));
                }
            }

            return list;
        }

        /// <summary>Whether every requirement of <paramref name="offer"/> is met (false without an offer).</summary>
        public static bool AllMet(GameSession session, AreaOffer offer)
        {
            if (offer == null)
            {
                return false;
            }

            foreach (var r in offer.Requirements)
            {
                if (Current(session, r) < r.Target)
                {
                    return false;
                }
            }

            return true;
        }

        public static int Current(GameSession session, AreaRequirement requirement)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            switch (requirement.Kind)
            {
                case RequirementKind.Lifts:
                    return Lifts(session, requirement.Filter);
                case RequirementKind.Slopes:
                    return session.SlopeNetwork.Slopes.Count;
                case RequirementKind.DailySkiers:
                    return session.DailySkiers.Best;
                case RequirementKind.Reputation:
                    return (int)Math.Floor(session.ResortValue.Reputation.Value + 1e-6);
                case RequirementKind.Buildings:
                    return Buildings(session, requirement.Filter);
                case RequirementKind.Research:
                    return requirement.Filter != null && session.Research.IsInvented(requirement.Filter) ? 1 : 0;
                default:
                    return 0;
            }
        }

        private static int Lifts(GameSession session, string family)
        {
            var lifts = session.Lifts;
            switch (family)
            {
                case AreaRequirement.TowFamily: return lifts.TowLifts.Count;
                case AreaRequirement.ChairFamily: return lifts.ChairLifts.Count;
                case AreaRequirement.DetachableFamily: return lifts.DetachableLifts.Count;
                default: return lifts.TowLifts.Count + lifts.ChairLifts.Count + lifts.DetachableLifts.Count;
            }
        }

        private static int Buildings(GameSession session, string designId)
        {
            if (designId == null)
            {
                return 0;
            }

            var count = 0;
            foreach (var b in session.ServiceBuildings.All)
            {
                count += b.DesignId == designId ? 1 : 0;
            }

            foreach (var a in session.Apartments.All)
            {
                count += a.DesignId == designId ? 1 : 0;
            }

            foreach (var h in session.Hotels.All)
            {
                count += h.DesignId == designId ? 1 : 0;
            }

            foreach (var v in session.Venues.All)
            {
                count += v.DesignId == designId ? 1 : 0;
            }

            return count;
        }
    }
}
