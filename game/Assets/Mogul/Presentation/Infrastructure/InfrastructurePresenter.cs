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
    /// over the ground, cars and buses as instanced low-poly boxes in the design system's palette, stops as a
    /// shelter. Placeholder shapes built from code; no art yet.
    /// </summary>
    public sealed class InfrastructurePresenter : MonoBehaviour
    {
        /// <summary>The road surface sits this high over the sampled ground: the terrain LOD draws a little above it.</summary>
        private const float RoadLift = RoadGeometry.Lift;

        private static Material _roadMaterial;
        private static Material _bankMaterial;
        private static Material _busMaterial;
        private static Material _stopMaterial;
        private static Material[] _carMaterials;
        private static Material _carTrimMaterial;

        private GameSession _session;
        private Mesh _roadMesh;
        private Mesh _box;
        private bool _roadsDirty = true;
        /// <summary>Instance lists per (model, colour): index model * palette size + colour.</summary>
        private readonly List<Matrix4x4>[] _carMatrices = NewLists(3 * InfrastructureTuning.CarPaletteSize);
        private readonly List<Matrix4x4> _busMatrices = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _stopMatrices = new List<Matrix4x4>();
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
                ? new Vector3(p.x, MapAltitude.ToWorldY(drive) + Mogul.Presentation.Buildings.Services.ParkingLotView.Lift, p.y)
                : Ground(p, RoadLift);
        }
        private Vector3 Ground(float2 p, float extra)
        {
            var field = _session.Field;
            var altitude = field != null ? field.AltitudeAt(p.x, p.y) : 0f;
            return new Vector3(p.x, MapAltitude.ToWorldY(altitude) + extra, p.y);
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

        private void DrawVehicles()
        {
            _box ??= Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (_carMaterials == null)
            {
                _carMaterials = new Material[InfrastructureTuning.CarPaletteSize];
                for (var i = 0; i < _carMaterials.Length; i++)
                {
                    _carMaterials[i] = Lit("Car " + i, SceneColours.Car(i), true);
                }

                _carTrimMaterial = Lit("Car trim", new Color(0.09f, 0.10f, 0.12f), true);
            }

            foreach (var list in _carMatrices)
            {
                list.Clear();
            }

            CarsDrawn = 0;
            ModelsDrawn.Clear();
            foreach (var car in _session.Cars.Cars)
            {
                var heading = car.Heading;
                var rotation = Quaternion.LookRotation(new Vector3(heading.x, 0f, heading.y));
                var at = CarPosition(car);
                var model = (int)car.Model;
                var colour = math.clamp(car.Colour, 0, InfrastructureTuning.CarPaletteSize - 1);
                _carMatrices[model * InfrastructureTuning.CarPaletteSize + colour].Add(Matrix4x4.TRS(at, rotation, Vector3.one));
                ModelsDrawn.Add(car.Model);
                CarsDrawn++;
            }

            for (var i = 0; i < _carMatrices.Length; i++)
            {
                if (_carMatrices[i].Count == 0)
                {
                    continue;
                }

                var mesh = CarMeshes.Of((CarModel)(i / InfrastructureTuning.CarPaletteSize));
                Graphics.RenderMeshInstanced(new RenderParams(_carMaterials[i % InfrastructureTuning.CarPaletteSize]), mesh, 0, _carMatrices[i]);
                Graphics.RenderMeshInstanced(new RenderParams(_carTrimMaterial), mesh, 1, _carMatrices[i]);
            }

            _busMatrices.Clear();
            _stopMatrices.Clear();
            CollectShuttle(_busMatrices, _stopMatrices);
            BusesDrawn = _busMatrices.Count;
            StopShapesDrawn = _stopMatrices.Count;
            if (_busMatrices.Count > 0)
            {
                Graphics.RenderMeshInstanced(new RenderParams(_busMaterial ??= Lit("Shuttle bus", new Color(0.95f, 0.55f, 0.10f), true)), _box, 0, _busMatrices);
            }

            if (_stopMatrices.Count > 0)
            {
                Graphics.RenderMeshInstanced(new RenderParams(_stopMaterial ??= Lit("Bus stop", new Color(0.13f, 0.35f, 0.75f), true)), _box, 0, _stopMatrices);
            }
        }

        /// <summary>
        /// Bus and stop shapes (task 6.5): a stop is a 12 × 4 m platform with a shelter and a sign post at the road end; a
        /// bus is a 2.5 × 3 × 12 m orange box along the loop, facing its way.
        /// </summary>
        private void CollectShuttle(List<Matrix4x4> buses, List<Matrix4x4> stops)
        {
            var shuttle = _session.Shuttle;
            foreach (var stop in shuttle.Stops)
            {
                var rotation = Quaternion.Euler(0f, stop.YawDegrees, 0f);
                var size = InfrastructureTuning.StopSizeM;
                stops.Add(Matrix4x4.TRS(Ground(stop.Centre, 0.15f), rotation, new Vector3(size.x, 0.3f, size.y)));
                var back = Mogul.Simulation.Services.ServiceBuildingPlacement.ToWorld(stop.Centre, stop.YawDegrees, new float2(0f, size.y * 0.25f));
                var toRoad = math.normalizesafe(stop.RoadPoint - stop.Centre);
                if (math.dot(toRoad, back - stop.Centre) > 0f)
                {
                    back = stop.Centre * 2f - back; // the shelter stands on the side away from the road
                }

                stops.Add(Matrix4x4.TRS(Ground(back, 1.4f), rotation, new Vector3(4f, 2.5f, 1.2f)));
                var post = stop.Centre + toRoad * (size.y * 0.5f - 0.3f) + Mogul.Simulation.Services.ServiceBuildingPlacement.ToWorld(float2.zero, stop.YawDegrees, new float2(size.x * 0.4f, 0f));
                stops.Add(Matrix4x4.TRS(Ground(post, 1.5f), rotation, new Vector3(0.2f, 3f, 0.2f)));
            }

            foreach (var line in shuttle.Lines)
            {
                foreach (var bus in line.Buses)
                {
                    var at = line.PointAt(bus.Along);
                    var ahead = line.PointAt(bus.Along + 2f) - at;
                    var rotation = math.lengthsq(ahead) > 1e-6f ? Quaternion.LookRotation(new Vector3(ahead.x, 0f, ahead.y)) : Quaternion.identity;
                    buses.Add(Matrix4x4.TRS(Ground(at, 1.6f), rotation, new Vector3(2.5f, 3f, 12f)));
                }
            }
        }


        /// <summary>Stop shapes drawn in the last frame (three per stop: platform, shelter, sign post).</summary>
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
