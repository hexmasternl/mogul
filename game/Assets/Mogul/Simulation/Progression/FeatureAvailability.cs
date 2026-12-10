using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Progression
{
    /// <summary>What other systems read of the feature availability (feature-availability spec).</summary>
    public interface IFeatureAvailability
    {
        /// <summary>Whether a catalogue feature is available; false for a locked or unknown feature.</summary>
        bool IsAvailable(string featureId);

        /// <summary>Whether any feature of <paramref name="group"/> is available.</summary>
        bool AnyAvailable(FeatureGroup group);

        /// <summary>Whether any of <paramref name="featureIds"/> is available.</summary>
        bool AnyAvailable(params string[] featureIds);

        /// <summary>Raised once when a locked feature becomes available, naming it.</summary>
        event Action<string> Changed;
    }

    /// <summary>The features a game starts with (design §2); the default is every catalogue feature.</summary>
    public sealed class FeatureStartingSet
    {
        private FeatureStartingSet(IEnumerable<string> ids)
        {
            var list = new List<string>();
            foreach (var id in ids)
            {
                if (!FeatureCatalogue.Contains(id))
                {
                    throw new ArgumentException($"No feature '{id}' in the catalogue.", nameof(ids));
                }

                if (!list.Contains(id))
                {
                    list.Add(id);
                }
            }

            Ids = list;
        }

        /// <summary>The starting features, in the order given.</summary>
        public IReadOnlyList<string> Ids { get; }

        /// <summary>Every catalogue feature: the new-game default until research sets a real starting set.</summary>
        public static FeatureStartingSet All
        {
            get
            {
                var ids = new List<string>();
                foreach (var d in FeatureCatalogue.All)
                {
                    ids.Add(d.Id);
                }

                return new FeatureStartingSet(ids);
            }
        }

        /// <summary>Only <paramref name="ids"/>; throws for an id the catalogue does not have.</summary>
        public static FeatureStartingSet Of(params string[] ids) => new FeatureStartingSet(ids ?? Array.Empty<string>());
    }

    /// <summary>
    /// Which buildable features are available in one game (feature-availability spec; design §2). Starts from a
    /// <see cref="FeatureStartingSet"/>; a feature can be made available, never locked again. Depends only on the
    /// starting set and the features made available since.
    /// </summary>
    public sealed class FeatureAvailability : IFeatureAvailability
    {
        private readonly HashSet<string> _available = new HashSet<string>();

        public FeatureAvailability(FeatureStartingSet startingSet = null)
        {
            foreach (var id in (startingSet ?? FeatureStartingSet.All).Ids)
            {
                _available.Add(id);
            }
        }

        public event Action<string> Changed;

        /// <summary>How many catalogue features are available.</summary>
        public int Count => _available.Count;

        public bool IsAvailable(string featureId) => featureId != null && _available.Contains(featureId);

        public bool AnyAvailable(FeatureGroup group)
        {
            foreach (var d in FeatureCatalogue.All)
            {
                if (d.Group == group && _available.Contains(d.Id))
                {
                    return true;
                }
            }

            return false;
        }

        public bool AnyAvailable(params string[] featureIds)
        {
            if (featureIds == null)
            {
                return false;
            }

            foreach (var id in featureIds)
            {
                if (IsAvailable(id))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Makes a locked feature available and raises <see cref="Changed"/> once; does nothing for an available one.
        /// Throws for an id the catalogue does not have. Returns whether the state changed.
        /// </summary>
        public bool MakeAvailable(string featureId)
        {
            if (!FeatureCatalogue.Contains(featureId))
            {
                throw new ArgumentException($"No feature '{featureId}' in the catalogue.", nameof(featureId));
            }

            if (!_available.Add(featureId))
            {
                return false;
            }

            Changed?.Invoke(featureId);
            return true;
        }
    }
}
