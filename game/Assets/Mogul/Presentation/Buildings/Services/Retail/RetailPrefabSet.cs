using System;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>Maps every retail design id (RetailCatalogue) to its model prefab (game-play-ski-rental-and-shop task 2.1).</summary>
    [CreateAssetMenu(menuName = "Mogul/Retail prefab set", fileName = "RetailPrefabSet")]
    public sealed class RetailPrefabSet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string DesignId;
            public RetailModelView Prefab;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        public Entry[] Entries
        {
            get => _entries;
            set => _entries = value ?? Array.Empty<Entry>();
        }

        /// <summary>The prefab of <paramref name="designId"/>, or null.</summary>
        public RetailModelView Get(string designId)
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
