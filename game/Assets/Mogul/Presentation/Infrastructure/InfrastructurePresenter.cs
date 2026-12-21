using System.Collections.Generic;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Infrastructure
{
    /// <summary>
    /// Roads, cars, bus stops and buses (game-play-parking-roads-shuttle tasks 3.2 and 6.5, game-play-main-road-cars 4.1,
    /// 4.2): roads as 6 m dark surfaces with snow banks and edge posts
    /// over the ground, cars and buses as the instanced detailed models of CarMeshSet (game-art-detail-cars-buses), stops as
    /// the shelter models of InfrastructureMeshSet.
    /// </summary>
    public sealed class InfrastructurePresenter : MonoBehaviour
    {
        /// <summary>The road surface sits this high over the sampled ground: the terrain LOD draws a little above it.</summary>
        private const float RoadLift = RoadGeometry.Lift;

        private static Material _roadMaterial;
        private static Material _bankMaterial;

        private GameSession _session;
        private Mesh _roadMesh;
        private bool _roadsDirty = true;
        private readonly List<Matrix4x4> _postMatrices = new List<Matrix4x4>();

        /// <summary>Cars drawn in the last frame (for tests).</summary>
        public int CarsDrawn { get; private set; }

        /// <summary>The car models drawn in the last frame (for tests).</summary>
        public HashSet<CarModel> ModelsDrawn { get; } = new HashSet<CarModel>();

        private static List<Matrix4x4>[] NewLists(int n)
        {
            var lists = new List<Matrix4x4>[n];
            for (var i = 0; i < n; i++)
            {
                lists[i] = new List<Matrix4x4>();
            }

            return lists;
        }

        /// <summary>Buses drawn in the last frame (for tests).</summary>
        public int BusesDrawn { get; private set; }

        /// <summary>The vehicle-light level to use instead of the night-light signal (tests and previews), or null.</summary>
        public float? LightLevelOverride { get; set; }

        /// <summary>The camera the vehicle LODs are chosen for; <c>Camera.main</c> when not set.</summary>
        public Camera LodCamera { get; set; }

        /// <summary>Triangles of the cars and buses drawn in the last frame (for the measurement).</summary>
        public long TrianglesDrawn { get; private set; }

        /// <summary>Cars drawn with lit lights in the last frame (for tests).</summary>
        public int LitCarsDrawn { get; private set; }

        /// <summary>Buses drawn with lit lights in the last frame (for tests).</summary>
        public int LitBusesDrawn { get; private set; }

        private static long TrianglesOf(Mesh mesh, int submesh) => (long)mesh.GetIndexCount(submesh) / 3;

        /// <summary>Snow bank strips in the road mesh (6 m each, both sides; none near junctions).</summary>
        public int BankSegments { get; private set; }

        /// <summary>Edge posts drawn in the last frame.</summary>
        public int PostsDrawn { get; private set; }

        /// <summary>Road segments in the road mesh.</summary>
        public int RoadSegments { get; private set; }

        public static InfrastructurePresenter Attach(Transform parent, GameSession session)
        {
            var go = new GameObject("Infrastructure");
            go.transform.SetParent(parent, false);
            var presenter = go.AddComponent<InfrastructurePresenter>();
            presenter.Bind(session);
            return presenter;
        }

        public void Bind(GameSession session)
        {
            if (_session != null)
            {
                _session.Roads.Changed -= MarkRoads;
            }

            _session = session;
            if (_session != null)
            {
                _session.Roads.Changed += MarkRoads;
            }

            _roadsDirty = true;
        }

        private void MarkRoads() => _roadsDirty = true;

        private void OnDestroy()
        {
            Bind(null);
            if (_roadMesh != null)
            {
                Destroy(_roadMesh);
            }
        }

        private void LateUpdate() => Refresh();

        /// <summary>Rebuilds the roads when they changed and draws the vehicles (each frame).</summary>
        public void Refresh()
        {
            if (_session == null)
            {
                return;
            }

            if (_roadsDirty)
            {
                _roadsDirty = false;
                BuildRoads();
            }

            DrawPosts();
            DrawVehicles();
        }


        private readonly Dictionary<int, Mogul.Simulation.Visitors.ParkingLotSurface> _lotSurfaces = new Dictionary<int, Mogul.Simulation.Visitors.ParkingLotSurface>();

        /// <summary>
        /// Where a car is drawn (game-play-parking-lot-upgrade D3): on the road on the ground, and on its lot's entry ramp
        /// and raised surface at their height.
        /// </summary>
        public Vector3 CarPosition(Car car)
        {
            var p = car.Position;
            var lot = car.LotId >= 0 ? _session.ParkingLots.Find(car.LotId) : null;
            if (lot == null)
            {
                return Ground(p, RoadLift);
            }

            if (!_lotSurfaces.TryGetValue(lot.Id, out var surface) || !math.all(surface.Centre == lot.Centre) || surface.YawDegrees != lot.YawDegrees
                || !math.all(surface.SizeM == lot.SizeM))
            {
                surface = Mogul.Simulation.Visitors.ParkingLotSurface.Of(_session.Field, lot);
                _lotSurfaces[lot.Id] = surface;
            }

            var ground = surface.GroundAltitudeAt(p);
            var drive = surface.DriveAltitudeAt(p);
            return drive > ground + 0.01f
                ? new Vector3(p.x, _session.Profile.ToWorldY(drive) + Mogul.Presentation.Buildings.Services.ParkingLotView.Lift, p.y)
                : Ground(p, RoadLift);
        }
        private Vector3 Ground(float2 p, float extra)
        {
            var field = _session.Field;
            var altitude = field != null ? field.AltitudeAt(p.x, p.y) : 0f;
            return new Vector3(p.x, _session.Profile.ToWorldY(altitude) + extra, p.y);
        }

        /// <summary>
        /// Builds the road meshes (game-art-detail-infrastructure 4.2-4.4, <see cref="RoadGeometry"/>): the asphalt
        /// surface with its wheel tracks and centre line on the shared detail material, the rounded banks in two meshes
        /// (7 profile points near, 3 beyond <see cref="BankLod1From"/>), left out near junctions so joining roads stay
        /// open, and the edge-post matrices every 25 m on both sides.
        /// </summary>
        public void BuildRoads()
        {
            if (_roadMesh == null)
            {
                _roadMesh = new Mesh { name = "Roads", indexFormat = IndexFormat.UInt32 };
                _bankMesh0 = new Mesh { name = "Road banks LOD0", indexFormat = IndexFormat.UInt32 };
                _bankMesh1 = new Mesh { name = "Road banks LOD1", indexFormat = IndexFormat.UInt32 };
                var set = InfrastructureMeshSet.Load();
                if (set != null && set.Detail != null)
                {
                    _roadMaterial ??= RoadSurfaceMaterial(set.Detail);
                    _bankMaterial ??= set.Detail;
                }
                else
                {
                    _roadMaterial ??= Lit("Road surface", SceneColours.RoadSurface, false);
                    _bankMaterial ??= Lit("Road bank", SceneColours.RoadBank, false);
                }

                Part("Roads", _roadMesh, new[] { _roadMaterial, _bankMaterial });
                _banks0 = Part("Road banks LOD0", _bankMesh0, new[] { _bankMaterial });
                _banks1 = Part("Road banks LOD1", _bankMesh1, new[] { _bankMaterial });
                _banks1.enabled = false;
            }

            var roads = _session.Roads;
            var junctions = new List<float2>();
            foreach (var node in roads.Nodes)
            {
                if (node.Edges.Count > 2)
                {
                    junctions.Add(node.Position);
                }
            }

            bool NearJunction(float2 p)
            {
                foreach (var j in junctions)
                {
                    if (math.distance(j, p) < RoadNetwork.Width + RoadGeometry.BankWidth)
                    {
                        return true;
                    }
                }

                return false;
            }

            _surface.Clear();
            _lines.Clear();
            _banksLod0.Clear();
            _banksLod1.Clear();
            _postMatrices.Clear();
            RoadSegments = 0;
            BankSegments = 0;
            var postAlong = 0f;
            foreach (var e in roads.Edges)
            {
                var a = roads.Nodes[e.A].Position;
                var b = roads.Nodes[e.B].Position;
                BankSegments += RoadGeometry.AddEdge(a, b, e.RoadId, Ground, NearJunction, _surface, _lines, _banksLod0, _banksLod1);
                postAlong = RoadGeometry.AddPosts(a, b, postAlong, Ground, NearJunction, _postMatrices);
                RoadSegments++;
            }

            // Surface (submesh 0, the road material) and the centre line (submesh 1, the shared white detail material).
            var lineStart = _surface.Vertices.Count;
            _surface.Vertices.AddRange(_lines.Vertices);
            _surface.Uv0.AddRange(_lines.Uv0);
            _surface.Uv1.AddRange(_lines.Uv1);
            _surface.Colours.AddRange(_lines.Colours);
            _surface.WriteTo(_roadMesh);
            _roadMesh.subMeshCount = 2;
            var lineTriangles = new List<int>(_lines.Triangles.Count);
            foreach (var t in _lines.Triangles)
            {
                lineTriangles.Add(t + lineStart);
            }

            _roadMesh.SetTriangles(lineTriangles, 1);
            _banksLod0.WriteTo(_bankMesh0);
            _banksLod1.WriteTo(_bankMesh1);
            _postLodCamera = new Vector3(float.NaN, 0f, 0f);
        }

        /// <summary>Beyond this camera distance from the road network the banks switch to the 3-point profile (m).</summary>
        public const float BankLod1From = 250f;

        private readonly RoadGeometry.Streams _surface = new RoadGeometry.Streams();
        private readonly RoadGeometry.Streams _lines = new RoadGeometry.Streams();
        private readonly RoadGeometry.Streams _banksLod0 = new RoadGeometry.Streams();
        private readonly RoadGeometry.Streams _banksLod1 = new RoadGeometry.Streams();
        private Mesh _bankMesh0;
        private Mesh _bankMesh1;
        private MeshRenderer _banks0;
        private MeshRenderer _banks1;
        private readonly List<Matrix4x4> _postsNear = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _postsFar = new List<Matrix4x4>();
        private Vector3 _postLodCamera;

        /// <summary>The bank mesh shown now: 0 near, 1 far (for tests).</summary>
        public int BankLod => _banks1 != null && _banks1.enabled ? 1 : 0;

        /// <summary>The road meshes (surface with centre line, near banks, far banks) for tests.</summary>
        public Mesh RoadMesh => _roadMesh;
        public Mesh BankMesh(int lod) => lod == 0 ? _bankMesh0 : _bankMesh1;

        /// <summary>The materials the road parts draw with (shared by every presenter; for tests).</summary>
        public IEnumerable<Material> RoadMaterials
        {
            get
            {
                yield return _roadMaterial;
                yield return _bankMaterial;
            }
        }

        private MeshRenderer Part(string name, Mesh mesh, Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        /// <summary>The surface: the detail material's white swatch times the scene colour <c>road-surface</c>.</summary>
        private static Material RoadSurfaceMaterial(Material detail)
        {
            var material = new Material(detail) { name = "Road surface (detail)" };
            material.SetColor("_BaseColor", SceneColours.RoadSurface);
            return material;
        }

        /// <summary>
        /// Draws the edge posts from the mesh set, LOD1 beyond <see cref="InfrastructureMeshSet.Lod1From"/>; the split
        /// is redone when the camera moved more than 5 m. Bank LOD follows the camera's distance to the road bounds.
        /// </summary>
        private void DrawPosts()
        {
            PostsDrawn = _postMatrices.Count;
            var set = InfrastructureMeshSet.Load();
            var cam = Camera.main;
            var eye = cam != null ? cam.transform.position : Vector3.zero;
            if (_banks0 != null && _bankMesh0 != null)
            {
                var far = cam != null && Mathf.Sqrt(_bankMesh0.bounds.SqrDistance(eye)) > BankLod1From;
                _banks0.enabled = !far;
                _banks1.enabled = far;
            }

            if (set == null || set.Detail == null || !set.EdgePost.IsComplete || _postMatrices.Count == 0)
            {
                return;
            }

            if (float.IsNaN(_postLodCamera.x) || (eye - _postLodCamera).sqrMagnitude > 25f)
            {
                _postLodCamera = eye;
                _postsNear.Clear();
                _postsFar.Clear();
                var limit = InfrastructureMeshSet.Lod1From * InfrastructureMeshSet.Lod1From;
                foreach (var m in _postMatrices)
                {
                    var at = new Vector3(m.m03, m.m13, m.m23);
                    (cam == null || (at - eye).sqrMagnitude <= limit ? _postsNear : _postsFar).Add(m);
                }
            }

            var rp = new RenderParams(set.Detail) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true };
            if (_postsNear.Count > 0)
            {
                Graphics.RenderMeshInstanced(rp, set.EdgePost.Lod0, 0, _postsNear);
            }

            if (_postsFar.Count > 0)
            {
                Graphics.RenderMeshInstanced(rp, set.EdgePost.Lod1, 0, _postsFar);
            }
        }

        /// <summary>Paint per car colour (and one for the bus), each a property block with its <c>_PaintTint</c>.</summary>
        private MaterialPropertyBlock[] _paint;
        private MaterialPropertyBlock _busPaint;
        private MaterialPropertyBlock _lampsLit;
        private readonly Dictionary<long, int> _lods = new Dictionary<long, int>();
        private readonly HashSet<long> _seen = new HashSet<long>();

        /// <summary>Car body lists per (model, level, colour): index (model * Levels + lod) * palette + colour.</summary>
        private readonly List<Matrix4x4>[] _carBodies = NewLists(3 * CarMeshes.Levels * InfrastructureTuning.CarPaletteSize);
        /// <summary>Car lamp lists per (model, level), lit and unlit: index model * Levels + lod.</summary>
        private readonly List<Matrix4x4>[] _carLampsLit = NewLists(3 * CarMeshes.Levels);
        private readonly List<Matrix4x4>[] _carLampsUnlit = NewLists(3 * CarMeshes.Levels);
        /// <summary>Roof loads per (load, level): index (load - 1) * 2 + lod.</summary>
        private readonly List<Matrix4x4>[] _roofLoads = NewLists(4);
        private readonly List<Matrix4x4>[] _busBodies = NewLists(CarMeshes.Levels);
        private readonly List<Matrix4x4>[] _busLampsLit = NewLists(CarMeshes.Levels);
        private readonly List<Matrix4x4>[] _busLampsUnlit = NewLists(CarMeshes.Levels);

        /// <summary>The level each car and bus was drawn at in the last frame, by car id (buses: negative keys; for tests).</summary>
        public IReadOnlyDictionary<long, int> Lods => _lods;

        /// <summary>The roof loads drawn in the last frame, by car id (for tests).</summary>
        public Dictionary<int, RoofLoad> RoofLoadsShown { get; } = new Dictionary<int, RoofLoad>();

        /// <summary>Materials the cars and buses were drawn with in the last frame (for tests).</summary>
        public HashSet<Material> VehicleMaterials { get; } = new HashSet<Material>();

        /// <summary>The key of a bus in <see cref="Lods"/>: negative, from its line and its place in the line.</summary>
        public static long BusKey(int lineId, int index) => -1L - (lineId * 64L + index);

        /// <summary>Whether a car's lights are on (design D6): while it drives in, out, through or turns away, never parked.</summary>
        public static bool IsCarLit(CarState state) => state != CarState.Parked;

        private int LodOf(long key, Vector3 at, Vector3 eye, bool hasCamera)
        {
            _seen.Add(key);
            if (!hasCamera)
            {
                return _lods[key] = 0;
            }

            var lod = CarMeshes.LodFor(Vector3.Distance(at, eye), _lods.TryGetValue(key, out var was) ? was : -1);
            _lods[key] = lod;
            return lod;
        }

        /// <summary>
        /// Cars and buses (game-art-detail-cars-buses 5.2-5.5): the imported models of <see cref="CarMeshSet"/> on the
        /// one shared detail material, instanced per model, colour and level (by camera distance, with hysteresis);
        /// the car's palette colour or the bus's <c>brand</c> goes in as <c>_PaintTint</c> per draw. Light lenses are
        /// drawn per model and level in a lit draw (driving cars, buses in service hours, while the night-light signal
        /// is on) and an unlit one. Roof loads ride on the car's matrix at its roof height. No real-time lights.
        /// </summary>
        private void DrawVehicles()
        {
            foreach (var list in _carBodies) list.Clear();
            foreach (var list in _carLampsLit) list.Clear();
            foreach (var list in _carLampsUnlit) list.Clear();
            foreach (var list in _roofLoads) list.Clear();
            foreach (var list in _busBodies) list.Clear();
            foreach (var list in _busLampsLit) list.Clear();
            foreach (var list in _busLampsUnlit) list.Clear();
            CarsDrawn = 0;
            LitCarsDrawn = 0;
            LitBusesDrawn = 0;
            TrianglesDrawn = 0;
            ModelsDrawn.Clear();
            RoofLoadsShown.Clear();
            VehicleMaterials.Clear();
            _seen.Clear();

            var cam = LodCamera != null ? LodCamera : Camera.main;
            var eye = cam != null ? cam.transform.position : Vector3.zero;
            var level = LightLevelOverride ?? Lighting.NightLightPresenter.CurrentVehicleLightLevel;
            var palette = InfrastructureTuning.CarPaletteSize;
            foreach (var car in _session.Cars.Cars)
            {
                var heading = car.Heading;
                var rotation = Quaternion.LookRotation(new Vector3(heading.x, 0f, heading.y));
                var at = CarPosition(car);
                var matrix = Matrix4x4.TRS(at, rotation, Vector3.one);
                var model = (int)car.Model;
                var colour = math.clamp(car.Colour, 0, palette - 1);
                var lod = LodOf(car.GroupId, at, eye, cam != null);
                _carBodies[(model * CarMeshes.Levels + lod) * palette + colour].Add(matrix);
                var lit = level > 0f && IsCarLit(car.State);
                (lit ? _carLampsLit : _carLampsUnlit)[model * CarMeshes.Levels + lod].Add(matrix);
                LitCarsDrawn += lit ? 1 : 0;
                var load = CarMeshes.RoofLoadOf(car.GroupId, car.Model);
                RoofLoadsShown[car.GroupId] = load;
                if (load != RoofLoad.None && lod < 2)
                {
                    _roofLoads[((int)load - 1) * 2 + lod].Add(matrix * Matrix4x4.Translate(new Vector3(0f, CarMeshes.RoofHeightOf(car.Model), 0f)));
                }

                ModelsDrawn.Add(car.Model);
                CarsDrawn++;
            }

            CollectShuttle(eye, cam != null, level);
            ForgetUnseen();
            DrawStops();

            var set = CarMeshSet.Load();
            if (set == null || !set.IsComplete)
            {
                return;
            }

            if (_paint == null)
            {
                _paint = new MaterialPropertyBlock[palette];
                for (var i = 0; i < palette; i++)
                {
                    _paint[i] = new MaterialPropertyBlock();
                    _paint[i].SetColor(PaintTintId, SceneColours.Car(i));
                }

                _busPaint = new MaterialPropertyBlock();
                _busPaint.SetColor(PaintTintId, BusPaint);
                _lampsLit = new MaterialPropertyBlock();
            }

            _lampsLit.SetFloat(LampLitId, level);
            for (var model = 0; model < 3; model++)
            {
                var meshes = set.Car((CarModel)model);
                for (var lod = 0; lod < CarMeshes.Levels; lod++)
                {
                    for (var colour = 0; colour < palette; colour++)
                    {
                        Draw(set.Detail, _paint[colour], meshes.Of(lod), _carBodies[(model * CarMeshes.Levels + lod) * palette + colour], lod == 0);
                    }

                    Draw(set.Detail, _lampsLit, meshes.LampsOf(lod), _carLampsLit[model * CarMeshes.Levels + lod]);
                    Draw(set.Detail, null, meshes.LampsOf(lod), _carLampsUnlit[model * CarMeshes.Levels + lod]);
                }
            }

            for (var i = 0; i < _roofLoads.Length; i++)
            {
                Draw(set.Detail, null, set.Load((RoofLoad)(i / 2 + 1)).Of(i % 2), _roofLoads[i]);
            }

            for (var lod = 0; lod < CarMeshes.Levels; lod++)
            {
                Draw(set.Detail, _busPaint, set.Bus.Of(lod), _busBodies[lod], lod < 2);
                Draw(set.Detail, _lampsLit, set.Bus.LampsOf(lod), _busLampsLit[lod]);
                Draw(set.Detail, null, set.Bus.LampsOf(lod), _busLampsUnlit[lod]);
            }
        }

        private void Draw(Material material, MaterialPropertyBlock block, Mesh mesh, List<Matrix4x4> matrices, bool shadows = false)
        {
            if (mesh == null || matrices.Count == 0)
            {
                return;
            }

            // Only the near bodies cast shadows (6.3): lamps, roof loads and far levels add draws to every shadow cascade
            // for shadows nobody can see at that size.
            var rp = new RenderParams(material)
            {
                shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, matProps = block,
            };
            Graphics.RenderMeshInstanced(rp, mesh, 0, matrices);
            VehicleMaterials.Add(material);
            TrianglesDrawn += TrianglesOf(mesh, 0) * matrices.Count;
        }

        private readonly List<long> _forget = new List<long>();

        private void ForgetUnseen()
        {
            _forget.Clear();
            foreach (var key in _lods.Keys)
            {
                if (!_seen.Contains(key))
                {
                    _forget.Add(key);
                }
            }

            foreach (var key in _forget)
            {
                _lods.Remove(key);
            }
        }

        private static readonly int PaintTintId = Shader.PropertyToID("_PaintTint");
        private static readonly int LampLitId = Shader.PropertyToID("_LampLit");

        /// <summary>The shuttle bus paint: the design system's <c>brand</c> alpine blue (#1f5fa8).</summary>
        public static readonly Color BusPaint = new Color(0x1f / 255f, 0x5f / 255f, 0xa8 / 255f);
        /// <summary>The shelter design of a stop (design D6: <c>hash(stop.Id) &amp; 1</c>; 0 timber, 1 glass), stable over loads.</summary>
        public static int StopDesign(int stopId) => (int)(math.hash(new int2(stopId, 0x5709)) & 1u);

        /// <summary>
        /// What a stop's line plate shows (shuttle-bus spec): the ids of the lines serving it, lowest first, up to three,
        /// as one number when they are all single digits ("1", "12", "123"), else the lowest id; -1 (blank) on no line.
        /// </summary>
        public static int PlateNumber(IReadOnlyList<int> lineIds)
        {
            if (lineIds == null || lineIds.Count == 0)
            {
                return -1;
            }

            var ids = new List<int>(lineIds);
            ids.Sort();
            if (ids.Count > 3)
            {
                ids.RemoveRange(3, ids.Count - 3);
            }

            var n = 0;
            foreach (var id in ids)
            {
                if (id < 0 || id > 9)
                {
                    return ids[0];
                }

                n = n * 10 + id;
            }

            return n;
        }

        /// <summary>The plate number of each stop drawn in the last frame, by stop id (for tests).</summary>
        public Dictionary<int, int> PlatesShown { get; } = new Dictionary<int, int>();

        /// <summary>The shelter design of each stop drawn in the last frame, by stop id (for tests).</summary>
        public Dictionary<int, int> DesignsShown { get; } = new Dictionary<int, int>();

        private readonly List<Matrix4x4>[] _stopsByDesign = { new List<Matrix4x4>(), new List<Matrix4x4>() };
        private readonly List<Matrix4x4> _plateMatrices = new List<Matrix4x4>();
        private readonly List<Vector4> _plateColours = new List<Vector4>();
        private readonly List<float> _plateNumbers = new List<float>();
        private MaterialPropertyBlock _stopNight;
        private MaterialPropertyBlock _plateBlock;
        private Material _plateMaterial;
        private Mesh _plateMesh;

        /// <summary>The colour of the line plates: the design system's `rental-blue`.</summary>
        public static readonly Color PlateColour = new Color(0x1e / 255f, 0x78 / 255f, 0xc8 / 255f);

        /// <summary>
        /// Bus stops (game-art-detail-infrastructure 5.3, design D6): one instanced model per stop from the mesh set
        /// (platform, shelter, bench, timetable and line-sign post), the design from the stop id, the shelter on the side
        /// away from the road (the model's road side is −Z), the Heavy roof cap with Heavy snow, and the round line plate
        /// on the post through the marker digit shader in white on rental-blue. Shelter lights are lit all night through
        /// the night user value (one value for every stop: they switch together, like street lights on a timer).
        /// </summary>
        private void DrawStops()
        {
            PlatesShown.Clear();
            DesignsShown.Clear();
            StopShapesDrawn = 0;
            var set = InfrastructureMeshSet.Load();
            var stops = _session.Shuttle.Stops;
            if (stops.Count == 0)
            {
                return;
            }

            _stopsByDesign[0].Clear();
            _stopsByDesign[1].Clear();
            _plateMatrices.Clear();
            _plateColours.Clear();
            _plateNumbers.Clear();
            var plateColour = (Vector4)PlateColour.linear;
            foreach (var stop in stops)
            {
                var toRoad = math.normalizesafe(stop.RoadPoint - stop.Centre, new float2(0f, -1f));
                var rotation = Quaternion.LookRotation(new Vector3(-toRoad.x, 0f, -toRoad.y));
                var model = Matrix4x4.TRS(Ground(stop.Centre, 0f), rotation, Vector3.one);
                var design = StopDesign(stop.Id);
                _stopsByDesign[design].Add(model);
                DesignsShown[stop.Id] = design;
                var ids = new List<int>();
                foreach (var line in _session.Shuttle.LinesAt(stop.Id))
                {
                    ids.Add(line.Id);
                }

                var number = PlateNumber(ids);
                PlatesShown[stop.Id] = number;
                var top = set != null ? set.LineSignTop : new Vector3(5.4f, 3f, -1.55f);
                var centre = model.MultiplyPoint3x4(top - new Vector3(0f, 0.22f, 0f));
                // The plate faces along the road, so it reads to an approaching bus and to people on the platform.
                _plateMatrices.Add(Matrix4x4.TRS(centre, rotation * Quaternion.Euler(0f, 90f, 0f), new Vector3(0.5f, 0.5f, 0.03f)));
                _plateColours.Add(plateColour);
                _plateNumbers.Add(number);
                StopShapesDrawn += 2;
            }

            if (set == null || set.Detail == null || !set.StopTimber.IsComplete || !set.StopGlass.IsComplete)
            {
                return;
            }

            var cam = Camera.main;
            var eye = cam != null ? cam.transform.position : Vector3.zero;
            var heavy = BuildingSnowPresenterLevel() == Mogul.Simulation.Snow.BuildingSnowLevel.Heavy;
            _stopNight ??= new MaterialPropertyBlock();
            _stopNight.Clear();
            _stopNight.SetInteger(UserValueId, unchecked((int)StopNightValue));
            var rp = new RenderParams(set.Detail) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, matProps = _stopNight };
            for (var d = 0; d < 2; d++)
            {
                var list = _stopsByDesign[d];
                if (list.Count == 0)
                {
                    continue;
                }

                var far = cam != null && (list[0].GetColumn(3) - (Vector4)eye).sqrMagnitude > 150f * 150f;
                var model = set.Stop(d);
                Graphics.RenderMeshInstanced(rp, model.Of(far ? 1 : 0), 0, list);
                if (heavy && model.SnowOf(far ? 1 : 0) != null)
                {
                    Graphics.RenderMeshInstanced(rp, model.SnowOf(far ? 1 : 0), 0, list);
                }
            }

            _plateMaterial ??= Resources.Load<Material>(Mogul.Presentation.Slopes.SlopeMarkerDigits.MaterialResource);
            if (_plateMaterial == null)
            {
                return;
            }

            _plateMesh ??= Mogul.Presentation.Slopes.SlopeMarkerView.RimmedDiscMesh();
            _plateBlock ??= new MaterialPropertyBlock();
            _plateBlock.Clear();
            _plateBlock.SetTexture(Mogul.Presentation.Slopes.SlopeMarkerDigits.AtlasId, Mogul.Presentation.Slopes.SlopeMarkerDigits.Atlas);
            _plateBlock.SetVectorArray(Mogul.Presentation.Slopes.SlopeMarkerDigits.ColourId, _plateColours);
            _plateBlock.SetFloatArray(Mogul.Presentation.Slopes.SlopeMarkerDigits.NumberId, _plateNumbers);
            Graphics.RenderMeshInstanced(new RenderParams(_plateMaterial) { matProps = _plateBlock, layer = 2 }, _plateMesh, 0, _plateMatrices);
        }

        private static readonly int UserValueId = Shader.PropertyToID("_MogulUserValue");

        /// <summary>The night value of every built stop's shelter light: on all night like an accommodation entrance (7.1).</summary>
        public static uint StopNightValue => Lighting.NightLightRenderers.ValueOf(
            Mogul.Simulation.Lighting.NightLightClass.Accommodation, Lighting.NightLightRenderers.BusStopFamily, 0);

        private static Mogul.Simulation.Snow.BuildingSnowLevel BuildingSnowPresenterLevel()
        {
            var snow = Mogul.Presentation.Buildings.BuildingSnowPresenter.Current;
            return snow == null ? Mogul.Simulation.Snow.BuildingSnowLevel.None : snow.Override ?? snow.Level;
        }

        /// <summary>
        /// Buses (game-art-detail-cars-buses 5.5, design D8): the bus model standing on the road along its loop, facing
        /// its way, at the level for its distance; lit in service hours while the night-light signal is on (also at a
        /// stop), unlit while waiting at the first stop outside service.
        /// </summary>
        private void CollectShuttle(Vector3 eye, bool hasCamera, float level)
        {
            var shuttle = _session.Shuttle;
            var inService = ShuttleSystem.InService((long)_session.Calendar.GameSeconds);
            BusesDrawn = 0;
            foreach (var line in shuttle.Lines)
            {
                for (var i = 0; i < line.Buses.Count; i++)
                {
                    var bus = line.Buses[i];
                    var at = line.PointAt(bus.Along);
                    var ahead = line.PointAt(bus.Along + 2f) - at;
                    var rotation = math.lengthsq(ahead) > 1e-6f ? Quaternion.LookRotation(new Vector3(ahead.x, 0f, ahead.y)) : Quaternion.identity;
                    var position = Ground(at, RoadLift);
                    var matrix = Matrix4x4.TRS(position, rotation, Vector3.one);
                    var lod = LodOf(BusKey(line.Id, i), position, eye, hasCamera);
                    _busBodies[lod].Add(matrix);
                    var lit = level > 0f && inService;
                    (lit ? _busLampsLit : _busLampsUnlit)[lod].Add(matrix);
                    LitBusesDrawn += lit ? 1 : 0;
                    BusesDrawn++;
                }
            }
        }

        /// <summary>Stop shapes drawn in the last frame (two per stop: the stop model and its line plate).</summary>
        public int StopShapesDrawn { get; private set; }

        private static Material Lit(string name, Color colour, bool instanced)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var material = new Material(shader) { name = name, enableInstancing = instanced };
            material.SetColor("_BaseColor", colour);
            return material;
        }
    }
}
