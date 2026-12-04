using System;
using UnityEngine;

namespace Mogul.Presentation.Buildings.FoodAndDrink
{
    /// <summary>The prefab of every food and drink design, by catalogue id (assets-restaurants-and-bars task 4.4).</summary>
    [CreateAssetMenu(menuName = "Mogul/Food and drink/Venue prefab set")]
    public sealed class VenuePrefabSet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string DesignId;
            public VenueView Prefab;
        }

        public Entry[] Entries = Array.Empty<Entry>();

        /// <summary>The prefab for <paramref name="designId"/>, or null.</summary>
        public VenueView Get(string designId)
        {
            foreach (var e in Entries)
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
