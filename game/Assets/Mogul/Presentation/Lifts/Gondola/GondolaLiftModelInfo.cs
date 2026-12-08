using System;
using Mogul.Simulation.Lifts.Gondola;
using UnityEngine;

namespace Mogul.Presentation.Lifts.Gondola
{
    /// <summary>
    /// The gondola kit per type (game-play-gondola-lift design §8, specs/gondola-models): base, top and mid-station and
    /// bullwheel prefabs, the tower head and cabin meshes the view merges or instances, and the cabin measures (sitting
    /// points, submeshes, parking slots). Cabins come with their doors closed and open; each cabin mesh has the
    /// palette (submesh 0), the snow-collecting roof, the see-through windows and the body, which the view draws with
    /// the palette offset of the lift's cabin colour. LOD 0 is full detail, LOD 1 the far version. Built by
    /// GondolaLiftPrefabBuilder from the Blender exports (art/blender/lifts/gondola).
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Gondola lift model info", fileName = "GondolaLiftModelInfo")]
    public sealed class GondolaLiftModelInfo : ScriptableObject
    {
        public const int LodCount = 2;

        /// <summary>The mast socket of a head is this many whole metres below the cable point.</summary>
        public const int HeadOffset = 2;

        [Serializable]
        public sealed class Kit
        {
            /// <summary>GondolaLiftType id, e.g. lift.gondola.8.</summary>
            public string TypeId;

            public GameObject BaseStation;
            public GameObject TopStation;
            public GameObject MidStation;

            /// <summary>The turning wheel, placed in the base and top station at its pivot and spun by the cable travel.</summary>
            public GameObject Bullwheel;

            /// <summary>Index = LOD. Head pivot = cable point.</summary>
            public Mesh[] HeadSupport = new Mesh[LodCount];
            public Mesh[] HeadCompression = new Mesh[LodCount];

            /// <summary>Whole cabins, pivot at the grip, hanging along -Y, facing +Z, doors on +X; index = LOD.</summary>
            public Mesh[] CabinClosed = new Mesh[LodCount];
            public Mesh[] CabinOpen = new Mesh[LodCount];

            /// <summary>The cabin submeshes (same in both poses and LODs): snow-collecting roof, windows, body.</summary>
            public int RoofSubmesh = 1;
            public int WindowSubmesh = 2;
            public int BodySubmesh = 3;

            /// <summary>Middle of each place on the two benches, in the cabin frame (back bench first).</summary>
            public Vector3[] SittingPoints = Array.Empty<Vector3>();

            /// <summary>Grip points of the spare cabins on the base station's parking rail, in the station frame.</summary>
            public Vector3[] ParkingSlots = Array.Empty<Vector3>();

            /// <summary>Cabin width across the line (m).</summary>
            public float CabinWidth;

            public Mesh Cabin(GondolaDoorPose doors, int lod) => doors == GondolaDoorPose.Open ? CabinOpen[lod] : CabinClosed[lod];
        }

        [SerializeField] private Kit[] _kits = Array.Empty<Kit>();
        [SerializeField] private Mesh[] _towerFoundation = new Mesh[LodCount];
        [SerializeField] private Mesh[] _towerMastSegment = new Mesh[LodCount];
        [SerializeField] private Vector2[] _colourOffsets = new Vector2[GondolaCabinColours.Count];
        [SerializeField] private Material _palette;
        [SerializeField] private Material _cable;
        [SerializeField] private Material _glass;
        [SerializeField] private Material _roof;

        public Kit[] Kits
        {
            get => _kits;
            set => _kits = value ?? Array.Empty<Kit>();
        }

        /// <summary>The concrete foundation of the fixed-grip kit, standing on the ground at the mast axis.</summary>
        public Mesh[] TowerFoundation
        {
            get => _towerFoundation;
            set => _towerFoundation = value;
        }

        /// <summary>A 1 m piece of the wide mast (the detachable kit's Tower_MastSegment_L); stacked, never scaled.</summary>
        public Mesh[] TowerMastSegment
        {
            get => _towerMastSegment;
            set => _towerMastSegment = value;
        }

        /// <summary>
        /// Palette UV offset per <see cref="GondolaCabinColours"/> entry: added to the body's UVs (which sit on the first
        /// colour's swatch) to move them onto that colour's swatch. Offset 0 is (0, 0).
        /// </summary>
        public Vector2[] ColourOffsets
        {
            get => _colourOffsets;
            set => _colourOffsets = value;
        }

        public Material Palette
        {
            get => _palette;
            set => _palette = value;
        }

        /// <summary>The shared Mogul/Cable material.</summary>
        public Material Cable
        {
            get => _cable;
            set => _cable = value;
        }

        /// <summary>MogulCabinGlass: the shared tinted see-through window material.</summary>
        public Material Glass
        {
            get => _glass;
            set => _glass = value;
        }

        /// <summary>MogulRoofSlate: the shared snow-collecting roof material.</summary>
        public Material Roof
        {
            get => _roof;
            set => _roof = value;
        }

        public Kit Get(string typeId) => Array.Find(_kits, k => k.TypeId == typeId);
    }
}
