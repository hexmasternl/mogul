using System;
using UnityEngine;

namespace Mogul.Presentation.Buildings
{
    /// <summary>Maps every apartment design id (ApartmentCatalogue) to its prefab (apartment design §6).</summary>
    [CreateAssetMenu(menuName = "Mogul/Apartment prefab set", fileName = "ApartmentPrefabSet")]
    public sealed class ApartmentPrefabSet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string DesignId;
            public ApartmentView Prefab;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        public Entry[] Entries
        {
            get => _entries;
            set => _entries = value ?? Array.Empty<Entry>();
        }

        public ApartmentView Get(string designId)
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
