using System;
using UnityEngine;

namespace Mogul.Presentation.Lifts.Tow
{
    /// <summary>
    /// The tow lift kit per type (design §6): station prefabs, and the pole and carrier meshes the lift view
    /// merges or instances itself. LOD 0 is full detail, LOD 1 the far version. Built by TowLiftPrefabBuilder.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Tow lift prefab set", fileName = "TowLiftPrefabSet")]
    public sealed class TowLiftPrefabSet : ScriptableObject
    {
        public const int LodCount = 2;

        [Serializable]
        public sealed class Kit
        {
            /// <summary>TowLiftType id, e.g. lift.tow.button.</summary>
            public string TypeId;

            public GameObject BaseStation;
            public GameObject TopStation;

            /// <summary>The turning wheel, placed in each station at its pivot and spun by the cable offset.</summary>
            public GameObject Bullwheel;

            /// <summary>Index = LOD. Mast is a 1 m unit tube; Head's pivot is the cable point.</summary>
            public Mesh[] PoleFoundation = new Mesh[LodCount];
            public Mesh[] PoleMast = new Mesh[LodCount];
            public Mesh[] PoleHead = new Mesh[LodCount];

            /// <summary>Carrier pieces: clamp and spring box, the 1 m rod or cord, and the disc or bar.</summary>
            public Mesh[] CarrierHead = new Mesh[LodCount];
            public Mesh[] CarrierRod = new Mesh[LodCount];
            public Mesh[] CarrierEnd = new Mesh[LodCount];

            /// <summary>The empty pose in one mesh (rod pulled up, disc or bar about 1.5 m under the cable).</summary>
            public Mesh[] CarrierEmpty = new Mesh[LodCount];
        }

        [SerializeField] private Kit[] _kits = Array.Empty<Kit>();
        [SerializeField] private Material _palette;
        [SerializeField] private Material _cable;
        [SerializeField] private Material _ghost;
        [SerializeField] private Material _ghostInvalid;
        [SerializeField] private Material _marker;

        public Kit[] Kits
        {
            get => _kits;
            set => _kits = value ?? Array.Empty<Kit>();
        }

        /// <summary>The shared palette material the pole and carrier meshes are drawn with.</summary>
        public Material Palette
        {
            get => _palette;
            set => _palette = value;
        }

        /// <summary>The Mogul/Cable material the cable ribbons are drawn with.</summary>
        public Material Cable
        {
            get => _cable;
            set => _cable = value;
        }

        /// <summary>Previews: the palette at 60% opacity.</summary>
        public Material Ghost
        {
            get => _ghost;
            set => _ghost = value;
        }

        /// <summary>Previews: the ghost tinted with the design system's invalid colour (#c42b1c).</summary>
        public Material GhostInvalid
        {
            get => _ghostInvalid;
            set => _ghostInvalid = value;
        }

        /// <summary>Previews: unlit marker for cleared-tree rings and warning signs (colour set per renderer).</summary>
        public Material Marker
        {
            get => _marker;
            set => _marker = value;
        }

        public Kit Get(string typeId) => Array.Find(_kits, k => k.TypeId == typeId);
    }
}
