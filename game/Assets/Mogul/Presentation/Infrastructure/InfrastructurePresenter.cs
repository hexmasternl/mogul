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
    /// Roads, cars, bus stops and buses (game-play-parking-roads-shuttle tasks 3.2 and 6.5): roads as 6 m packed-snow
    /// ribbons over the ground, cars and buses as instanced low-poly boxes in the design system's palette, stops as a
    /// shelter. Placeholder shapes built from code; no art yet.
    /// </summary>
    public sealed class InfrastructurePresenter : MonoBehaviour
    {
        private const float RoadLift = 0.1f;

        /// <summary>Car body colours from the design system's accent palette.</summary>
        private static readonly Color[] CarColours =
        {
            new Color(0.80f, 0.20f, 0.22f), new Color(0.13f, 0.35f, 0.75f), new Color(0.95f, 0.75f, 0.20f),
            new Color(0.20f, 0.55f, 0.35f), new Color(0.25f, 0.27f, 0.32f), new Color(0.92f, 0.93f, 0.95f),
        };

        private static Material _roadMaterial;
        private static Material _busMaterial;
        private static Material _stopMaterial;
        private static Material[] _carMaterials;

        private GameSession _session;
        private Mesh _roadMesh;
        private Mesh _box;
        private bool _roadsDirty = true;
        private readonly List<Matrix4x4>[] _carMatrices = new List<Matrix4x4>[CarColours.Length];
        private readonly List<Matrix4x4> _busMatrices = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _stopMatrices = new List<Matrix4x4>();

        /// <summary>Cars drawn in the last frame (for tests).</summary>
        public int CarsDrawn { get; private set; }

        /// <summary>Buses drawn in the last frame (for tests).</summary>
        public int BusesDrawn { get; private set; }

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

        private Vector3 Ground(float2 p, float extra)
        {
            var field = _session.Field;
            var altitude = field != null ? field.AltitudeAt(p.x, p.y) : 0f;
            return new Vector3(p.x, MapAltitude.ToWorldY(altitude) + extra, p.y);
        }

        /// <summary>Builds the ribbon mesh of every road edge, sampled every 6 m so it follows the ground.</summary>
        public void BuildRoads()
        {
            if (_roadMesh == null)
            {
                _roadMesh = new Mesh { name = "Roads", indexFormat = IndexFormat.UInt32 };
                var go = new GameObject("Roads");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = _roadMesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _roadMaterial ??= Lit("Road packed snow", new Color(0.78f, 0.80f, 0.84f), false);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            var verts = new List<Vector3>();
            var tris = new List<int>();
            var roads = _session.Roads;
            RoadSegments = 0;
            foreach (var e in roads.Edges)
            {
                var a = roads.Nodes[e.A].Position;
                var b = roads.Nodes[e.B].Position;
                var dir = math.normalizesafe(b - a);
                var side = new float2(-dir.y, dir.x) * (RoadNetwork.Width * 0.5f);
                var steps = math.max(1, (int)math.ceil(e.Length / 6f));
                var start = verts.Count;
                for (var s = 0; s <= steps; s++)
                {
                    var p = math.lerp(a, b, s / (float)steps);
                    verts.Add(Ground(p - side, RoadLift));
                    verts.Add(Ground(p + side, RoadLift));
                }

                for (var s = 0; s < steps; s++)
                {
                    var i = start + s * 2;
                    tris.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
                }

                RoadSegments++;
            }

            _roadMesh.Clear();
            _roadMesh.SetVertices(verts);
            _roadMesh.SetTriangles(tris, 0);
            _roadMesh.RecalculateNormals();
            _roadMesh.RecalculateBounds();
        }

        private void DrawVehicles()
        {
            _box ??= Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            if (_carMaterials == null)
            {
                _carMaterials = new Material[CarColours.Length];
                for (var i = 0; i < CarColours.Length; i++)
                {
                    _carMaterials[i] = Lit("Car " + i, CarColours[i], true);
                }
            }

            for (var i = 0; i < _carMatrices.Length; i++)
            {
                (_carMatrices[i] ??= new List<Matrix4x4>()).Clear();
            }

            CarsDrawn = 0;
            foreach (var car in _session.Cars.Cars)
            {
                var heading = car.Heading;
                var rotation = Quaternion.LookRotation(new Vector3(heading.x, 0f, heading.y));
                var m = Matrix4x4.TRS(Ground(car.Position, 0.75f), rotation, new Vector3(1.8f, 1.5f, 4.2f));
                _carMatrices[(car.GroupId & 0x7fffffff) % CarColours.Length].Add(m);
                CarsDrawn++;
            }

            for (var i = 0; i < _carMatrices.Length; i++)
            {
                if (_carMatrices[i].Count > 0)
                {
                    Graphics.RenderMeshInstanced(new RenderParams(_carMaterials[i]), _box, 0, _carMatrices[i]);
                }
            }

            _busMatrices.Clear();
            _stopMatrices.Clear();
            CollectShuttle(_busMatrices, _stopMatrices);
            BusesDrawn = _busMatrices.Count;
            if (_busMatrices.Count > 0)
            {
                Graphics.RenderMeshInstanced(new RenderParams(_busMaterial ??= Lit("Shuttle bus", new Color(0.95f, 0.55f, 0.10f), true)), _box, 0, _busMatrices);
            }

            if (_stopMatrices.Count > 0)
            {
                Graphics.RenderMeshInstanced(new RenderParams(_stopMaterial ??= Lit("Bus stop", new Color(0.13f, 0.35f, 0.75f), true)), _box, 0, _stopMatrices);
            }
        }

        /// <summary>Bus and stop shapes (task 6.5).</summary>
        private void CollectShuttle(List<Matrix4x4> buses, List<Matrix4x4> stops)
        {
        }

        private static Material Lit(string name, Color colour, bool instanced)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var material = new Material(shader) { name = name, enableInstancing = instanced };
            material.SetColor("_BaseColor", colour);
            return material;
        }
    }
}
