using System;
using Mogul.Simulation.Lifts.Detachable;
using UnityEngine;

namespace Mogul.Presentation.Lifts.Detachable
{
    /// <summary>
    /// The detachable chairlift kit per type (design §6): terminal and bullwheel prefabs, the tower and chair meshes
    /// the view merges or instances, and the chair measures (sitting points, grip-to-seat, seat width). Chairs come
    /// in the six <see cref="DetachableChairPose"/>s; the cover poses carry the cover as their own submesh. LOD 0 is
    /// full detail, LOD 1 the far version. Built by DetachableLiftPrefabBuilder from the Blender exports.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Detachable lift model info", fileName = "DetachableLiftModelInfo")]
    public sealed class DetachableLiftModelInfo : ScriptableObject
    {
        public const int LodCount = 2;

        public const int PoseCount = 6;

        /// <summary>The mast socket of a head is this many whole metres below the cable point.</summary>
        public const int HeadOffset = 2;

        [Serializable]
        public sealed class Kit
        {
            /// <summary>DetachableLiftType id, e.g. lift.detachable.quad.</summary>
            public string TypeId;

            public GameObject BaseTerminal;
            public GameObject TopTerminal;

            /// <summary>The turning wheel, placed in each terminal at its pivot and spun by the cable travel.</summary>
            public GameObject Bullwheel;

            /// <summary>Index = LOD. Head pivot = cable point.</summary>
            public Mesh[] HeadSupport = new Mesh[LodCount];
            public Mesh[] HeadCompression = new Mesh[LodCount];

            /// <summary>Whole chairs, pivot at the grip, hanging along -Y, facing +Z; index = pose × LodCount + LOD.</summary>
            public Mesh[] Chairs = new Mesh[PoseCount * LodCount];

            /// <summary>The submesh of a cover pose that holds the cover (the rest is submesh 0, the palette).</summary>
            public int CoverSubmesh = 1;

            /// <summary>Middle of each place on the seat, in the chair frame.</summary>
            public Vector3[] SittingPoints = Array.Empty<Vector3>();

            public float SeatWidth;

            public Mesh Chair(DetachableChairPose pose, int lod) => Chairs[(int)pose * LodCount + lod];

            public static bool HasCover(DetachableChairPose pose) => pose >= DetachableChairPose.BarUpCoverOpen;
        }

        [SerializeField] private Kit[] _kits = Array.Empty<Kit>();
        [SerializeField] private Mesh[] _towerFoundation = new Mesh[LodCount];
        [SerializeField] private Mesh[] _towerMastSegment = new Mesh[LodCount];
        [SerializeField] private float _gripToSeat = DetachableLiftCatalogue.GripToSeat;
        [SerializeField] private Material _palette;
        [SerializeField] private Material _cable;
        [SerializeField] private Material _cover;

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

        /// <summary>A 1 m piece of the wider mast (Tower_MastSegment_L) with its ladder; stacked, never scaled.</summary>
        public Mesh[] TowerMastSegment
        {
            get => _towerMastSegment;
            set => _towerMastSegment = value;
        }

        public float GripToSeat
        {
            get => _gripToSeat;
            set => _gripToSeat = value;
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

        /// <summary>MogulCoverGlass: the transparent, shadowless chair cover material.</summary>
        public Material Cover
        {
            get => _cover;
            set => _cover = value;
        }

        public Kit Get(string typeId) => Array.Find(_kits, k => k.TypeId == typeId);
    }
}
