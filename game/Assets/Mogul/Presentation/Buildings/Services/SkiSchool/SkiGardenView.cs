using System.Collections.Generic;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// One ski garden in the world (assets-ski-school design §2, §10). The prefab holds the netting, the conveyor and the
    /// distant level as meshes in the garden frame with their ground at Y 0; <see cref="PlaceOn"/> drapes every vertex of
    /// those meshes over the terrain (each vertex keeps its height above the ground under it), so posts stand on the
    /// ground, the panels follow it and the conveyor's 2 m sections follow the slope. Each board stands on the lowest
    /// ground under its two legs, and so does each figure (gates, arches, tunnel; game-art-detail-ski-school 5.2). The snow
    /// level goes into the roof slot (board and figure tops, post caps, capping rails, hoop ridge, canopy); the belt is
    /// on the detail material and never shows snow.
    /// </summary>
    public sealed class SkiGardenView : MonoBehaviour, IBuildingSnowView
    {
        /// <summary>Prefix of the shared roof materials, plain (<c>BuildingRoof_</c>) and detail (<c>BuildingRoofDetail_</c>).</summary>
        public const string RoofMaterialPrefix = "BuildingRoof";

        /// <summary>Half the spread of a board's legs: the board stands on the lowest ground at its foot ± this along its X.</summary>
        public const float BoardLegHalfSpreadM = 0.6f;

        private static readonly List<SkiGardenView> Registered = new List<SkiGardenView>();

        [Tooltip("Roof materials by snow level: None, Light, Moderate, Heavy.")]
        [SerializeField] private Material[] _roofMaterials = new Material[4];
        [SerializeField] private Transform _netting;
        [SerializeField] private Transform _conveyor;
        [SerializeField] private Transform _boards;
        [SerializeField] private Transform _figures;
        [SerializeField] private Transform _distant;

        [SerializeField] private bool _hasOverride;
        [SerializeField] private BuildingSnowLevel _override;

        private readonly List<(MeshFilter Filter, Mesh Source, Mesh Draped)> _draped = new List<(MeshFilter, Mesh, Mesh)>();
        private readonly List<(Transform Board, Vector3 Local)> _boardFeet = new List<(Transform, Vector3)>();
        private BuildingSnowLevel _depthLevel = BuildingSnowLevel.Moderate;
        private bool _applied;
        private BuildingSnowLevel _shown;

        /// <summary>Every enabled ski garden view (not previews).</summary>
        public static IReadOnlyList<SkiGardenView> All => Registered;

        /// <summary>The session's id of the garden shown, 0 for previews and galleries.</summary>
        public int GardenId { get; set; }

        public bool IsPreview { get; private set; }

        public Transform Netting => _netting;

        public Transform Conveyor => _conveyor;

        public Transform Boards => _boards;

        /// <summary>The slalom gates, arches and tunnel (<c>SkiGarden_Figure_*</c>), each standing on its own ground like a board.</summary>
        public Transform Figures => _figures;

        public Transform Distant => _distant;

        /// <summary>The meshes draped by <see cref="PlaceOn"/>: each filter with its prefab mesh and its draped copy.</summary>
        public IReadOnlyList<(MeshFilter Filter, Mesh Source, Mesh Draped)> DrapedMeshes => _draped;

        public BuildingSnowLevel SnowLevel => _hasOverride ? _override : _depthLevel;

        public BuildingSnowLevel? SnowLevelOverride => _hasOverride ? _override : (BuildingSnowLevel?)null;

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        public Material RoofMaterial(BuildingSnowLevel level) => _roofMaterials[(int)level];

        /// <summary>Sets up a view in code (prefab builder, tests).</summary>
        public void Configure(Material[] roofMaterials, Transform netting, Transform conveyor, Transform boards, Transform distant,
            Transform figures = null)
        {
            _roofMaterials = roofMaterials;
            _netting = netting;
            _conveyor = conveyor;
            _boards = boards;
            _distant = distant;
            _figures = figures;
            _applied = false;
            Apply();
        }

        public void SetSnowLevel(BuildingSnowLevel level)
        {
            _depthLevel = level;
            Apply();
        }

        public void SetSnowLevelOverride(BuildingSnowLevel? level)
        {
            _hasOverride = level.HasValue;
            _override = level ?? default;
            Apply();
        }

        /// <summary>Makes this view a preview; call before it is first enabled, or it is taken out of the lists now.</summary>
        public void MarkAsPreview()
        {
            IsPreview = true;
            Registered.Remove(this);
            BuildingSnowViews.Unregister(this);
        }

        // --- placing on the terrain ----------------------------------------------------------------------------------

        /// <summary>
        /// Stands the garden at <paramref name="centre"/> turned by <paramref name="yawDegrees"/> and lays every piece on
        /// the ground of <paramref name="field"/>. Safe to call again (previews): the draping always starts from the
        /// prefab's meshes.
        /// </summary>
        public void PlaceOn(HeightField field, MapProfile profile, float2 centre, float yawDegrees)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            var rootY = GroundY(field, profile, centre.x, centre.y);
            transform.SetPositionAndRotation(new Vector3(centre.x, rootY, centre.y), Quaternion.Euler(0f, yawDegrees, 0f));
            CollectPieces();
            foreach (var (filter, source, draped) in _draped)
            {
                Drape(field, profile, filter, source, draped, rootY);
            }

            foreach (var (board, local) in _boardFeet)
            {
                board.localPosition = local;
                var foot = board.position;
                var side = board.right;
                side.y = 0f;
                side = side.sqrMagnitude > 1e-6f ? side.normalized * BoardLegHalfSpreadM : Vector3.zero;
                var ground = math.min(GroundY(field, profile, foot.x - side.x, foot.z - side.z), GroundY(field, profile, foot.x + side.x, foot.z + side.z));
                ground = math.min(ground, GroundY(field, profile, foot.x, foot.z));
                board.position = new Vector3(foot.x, ground + (foot.y - rootY), foot.z);
            }
        }

        /// <summary>World Y of the ground at a map point.</summary>
        public static float GroundY(HeightField field, MapProfile profile, float x, float z) => profile.ToWorldY(field.AltitudeAt(x, z));

        private void CollectPieces()
        {
            if (_draped.Count > 0 || _boardFeet.Count > 0)
            {
                return;
            }

            foreach (var group in new[] { _netting, _conveyor, _distant })
            {
                if (group == null)
                {
                    continue;
                }

                foreach (var filter in group.GetComponentsInChildren<MeshFilter>(true))
                {
                    var source = filter.sharedMesh;
                    if (source == null)
                    {
                        continue;
                    }

                    var draped = Instantiate(source);
                    draped.name = source.name + " (draped)";
                    filter.sharedMesh = draped;
                    _draped.Add((filter, source, draped));
                }
            }

            // Boards and figures (gates, arches, tunnel) each stand on the lowest ground under their foot.
            foreach (var group in new[] { _boards, _figures })
            {
                if (group == null)
                {
                    continue;
                }

                foreach (var filter in group.GetComponentsInChildren<MeshFilter>(true))
                {
                    _boardFeet.Add((filter.transform, filter.transform.localPosition));
                }
            }
        }

        private static void Drape(HeightField field, MapProfile profile, MeshFilter filter, Mesh source, Mesh draped, float rootY)
        {
            var t = filter.transform;
            var vertices = source.vertices;
            for (var i = 0; i < vertices.Length; i++)
            {
                var world = t.TransformPoint(vertices[i]);
                world.y += GroundY(field, profile, world.x, world.z) - rootY;
                vertices[i] = t.InverseTransformPoint(world);
            }

            draped.vertices = vertices;
            draped.RecalculateBounds();
        }

        // --- lifecycle and snow ------------------------------------------------------------------------------------

        private void OnEnable()
        {
            if (IsPreview)
            {
                _applied = false;
                Apply();
                return;
            }

            if (!Registered.Contains(this))
            {
                Registered.Add(this);
            }

            if (BuildingSnowPresenter.Current != null)
            {
                _depthLevel = BuildingSnowPresenter.Current.Level;
            }

            _applied = false;
            Apply();
            BuildingSnowViews.Register(this);
        }

        private void OnDisable()
        {
            Registered.Remove(this);
            BuildingSnowViews.Unregister(this);
        }

        private void OnDestroy()
        {
            foreach (var (filter, source, draped) in _draped)
            {
                if (filter != null)
                {
                    filter.sharedMesh = source;
                }

                if (Application.isPlaying)
                {
                    Destroy(draped);
                }
                else
                {
                    DestroyImmediate(draped);
                }
            }

            _draped.Clear();
        }

        /// <summary>True for a material that shows building snow (any of the roof materials).</summary>
        public bool IsRoofMaterial(Material material) =>
            material != null && (material.name.StartsWith(RoofMaterialPrefix) || System.Array.IndexOf(_roofMaterials, material) >= 0);

        private void Apply()
        {
            var level = SnowLevel;
            if (_applied && level == _shown)
            {
                return;
            }

            _applied = true;
            _shown = level;
            var material = _roofMaterials != null && _roofMaterials.Length > (int)level ? _roofMaterials[(int)level] : null;
            if (material == null)
            {
                return;
            }

            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var materials = r.sharedMaterials; // a copy; assigning it back creates no instances
                var changed = false;
                for (var i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != material && IsRoofMaterial(materials[i]))
                    {
                        materials[i] = material;
                        changed = true;
                    }
                }

                if (changed)
                {
                    r.sharedMaterials = materials;
                }
            }
        }
    }
}
