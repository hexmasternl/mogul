using System;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Lodging
{
    /// <summary>
    /// Maps every lodging design id (<c>chalet.small</c> … <c>hostel.large</c>, lodging-catalogue spec) to its model
    /// prefab (game-play-chalets-guesthouses-hostels tasks 3.1–3.3). Written by LodgingPrefabBuilder.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Lodging prefab set", fileName = "LodgingPrefabSet")]
    public sealed class LodgingPrefabSet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string DesignId;
            public LodgingModelView Prefab;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        public Entry[] Entries
        {
            get => _entries;
            set => _entries = value ?? Array.Empty<Entry>();
        }

        /// <summary>The prefab of <paramref name="designId"/>, or null.</summary>
        public LodgingModelView Get(string designId)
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
