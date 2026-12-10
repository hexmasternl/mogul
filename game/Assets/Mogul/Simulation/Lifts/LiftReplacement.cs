using System.Collections.Generic;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;

namespace Mogul.Simulation.Lifts
{
    /// <summary>
    /// Which lift types may replace a lift and how long the works take (lift-replacement spec "Eligible target types",
    /// game-play-lift-upgrades design §4).
    /// </summary>
    public static class LiftReplacement
    {
        /// <summary>
        /// The types the lift build tools can build, in tier order and, within a family, from small to large: the tow
        /// lifts, the gondolas and the cable cars.
        /// </summary>
        public static IReadOnlyList<string> BuildToolTypeIds()
        {
            var ids = new List<string>();
            foreach (var t in TowLiftCatalogue.All)
            {
                ids.Add(t.Id);
            }

            foreach (var t in GondolaLiftCatalogue.All)
            {
                ids.Add(t.Id);
            }

            foreach (var t in CableCarCatalogue.All)
            {
                ids.Add(t.Id);
            }

            return ids;
        }

        /// <summary>
        /// The types that may replace a lift of <paramref name="typeId"/>: every build-tool type that is a step up, a
        /// larger variant of the same family or any type of a higher tier, in tier order. Empty for an unknown type.
        /// </summary>
        public static List<string> Targets(string typeId)
        {
            var targets = new List<string>();
            if (!LiftFamilyOf.TryGet(typeId, out var family))
            {
                return targets;
            }

            var all = BuildToolTypeIds();
            var ownRank = RankInFamily(typeId);
            foreach (var id in all)
            {
                var f = LiftFamilyOf.Get(id);
                if (f > family || (f == family && RankInFamily(id) > ownRank))
                {
                    targets.Add(id);
                }
            }

            return targets;
        }

        /// <summary>
        /// The work days of a replacement by <paramref name="targetTypeId"/>, by the new type's family: larger lifts take
        /// longer (tunable).
        /// </summary>
        public static int WorkDays(string targetTypeId)
        {
            if (!LiftFamilyOf.TryGet(targetTypeId, out var family))
            {
                return 0;
            }

            switch (family)
            {
                case LiftFamily.Tow: return 3;
                case LiftFamily.FixedGrip: return 7;
                case LiftFamily.Detachable: return 10;
                case LiftFamily.Gondola: return 14;
                default: return 21;
            }
        }

        /// <summary>The type's place within its family's catalogue, small to large; -1 when it is unknown.</summary>
        private static int RankInFamily(string typeId)
        {
            if (TowLiftCatalogue.TryGet(typeId, out _))
            {
                return IndexOf(TowLiftCatalogue.All, t => t.Id == typeId);
            }

            if (GondolaLiftCatalogue.TryGet(typeId, out _))
            {
                return IndexOf(GondolaLiftCatalogue.All, t => t.Id == typeId);
            }

            if (CableCarCatalogue.TryGet(typeId, out _))
            {
                return IndexOf(CableCarCatalogue.All, t => t.Id == typeId);
            }

            if (Chair.ChairLiftCatalogue.TryGet(typeId, out _))
            {
                return IndexOf(Chair.ChairLiftCatalogue.All, t => t.Id == typeId);
            }

            return Detachable.DetachableLiftCatalogue.TryGet(typeId, out _)
                ? IndexOf(Detachable.DetachableLiftCatalogue.All, t => t.Id == typeId)
                : -1;
        }

        private static int IndexOf<T>(IReadOnlyList<T> list, System.Func<T, bool> match)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (match(list[i]))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
