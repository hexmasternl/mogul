using System.Collections.Generic;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// One ski school building in the world (assets-ski-school design §3, §10), as <see cref="ServiceBuildingView"/>: one
    /// of the four snow levels through the shared roof material, the Heavy cap and the impostor baked for that level, the
    /// floor at the placement's floor altitude and a stone plinth along the 16 × 10 m footprint down to
    /// <see cref="PlinthBelowM"/> below the lowest ground.
    /// </summary>
    public sealed class SkiSchoolView : MonoBehaviour, IBuildingSnowView
    {
        public const float PlinthBelowM = HotelAssembler.PlinthBelowM;

        private static readonly List<SkiSchoolView> Registered = new List<SkiSchoolView>();

        [Tooltip("Roof materials by snow level: None, Light, Moderate, Heavy.")]
        [SerializeField] private Material[] _roofMaterials = new Material[4];
        [SerializeField] private Renderer[] _roofRenderers = new Renderer[0];
        [SerializeField] private int _roofSlot = 1;
        [SerializeField] private GameObject _heavyCap;
        [SerializeField] private MeshFilter _impostor;
        [SerializeField] private Mesh[] _impostorMeshes = new Mesh[4];
        [SerializeField] private MeshFilter _plinth;
        [SerializeField] private bool _hasOverride;
        [SerializeField] private BuildingSnowLevel _override;
        [SerializeField] private float _plinthDepth = -1f;
        [SerializeField] private Renderer[] _snowBanks = new Renderer[0];

        private BuildingSnowLevel _depthLevel = BuildingSnowLevel.Moderate;
        private Mesh _plinthMesh;
        private bool _applied;
        private BuildingSnowLevel _shown;

        /// <summary>Every enabled ski school view (not previews).</summary>
        public static IReadOnlyList<SkiSchoolView> All => Registered;

        /// <summary>The session's id of the school shown, 0 for previews and galleries.</summary>
        public int SchoolId { get; set; }

        public bool IsPreview { get; private set; }

        public BuildingSnowLevel SnowLevel => _hasOverride ? _override : _depthLevel;

        public BuildingSnowLevel? SnowLevelOverride => _hasOverride ? _override : (BuildingSnowLevel?)null;

        public GameObject HeavyCap => _heavyCap;

        public IReadOnlyList<Renderer> RoofRenderers => _roofRenderers;

        public int RoofSlot => _roofSlot;

        public MeshFilter Impostor => _impostor;

        public MeshFilter Plinth => _plinth;

        public float PlinthDepth => _plinthDepth;

        /// <summary>The Heavy snow banks along the walls (<c>SkiSchool_SnowCap_Bank*</c>), under the Heavy cap, LOD0 only.</summary>
        public IReadOnlyList<Renderer> SnowBanks => _snowBanks;

        /// <summary>A side's bank stays only where the floor stands at most this far above the terrain (as apartments).</summary>
        public const float BankMaxFloorHeightM = ApartmentView.BankMaxFloorHeightM;

        /// <summary>Spacing of the ground samples along a bank.</summary>
        public const float BankSampleStepM = 2f;

        /// <summary>Sets the bank renderers (prefab builder, tests); all shown until <see cref="FitBanks"/> runs.</summary>
        public void ConfigureBanks(Renderer[] banks) => _snowBanks = banks ?? new Renderer[0];

        /// <summary>
        /// Shows or hides each Heavy snow bank for the placement (game-art-detail-ski-school 5.3), decided once: a bank
        /// stays only where the ground under it, sampled every <see cref="BankSampleStepM"/> along its length, lies at
        /// most <see cref="BankMaxFloorHeightM"/> below the floor at <paramref name="floorAltitude"/>, so no bank hangs
        /// in the air beside a tall plinth. Call after the school stands at its placement.
        /// </summary>
        public void FitBanks(HeightField field, float floorAltitude)
        {
            if (_snowBanks == null || field == null)
            {
                return;
            }

            foreach (var bank in _snowBanks)
            {
                if (bank == null || !bank.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null)
                {
                    continue;
                }

                var t = filter.transform;
                var visible = BankVisible(filter.sharedMesh.bounds, floorAltitude, local =>
                {
                    var world = t.TransformPoint(local);
                    return field.AltitudeAt(world.x, world.z);
                });
                if (bank.gameObject.activeSelf != visible)
                {
                    bank.gameObject.SetActive(visible);
                }
            }
        }

        /// <summary>
        /// Whether a bank with mesh bounds <paramref name="bounds"/> stays: the ground altitude
        /// (<paramref name="groundAt"/>, from a point in the bank's frame) along the bank's long axis, at its centre
        /// line, is everywhere at most <see cref="BankMaxFloorHeightM"/> below <paramref name="floorAltitude"/>.
        /// </summary>
        public static bool BankVisible(Bounds bounds, float floorAltitude, System.Func<Vector3, float> groundAt)
        {
            var alongX = bounds.size.x >= bounds.size.z;
            var length = alongX ? bounds.size.x : bounds.size.z;
            var steps = Mathf.Max(1, Mathf.CeilToInt(length / BankSampleStepM));
            for (var i = 0; i <= steps; i++)
            {
                var u = -0.5f + (float)i / steps;
                var p = bounds.center + (alongX ? new Vector3(u * bounds.size.x, 0f, 0f) : new Vector3(0f, 0f, u * bounds.size.z));
                p.y = 0f;
                if (floorAltitude - groundAt(p) > BankMaxFloorHeightM)
                {
                    return false;
                }
            }

            return true;
        }

        public Material RoofMaterial(BuildingSnowLevel level) => _roofMaterials[(int)level];

        public Mesh ImpostorMesh(BuildingSnowLevel level) =>
            _impostorMeshes != null && _impostorMeshes.Length > (int)level ? _impostorMeshes[(int)level] : null;

        /// <summary>Sets up a view in code (prefab builder, tests).</summary>
        public void Configure(Material[] roofMaterials, Renderer[] roofRenderers, int roofSlot, GameObject heavyCap,
            MeshFilter plinth, MeshFilter impostor = null, Mesh[] impostorMeshes = null)
        {
            _roofMaterials = roofMaterials;
            _roofRenderers = roofRenderers;
            _roofSlot = roofSlot;
            _heavyCap = heavyCap;
            _plinth = plinth;
            _impostor = impostor;
            _impostorMeshes = impostorMeshes ?? new Mesh[4];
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

        public void MarkAsPreview()
        {
            IsPreview = true;
            Registered.Remove(this);
            BuildingSnowViews.Unregister(this);
        }

        /// <summary>Checks the placement (nothing built, no trees) and, inside the map, stands the school there. Galleries and tests.</summary>
        public SkiSchoolPlacementResult Place(HeightField field, MapProfile profile, float2 centre, float yawDegrees)
        {
            var result = SkiSchoolPlacement.Evaluate(field, centre, yawDegrees, null, null);
            if (result.Issue != SkiPlacementIssue.OutsideMap)
            {
                PlaceAt(profile, centre, yawDegrees, result.FloorAltitude, result.MinGroundAltitude, field);
            }

            return result;
        }

        /// <summary>
        /// Floor at <paramref name="floorAltitude"/>, the plinth down to <see cref="PlinthBelowM"/> below
        /// <paramref name="minGroundAltitude"/>; with <paramref name="field"/> the Heavy banks are fitted to the ground.
        /// </summary>
        public void PlaceAt(MapProfile profile, float2 centre, float yawDegrees, float floorAltitude, float minGroundAltitude, HeightField field = null)
        {
            transform.SetPositionAndRotation(
                new Vector3(centre.x, profile.ToWorldY(floorAltitude), centre.y),
                Quaternion.Euler(0f, yawDegrees, 0f));
            BuildPlinth(math.max(0f, floorAltitude - minGroundAltitude) + PlinthBelowM);
            FitBanks(field, floorAltitude);
        }

        /// <summary>The lowest ground altitude under the footprint, sampled as the placement check does.</summary>
        public static float MinGroundAltitude(HeightField field, float2 centre, float yawDegrees) =>
            SkiSchoolPlacement.Evaluate(field, centre, yawDegrees, null, null).MinGroundAltitude;

        private void BuildPlinth(float depth)
        {
            _plinthDepth = depth;
            if (_plinth == null)
            {
                return;
            }

            if (_plinthMesh == null)
            {
                _plinthMesh = new Mesh { name = "Ski school plinth" };
            }

            FillPlinth(_plinthMesh, SkiSchoolCatalogue.SchoolItem.FootprintM * 0.5f, depth);
            _plinth.sharedMesh = _plinthMesh;
            if (_plinth.TryGetComponent<MeshRenderer>(out var renderer))
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        /// <summary>One outward-facing stone quad per footprint edge, from local Y 0 down to <paramref name="depth"/>.</summary>
        public static void FillPlinth(Mesh mesh, float2 half, float depth)
        {
            var corners = new[]
            {
                new Vector3(half.x, 0f, half.y), new Vector3(-half.x, 0f, half.y),
                new Vector3(-half.x, 0f, -half.y), new Vector3(half.x, 0f, -half.y),
            };
            var down = new Vector3(0f, -depth, 0f);
            var vertices = new Vector3[16];
            var normals = new Vector3[16];
            var uvs = new Vector2[16];
            var triangles = new int[24];
            for (var e = 0; e < 4; e++)
            {
                var a = corners[e];
                var b = corners[(e + 1) % 4];
                var normal = Vector3.Cross(b - a, Vector3.up).normalized * -1f;
                var v = e * 4;
                vertices[v] = a + down;
                vertices[v + 1] = a;
                vertices[v + 2] = b;
                vertices[v + 3] = b + down;
                for (var k = 0; k < 4; k++)
                {
                    normals[v + k] = normal;
                    uvs[v + k] = HotelAssembler.StoneUv;
                }

                var t = e * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        private void OnEnable()
        {
            if (_plinth != null && _plinth.sharedMesh == null && _plinthDepth >= 0f)
            {
                BuildPlinth(_plinthDepth);
            }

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
            if (_plinthMesh == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_plinthMesh);
            }
            else
            {
                DestroyImmediate(_plinthMesh);
            }
        }

        /// <summary>The roof slot of one renderer: the slot holding a level material (the FBX importer may order a
        /// converted model's submeshes differently per LOD), else the configured <see cref="RoofSlot"/>.</summary>
        public int RoofSlotOf(Material[] materials)
        {
            for (var i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null && _roofMaterials != null && System.Array.IndexOf(_roofMaterials, materials[i]) >= 0)
                {
                    return i;
                }
            }

            return _roofSlot;
        }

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
            if (material != null && _roofRenderers != null)
            {
                foreach (var r in _roofRenderers)
                {
                    if (r == null)
                    {
                        continue;
                    }

                    var materials = r.sharedMaterials;
                    var slot = RoofSlotOf(materials);
                    if (slot >= 0 && slot < materials.Length && materials[slot] != material)
                    {
                        materials[slot] = material;
                        r.sharedMaterials = materials;
                    }
                }
            }

            if (_heavyCap != null && _heavyCap.activeSelf != (level == BuildingSnowLevel.Heavy))
            {
                _heavyCap.SetActive(level == BuildingSnowLevel.Heavy);
            }

            var impostor = ImpostorMesh(level);
            if (_impostor != null && impostor != null)
            {
                _impostor.sharedMesh = impostor;
            }
        }
    }
}
