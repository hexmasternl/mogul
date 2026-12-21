using System.Collections.Generic;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Session;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Lifts.Chair
{
    /// <summary>
    /// Draws one fixed-grip chairlift (chair design §7): the station prefabs at the line ends with their bullwheels
    /// turning by the cable offset, and the towers merged into one mesh per LOD (foundation + stacked 1 m mast
    /// segments + head at the cable point). The root sits at Y = minus the map profile's valley floor so children are placed by altitude.
    /// </summary>
    public sealed partial class ChairLiftView : MonoBehaviour
    {
        /// <summary>The towers switch to LOD1 when the camera is further than this from the nearest point of the line.</summary>
        public const float TowerLod1Distance = 400f;

        private ChairLiftModelInfo _info;
        private ChairLiftModelInfo.Kit _kit;
        private MeshRenderer[] _towerRenderers = new MeshRenderer[0];
        private Transform _baseWheel;
        private Transform _topWheel;
        private Mesh _cableMesh;

        public ChairLift Lift { get; private set; }

        public ChairCablePath Path => Lift.Path;

        public GameObject BaseStation { get; private set; }

        public GameObject TopStation { get; private set; }

        /// <summary>The merged tower mesh per LOD (index = LOD).</summary>
        public Mesh[] TowerMeshes { get; private set; } = new Mesh[0];

        /// <summary>Current wheel angle about +Y in degrees (both wheels turn together).</summary>
        public float WheelAngleDegrees { get; private set; }

        /// <summary>The towers' active LOD (0 or 1); the whole line switches together.</summary>
        public int TowerLod { get; private set; }

        public static ChairLiftView Create(MapProfile profile, Transform parent, ChairLiftModelInfo info, ChairLift lift)
        {
            var go = new GameObject($"Chairlift {lift.Id} ({lift.Type.DisplayName})");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, -profile.ValleyFloor, 0f);
            var view = go.AddComponent<ChairLiftView>();
            view.Build(info, lift);
            return view;
        }

        private void Build(ChairLiftModelInfo info, ChairLift lift)
        {
            _info = info;
            _kit = info.Get(lift.Type.Id);
            Lift = lift;
            Mogul.Presentation.Visitors.LiftRiderAnchors.Register(lift.Id, this);
            var line = lift.Line;
            var yaw = Quaternion.Euler(0f, line.Frame.YawDegrees, 0f);
            BaseStation = Station(_kit.BaseStation, line.BaseGround, Path.BaseGroundAltitude, yaw, "Base station", out _baseWheel);
            TopStation = Station(_kit.TopStation, line.TopGround, Path.TopGroundAltitude, yaw, "Top station", out _topWheel);
            BuildTowers(yaw);
            BuildCable();
            BuildChairs();
            UpdateWheels(0f);
        }

        partial void BuildChairs();

        partial void DrawChairs(Vector3 cameraWorld, float alpha, float dt);

        partial void DestroyChairs();

        /// <summary>The cable ribbon: one closed loop round both bullwheels and every sheave, one renderer (one draw call).</summary>
        public MeshRenderer Cable { get; private set; }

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

        private GameObject Station(GameObject prefab, float2 at, float altitude, Quaternion yaw, string name, out Transform wheel)
        {
            var station = Instantiate(prefab, transform);
            station.name = name;
            station.transform.SetLocalPositionAndRotation(new Vector3(at.x, altitude, at.y), yaw);
            NumberSign(station, Lift.Id);
            wheel =Instantiate(_kit.Bullwheel, station.transform).transform;
            wheel.name = "Bullwheel";
            wheel.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return station;
        }

        /// <summary>The sign meshes copied for this lift (destroyed with the view).</summary>
        private readonly List<Mesh> _signMeshes = new List<Mesh>();

        /// <summary>The number the stations' lift signs show: the lift's id, its place in the resort's build order.</summary>
        public int SignNumber { get; private set; }

        /// <summary>
        /// Points the station's sign digits at the lift's number (as the tow lifts do): the sign mesh is copied once
        /// and its two digit quads re-pointed in UV0; the shared material stays.
        /// </summary>
        private void NumberSign(GameObject station, int number)
        {
            foreach (var filter in station.GetComponentsInChildren<MeshFilter>(true))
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

        /// <summary>One merged mesh per LOD: foundation, (height − head offset) stacked 1 m segments, head at the cable point.</summary>
        private void BuildTowers(Quaternion yaw)
        {
            var towers = Lift.Line.Towers;
            if (towers.Count == 0)
            {
                return;
            }

            var root = new GameObject("Towers");
            root.transform.SetParent(transform, false);
            _towerRenderers = new MeshRenderer[ChairLiftModelInfo.LodCount];
            TowerMeshes = new Mesh[ChairLiftModelInfo.LodCount];
            for (var lod = 0; lod < _towerRenderers.Length; lod++)
            {
                var combine = new List<CombineInstance>(towers.Count * 24);
                for (var i = 0; i < towers.Count; i++)
                {
                    var ground = TowerGround(i);
                    Add(combine, _info.TowerFoundation[lod], Matrix4x4.TRS(ground, yaw, Vector3.one));
                    var segments = towers[i].Height - ChairLiftModelInfo.HeadOffset;
                    var ladder = lod == 0 && _info.TowerLadder != null && _info.TowerLadder.Length > 0 ? _info.TowerLadder[0] : null;
                    for (var k = 0; k < segments; k++)
                    {
                        // Segment k tapers by MastTaper^k across the mast (Blender X/Y = Unity X/Z; its height stays
                        // 1), so every joint matches; the ladder piece
                        // stays unscaled at that segment's mast face, so its rungs keep their width and spacing.
                        var t = ChairLiftModelInfo.MastScale(k);
                        var at = ground + Vector3.up * k;
                        Add(combine, _info.TowerMastSegment[lod], Matrix4x4.TRS(at, yaw, new Vector3(t, 1f, t)));
                        if (ladder != null)
                        {
                            Add(combine, ladder, Matrix4x4.TRS(at + yaw * (Vector3.back * (ChairLiftModelInfo.MastFace * t)), yaw, Vector3.one));
                        }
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

            DrawChairs(camera != null ? camera.transform.position : BaseStation.transform.position, alpha, Time.deltaTime);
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
                Destroy(mesh);
            }

            DestroyChairs();
        }
    }
}
