using System;
using System.Collections.Generic;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Mogul.Tools.Lifts
{
    /// <summary>
    /// The chairlift build tool's 3D preview (chair-lift-build-tool "Feedback never by colour alone"): the base station
    /// in step 1; from step 2 on also the towers at their chosen heights, the cable over them and, in step 3, the end
    /// station, all in the shared ghost material, the invalid ghost while the line has problems, a warning sign at every
    /// problem and an amber disc at every tree the line would clear. Stations are the type's prefabs; towers and cable
    /// are simple boxes. It is rebuilt only when the plan changes, never touches the session, and is disposed when the
    /// tool ends.
    /// </summary>
    public sealed class ChairLiftBuildPreview : IChairLiftPreview
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>Tower mast and cable thickness of the boxes (m).</summary>
        public const float MastWidth = 0.8f;

        public const float CableWidth = 0.15f;

        private readonly Transform _parent;
        private readonly Func<string, (GameObject Base, GameObject Top)> _stations;
        private readonly TowLiftPrefabSet _ghosts;

        /// <summary>The station levellings drawn now (under the preview root; null before the first show).</summary>
        public LevellingPreview Levelling { get; private set; }
        private readonly ITowTerrain _terrain;
        private readonly MapProfile _profile;
        private readonly List<GameObject> _markers = new List<GameObject>();
        private GameObject _root;
        private Mesh _box;
        private Mesh _warningMesh;
        private Mesh _discMesh;
        private object _shown;
        private float2 _shownBase = new float2(float.NaN, float.NaN);
        private float _shownFacing = float.NaN;

        /// <param name="stations">The base and end station prefabs of a type id (either may be null: a box stands in).</param>
        public ChairLiftBuildPreview(Transform parent, Func<string, (GameObject Base, GameObject Top)> stations, TowLiftPrefabSet ghosts, ITowTerrain terrain,
            MapProfile profile)
        {
            _parent = parent;
            _stations = stations;
            _ghosts = ghosts;
            _terrain = terrain;
            _profile = profile;
        }

        /// <summary>The preview's root while something is shown.</summary>
        public GameObject Root => _root;

        /// <summary>Tower boxes shown now.</summary>
        public int TowerCount { get; private set; }

        /// <summary>Warning signs and cleared-tree discs shown now.</summary>
        public int Markers => _markers.Count;

        /// <summary>Whether the shown parts use the invalid ghost.</summary>
        public bool ShownInvalid { get; private set; }

        public void Show(ChairLiftBuildTool tool)
        {
            if (tool.State == ChairToolState.Idle)
            {
                Clear();
                return;
            }

            object key = tool.State == ChairToolState.PlaceBase || tool.Plan == null ? (object)tool.BaseIssues : tool.Plan;
            if (ReferenceEquals(key, _shown) && math.all(tool.BasePosition == _shownBase) && tool.FacingDegrees == _shownFacing)
            {
                return;
            }

            Clear();
            _shown = key;
            _shownBase = tool.BasePosition;
            _shownFacing = tool.FacingDegrees;
            _root = new GameObject("Chairlift build preview");
            if (_parent != null)
            {
                _root.transform.SetParent(_parent, false);
            }

            // The planned station levellings, drawn like the flatten mask (lift-station-levelling).
            var baseStep = tool.State == ChairToolState.PlaceBase || tool.Plan == null;
            Levelling = new LevellingPreview(_root.transform, _ghosts != null ? _ghosts.Marker : null);
            Levelling.Show(baseStep ? tool.BaseLevellings : tool.Plan.Levellings, baseStep ? tool.BaseRefusedLevellings : tool.Plan.RefusedLevellings, _terrain, _profile);

            var prefabs = _stations?.Invoke(tool.Spec.TypeId) ?? default;
            if (tool.State == ChairToolState.PlaceBase || tool.Plan == null)
            {
                ShownInvalid = tool.BaseIssues.Count > 0;
                Station(prefabs.Base, tool.BasePosition, tool.FacingDegrees, ShownInvalid);
                foreach (var issue in tool.BaseIssues)
                {
                    Warning(issue.Position);
                }

                return;
            }

            var plan = tool.Plan;
            var issues = tool.State == ChairToolState.PlaceTowers ? tool.PreviewIssues : plan.Issues;
            ShownInvalid = issues.Count > 0;
            var yaw = math.degrees(math.atan2(tool.Direction.x, tool.Direction.y));
            Station(prefabs.Base, tool.BasePosition, yaw, ShownInvalid);
            if (tool.State == ChairToolState.PlaceEnd)
            {
                Station(prefabs.Top, tool.EndPosition, yaw, ShownInvalid);
            }

            foreach (var tower in plan.Towers)
            {
                if (tool.State == ChairToolState.PlaceTowers && tower.DistanceAlong > tool.PreviewAlong + 0.5f)
                {
                    continue; // the provisional line beyond the preview tower is not shown
                }

                var at = plan.Frame.ToMap(new float2(0f, tower.DistanceAlong));
                var ground = _terrain.AltitudeAt(at.x, at.y) - _profile.ValleyFloor;
                Box("Tower", new Vector3(at.x, ground + tower.Height * 0.5f, at.y), Quaternion.Euler(0f, yaw, 0f),
                    new Vector3(MastWidth, tower.Height, MastWidth), ShownInvalid);
                Box("Tower head", new Vector3(at.x, ground + tower.Height, at.y), Quaternion.Euler(0f, yaw, 0f),
                    new Vector3(tool.Spec.Gauge + 1f, 0.4f, 0.6f), ShownInvalid);
                TowerCount++;
            }

            Cable(tool, plan, yaw);
            foreach (var issue in issues)
            {
                Warning(issue.Position);
            }

            ClearedTrees(plan);
        }

        /// <summary>One cable box per span on each side, from support to support (stations included in step 3).</summary>
        private void Cable(ChairLiftBuildTool tool, Simulation.Lifts.Chair.ChairLinePlan plan, float yaw)
        {
            var supports = plan.Supports;
            var last = supports.Length - 1;
            var r = tool.Spec.Gauge * 0.5f;
            for (var k = 0; k < last; k++)
            {
                var a = supports[k];
                var b = supports[k + 1];
                if (tool.State == ChairToolState.PlaceTowers && b.Along > tool.PreviewAlong + 0.5f)
                {
                    break;
                }

                foreach (var side in new[] { -r, r })
                {
                    var pa = plan.Frame.ToMap(new float2(side, a.Along));
                    var pb = plan.Frame.ToMap(new float2(side, b.Along));
                    var wa = new Vector3(pa.x, a.Altitude - _profile.ValleyFloor, pa.y);
                    var wb = new Vector3(pb.x, b.Altitude - _profile.ValleyFloor, pb.y);
                    var d = wb - wa;
                    if (d.sqrMagnitude < 0.01f)
                    {
                        continue;
                    }

                    Box("Cable", (wa + wb) * 0.5f, Quaternion.LookRotation(d), new Vector3(CableWidth, CableWidth, d.magnitude), ShownInvalid);
                }
            }
        }

        private void Station(GameObject prefab, float2 at, float yaw, bool invalid)
        {
            var position = new Vector3(at.x, _terrain.AltitudeAt(at.x, at.y) - _profile.ValleyFloor, at.y);
            if (prefab == null)
            {
                Box("Station", position + Vector3.up * 2f, Quaternion.Euler(0f, yaw, 0f), new Vector3(8f, 4f, 12f), invalid);
                return;
            }

            var station = Object.Instantiate(prefab, _root.transform);
            station.name = "Station preview";
            station.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            foreach (var renderer in station.GetComponentsInChildren<Renderer>(true))
            {
                Ghost(renderer, invalid);
            }
        }

        private void Box(string name, Vector3 position, Quaternion rotation, Vector3 scale, bool invalid)
        {
            if (_box == null)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _box = cube.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(cube);
            }

            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = _box;
            Ghost(go.AddComponent<MeshRenderer>(), invalid);
        }

        private void Ghost(Renderer renderer, bool invalid)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (_ghosts == null)
            {
                return;
            }

            var material = invalid ? _ghosts.GhostInvalid : _ghosts.Ghost;
            var materials = renderer.sharedMaterials;
            if (materials.Length == 0)
            {
                materials = new Material[1];
            }

            for (var i = 0; i < materials.Length; i++)
            {
                materials[i] = material;
            }

            renderer.sharedMaterials = materials;
        }

        private void Warning(float2 at)
        {
            _warningMesh ??= TowLiftView.CreateWarningMesh();
            Marker("Warning", _warningMesh, at, TowLiftView.WarningHeight, TowLiftView.WarningColour, Vector3.one);
        }

        private void ClearedTrees(Simulation.Lifts.Chair.ChairLinePlan plan)
        {
            if (plan.ClearedTrees.Length == 0)
            {
                return;
            }

            var cleared = new HashSet<int>(plan.ClearedTrees);
            var found = new List<TowObstacle>();
            foreach (var rect in plan.Occupied)
            {
                var extent = math.abs(rect.AxisZ * rect.HalfLength) + math.abs(rect.AxisX * rect.HalfWidth);
                _terrain.QueryObstacles(rect.Centre - extent, rect.Centre + extent, found);
            }

            if (_discMesh == null)
            {
                var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _discMesh = cylinder.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(cylinder);
            }

            foreach (var o in found)
            {
                if (o.Kind == TowObstacleKind.Tree && cleared.Remove(o.Index))
                {
                    Marker("Cleared tree", _discMesh, o.Position, 0.15f, TowLiftView.ClearedTreeColour, new Vector3(2.6f, 0.1f, 2.6f));
                }
            }
        }

        private void Marker(string name, Mesh mesh, float2 at, float above, Color colour, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            go.transform.localPosition = new Vector3(at.x, _terrain.AltitudeAt(at.x, at.y) + above - _profile.ValleyFloor, at.y);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (_ghosts != null)
            {
                renderer.sharedMaterial = _ghosts.Marker;
            }

            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, colour);
            renderer.SetPropertyBlock(block);
            _markers.Add(go);
        }

        private void Clear()
        {
            if (_root != null)
            {
                if (Application.isPlaying)
                {
                    Object.Destroy(_root);
                }
                else
                {
                    Object.DestroyImmediate(_root);
                }
            }

            _root = null;
            TowerCount = 0;
            _markers.Clear();
            _shown = null;
        }

        public void Dispose()
        {
            Clear();
            if (_warningMesh != null)
            {
                Object.DestroyImmediate(_warningMesh);
                _warningMesh = null;
            }
        }
    }
}
