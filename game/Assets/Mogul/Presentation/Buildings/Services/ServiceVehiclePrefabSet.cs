using System;
using Mogul.Simulation.Services;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>Maps every service vehicle kind (by its stable id, ServiceVehicles) to its prefab (design §6).</summary>
    [CreateAssetMenu(menuName = "Mogul/Service vehicle prefab set", fileName = "ServiceVehiclePrefabSet")]
    public sealed class ServiceVehiclePrefabSet : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip("Stable vehicle kind id, e.g. vehicle.piste-groomer.")]
            public string KindId;
            public ServiceVehicleView Prefab;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        public Entry[] Entries
        {
            get => _entries;
            set => _entries = value ?? Array.Empty<Entry>();
        }

        public ServiceVehicleView Get(ServiceVehicleKind kind)
        {
            var id = ServiceVehicles.IdOf(kind);
            foreach (var e in _entries)
            {
                if (e.KindId == id)
                {
                    return e.Prefab;
                }
            }

            return null;
        }
    }
}
