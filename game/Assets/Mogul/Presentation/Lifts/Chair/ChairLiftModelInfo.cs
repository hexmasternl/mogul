using System;
using UnityEngine;

namespace Mogul.Presentation.Lifts.Chair
{
    /// <summary>
    /// The fixed-grip chairlift kit per type (design §6): station and bullwheel prefabs, the tower and chair meshes
    /// the view merges or instances, and the chair measures (sitting points, grip-to-seat, seat width). LOD 0 is
    /// full detail, LOD 1 the far version. Built by ChairLiftPrefabBuilder from the Blender exports.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Chairlift model info", fileName = "ChairLiftModelInfo")]
    public sealed class ChairLiftModelInfo : ScriptableObject
    {
        public const int LodCount = 2;

        /// <summary>The mast socket of a head is this many whole metres below the cable point.</summary>
        public const int HeadOffset = 2;

        /// <summary>
        /// The mast's taper per 1 m segment (art/blender/lifts/chair/chair_kit.py MAST_TAPER): segment k is placed
        /// with an X/Y scale of MastTaper^k, so its foot matches the head of segment k − 1 (design D2).
        /// </summary>
        public const float MastTaper = 0.985f;

        /// <summary>
        /// Distance from the mast axis to its ladder face at the foot of the mast (chair_kit.py MAST_FACE: the
        /// 0.34 m radius of the 8-sided mast times cos 22.5°); a ladder piece on segment k sits MastFace × MastTaper^k
        /// out towards −Z, unscaled.
        /// </summary>
        public const float MastFace = 0.31412f;

        /// <summary>X/Y scale of mast segment <paramref name="k"/> (0 at the foundation).</summary>
        public static float MastScale(int k) => Mathf.Pow(MastTaper, k);

        [Serializable]
        public sealed class Kit
        {
            /// <summary>ChairLiftType id, e.g. lift.chair.quad.</summary>
            public string TypeId;

            public GameObject BaseStation;
            public GameObject TopStation;

            /// <summary>The turning wheel, placed in each station at its pivot and spun by the cable offset.</summary>
            public GameObject Bullwheel;

            /// <summary>Index = LOD. Head pivot = cable point.</summary>
            public Mesh[] HeadSupport = new Mesh[LodCount];
            public Mesh[] HeadCompression = new Mesh[LodCount];

            /// <summary>Whole chairs, pivot at the grip, hanging along -Y, facing +Z.</summary>
            public Mesh[] ChairBarUp = new Mesh[LodCount];
            public Mesh[] ChairBarDown = new Mesh[LodCount];

            /// <summary>Middle of each place on the seat, in the chair frame.</summary>
            public Vector3[] SittingPoints = Array.Empty<Vector3>();

            public float SeatWidth;
        }

        [SerializeField] private Kit[] _kits = Array.Empty<Kit>();
        [SerializeField] private Mesh[] _towerFoundation = new Mesh[LodCount];
        [SerializeField] private Mesh[] _towerMastSegment = new Mesh[LodCount];
        [SerializeField] private Mesh[] _towerLadder = new Mesh[LodCount];
        [SerializeField] private float _gripToSeat = 2.7f;
        [SerializeField] private Material _palette;
        [SerializeField] private Material _cable;

        public Kit[] Kits
        {
            get => _kits;
            set => _kits = value ?? Array.Empty<Kit>();
        }

        /// <summary>The concrete foundation, standing on the ground at the mast axis (shared by every type).</summary>
        public Mesh[] TowerFoundation
        {
            get => _towerFoundation;
            set => _towerFoundation = value;
        }

        /// <summary>A 1 m tapered mast piece; stacked, segment k scaled by <see cref="MastScale"/> in X/Y.</summary>
        public Mesh[] TowerMastSegment
        {
            get => _towerMastSegment;
            set => _towerMastSegment = value;
        }

        /// <summary>A 1 m ladder piece (rails and three rungs 0.33 m apart), placed unscaled on the mast face (LOD 0).</summary>
        public Mesh[] TowerLadder
        {
            get => _towerLadder;
            set => _towerLadder = value;
        }

        public float GripToSeat
        {
            get => _gripToSeat;
            set => _gripToSeat = value;
        }

        /// <summary>The shared palette detail material (MogulPaletteDetail: Detail UV and AO), for towers and chairs.</summary>
        public Material Palette
        {
            get => _palette;
            set => _palette = value;
        }

        /// <summary>The shared Mogul/Cable material (the tow lift cable).</summary>
        public Material Cable
        {
            get => _cable;
            set => _cable = value;
        }

        public Kit Get(string typeId) => Array.Find(_kits, k => k.TypeId == typeId);
    }
}
