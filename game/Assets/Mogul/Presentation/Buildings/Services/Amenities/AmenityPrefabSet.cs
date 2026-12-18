using System;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>Maps every amenity design id (AmenityCatalogue) to its model prefab (assets-amenity-models task 2.1).</summary>
    [CreateAssetMenu(menuName = "Mogul/Amenity prefab set", fileName = "AmenityPrefabSet")]
    public sealed class AmenityPrefabSet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string DesignId;
            public AmenityModelView Prefab;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        public Entry[] Entries
        {
            get => _entries;
            set => _entries = value ?? Array.Empty<Entry>();
        }

        /// <summary>The prefab of <paramref name="designId"/>, or null.</summary>
        public AmenityModelView Get(string designId)
        {
            foreach (var e in _entries)
            {
                if (e.DesignId == designId)
                {
                    return e.Prefab;
                }
            }

            return null;
        }
    }
}
