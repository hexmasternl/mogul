using System.Collections.Generic;
using Mogul.Presentation.Lifts.CableCar;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Tools.Lifts
{
    /// <summary>
    /// The cable car build tool's 3D preview (cable car design §7, task 6.1): in step 1 the base station alone, in
    /// step 2 and the Towers step the whole line as a <see cref="CableCarView"/> preview (stations, plinth, towers and
    /// ropes, no cabins) in the shared ghost material, the invalid ghost when the line has problems, an amber disc at
    /// every tree the line would clear and a warning sign at every problem. It is rebuilt only when the line changes,
    /// never touches the session, and is disposed when the tool ends.
    /// </summary>
    public sealed class CableCarBuildPreview : ICableCarPreview
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly Transform _parent;
        private readonly CableCarModelInfo _info;
        private readonly TowLiftPrefabSet _ghosts;
        private readonly ITowTerrain _terrain;
        private readonly MapProfile _profile;
        private readonly List<GameObject> _markers = new List<GameObject>();
        private GameObject _root;
        private Mesh _warningMesh;
        private Mesh _discMesh;
        private object _shown;
        private float2 _shownBase = new float2(float.NaN, float.NaN);

        public CableCarBuildPreview(Transform parent, CableCarModelInfo info, TowLiftPrefabSet ghosts, ITowTerrain terrain, MapProfile profile)
        {
            _parent = parent;
            _info = info;
            _ghosts = ghosts;
            _terrain = terrain;
            _profile = profile;
        }

        /// <summary>The line view while a line is shown; null in step 1.</summary>
        public CableCarView Line { get; private set; }

        /// <summary>The base station levelling drawn now (lives under the preview root; null before the first show).</summary>
        public LevellingPreview Levelling { get; private set; }

        /// <summary>Warning signs and cleared-tree discs shown now.</summary>
        public int Markers => _markers.Count;

        public void Show(CableCarBuildTool tool)
        {
            if (tool.State == CableCarToolState.Idle)
            {
                Clear();
                return;
            }

            object key = tool.State == CableCarToolState.PlaceBase || tool.Plan == null ? (object)tool.BaseIssues : tool.Plan;
            if (ReferenceEquals(key, _shown) && math.all(tool.BasePosition == _shownBase))
            {
                return;
            }

            Clear();
            _shown = key;
            _shownBase = tool.BasePosition;
            _root = new GameObject("Cable car build preview");
            _root.transform.SetParent(_parent, false);
            var plan = tool.State == CableCarToolState.PlaceBase ? null : tool.Plan;
            Levelling = new LevellingPreview(_root.transform, _ghosts != null ? _ghosts.Marker : null);
            Levelling.Show(plan?.Levellings, plan?.RefusedLevellings, _terrain, _profile); // the levelled base area and band (lift-station-levelling)
            if (plan?.Path == null)
            {
                BaseAlone(tool.BasePosition, tool.BaseIssues.Count == 0 && (plan == null || plan.IsValid), tool.Type.Id);
                if (plan != null)
                {
                    foreach (var issue in plan.Issues)
                    {
                        Warning(issue.Position);
                    }
                }

                return;
            }

            Line = CableCarView.CreatePreview(_profile, _root.transform, _info, plan.Path, _terrain.AltitudeAt);
            var invalid = !plan.IsValid;
            foreach (var renderer in Line.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == Line.Ropes)
                {
                    if (invalid)
                    {
                        var block = new MaterialPropertyBlock();
                        block.SetColor(BaseColorId, TowLiftView.WarningColour);
                        renderer.SetPropertyBlock(block);
                    }

                    continue;
                }

                Ghost(renderer, invalid);
            }

            foreach (var issue in plan.Issues)
            {
                Warning(issue.Position);
            }

            ClearedTrees(plan);
        }

        private void BaseAlone(float2 at, bool valid, string typeId)
        {
            var kit = _info.Get(typeId);
            if (kit?.Base.Prefab == null)
            {
                return;
            }

            var station = Object.Instantiate(kit.Base.Prefab, _root.transform);
            station.name = "Base station preview";
            station.transform.SetLocalPositionAndRotation(new Vector3(at.x, _terrain.AltitudeAt(at.x, at.y) - _profile.ValleyFloor, at.y), Quaternion.identity);
            foreach (var renderer in station.GetComponentsInChildren<Renderer>(true))
            {
                Ghost(renderer, !valid);
            }

            if (!valid)
            {
                Warning(at);
            }
        }

        private void Ghost(Renderer renderer, bool invalid)
        {
            if (_ghosts == null)
            {
                return;
            }

            var material = invalid ? _ghosts.GhostInvalid : _ghosts.Ghost;
            var materials = renderer.sharedMaterials;
            for (var i = 0; i < materials.Length; i++)
            {
                materials[i] = material;
            }

            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void Warning(float2 at)
        {
            _warningMesh ??= TowLiftView.CreateWarningMesh();
            Marker("Warning", _warningMesh, at, TowLiftView.WarningHeight, TowLiftView.WarningColour, Vector3.one);
        }

        private void ClearedTrees(CableCarLinePlan plan)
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
                Object.Destroy(cylinder);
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
            renderer.sharedMaterial = _ghosts != null ? _ghosts.Marker : _info.Palette;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, colour);
            renderer.SetPropertyBlock(block);
            _markers.Add(go);
        }

        private void Clear()
        {
            if (_root != null)
            {
                Object.Destroy(_root);
            }

            _root = null;
            Line = null;
            _markers.Clear();
            _shown = null;
        }

        public void Dispose()
        {
            Clear();
            if (_warningMesh != null)
            {
                Object.Destroy(_warningMesh);
                _warningMesh = null;
            }
        }
    }
}
