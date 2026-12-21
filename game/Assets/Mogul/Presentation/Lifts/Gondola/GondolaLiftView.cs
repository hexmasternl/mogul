using System.Collections.Generic;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Session;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Lifts.Gondola
{
    /// <summary>
    /// Draws one gondola (game-play-gondola-lift task 3.3, specs/gondola-models): the base and top station prefabs with
    /// their bullwheels turning by the cable travelled, the mid-station prefab when there is one, the towers merged
    /// into one mesh per LOD (foundation + stacked 1 m mast segments + head at the cable point), the cable as one
    /// closed loop round both wheels, over every tower and through the mid-station, and the cabins instanced by
    /// <see cref="GondolaCabinDrawer"/> with their swing, doors and the lift's cabin colour. The root sits at
    /// Y = -ValleyFloor so children are placed by altitude. The merged towers keep the parts' Detail UV and AO colour
    /// and draw with the palette detail material; the stations' lift signs show the lift's number
    /// (game-art-detail-gondolas 3.2).
    /// </summary>
    public sealed class GondolaLiftView : MonoBehaviour
    {
        /// <summary>The towers switch to LOD1 when the camera is further than this from the nearest point of the line.</summary>
        public const float TowerLod1Distance = 400f;

        private GondolaLiftModelInfo _info;
        private GondolaLiftModelInfo.Kit _kit;
        private MeshRenderer[] _towerRenderers = new MeshRenderer[0];
        private Transform _baseWheel;
        private Transform _topWheel;
        private Mesh _cableMesh;

        public GondolaLift Lift { get; private set; }

        public GondolaCablePath Path => Lift.Path;

        public GameObject BaseStation { get; private set; }

        public GameObject TopStation { get; private set; }

        /// <summary>The mid-station, or null when the line has none.</summary>
        public GameObject MidStation { get; private set; }

        /// <summary>The merged tower mesh per LOD (index = LOD).</summary>
        public Mesh[] TowerMeshes { get; private set; } = new Mesh[0];

        /// <summary>Current wheel angle about +Y in degrees (both wheels turn together).</summary>
        public float WheelAngleDegrees { get; private set; }

        public int TowerLod { get; private set; }

        /// <summary>The cable ribbon: one closed loop, one renderer.</summary>
        public MeshRenderer Cable { get; private set; }

        public Mesh CableMesh => _cableMesh;

        public GondolaCabinDrawer Cabins { get; private set; }

        /// <summary>Forces the cabins' LOD (0 or 1), or -1 for the distance buckets.</summary>
        public int ForceCabinLod { get; set; } = -1;

        public static GondolaLiftView Create(MapProfile profile, Transform parent, GondolaLiftModelInfo info, GondolaLift lift)
        {
            var go = new GameObject($"Gondola {lift.Id} ({lift.Type.DisplayName})");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, -profile.ValleyFloor, 0f);
            var view = go.AddComponent<GondolaLiftView>();
            view.Build(info, lift);
            return view;
        }

        private void Build(GondolaLiftModelInfo info, GondolaLift lift)
        {
            _info = info;
            _kit = info.Get(lift.Type.Id);
            Lift = lift;
            var line = lift.Line;
            var yaw = Quaternion.Euler(0f, line.Frame.YawDegrees, 0f);
            BaseStation = Station(_kit.BaseStation, line.BaseGround, Path.BaseGroundAltitude, yaw, "Base station");
            TopStation = Station(_kit.TopStation, line.TopGround, Path.TopGroundAltitude, yaw, "Top station");
            _baseWheel = Wheel(BaseStation);
            _topWheel = Wheel(TopStation);
            if (line.HasMidStation)
            {
                MidStation = Station(_kit.MidStation, line.MidStationGround, Path.MidGroundAltitude, yaw, "Mid-station");
            }

            BuildTowers(yaw);
            BuildCable();
            Cabins = new GondolaCabinDrawer(lift, _kit, info);
            UpdateWheels(0f);
        }

        private GameObject Station(GameObject prefab, float2 at, float altitude, Quaternion yaw, string name)
        {
            var station = Instantiate(prefab, transform);
            station.name = name;
            station.transform.SetLocalPositionAndRotation(new Vector3(at.x, altitude, at.y), yaw);
            NumberSign(station, Lift.Id);
            return station;
        }

        /// <summary>The sign meshes copied for this lift (destroyed with the view).</summary>
        private readonly List<Mesh> _signMeshes = new List<Mesh>();

        /// <summary>The number the stations' lift signs show: the lift's id, its place in the resort's build order.</summary>
        public int SignNumber { get; private set; }

        /// <summary>
        /// Points the station's sign digits (the <c>_Sign_</c> child, game-art-detail-gondolas 1.3) at the lift's number,
        /// as the other lifts do: the sign mesh is copied once and its two digit quads re-pointed in UV0; the shared
        /// material stays.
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

        private Transform Wheel(GameObject station)
        {
            var wheel = Instantiate(_kit.Bullwheel, station.transform).transform;
            wheel.name = "Bullwheel";
            wheel.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return wheel;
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
            _towerRenderers = new MeshRenderer[GondolaLiftModelInfo.LodCount];
            TowerMeshes = new Mesh[GondolaLiftModelInfo.LodCount];
            for (var lod = 0; lod < _towerRenderers.Length; lod++)
            {
                var combine = new List<CombineInstance>(towers.Count * 44);
                for (var i = 0; i < towers.Count; i++)
                {
                    var ground = TowerGround(i);
                    Add(combine, _info.TowerFoundation[lod], Matrix4x4.TRS(ground, yaw, Vector3.one));
                    var segments = towers[i].Height - GondolaLiftModelInfo.HeadOffset;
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

        private static void Add(List<CombineInstance> into, Mesh mesh, Matrix4x4 matrix)
        {
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                into.Add(new CombineInstance { mesh = mesh, subMeshIndex = s, transform = matrix });
            }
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

        /// <summary>
        /// Triangles drawn at full detail: stations (with wheels), the LOD0 towers, every cabin at LOD0 and the cable.
        /// </summary>
        public int FullDetailTriangles()
        {
            var total = 0;
            foreach (var station in new[] { BaseStation, TopStation, MidStation })
            {
                if (station == null)
                {
                    continue;
                }

                foreach (var filter in station.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.name.EndsWith("_LOD0"))
                    {
                        total += Tris(filter.sharedMesh);
                    }
                }
            }

            if (TowerMeshes.Length > 0)
            {
                total += Tris(TowerMeshes[0]);
            }

            total += Tris(_kit.CabinClosed[0]) * Lift.CabinCount;
            total += Tris(_cableMesh);
            return total;
        }

        private static int Tris(Mesh mesh)
        {
            long n = 0;
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                n += mesh.GetIndexCount(s);
            }

            return (int)(n / 3);
        }

        /// <summary>Places the cabins for this frame and, when <paramref name="draw"/>, queues them (public for tests).</summary>
        public void PlaceCabins(Vector3 cameraWorld, float alpha, bool draw)
        {
            Cabins.Prepare(transform.localToWorldMatrix, cameraWorld, alpha, ForceCabinLod);
            if (draw)
            {
                Cabins.Draw(Cable.bounds);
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

            PlaceCabins(camera != null ? camera.transform.position : BaseStation.transform.position, alpha, true);
        }

        /// <summary>
        /// Turns both wheels by the cable travelled (interpolated between steps). The cable runs counter-clockwise seen
        /// from above (up on +X, down on -X), a negative angle about Unity's +Y.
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
        }
    }
}
