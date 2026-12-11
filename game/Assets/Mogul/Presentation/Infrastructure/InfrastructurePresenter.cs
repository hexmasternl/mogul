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
        private const float RoadLift = 0.4f;
        private const float BankWidth = 1f;
        private const float BankHeight = 0.35f;
        private const float PostHeight = 1.6f;
        private const float PostSpacing = 25f;

        private static Material _roadMaterial;
        private static Material _bankMaterial;
        private static Material _postMaterial;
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
        /// Builds the road mesh (game-play-main-road-cars design D7): every road edge as a 6 m dark surface sampled every
        /// 6 m so it follows the ground (submesh 0), a 1 m snow bank along each side (submesh 1), left out near junctions
        /// so joining roads stay open, and orange edge posts every 25 m on both sides.
        /// </summary>
        public void BuildRoads()
        {
            if (_roadMesh == null)
            {
                _roadMesh = new Mesh { name = "Roads", indexFormat = IndexFormat.UInt32 };
                var go = new GameObject("Roads");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = _roadMesh;
                var renderer = go.AddComponent<MeshRenderer>();
                _roadMaterial ??= Lit("Road surface", SceneColours.RoadSurface, false);
                if (_bankMaterial == null)
                {
                    _bankMaterial = Lit("Road bank", SceneColours.RoadBank, false);
                    _bankMaterial.SetFloat("_Cull", 0f); // both sides of the sloped strip
                }
                renderer.sharedMaterials = new[] { _roadMaterial, _bankMaterial };
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            var verts = new List<Vector3>();
            var surface = new List<int>();
            var banks = new List<int>();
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
                    if (math.distance(j, p) < RoadNetwork.Width + BankWidth)
                    {
                        return true;
                    }
                }

                return false;
            }

            _postMatrices.Clear();
            RoadSegments = 0;
            BankSegments = 0;
            var postAlong = 0f;
            foreach (var e in roads.Edges)
            {
                var a = roads.Nodes[e.A].Position;
                var b = roads.Nodes[e.B].Position;
                var dir = math.normalizesafe(b - a);
                var normal = new float2(-dir.y, dir.x);
                var half = RoadNetwork.Width * 0.5f;
                var steps = math.max(1, (int)math.ceil(e.Length / 6f));
                var start = verts.Count;
                for (var s = 0; s <= steps; s++)
                {
                    var p = math.lerp(a, b, s / (float)steps);
                    verts.Add(Ground(p - normal * half, RoadLift));
                    verts.Add(Ground(p + normal * half, RoadLift));
                }

                for (var s = 0; s < steps; s++)
                {
                    var i = start + s * 2;
                    surface.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 }); // clockwise seen from above
                }

                // Snow banks: a sloped strip from the road edge (0.35 m high) to 1 m out (at the ground), each side.
                foreach (var sign in new[] { -1f, 1f })
                {
                    for (var s = 0; s < steps; s++)
                    {
                        var p0 = math.lerp(a, b, s / (float)steps);
                        var p1 = math.lerp(a, b, (s + 1) / (float)steps);
                        if (NearJunction(p0) || NearJunction(p1))
                        {
                            continue;
                        }

                        var inner = normal * sign * half;
                        var outer = normal * sign * (half + BankWidth);
                        var k = verts.Count;
                        verts.Add(Ground(p0 + inner, RoadLift + BankHeight));
                        verts.Add(Ground(p0 + outer, 0.05f));
                        verts.Add(Ground(p1 + inner, RoadLift + BankHeight));
                        verts.Add(Ground(p1 + outer, 0.05f));
                        if (sign < 0f)
                        {
                            banks.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
                        }
                        else
                        {
                            banks.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
                        }

                        BankSegments++;
                    }
                }

                // Edge posts every 25 m along the network, on both sides.
                var along = postAlong;
                while (along <= e.Length)
                {
                    var p = a + dir * along;
                    if (!NearJunction(p))
                    {
                        foreach (var sign in new[] { -1f, 1f })
                        {
                            var at = p + normal * sign * (half + BankWidth + 0.2f);
                            _postMatrices.Add(Matrix4x4.TRS(Ground(at, PostHeight * 0.5f), Quaternion.identity, new Vector3(0.25f, PostHeight, 0.25f)));
                        }
                    }

                    along += PostSpacing;
                }

                postAlong = along - e.Length;
                RoadSegments++;
            }

            _roadMesh.Clear();
            _roadMesh.subMeshCount = 2;
            _roadMesh.SetVertices(verts);
            _roadMesh.SetTriangles(surface, 0);
            _roadMesh.SetTriangles(banks, 1);
            _roadMesh.RecalculateNormals();
            _roadMesh.RecalculateBounds();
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
            PostsDrawn = _postMatrices.Count;
            if (_postMatrices.Count > 0)
            {
                Graphics.RenderMeshInstanced(new RenderParams(_postMaterial ??= Lit("Road edge post", SceneColours.RoadPost, true)), _box, 0, _postMatrices);
            }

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
