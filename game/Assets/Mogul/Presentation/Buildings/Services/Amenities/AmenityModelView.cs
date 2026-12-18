using System.Collections.Generic;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Snow;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// The model of one amenity design (assets-amenity-models task 2.1, amenity-models spec), the root of its
    /// prefab: shows exactly one of the four building snow levels like <see cref="ServiceBuildingView"/> (the shared
    /// roof material on the roof slot, the Heavy cap, the impostor baked for that level; no material instances) and
    /// draws the stone plinth along the footprint down to the depth <see cref="AmenityView"/> asks for. Children: Body
    /// (LOD0, LOD1), SnowCap_Heavy, Plinth and Impostor, switched by the root's LODGroup.
    /// </summary>
    public sealed class AmenityModelView : MonoBehaviour, IBuildingSnowView
    {
        [SerializeField] private string _designId;
        [Tooltip("Roof materials by snow level: None, Light, Moderate, Heavy.")]
        [SerializeField] private Material[] _roofMaterials = new Material[4];
        [SerializeField] private Renderer[] _roofRenderers = new Renderer[0];
        [SerializeField] private int _roofSlot = 1;
        [SerializeField] private GameObject _heavyCap;
        [SerializeField] private MeshFilter _impostor;
        [Tooltip("Impostor box per snow level: None, Light, Moderate, Heavy (each maps to its atlas cell).")]
        [SerializeField] private Mesh[] _impostorMeshes = new Mesh[4];
        [Tooltip("The stone plinth along the footprint, built when the building is placed.")]
        [SerializeField] private MeshFilter _plinth;

        [Tooltip("A fixed level (gallery, previews, impostor bake) that ignores the snow depth.")]
        [SerializeField] private bool _hasOverride;
        [SerializeField] private BuildingSnowLevel _override;
        [SerializeField] private float _plinthDepth = -1f;

        private BuildingSnowLevel _depthLevel = BuildingSnowLevel.Moderate;
        private Mesh _plinthMesh;
        private bool _applied;
        private bool _registered;
        private BuildingSnowLevel _shown;

        public string DesignId => _designId;

        public AmenityDesign Design => AmenityCatalogue.Get(_designId);

        public BuildingSnowLevel SnowLevel => _hasOverride ? _override : _depthLevel;

        public BuildingSnowLevel? SnowLevelOverride => _hasOverride ? _override : (BuildingSnowLevel?)null;

        public GameObject HeavyCap => _heavyCap;

        public IReadOnlyList<Renderer> RoofRenderers => _roofRenderers;

        public int RoofSlot => _roofSlot;

        public MeshFilter Impostor => _impostor;

        public MeshFilter Plinth => _plinth;

        /// <summary>Distance from the floor down to the plinth's bottom edge, or −1 before the building is placed.</summary>
        public float PlinthDepth => _plinthDepth;

        /// <summary>True for a build preview: never in the building snow views.</summary>
        public bool IsPreview { get; private set; }

        public Material RoofMaterial(BuildingSnowLevel level) => _roofMaterials[(int)level];

        public Mesh ImpostorMesh(BuildingSnowLevel level) =>
            _impostorMeshes != null && _impostorMeshes.Length > (int)level ? _impostorMeshes[(int)level] : null;

        /// <summary>Sets up a view in code (prefab builder, tests).</summary>
        public void Configure(string designId, Material[] roofMaterials, Renderer[] roofRenderers, int roofSlot,
            GameObject heavyCap, MeshFilter plinth, MeshFilter impostor = null, Mesh[] impostorMeshes = null)
        {
            _designId = designId;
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

        /// <summary>Makes this view a preview; call before it is first enabled, or it is taken out of the list now.</summary>
        public void MarkAsPreview()
        {
            IsPreview = true;
            if (_registered)
            {
                BuildingSnowViews.Unregister(this);
                _registered = false;
            }
        }

        /// <summary>
        /// The stone plinth: one outward-facing quad per footprint edge from the floor (local Y 0) down to
        /// <paramref name="depth"/>, on the palette's stone swatch.
        /// </summary>
        public void BuildPlinth(float depth)
        {
            _plinthDepth = depth;
            if (_plinth == null || string.IsNullOrEmpty(_designId))
            {
                return;
            }

            var half = Design.FootprintM * 0.5f;
            // Corners walked so that each edge A → B has the outside on its left seen from above (+Y).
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
                var normal = -Vector3.Cross(b - a, Vector3.up).normalized;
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

            if (_plinthMesh == null)
            {
                _plinthMesh = new Mesh { name = "Amenity plinth" };
            }

            _plinthMesh.Clear();
            _plinthMesh.vertices = vertices;
            _plinthMesh.normals = normals;
            _plinthMesh.uv = uvs;
            _plinthMesh.triangles = triangles;
            _plinthMesh.RecalculateBounds();
            _plinth.sharedMesh = _plinthMesh;
        }

        private void OnEnable()
        {
            if (_plinth != null && _plinth.sharedMesh == null && _plinthDepth >= 0f)
            {
                BuildPlinth(_plinthDepth);
            }

            if (!IsPreview)
            {
                if (BuildingSnowPresenter.Current != null)
                {
                    _depthLevel = BuildingSnowPresenter.Current.Level;
                }

                BuildingSnowViews.Register(this);
                _registered = true;
            }

            _applied = false;
            Apply();
        }

        private void OnDisable()
        {
            BuildingSnowViews.Unregister(this);
            _registered = false;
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

                    var materials = r.sharedMaterials; // a copy; assigning it back creates no instances
                    if (_roofSlot >= 0 && _roofSlot < materials.Length && materials[_roofSlot] != material)
                    {
                        materials[_roofSlot] = material;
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
