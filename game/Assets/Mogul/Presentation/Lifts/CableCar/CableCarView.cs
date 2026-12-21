using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

using CableCarLift = Mogul.Simulation.Lifts.CableCar.CableCar;

namespace Mogul.Presentation.Lifts.CableCar
{
    /// <summary>
    /// Draws one cable car (game-play-cable-car task 6.1, design §9): the base and top station prefabs (their roofs
    /// carry the snow-collecting roof material), the bullwheels turning with the haul rope, the generated plinth
    /// skirted from the top station's deck down below the ground, the lattice towers merged into one mesh per LOD
    /// (feet, stacked 5 m sections, head at the saddles), the four track ropes and two haul ropes along the sagging
    /// cabin path (sampled every <see cref="RopeStep"/> m and exactly at every saddle), and the two cabins with their
    /// doors open while they dwell, their swing about the carriage and their riders on the standing points. The root
    /// sits at Y = minus the map profile's valley floor so children are placed by altitude. Without a cable car (the build tool's preview) it
    /// draws the stations, plinth, towers and ropes of a path only.
    /// </summary>
    public sealed class CableCarView : MonoBehaviour
    {
        /// <summary>Rope sample spacing along the line (m).</summary>
        public const float RopeStep = 10f;

        /// <summary>Plinth sample spacing along the outline (m).</summary>
        public const float PlinthStep = 1f;

        /// <summary>The plinth reaches this far below the ground at every outline sample, so it never shows a gap.</summary>
        public const float PlinthBury = 0.5f;

        /// <summary>The plinth's palette swatch (mogul_blender.SWATCHES "stone") and detail kind (DetailKinds.json
        /// "strata": bedded stone with joints; the atlas has no separate rubble cell, game-art-detail-cable-cars 5.3).</summary>
        public const int PlinthSwatch = 19, PlinthKind = 15;

        /// <summary>Foot weathering (look-and-feel §8.4): the plinth's AO is this at the ground, rising to 1 at
        /// <see cref="PlinthWeatherHeight"/> m above it.</summary>
        public const float PlinthFootAo = 0.84f, PlinthWeatherHeight = 0.6f;

        /// <summary>The towers switch to LOD1 when the camera is further than this from the nearest point of the line.</summary>
        public const float TowerLod1Distance = 500f;

        private CableCarModelInfo _info;
        private CableCarModelInfo.Kit _kit;
        private MeshRenderer[] _towerRenderers = Array.Empty<MeshRenderer>();
        private Mesh _riderMesh;
        private readonly List<Matrix4x4> _riderMatrices = new List<Matrix4x4>();

        public CableCarLift Car { get; private set; }

        public CableCarPath Path { get; private set; }

        public GameObject BaseStation { get; private set; }

        public GameObject TopStation { get; private set; }

        public Transform BaseWheel { get; private set; }

        public Transform TopWheel { get; private set; }

        /// <summary>The generated plinth under the top station's deck.</summary>
        public Mesh PlinthMesh { get; private set; }

        /// <summary>The merged tower mesh per LOD (index = LOD); empty without towers.</summary>
        public Mesh[] TowerMeshes { get; private set; } = Array.Empty<Mesh>();

        public int TowerLod { get; private set; }

        /// <summary>The four track ropes and the two haul ropes, one renderer.</summary>
        public Mesh RopeMesh { get; private set; }

        public MeshRenderer Ropes { get; private set; }

        /// <summary>The rope polylines in map coordinates (x, altitude, z): four track ropes, then two haul ropes.</summary>
        public List<Vector3[]> RopeLines { get; } = new List<Vector3[]>();

        /// <summary>Per cabin: the swing pivot (at the carriage), the doors-closed and doors-open models.</summary>
        public Transform[] CabinPivots { get; private set; } = Array.Empty<Transform>();

        public GameObject[] CabinsClosed { get; private set; } = Array.Empty<GameObject>();

        public GameObject[] CabinsOpen { get; private set; } = Array.Empty<GameObject>();

        /// <summary>The bullwheel angle last shown (degrees about +Y).</summary>
        public float WheelAngleDegrees { get; private set; }

        public static CableCarView Create(MapProfile profile, Transform parent, CableCarModelInfo info, CableCarLift car, Func<float, float, float> ground) =>
            Create(profile, parent, info, car.Path, car, ground, $"Cable car {car.Id} ({car.Type.DisplayName})");

        /// <summary>A view of a path with no cable car (the build preview): no cabins, no turning.</summary>
        public static CableCarView CreatePreview(MapProfile profile, Transform parent, CableCarModelInfo info, CableCarPath path, Func<float, float, float> ground) =>
            Create(profile, parent, info, path, null, ground, "Cable car preview");

        private static CableCarView Create(MapProfile profile, Transform parent, CableCarModelInfo info, CableCarPath path, CableCarLift car,
            Func<float, float, float> ground, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, -profile.ValleyFloor, 0f);
            var view = go.AddComponent<CableCarView>();
            view.Build(info, path, car, ground);
            return view;
        }

        private void Build(CableCarModelInfo info, CableCarPath path, CableCarLift car, Func<float, float, float> ground)
        {
            _info = info;
            _kit = info.Get(path.Type.Id);
            Path = path;
            Car = car;
            var line = path.Line;
            var yaw = Quaternion.Euler(0f, line.Frame.YawDegrees, 0f);
            BaseStation = Station(_kit.Base.Prefab, line.Base, path.BaseGroundAltitude, yaw, "Base station");
            TopStation = Station(_kit.Top.Prefab, line.Top, path.TopGroundAltitude, yaw, "Top station");
            BaseWheel = Wheel(BaseStation, _kit.Base.BullwheelPivot);
            TopWheel = Wheel(TopStation, _kit.Top.BullwheelPivot);
            BuildPlinth(ground);
            BuildTowers(yaw);
            BuildRopes();
            if (car != null)
            {
                BuildCabins();
                Refresh();
            }
        }

        private GameObject Station(GameObject prefab, float2 at, float altitude, Quaternion yaw, string name)
        {
            var station = prefab != null ? Instantiate(prefab, transform) : new GameObject();
            station.name = name;
            station.transform.SetParent(transform, false);
            station.transform.SetLocalPositionAndRotation(new Vector3(at.x, altitude, at.y), yaw);
            return station;
        }

        private Transform Wheel(GameObject station, Vector3 pivot)
        {
            var wheel = _info.Bullwheel != null ? Instantiate(_info.Bullwheel, station.transform).transform : new GameObject().transform;
            wheel.name = "Bullwheel";
            wheel.SetParent(station.transform, false);
            wheel.SetLocalPositionAndRotation(pivot, Quaternion.identity);
            return wheel;
        }

        // --- plinth ---------------------------------------------------------------------------------------------

        /// <summary>
        /// The top station's plinth: a wall down from every edge of the deck outline, sampled every
        /// <see cref="PlinthStep"/> m, reaching <see cref="PlinthBury"/> m below the ground there (no gap on steep ground).
        /// </summary>
        private void BuildPlinth(Func<float, float, float> ground)
        {
            var outline = _kit.Top.PlinthOutline;
            if (outline == null || outline.Length < 3)
            {
                var r = CableCarModelInfo.TopFootprint;
                outline = new[] { new Vector3(r.xMin, 0f, r.yMin), new Vector3(r.xMax, 0f, r.yMin), new Vector3(r.xMax, 0f, r.yMax), new Vector3(r.xMin, 0f, r.yMax) };
            }

            var frame = Path.Line.Frame;
            var map = new Vector3[outline.Length];
            for (var i = 0; i < outline.Length; i++)
            {
                var m = Path.Line.Top + frame.Right * outline[i].x + frame.Forward * outline[i].z;
                map[i] = new Vector3(m.x, 0f, m.y);
            }

            PlinthMesh = PlinthGeometry(map, Path.TopGroundAltitude, ground);
            var go = new GameObject("Plinth");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = PlinthMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _info.Palette;
        }

        /// <summary>
        /// The plinth wall down from the deck outline (map x/z, in order either way round) at altitude
        /// <paramref name="deck"/>: per outline sample (every <see cref="PlinthStep"/> m) the deck edge, a row
        /// <see cref="PlinthWeatherHeight"/> m above the ground there and the foot <see cref="PlinthBury"/> m below
        /// it. It carries the detail channels of the foundation's finish step (game-art-detail-cable-cars 5.3): UV0 on
        /// the stone swatch, UV1 <c>Detail</c> in metres (distance along the outline, altitude), so the texture keeps its
        /// scale on a 4 m and a 20 m plinth, and the vertex colour with the AO (foot weathering from the ground height
        /// sampled at each outline point) in R and the stone detail kind in G.
        /// </summary>
        public static Mesh PlinthGeometry(Vector3[] outline, float deck, Func<float, float, float> ground)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv0 = new List<Vector2>();
            var uv1 = new List<Vector2>();
            var colours = new List<Color32>();
            var indices = new List<int>();
            var swatch = Infrastructure.RoadGeometry.SwatchUv(PlinthSwatch);
            var orientation = Orientation(outline);
            var along = 0f;
            for (var e = 0; e < outline.Length; e++)
            {
                var a = outline[e];
                var b = outline[(e + 1) % outline.Length];
                var length = Vector3.Distance(a, b);
                var n = Mathf.Max(1, Mathf.CeilToInt(length / PlinthStep));
                var normal = new Vector3(b.z - a.z, 0f, -(b.x - a.x)).normalized * orientation;
                var first = vertices.Count;
                for (var i = 0; i <= n; i++)
                {
                    var p = Vector3.Lerp(a, b, i / (float)n);
                    var g = ground(p.x, p.z);
                    var foot = Mathf.Min(deck, g) - PlinthBury;
                    var rows = new[] { deck, Mathf.Clamp(g + PlinthWeatherHeight, foot, deck), foot };
                    var s = along + length * i / n;
                    foreach (var y in rows)
                    {
                        vertices.Add(new Vector3(p.x, y, p.z));
                        normals.Add(normal);
                        uv0.Add(swatch);
                        uv1.Add(new Vector2(s, y));
                        var ao = Mathf.Clamp(PlinthFootAo + (1f - PlinthFootAo) * (y - g) / PlinthWeatherHeight, 0.7f, 1f);
                        colours.Add(Infrastructure.RoadGeometry.Finish(ao, PlinthKind));
                    }

                    if (i == 0)
                    {
                        continue;
                    }

                    var k = first + 3 * i;
                    for (var r = 0; r < 2; r++)
                    {
                        Triangle(indices, vertices, normal, k - 3 + r, k + r, k - 3 + r + 1);
                        Triangle(indices, vertices, normal, k - 3 + r + 1, k + r, k + r + 1);
                    }
                }

                along += length;
            }

            var mesh = new Mesh { name = "Plinth" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv1);
            mesh.SetColors(colours);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Adds a triangle wound so it faces along <paramref name="normal"/> (a front face's cross product
        /// points at the viewer).</summary>
        private static void Triangle(List<int> indices, List<Vector3> v, Vector3 normal, int a, int b, int c)
        {
            var front = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), normal) >= 0f;
            indices.Add(a);
            indices.Add(front ? b : c);
            indices.Add(front ? c : b);
        }

        /// <summary>+1 when the outline runs one way round, -1 the other, so the walls face outward either way.</summary>
        private static float Orientation(Vector3[] outline)
        {
            var area = 0f;
            for (var i = 0; i < outline.Length; i++)
            {
                var p = outline[i];
                var q = outline[(i + 1) % outline.Length];
                area += p.x * q.z - q.x * p.z;
            }

            return area >= 0f ? 1f : -1f;
        }

        /// <summary>The lowest point of the plinth at each outline sample, with the ground there (for tests).</summary>
        public IEnumerable<(Vector3 Bottom, Vector3 Top)> PlinthSamples()
        {
            var v = PlinthMesh.vertices;
            for (var i = 0; i + 2 < v.Length; i += 3)
            {
                yield return (v[i + 2], v[i]);
            }
        }

        // --- towers ---------------------------------------------------------------------------------------------

        /// <summary>Map position and ground altitude of tower <paramref name="i"/>.</summary>
        public Vector3 TowerGround(int i)
        {
            var at = Path.Line.Frame.ToMap(new float2(0f, Path.Line.Towers[i].Along));
            return new Vector3(at.x, Path.TowerGround[i], at.y);
        }

        /// <summary>The saddle line of tower <paramref name="i"/> (the head's pivot).</summary>
        public Vector3 TowerHead(int i) => new Vector3(TowerGround(i).x, Path.Supports[i + 1].Saddle, TowerGround(i).z);

        private void BuildTowers(Quaternion yaw)
        {
            var towers = Path.Line.Towers;
            if (towers.Count == 0 || _info.TowerSection == null || _info.TowerSection.Length < CableCarModelInfo.LodCount)
            {
                return;
            }

            var root = new GameObject("Towers");
            root.transform.SetParent(transform, false);
            _towerRenderers = new MeshRenderer[CableCarModelInfo.LodCount];
            TowerMeshes = new Mesh[CableCarModelInfo.LodCount];
            for (var lod = 0; lod < CableCarModelInfo.LodCount; lod++)
            {
                var combine = new List<CombineInstance>();
                for (var i = 0; i < towers.Count; i++)
                {
                    var foot = TowerGround(i);
                    var head = TowerHead(i);
                    Add(combine, _info.TowerFoot[lod], Matrix4x4.TRS(foot, yaw, Vector3.one));
                    var sections = CableCarModelInfo.TowerSections(head.y - foot.y);
                    for (var k = 0; k < sections; k++)
                    {
                        Add(combine, _info.TowerSection[lod], Matrix4x4.TRS(foot + Vector3.up * (k * CableCarModelInfo.TowerSectionHeight), yaw, Vector3.one));
                    }

                    Add(combine, _info.TowerHead[lod], Matrix4x4.TRS(head, yaw, Vector3.one));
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
            if (mesh == null)
            {
                return;
            }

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

        // --- ropes ----------------------------------------------------------------------------------------------

        /// <summary>The horizontal distances the ropes are sampled at: every <see cref="RopeStep"/> m and every saddle.</summary>
        public List<float> RopeSamples()
        {
            var lh = Path.Line.HorizontalLength;
            var samples = new List<float>();
            for (var a = 0f; a < lh; a += RopeStep)
            {
                samples.Add(a);
            }

            foreach (var s in Path.Supports)
            {
                samples.Add(s.Along);
            }

            samples.Add(lh);
            samples.Sort();
            for (var i = samples.Count - 1; i > 0; i--)
            {
                if (samples[i] - samples[i - 1] < 0.05f)
                {
                    samples.RemoveAt(i);
                }
            }

            return samples;
        }

        private void BuildRopes()
        {
            var line = Path.Line;
            var samples = RopeSamples();
            RopeLines.Clear();
            foreach (var side in new[] { -1f, 1f })
            {
                foreach (var gauge in new[] { -CableCarModelInfo.TrackRopeHalfGauge, CableCarModelInfo.TrackRopeHalfGauge })
                {
                    RopeLines.Add(Rope(samples, a => line.Frame.ToMap(new float2(side * CableCarLayout.TrackOffset + gauge, a)), 0f));
                }
            }

            foreach (var side in new[] { -1f, 1f })
            {
                RopeLines.Add(Rope(samples, a => line.TrackPoint(side, a), CableCarModelInfo.HaulRopeAbove));
            }

            RopeMesh = RibbonMesh(RopeLines);
            var go = new GameObject("Ropes");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = RopeMesh;
            Ropes = go.AddComponent<MeshRenderer>();
            Ropes.sharedMaterial = _info.Cable;
            Ropes.shadowCastingMode = ShadowCastingMode.Off;
            Ropes.receiveShadows = false;
            Ropes.lightProbeUsage = LightProbeUsage.Off;
            Ropes.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private Vector3[] Rope(List<float> samples, Func<float, float2> at, float above)
        {
            var points = new Vector3[samples.Count];
            for (var i = 0; i < samples.Count; i++)
            {
                var p = at(samples[i]);
                points[i] = new Vector3(p.x, Path.RopeAt(samples[i]) + above, p.y);
            }

            return points;
        }

        /// <summary>
        /// Open ribbons in the Mogul/Cable format (as <c>TowCableMesh</c>): two vertices per point at the point, the
        /// direction in the normal and ±1 in uv.x; the shader widens them towards the camera.
        /// </summary>
        public static Mesh RibbonMesh(IReadOnlyList<Vector3[]> lines)
        {
            var vertices = new List<Vector3>();
            var directions = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            foreach (var points in lines)
            {
                var first = vertices.Count;
                for (var i = 0; i < points.Length; i++)
                {
                    var previous = points[math.max(0, i - 1)];
                    var next = points[math.min(points.Length - 1, i + 1)];
                    var direction = (next - previous).normalized;
                    vertices.Add(points[i]);
                    vertices.Add(points[i]);
                    directions.Add(direction);
                    directions.Add(direction);
                    uv.Add(new Vector2(-1f, 0f));
                    uv.Add(new Vector2(1f, 0f));
                    if (i > 0)
                    {
                        var k = first + 2 * i;
                        indices.Add(k - 2);
                        indices.Add(k);
                        indices.Add(k - 1);
                        indices.Add(k - 1);
                        indices.Add(k);
                        indices.Add(k + 1);
                    }
                }
            }

            var mesh = new Mesh { name = "Cable car ropes", indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(directions);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0, false);
            mesh.RecalculateBounds();
            var bounds = mesh.bounds;
            bounds.Expand(2f);
            mesh.bounds = bounds;
            return mesh;
        }

        // --- cabins ---------------------------------------------------------------------------------------------

        private void BuildCabins()
        {
            CabinPivots = new Transform[2];
            CabinsClosed = new GameObject[2];
            CabinsOpen = new GameObject[2];
            for (var c = 0; c < 2; c++)
            {
                var pivot = new GameObject(c == 0 ? "Cabin A" : "Cabin B").transform;
                pivot.SetParent(transform, false);
                CabinPivots[c] = pivot;
                CabinsClosed[c] = Cabin(_kit.CabinDoorsClosed, pivot, "Doors closed");
                CabinsOpen[c] = Cabin(_kit.CabinDoorsOpen, pivot, "Doors open");
            }

            _riderMesh = RiderMesh();
        }

        private GameObject Cabin(GameObject prefab, Transform pivot, string name)
        {
            var cabin = prefab != null ? Instantiate(prefab, pivot) : new GameObject();
            cabin.name = name;
            cabin.transform.SetParent(pivot, false);
            cabin.transform.SetLocalPositionAndRotation(Vector3.down * CableCarModelInfo.Hanger, Quaternion.identity);
            return cabin;
        }

        /// <summary>The cabin floor centre of cabin <paramref name="cabin"/> in map coordinates (x, altitude, z).</summary>
        public Vector3 CabinFloor(int cabin) => Car.CabinPosition(cabin);

        /// <summary>Places the cabins, doors, swing and wheels for the cable car's current state (public for tests).</summary>
        public void Refresh()
        {
            if (Car == null)
            {
                return;
            }

            var yaw = Quaternion.Euler(0f, Path.Line.Frame.YawDegrees, 0f);
            for (var c = 0; c < 2; c++)
            {
                var floor = CabinFloor(c);
                var pivot = CabinPivots[c];
                pivot.SetLocalPositionAndRotation(floor + Vector3.up * CableCarModelInfo.Hanger,
                    yaw * Quaternion.Euler(Car.Swing[c] * Mathf.Rad2Deg, 0f, 0f));
                var open = Car.DoorsOpen;
                CabinsOpen[c].SetActive(open);
                CabinsClosed[c].SetActive(!open);
            }

            WheelAngleDegrees = -(float)(Car.BullwheelAngle * Mathf.Rad2Deg);
            var rotation = Quaternion.Euler(0f, WheelAngleDegrees, 0f);
            BaseWheel.localRotation = rotation;
            TopWheel.localRotation = rotation;
        }

        /// <summary>The riders standing in cabin <paramref name="cabin"/>: one per rider, on the first standing points.</summary>
        public int RiderCount(int cabin) => Car == null ? 0 : Mathf.Min(Car.RidersOn(cabin), _kit.StandingPoints.Length);

        private void DrawRiders()
        {
            if (_riderMesh == null || _info.Palette == null)
            {
                return;
            }

            _riderMatrices.Clear();
            for (var c = 0; c < 2; c++)
            {
                var cabin = CabinsOpen[c].activeSelf ? CabinsOpen[c].transform : CabinsClosed[c].transform;
                var n = RiderCount(c);
                for (var i = 0; i < n; i++)
                {
                    _riderMatrices.Add(cabin.localToWorldMatrix * Matrix4x4.Translate(_kit.StandingPoints[i]));
                }
            }

            if (_riderMatrices.Count > 0)
            {
                Graphics.RenderMeshInstanced(new RenderParams(_info.Palette) { shadowCastingMode = ShadowCastingMode.Off }, _riderMesh, 0, _riderMatrices);
            }
        }

        /// <summary>A plain standing figure (0.45 × 1.7 × 0.3 m box) for the riders.</summary>
        private static Mesh RiderMesh()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var cube = go.GetComponent<MeshFilter>().sharedMesh;
            var mesh = new Mesh { name = "Cable car rider" };
            var v = cube.vertices;
            for (var i = 0; i < v.Length; i++)
            {
                v[i] = Vector3.Scale(v[i], new Vector3(0.45f, 1.7f, 0.3f)) + Vector3.up * 0.85f;
            }

            mesh.vertices = v;
            mesh.normals = cube.normals;
            mesh.uv = cube.uv;
            // The palette detail material reads the Detail UV and the AO colour: full light, plain kind.
            mesh.uv2 = new Vector2[v.Length];
            var white = new Color32[v.Length];
            Array.Fill(white, Infrastructure.RoadGeometry.Finish(1f, 0));
            mesh.colors32 = white;
            mesh.triangles = cube.triangles;
            mesh.RecalculateBounds();
            if (Application.isPlaying)
            {
                Destroy(go);
            }
            else
            {
                DestroyImmediate(go);
            }

            return mesh;
        }

        // --- budget ---------------------------------------------------------------------------------------------

        /// <summary>Triangles drawn at full detail: stations (with wheels), plinth, LOD0 towers, ropes and both cabins (doors closed).</summary>
        public int FullDetailTriangles()
        {
            var total = 0;
            foreach (var station in new[] { BaseStation, TopStation })
            {
                foreach (var filter in station.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!filter.name.EndsWith("_LOD1") && filter.sharedMesh != null)
                    {
                        total += Tris(filter.sharedMesh);
                    }
                }
            }

            total += Tris(PlinthMesh);
            if (TowerMeshes.Length > 0)
            {
                total += Tris(TowerMeshes[0]);
            }

            total += Tris(RopeMesh);
            if (_kit.Cabin[0] != null)
            {
                total += 2 * (Tris(_kit.Cabin[0]) + (_kit.DoorsClosed[0] != null ? Tris(_kit.DoorsClosed[0]) : 0));
            }

            return total;
        }

        private static int Tris(Mesh mesh)
        {
            if (mesh == null)
            {
                return 0;
            }

            long n = 0;
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                n += mesh.GetIndexCount(s);
            }

            return (int)(n / 3);
        }

        /// <summary>Distance from a world point to the straight line between the two station platforms.</summary>
        public float DistanceToLine(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            var line = Path.Line;
            var a = new Vector3(line.Base.x, Path.BasePlatformAltitude, line.Base.y);
            var b = new Vector3(line.Top.x, Path.TopPlatformAltitude, line.Top.y);
            var ab = b - a;
            var t = Mathf.Clamp01(Vector3.Dot(local - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            return Vector3.Distance(local, a + ab * t);
        }

        private void LateUpdate()
        {
            Refresh();
            var camera = Camera.main;
            if (camera != null && _towerRenderers.Length > 0)
            {
                SetTowerLod(DistanceToLine(camera.transform.position) > TowerLod1Distance ? 1 : 0);
            }

            if (Car != null)
            {
                DrawRiders();
            }
        }

        private void OnDestroy()
        {
            foreach (var mesh in TowerMeshes)
            {
                Release(mesh);
            }

            Release(RopeMesh);
            Release(PlinthMesh);
            Release(_riderMesh);
        }

        private static void Release(UnityEngine.Object o)
        {
            if (o == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(o);
            }
            else
            {
                DestroyImmediate(o);
            }
        }
    }
}
