using System.Collections.Generic;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Session;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Lifts.Detachable
{
    /// <summary>
    /// Draws one detachable chairlift (design §7): the terminal prefabs at the line ends with their bullwheels turning
    /// by the cable travelled, the towers merged into one mesh per LOD (foundation + stacked 1 m wide mast segments +
    /// head at the cable point), the cable ribbon, and the chairs instanced per pose and LOD with the swing weighted
    /// by where each chair is (on the cable or held by the rail). The root sits at Y = minus the map profile's valley floor so children are
    /// placed by altitude.
    /// </summary>
    public sealed class DetachableLiftView : MonoBehaviour, Mogul.Presentation.Visitors.ILiftRiderAnchor
    {
        /// <summary>Riders sit on the chairs as drawn this frame (game-play-real-time-motion design §3).</summary>
        public string RidePose => "Ride_Chair";

        public bool TryPlace(int carrier, int place, Mogul.Simulation.Visitors.Appearance.VisitorSport sport, float heightScale,
            out Mogul.Presentation.Visitors.RiderPlacement placement)
        {
            placement = default;
            if (Chairs == null || Lift == null || carrier < 0 || carrier >= Lift.ChairCount || Lift.RidersOn(carrier) == 0)
            {
                return false;
            }

            placement = Mogul.Presentation.Visitors.LiftRiderAnchors.OnChair(Chairs.ChairMatrix(carrier), Lift.Type.Seats, place, sport, heightScale);
            return true;
        }

        /// <summary>The towers switch to LOD1 when the camera is further than this from the nearest point of the line.</summary>
        public const float TowerLod1Distance = 400f;

        private DetachableLiftModelInfo _info;
        private DetachableLiftModelInfo.Kit _kit;
        private MeshRenderer[] _towerRenderers = new MeshRenderer[0];
        private Transform _baseWheel;
        private Transform _topWheel;
        private Mesh _cableMesh;

        public DetachableLift Lift { get; private set; }

        public DetachableCablePath Path => Lift.Path;

        public GameObject BaseTerminal { get; private set; }

        public GameObject TopTerminal { get; private set; }

        /// <summary>The merged tower mesh per LOD (index = LOD).</summary>
        public Mesh[] TowerMeshes { get; private set; } = new Mesh[0];

        /// <summary>Current wheel angle about +Y in degrees (both wheels turn together).</summary>
        public float WheelAngleDegrees { get; private set; }

        /// <summary>The towers' active LOD (0 or 1); the whole line switches together.</summary>
        public int TowerLod { get; private set; }

        /// <summary>The cable ribbon: one closed loop round both bullwheels and every sheave, one renderer.</summary>
        public MeshRenderer Cable { get; private set; }

        /// <summary>The instanced chairs.</summary>
        public DetachableChairDrawer Chairs { get; private set; }

        /// <summary>Forces the chairs' LOD (0 or 1), or -1 for the distance buckets.</summary>
        public int ForceChairLod { get; set; } = -1;

        /// <summary>The lift's swing (one pendulum; each chair takes it times its track swing weight).</summary>
        public ChairSwing Swing { get; } = new ChairSwing(DetachableLiftCatalogue.GripToSeat);

        public static DetachableLiftView Create(MapProfile profile, Transform parent, DetachableLiftModelInfo info, DetachableLift lift)
        {
            var go = new GameObject($"Detachable lift {lift.Id} ({lift.Type.DisplayName})");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, -profile.ValleyFloor, 0f);
            var view = go.AddComponent<DetachableLiftView>();
            view.Build(info, lift);
            return view;
        }

        private void Build(DetachableLiftModelInfo info, DetachableLift lift)
        {
            _info = info;
            _kit = info.Get(lift.Type.Id);
            Lift = lift;
            Mogul.Presentation.Visitors.LiftRiderAnchors.Register(lift.Id, this);
            var line = lift.Line;
            var yaw = Quaternion.Euler(0f, line.Frame.YawDegrees, 0f);
            BaseTerminal = Terminal(_kit.BaseTerminal, line.BaseGround, Path.BaseGroundAltitude, yaw, "Base terminal", out _baseWheel);
            TopTerminal = Terminal(_kit.TopTerminal, line.TopGround, Path.TopGroundAltitude, yaw, "Top terminal", out _topWheel);
            BuildTowers(yaw);
            BuildCable();
            Chairs = new DetachableChairDrawer(lift, _kit, info.Palette, info.Cover);
            UpdateWheels(0f);
        }

        private void BuildCable()
        {
            var go = new GameObject("Cable");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _cableMesh = TowCableMesh.Build(Lift.Loop);
            Cable = go.AddComponent<MeshRenderer>();
            Cable.sharedMaterial = _info.Cable;
            Cable.shadowCastingMode = ShadowCastingMode.Off;
            Cable.receiveShadows = false;
            Cable.lightProbeUsage = LightProbeUsage.Off;
            Cable.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private GameObject Terminal(GameObject prefab, float2 at, float altitude, Quaternion yaw, string name, out Transform wheel)
        {
            var terminal = Instantiate(prefab, transform);
            terminal.name = name;
            terminal.transform.SetLocalPositionAndRotation(new Vector3(at.x, altitude, at.y), yaw);
            NumberSign(terminal, Lift.Id);
            wheel = Instantiate(_kit.Bullwheel, terminal.transform).transform;
            wheel.name = "Bullwheel";
            wheel.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return terminal;
        }

        /// <summary>The sign meshes copied for this lift (destroyed with the view).</summary>
        private readonly List<Mesh> _signMeshes = new List<Mesh>();

        /// <summary>The number the terminals' lift signs show: the lift's id, its place in the resort's build order.</summary>
        public int SignNumber { get; private set; }

        /// <summary>
        /// Points the terminal's sign digits (the <c>_Sign_</c> child, game-art-detail-detachable-lifts 2.3) at the
        /// lift's number, as the chair and tow lifts do: the sign mesh is copied once and its two digit quads re-pointed
        /// in UV0; the shared material stays.
        /// </summary>
        private void NumberSign(GameObject terminal, int number)
        {
            foreach (var filter in terminal.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || !filter.name.Contains("_Sign_"))
                {
                    continue;
                }

                var mesh = Instantiate(filter.sharedMesh);
                mesh.name = filter.sharedMesh.name + $" #{number}";
                var uv = new List<Vector2>(mesh.vertexCount);
                mesh.GetUVs(0, uv);
                LiftSignGlyphs.PointAt(uv, 0, uv.Count, number);
                mesh.SetUVs(0, uv);
                filter.sharedMesh = mesh;
                _signMeshes.Add(mesh);
                SignNumber = number;
            }
        }

        /// <summary>Map position and ground altitude of tower <paramref name="i"/>.</summary>
        public Vector3 TowerGround(int i)
        {
            var at = Lift.Line.Frame.ToMap(new float2(0f, Lift.Line.Towers[i].DistanceAlong));
            return new Vector3(at.x, Path.TowerGround[i], at.y);
        }

        /// <summary>The cable point at tower <paramref name="i"/> (where its head's pivot sits).</summary>
        public Vector3 TowerHead(int i) => TowerGround(i) + Vector3.up * Lift.Line.Towers[i].Height;

        private void BuildTowers(Quaternion yaw)
        {
            var towers = Lift.Line.Towers;
            if (towers.Count == 0)
            {
                return;
            }

            var root = new GameObject("Towers");
            root.transform.SetParent(transform, false);
            _towerRenderers = new MeshRenderer[DetachableLiftModelInfo.LodCount];
            TowerMeshes = new Mesh[DetachableLiftModelInfo.LodCount];
            for (var lod = 0; lod < _towerRenderers.Length; lod++)
            {
                var combine = new List<CombineInstance>(towers.Count * 30);
                for (var i = 0; i < towers.Count; i++)
                {
                    var ground = TowerGround(i);
                    Add(combine, _info.TowerFoundation[lod], Matrix4x4.TRS(ground, yaw, Vector3.one));
                    var segments = towers[i].Height - DetachableLiftModelInfo.HeadOffset;
                    for (var k = 0; k < segments; k++)
                    {
                        Add(combine, _info.TowerMastSegment[lod], Matrix4x4.TRS(ground + Vector3.up * k, yaw, Vector3.one));
                    }

                    var head = towers[i].Head == ChairTowerHead.Compression ? _kit.HeadCompression[lod] : _kit.HeadSupport[lod];
                    Add(combine, head, Matrix4x4.TRS(TowerHead(i), yaw, Vector3.one));
                }

                var mesh = new Mesh { name = $"Towers LOD{lod}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(combine.ToArray(), true, true);
                mesh.RecalculateBounds();
                TowerMeshes[lod] = mesh;

                var child = new GameObject($"Towers_LOD{lod}");
                child.transform.SetParent(root.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _info.Palette;
                renderer.shadowCastingMode = lod == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                _towerRenderers[lod] = renderer;
            }

            SetTowerLod(0);
        }

        public void SetTowerLod(int lod)
        {
            TowerLod = lod;
            for (var i = 0; i < _towerRenderers.Length; i++)
            {
                _towerRenderers[i].enabled = i == lod;
            }
        }

        /// <summary>Distance from a world point to the straight line between the two bullwheels.</summary>
        public float DistanceToLine(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            var line = Lift.Line;
            var a = new Vector3(line.BaseGround.x, Path.Supports[0].Altitude, line.BaseGround.y);
            var b = new Vector3(line.TopGround.x, Path.Supports[Path.Supports.Count - 1].Altitude, line.TopGround.y);
            var ab = b - a;
            var t = Mathf.Clamp01(Vector3.Dot(local - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            return Vector3.Distance(local, a + ab * t);
        }

        private static void Add(List<CombineInstance> into, Mesh mesh, Matrix4x4 matrix)
        {
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                into.Add(new CombineInstance { mesh = mesh, subMeshIndex = s, transform = matrix });
            }
        }

        /// <summary>Advances the swing by a frame under the cable's current acceleration.</summary>
        public void StepSwing(float dt) => Swing.Step(ChairSwing.CableAcceleration(Lift.State), dt);

        /// <summary>Places the chairs for this frame and, when <paramref name="draw"/>, queues them (public for tests).</summary>
        public void PlaceChairs(Vector3 cameraWorld, float alpha, bool draw)
        {
            Chairs.Prepare(transform.localToWorldMatrix, cameraWorld, alpha, Swing.Theta, ForceChairLod);
            if (draw)
            {
                Chairs.Draw(Cable.bounds);
            }
        }

        private void LateUpdate()
        {
            var runner = SimulationRunner.Current;
            var alpha = runner != null ? runner.Alpha : 0f;
            UpdateWheels(alpha);
            var camera = Camera.main;
            if (camera != null)
            {
                SetTowerLod(DistanceToLine(camera.transform.position) > TowerLod1Distance ? 1 : 0);
            }

            StepSwing(Time.deltaTime);
            PlaceChairs(camera != null ? camera.transform.position : BaseTerminal.transform.position, alpha, true);
        }

        /// <summary>
        /// Turns both wheels by the cable travelled (interpolated between steps). The cable runs counter-clockwise
        /// seen from above (up on +X, down on -X), a negative angle about Unity's +Y.
        /// </summary>
        public void UpdateWheels(float alpha)
        {
            WheelAngleDegrees = -(float)(Lift.WheelAngleRadiansAt(alpha) * (180.0 / math.PI_DBL));
            var rotation = Quaternion.Euler(0f, WheelAngleDegrees, 0f);
            _baseWheel.localRotation = rotation;
            _topWheel.localRotation = rotation;
        }

        private void OnDestroy()
        {
            if (Lift != null)
            {
                Mogul.Presentation.Visitors.LiftRiderAnchors.Unregister(Lift.Id, this);
            }

            foreach (var mesh in TowerMeshes)
            {
                if (mesh != null)
                {
                    Destroy(mesh);
                }
            }

            if (_cableMesh != null)
            {
                Destroy(_cableMesh);
            }

            foreach (var mesh in _signMeshes)
            {
                if (mesh != null)
                {
                    Destroy(mesh);
                }
            }

            Chairs?.Dispose();
        }
    }
}
