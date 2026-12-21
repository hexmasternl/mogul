using System.Collections.Generic;
using Mogul.Presentation.Session;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Lifts.Tow
{
    /// <summary>
    /// Draws one tow lift (design §7): the two station prefabs at the plan's ends with their bullwheels turning by
    /// the cable offset, and the poles merged into one mesh per LOD (poles never move). The view's root sits at
    /// Y = -ValleyFloor so everything below it is placed by altitude, as the simulation stores it.
    /// </summary>
    public sealed partial class TowLiftView : MonoBehaviour
    {
        /// <summary>Head reaches this far below the cable point; the mast ends there (tow_kit.HEAD_DROP).</summary>
        public const float HeadDrop = 1f;

        /// <summary>The poles switch to LOD1 when the camera is further than this from the nearest point of the line.</summary>
        public const float PoleLod1Distance = 400f;

        private TowLiftPrefabSet.Kit _kit;
        private TowLiftPrefabSet _set;
        private MeshRenderer[] _poleRenderers = new MeshRenderer[0];
        private Mesh _cableMesh;
        private Transform _baseWheel;
        private Transform _topWheel;

        public TowLinePlan Plan { get; private set; }

        /// <summary>The running lift, or null for a preview.</summary>
        public TowLift Lift { get; private set; }

        public GameObject BaseStation { get; private set; }

        public GameObject TopStation { get; private set; }

        /// <summary>The merged pole mesh per LOD (index = LOD).</summary>
        public Mesh[] PoleMeshes { get; private set; } = new Mesh[0];

        /// <summary>Current wheel angle about +Y in degrees (both wheels turn together).</summary>
        public float WheelAngleDegrees { get; private set; }

        /// <summary>Builds the view of a running lift (or, with <paramref name="lift"/> null, of a plan).</summary>
        /// <param name="terrain">The ground under ridden carriers (optional; without it they ride as under a 6 m cable).</param>
        public static TowLiftView Create(MapProfile profile, Transform parent, TowLiftPrefabSet set, TowLinePlan plan, TowLift lift, ITowTerrain terrain = null)
        {
            var go = new GameObject(lift != null ? $"Tow lift {lift.Id} ({plan.Type.DisplayName})" : $"Tow lift preview ({plan.Type.DisplayName})");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, -profile.ValleyFloor, 0f);
            var view = go.AddComponent<TowLiftView>();
            view.Build(set, plan, lift, terrain);
            return view;
        }

        /// <summary>The carriers (null for a preview, which has none).</summary>
        public TowCarrierDrawer Carriers { get; private set; }

        /// <summary>Forces the carriers' LOD bucket (0 or 1), or -1 for the distance buckets.</summary>
        public int ForceCarrierLod { get; set; } = -1;

        private void Build(TowLiftPrefabSet set, TowLinePlan plan, TowLift lift, ITowTerrain terrain)
        {
            _set = set;
            _kit = set.Get(plan.Type.Id);
            Plan = plan;
            Lift = lift;
            if (lift != null)
            {
                Mogul.Presentation.Visitors.LiftRiderAnchors.Register(lift.Id, this);
            }

            var yaw =Quaternion.Euler(0f, plan.YawDegrees, 0f);
            BaseStation = Station(_kit.BaseStation, plan.Request.Base, plan.BaseAltitude, yaw, "Base station", out _baseWheel);
            TopStation = Station(_kit.TopStation, plan.Request.Top, plan.TopAltitude, yaw, "Top station", out _topWheel);
            BuildPoles(yaw);
            BuildCable();
            if (lift != null)
            {
                Carriers = new TowCarrierDrawer(lift, _kit, set.Palette, terrain);
            }

            UpdateWheels(0f);
        }

        /// <summary>Places and queues the carriers for this frame (called from LateUpdate; public for tests).</summary>
        public void DrawCarriers(Vector3 cameraWorld, float alpha)
        {
            if (Carriers == null)
            {
                return;
            }

            Carriers.Prepare(transform.localToWorldMatrix, cameraWorld, alpha, ForceCarrierLod);
            Carriers.Draw(Cable.bounds);
        }

        /// <summary>The cable loop the view draws (the lift's own, or one built from the plan for a preview).</summary>
        public TowCablePath Path { get; private set; }

        /// <summary>The cable ribbon: one closed loop, one renderer, one material (one draw call).</summary>
        public MeshRenderer Cable { get; private set; }

        private void BuildCable()
        {
            Path = Lift != null ? Lift.Path : new TowCablePath(Plan);
            var go = new GameObject("Cable");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _cableMesh = TowCableMesh.Build(Path);
            Cable = go.AddComponent<MeshRenderer>();
            Cable.sharedMaterial = _set.Cable;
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
            if (Lift != null)
            {
                NumberSign(station, Lift.Id);
            }

            wheel = Instantiate(_kit.Bullwheel, station.transform).transform;
            wheel.name = "Bullwheel";
            wheel.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return station;
        }

        /// <summary>The sign meshes copied for this lift (destroyed with the view).</summary>
        private readonly List<Mesh> _signMeshes = new List<Mesh>();

        /// <summary>The number the lift sign shows: the lift's id, its place in the order the resort's lifts were built.</summary>
        public int SignNumber { get; private set; }

        /// <summary>
        /// Points the station's sign digits at the lift's number (design D4): the sign mesh is copied once and its
        /// two digit quads re-pointed in UV0; the shared material stays. Stations without a sign are left alone.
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
                Lifts.LiftSignGlyphs.PointAt(uv, 0, uv.Count, number);
                mesh.SetUVs(0, uv);
                filter.sharedMesh = mesh;
                _signMeshes.Add(mesh);
                SignNumber = number;
            }
        }

        /// <summary>One merged mesh per LOD: foundation, mast scaled to (height - HeadDrop) and head at the cable point.</summary>
        private void BuildPoles(Quaternion yaw)
        {
            var poles = Plan.Poles;
            if (poles.Length == 0)
            {
                return;
            }

            var root = new GameObject("Poles");
            root.transform.SetParent(transform, false);
            _poleRenderers = new MeshRenderer[TowLiftPrefabSet.LodCount];
            PoleMeshes = new Mesh[TowLiftPrefabSet.LodCount];
            for (var lod = 0; lod < _poleRenderers.Length; lod++)
            {
                var combine = new List<CombineInstance>(poles.Length * 3);
                var pieces = new List<(int Pole, int Piece, float Mast)>(poles.Length * 3);
                for (var i = 0; i < poles.Length; i++)
                {
                    var pole = poles[i];
                    var ground = new Vector3(pole.Position.x, pole.GroundAltitude, pole.Position.y);
                    var mast = Mathf.Max(0.01f, pole.Height - HeadDrop);
                    Add(combine, pieces, (i, 0, mast), _kit.PoleFoundation[lod], Matrix4x4.TRS(ground, yaw, Vector3.one));
                    Add(combine, pieces, (i, 1, mast), _kit.PoleMast[lod], Matrix4x4.TRS(ground, yaw, new Vector3(1f, mast, 1f)));
                    Add(combine, pieces, (i, 2, mast), _kit.PoleHead[lod], Matrix4x4.TRS(new Vector3(pole.Position.x, pole.CableAltitude, pole.Position.y), yaw, Vector3.one));
                }

                var mesh = new Mesh { name = $"Poles LOD{lod}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(combine.ToArray(), true, true);
                FinishPoleUvs(mesh, combine, pieces);
                mesh.RecalculateBounds();
                PoleMeshes[lod] = mesh;

                var child = new GameObject($"Poles_LOD{lod}");
                child.transform.SetParent(root.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _set.Palette;
                renderer.shadowCastingMode = lod == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                _poleRenderers[lod] = renderer;
            }

            // A LODGroup measures from one point, which is wrong for a line up to 1.5 km long; the view switches
            // the whole line by the camera's distance to its nearest point instead.
            SetPoleLod(0);
        }

        /// <summary>The poles' active LOD (0 or 1); the whole line switches together.</summary>
        public int PoleLod { get; private set; }

        public void SetPoleLod(int lod)
        {
            PoleLod = lod;
            for (var i = 0; i < _poleRenderers.Length; i++)
            {
                _poleRenderers[i].enabled = i == lod;
            }
        }

        /// <summary>Distance from a world point to the straight line between the two bullwheels.</summary>
        public float DistanceToLine(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            var a = (Vector3)Plan.BaseWheel;
            var ab = (Vector3)Plan.TopWheel - a;
            var t = Mathf.Clamp01(Vector3.Dot(local - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            return Vector3.Distance(local, a + ab * t);
        }

        private static void Add(List<CombineInstance> into, List<(int Pole, int Piece, float Mast)> pieces,
            (int Pole, int Piece, float Mast) piece, Mesh mesh, Matrix4x4 matrix)
        {
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                into.Add(new CombineInstance { mesh = mesh, subMeshIndex = s, transform = matrix });
                pieces.Add(piece);
            }
        }

        /// <summary>
        /// Once per line (game-art-detail-tow-lifts design D3, D4): the mast's Detail v (UV1) is multiplied by the
        /// scaled mast height, so the ladder rungs keep their 30 cm spacing on every pole, and each pole plate's digit
        /// quads (UV0) are pointed at the pole's number counted from the base station. CombineMeshes appends every
        /// instance's whole vertex buffer, so each instance's range follows from the vertex counts.
        /// </summary>
        private static void FinishPoleUvs(Mesh mesh, List<CombineInstance> combine, List<(int Pole, int Piece, float Mast)> pieces)
        {
            var total = 0;
            foreach (var c in combine)
            {
                total += c.mesh.vertexCount;
            }

            if (total != mesh.vertexCount)
            {
                Debug.LogWarning($"[TowLifts] {mesh.name}: unexpected vertex layout ({total} != {mesh.vertexCount}); rungs and plates left as built.");
                return;
            }

            var uv0 = new List<Vector2>(total);
            var uv1 = new List<Vector2>(total);
            mesh.GetUVs(0, uv0);
            mesh.GetUVs(1, uv1);
            var start = 0;
            for (var k = 0; k < combine.Count; k++)
            {
                var count = combine[k].mesh.vertexCount;
                var (pole, piece, mast) = pieces[k];
                if (piece == 1 && uv1.Count == total)
                {
                    for (var v = start; v < start + count; v++)
                    {
                        uv1[v] = new Vector2(uv1[v].x, uv1[v].y * mast);
                    }
                }
                else if (piece == 2 && uv0.Count == total && (k == 0 || pieces[k - 1] != pieces[k]))
                {
                    Lifts.LiftSignGlyphs.PointAt(uv0, start, count, pole + 1);
                }

                start += count;
            }

            mesh.SetUVs(0, uv0);
            if (uv1.Count == total)
            {
                mesh.SetUVs(1, uv1);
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
                SetPoleLod(DistanceToLine(camera.transform.position) > PoleLod1Distance ? 1 : 0);
            }

            DrawCarriers(camera != null ? camera.transform.position : transform.TransformPoint((Vector3)Plan.BaseWheel), alpha);
            if (camera != null)
            {
                FaceWarnings(camera.transform.position);
            }
        }

        /// <summary>
        /// Turns both wheels by the cable travelled (interpolated between simulation steps). The cable runs
        /// counter-clockwise seen from above (up on +X, down on -X), which is a negative angle about Unity's +Y.
        /// </summary>
        public void UpdateWheels(float alpha)
        {
            if (Lift == null)
            {
                return;
            }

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

            foreach (var mesh in PoleMeshes)
            {
                if (mesh != null)
                {
                    Destroy(mesh);
                }
            }

            DestroyPreviewMeshes();
            foreach (var mesh in _signMeshes)
            {
                Destroy(mesh);
            }

            if (_cableMesh != null)
            {
                Destroy(_cableMesh);
            }
        }
    }
}
