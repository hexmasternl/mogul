using System;
using UnityEngine;

namespace Mogul.Presentation.Lifts.CableCar
{
    /// <summary>
    /// Station frame: a station prefab's origin is CableCarLine's Base (or Top) point, the platform end where a cabin
    /// stops, on the line centre at station ground (the base) or at the deck bottom = ground at that point (the top,
    /// whose plinth is generated below its outline); +Z points along the line (up the line), so the base footprint lies
    /// mostly behind the origin and the top footprint mostly beyond it. The cabins stop with their floor centre at
    /// (±6, PlatformHeight, 0); the station's track rope support is right above at (±6 ± 0.5, PlatformHeight + Hanger, 0).
    /// The aerial cable car kit (game-play-cable-car design §9, task 5.2): per type the base and top station prefabs
    /// with their rope and stop points, the cabin in its doors-closed and doors-open prefabs and meshes with the
    /// standing points and hanger, and the shared bullwheel and lattice tower pieces with their saddles. LOD 0 is
    /// full detail, LOD 1 the far version. Built by CableCarPrefabBuilder from the Blender exports
    /// (art/blender/lifts/cablecar). Every point is in its part's local frame (metres, +Z up the line, +Y up).
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Cable car model info", fileName = "CableCarModelInfo")]
    public sealed class CableCarModelInfo : ScriptableObject
    {
        public const int LodCount = 2;

        /// <summary>The two tracks' centres are this far apart (cable-car-models spec).</summary>
        public const float TrackSpacing = 12f;

        /// <summary>The two track ropes of a track are this far either side of its centre.</summary>
        public const float TrackRopeHalfGauge = 0.5f;

        /// <summary>The haul rope runs this far above the track ropes, on the track centre.</summary>
        public const float HaulRopeAbove = 1.2f;

        /// <summary>Cabin floor (the cabin path) to the track ropes the carriage runs on (design §3).</summary>
        public const float Hanger = 6f;

        /// <summary>Platforms (the cabin floor at a stop) above the station's pivot (CableCarLayout.PlatformHeight).</summary>
        public const float PlatformHeight = 1f;

        /// <summary>Groove radius of the horizontal bullwheel, 4 m across (CableCarLayout.BullwheelDiameter).</summary>
        public const float BullwheelRadius = 2f;

        /// <summary>
        /// Station footprints in the station frame (CableCarLayout): the base is 30 m along the line (local z from
        /// BaseAhead - BaseLength = -22 to BaseAhead = +8) by 18 m across (x ±9); the top is 24 m along (z from -TopAhead = -6
        /// to +18) by 16 m across (x ±8). Every part of a station model lies inside its footprint.
        /// </summary>
        public const float BaseLength = 30f, BaseWidth = 18f, BaseAhead = 8f;

        public const float TopLength = 24f, TopWidth = 16f, TopAhead = 6f;

        /// <summary>The base footprint in the station frame (x, z).</summary>
        public static Rect BaseFootprint => Rect.MinMaxRect(-BaseWidth / 2, BaseAhead - BaseLength, BaseWidth / 2, BaseAhead);

        /// <summary>The top footprint in the station frame (x, z); also the plinth outline.</summary>
        public static Rect TopFootprint => Rect.MinMaxRect(-TopWidth / 2, -TopAhead, TopWidth / 2, TopLength - TopAhead);

        /// <summary>A tower's lattice comes in sections of this height, stacked from the ground.</summary>
        public const float TowerSectionHeight = 5f;

        /// <summary>The tower head's lattice reaches this far below its pivot (the saddle line).</summary>
        public const float TowerHeadDrop = 5f;

        /// <summary>The distance an open door leaf has slid along the cabin side (and 0.1 m out).</summary>
        public const float DoorSlide = 0.9f;

        /// <summary>Sections under the head of a tower whose saddles are <paramref name="height"/> m above the ground.</summary>
        public static int TowerSections(float height) => Mathf.RoundToInt((height - TowerHeadDrop) / TowerSectionHeight);

        /// <summary>A station of one type: the prefab and its points, sorted by local x (left track first).</summary>
        [Serializable]
        public sealed class Station
        {
            /// <summary>LODGroup prefab. The bullwheel is a separate part (<see cref="Bullwheel"/>) placed at <see cref="BullwheelPivot"/>.</summary>
            public GameObject Prefab;

            /// <summary>The four track rope points on the station's saddle rails above the stopped cabins (z = 0), where the
            /// line's track ropes start (CableCarPath's station support: platform + hanger).</summary>
            public Vector3[] TrackSaddles = Array.Empty<Vector3>();

            /// <summary>The two haul rope points above the track centres at z = 0.</summary>
            public Vector3[] HaulSaddles = Array.Empty<Vector3>();

            /// <summary>Where each track's cabin floor centre is when the cabin stands at the platforms.</summary>
            public Vector3[] StopPoints = Array.Empty<Vector3>();

            /// <summary>Centre of the horizontal haul rope wheel at haul rope height (drive at the base, return at the top).</summary>
            public Vector3 BullwheelPivot;

            /// <summary>CableCarLine.Entrance (base: 10 m behind the footprint, z = -32) or Exit (top: 8 m beyond it, z = +26), at y = 0.</summary>
            public Vector3 Access;

            /// <summary>Top station only: the corners of the deck bottom the plinth is skirted down from (y = 0).</summary>
            public Vector3[] PlinthOutline = Array.Empty<Vector3>();

            /// <summary>Local bounds of the full-detail model; inside <see cref="BaseFootprint"/> or <see cref="TopFootprint"/>.</summary>
            public Bounds Bounds;
        }

        [Serializable]
        public sealed class Kit
        {
            /// <summary>CableCarType id: lift.cablecar.80, lift.cablecar.100 or lift.cablecar.150.</summary>
            public string TypeId;

            /// <summary>People per cabin (one standing point each).</summary>
            public int CabinSize;

            public Station Base = new Station();
            public Station Top = new Station();

            /// <summary>Whole cabin prefabs (body, carriage, hanger and doors in one LODGroup), pivot at the floor centre.</summary>
            public GameObject CabinDoorsClosed;
            public GameObject CabinDoorsOpen;

            /// <summary>Index = LOD. The cabin without its door leaves; submesh <see cref="CoverSubmesh"/> is the glass.</summary>
            public Mesh[] Cabin = new Mesh[LodCount];

            /// <summary>Index = LOD. The door leaves of both sides, in the cabin frame, closed and slid open.</summary>
            public Mesh[] DoorsClosed = new Mesh[LodCount];
            public Mesh[] DoorsOpen = new Mesh[LodCount];

            /// <summary>The submesh of the cabin and door meshes that is MogulCoverGlass (the rest is the palette).</summary>
            public int CoverSubmesh = 1;

            /// <summary>One point per person on the cabin floor, in the cabin frame.</summary>
            public Vector3[] StandingPoints = Array.Empty<Vector3>();

            /// <summary>The swing pivot: the carriage on the track ropes, <see cref="Hanger"/> above the floor centre.</summary>
            public Vector3 HangerPivot;

            /// <summary>Outside length (along the line) and width of the cabin.</summary>
            public Vector2 CabinSize2D;
        }

        [SerializeField] private Kit[] _kits = Array.Empty<Kit>();
        [SerializeField] private GameObject _bullwheel;
        [SerializeField] private Mesh[] _bullwheelMeshes = new Mesh[LodCount];
        [SerializeField] private Mesh[] _towerFoot = new Mesh[LodCount];
        [SerializeField] private Mesh[] _towerSection = new Mesh[LodCount];
        [SerializeField] private Mesh[] _towerHead = new Mesh[LodCount];
        [SerializeField] private Vector3[] _towerSaddles = Array.Empty<Vector3>();
        [SerializeField] private Vector3[] _towerHaulRollers = Array.Empty<Vector3>();
        [SerializeField] private Material _palette;
        [SerializeField] private Material _cable;
        [SerializeField] private Material _cover;
        [SerializeField] private Material _roof;

        public Kit[] Kits
        {
            get => _kits;
            set => _kits = value ?? Array.Empty<Kit>();
        }

        /// <summary>The horizontal haul rope wheel (groove radius <see cref="BullwheelRadius"/>), pivot at its centre; spun by the view.</summary>
        public GameObject Bullwheel
        {
            get => _bullwheel;
            set => _bullwheel = value;
        }

        public Mesh[] BullwheelMeshes
        {
            get => _bullwheelMeshes;
            set => _bullwheelMeshes = value;
        }

        /// <summary>Four concrete feet, standing on the ground at the tower axis.</summary>
        public Mesh[] TowerFoot
        {
            get => _towerFoot;
            set => _towerFoot = value;
        }

        /// <summary>A 5 m lattice section from y = 0 to 5; stacked, never scaled.</summary>
        public Mesh[] TowerSection
        {
            get => _towerSection;
            set => _towerSection = value;
        }

        /// <summary>Top lattice, gantry, saddles and haul rope rollers; pivot = the saddle line on the tower axis.</summary>
        public Mesh[] TowerHead
        {
            get => _towerHead;
            set => _towerHead = value;
        }

        /// <summary>The four track rope points on the head's saddles (y = 0), sorted by x.</summary>
        public Vector3[] TowerSaddles
        {
            get => _towerSaddles;
            set => _towerSaddles = value;
        }

        /// <summary>The two haul rope points on the head's roller batteries, sorted by x.</summary>
        public Vector3[] TowerHaulRollers
        {
            get => _towerHaulRollers;
            set => _towerHaulRollers = value;
        }

        public Material Palette
        {
            get => _palette;
            set => _palette = value;
        }

        /// <summary>The shared Mogul/Cable material for the generated track and haul ropes.</summary>
        public Material Cable
        {
            get => _cable;
            set => _cable = value;
        }

        /// <summary>MogulCoverGlass: the shared tinted glass of the cabins.</summary>
        public Material Cover
        {
            get => _cover;
            set => _cover = value;
        }

        /// <summary>The snow-collecting roof material the station roofs import with (MogulRoofSlate on Mogul/SnowLit).</summary>
        public Material Roof
        {
            get => _roof;
            set => _roof = value;
        }

        public Kit Get(string typeId) => Array.Find(_kits, k => k.TypeId == typeId);
    }
}
