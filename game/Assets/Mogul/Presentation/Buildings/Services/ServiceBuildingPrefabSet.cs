using System;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>Maps every service building design id (ServiceBuildingCatalogue) to its prefab (design §6).</summary>
    [CreateAssetMenu(menuName = "Mogul/Service building prefab set", fileName = "ServiceBuildingPrefabSet")]
    public sealed class ServiceBuildingPrefabSet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string DesignId;
            public ServiceBuildingView Prefab;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        [Tooltip("The vehicles parked at the buildings.")]
        [SerializeField] private ServiceVehiclePrefabSet _vehicles;

        public Entry[] Entries
        {
            get => _entries;
            set => _entries = value ?? Array.Empty<Entry>();
        }

        public ServiceVehiclePrefabSet Vehicles
        {
            get => _vehicles;
            set => _vehicles = value;
        }

        public ServiceBuildingView Get(string designId)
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
