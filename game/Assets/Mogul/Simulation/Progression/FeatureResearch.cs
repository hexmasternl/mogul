using System.Collections.Generic;
using Mogul.Simulation.Research;

namespace Mogul.Simulation.Progression
{
    /// <summary>
    /// Ties the feature availability to the research locks (research-locks): a feature is available when one of its
    /// build items is in the research start set or unlocked by an invented project, or when no research project
    /// covers any of its items (slopes, lodging). Everything the build menu lets the player build is therefore
    /// available, and nothing the research tree still locks.
    /// </summary>
    public static class FeatureResearch
    {
        /// <summary>Whether research lets the player build at least one of <paramref name="feature"/>'s items.</summary>
        public static bool IsUnlocked(FeatureDefinition feature, ResearchSystem research)
        {
            if (research == null)
            {
                return true;
            }

            var researchable = false;
            foreach (var item in Items(research))
            {
                if (!feature.Covers(item))
                {
                    continue;
                }

                researchable = true;
                if (research.IsUnlocked(item))
                {
                    return true;
                }
            }

            return !researchable;
        }

        /// <summary>The starting set for a game with <paramref name="research"/>: every feature research unlocks now.</summary>
        public static FeatureStartingSet StartingSet(ResearchSystem research)
        {
            var ids = new List<string>();
            foreach (var feature in FeatureCatalogue.All)
            {
                if (IsUnlocked(feature, research))
                {
                    ids.Add(feature.Id);
                }
            }

            return FeatureStartingSet.Of(ids.ToArray());
        }

        /// <summary>Makes every locked feature that research now unlocks available; returns how many became available.</summary>
        public static int Sync(FeatureAvailability availability, ResearchSystem research)
        {
            var count = 0;
            foreach (var feature in FeatureCatalogue.All)
            {
                if (!availability.IsAvailable(feature.Id) && IsUnlocked(feature, research) && availability.MakeAvailable(feature.Id))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Every build item the research tree knows: its start set and what each project unlocks.</summary>
        private static IEnumerable<string> Items(ResearchSystem research)
        {
            foreach (var item in research.StartSet)
            {
                yield return item;
            }

            foreach (var project in research.Catalogue)
            {
                foreach (var item in project.Unlocks)
                {
                    yield return item;
                }
            }
        }
    }
}
