using System.Collections.Generic;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings.FoodAndDrink
{
    /// <summary>
    /// One food and drink building in the world (assets-restaurants-and-bars design §2, §3, §6): one of the four snow
    /// levels through the shared roof material on every roof slot of the LOD0/LOD1 bodies, the Heavy cap and the impostor
    /// baked for that level. A valley venue stands on a stone plinth along its footprint down to the placement's plinth
    /// bottom; a mountain venue stands on the placement's pole grid, drawn instanced by <see cref="VenuePoles"/>.
    /// </summary>
    public sealed class VenueView : MonoBehaviour, IBuildingSnowView
    {
        private static readonly List<VenueView> Registered = new List<VenueView>();

        [SerializeField] private string _designId;
        [Tooltip("Roof materials by snow level: None, Light, Moderate, Heavy.")]
        [SerializeField] private Material[] _roofMaterials = new Material[4];
        [SerializeField] private Renderer[] _roofRenderers = new Renderer[0];
        [Tooltip("For each roof renderer, its roof material slots, flattened: renderer index * 8 + slot.")]
        [SerializeField] private int[] _roofSlots = new int[0];
        [SerializeField] private GameObject _heavyCap;
        [SerializeField] private MeshFilter _impostor;
        [SerializeField] private Mesh[] _impostorMeshes = new Mesh[4];
        [SerializeField] private MeshFilter _plinth;
        [SerializeField] private Material _poleMaterial;
        [SerializeField] private bool _hasOverride;
        [SerializeField] private BuildingSnowLevel _override;
        [SerializeField] private float _plinthDepth = -1f;

        private BuildingSnowLevel _depthLevel = BuildingSnowLevel.Moderate;
        private Mesh _plinthMesh;
        private bool _applied;
        private BuildingSnowLevel _shown;
        [SerializeField, HideInInspector] private Matrix4x4[] _poleMatrices = new Matrix4x4[0];
        [SerializeField, HideInInspector] private Matrix4x4[] _braceMatrices = new Matrix4x4[0];
        [SerializeField, HideInInspector] private Bounds _poleBounds;
        private LODGroup _lodGroup;
        private GameObject _partyRig;
        private GameObject _partyGlow;

        /// <summary>True while the party show runs (game-play-food-drink-catalogue-expansion 7.3).</summary>
        public bool IsPartyOn { get; private set; }

        /// <summary>The party lamps and DJ, built the first time the party starts; null before.</summary>
        public GameObject PartyRig => _partyRig;

        /// <summary>The distant-level glow disc, built with <see cref="PartyRig"/>.</summary>
        public GameObject PartyGlow => _partyGlow;

        /// <summary>Starts or stops the party show; builds the rig the first time. Only slopeside designs have one.</summary>
        public void SetParty(bool on)
        {
            if (Design.PlacementClass != VenuePlacementClass.Slopeside || IsPreview)
            {
                on = false;
            }

            if (on == IsPartyOn)
            {
                return;
            }

            IsPartyOn = on;
            if (on && _partyRig == null)
            {
                (_partyRig, _partyGlow) = VenuePartyRig.Build(this);
            }

            if (_partyRig != null)
            {
                _partyRig.SetActive(on);
                _partyGlow.SetActive(on);
            }
        }

        /// <summary>Every enabled venue view (not previews).</summary>
        public static IReadOnlyList<VenueView> All => Registered;

        public string DesignId => _designId;

        public VenueDesign Design => VenueCatalogue.Get(_designId);

        public bool IsPreview { get; private set; }

        public BuildingSnowLevel SnowLevel => _hasOverride ? _override : _depthLevel;

        public BuildingSnowLevel? SnowLevelOverride => _hasOverride ? _override : (BuildingSnowLevel?)null;

        public GameObject HeavyCap => _heavyCap;

        public IReadOnlyList<Renderer> RoofRenderers => _roofRenderers;

        public MeshFilter Impostor => _impostor;

        public MeshFilter Plinth => _plinth;

        public Material PoleMaterial => _poleMaterial;

        /// <summary>Distance from the floor down to the plinth's bottom edge, or −1 before a valley venue is placed.</summary>
        public float PlinthDepth => _plinthDepth;

        /// <summary>World matrices of the visible poles (pivot at the top, unit length scaled in Y), empty in the valley.</summary>
        public IReadOnlyList<Matrix4x4> PoleMatrices => _poleMatrices;

        /// <summary>World matrices of the cross-brace diagonals (unit length along local +Z, scaled in Z).</summary>
        public IReadOnlyList<Matrix4x4> BraceMatrices => _braceMatrices;

        public Bounds PoleBounds => _poleBounds;

        public Material RoofMaterial(BuildingSnowLevel level) => _roofMaterials[(int)level];

        public bool IsRoofMaterial(Material material)
        {
            if (material == null || _roofMaterials == null)
            {
                return false;
            }

            foreach (var m in _roofMaterials)
            {
                if (m == material)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The roof material slots of <paramref name="renderer"/> (index into <see cref="RoofRenderers"/>).</summary>
        public IEnumerable<int> RoofSlotsOf(int renderer)
        {
            foreach (var packed in _roofSlots)
            {
                if (packed / 8 == renderer)
                {
                    yield return packed % 8;
                }
            }
        }

        public Mesh ImpostorMesh(BuildingSnowLevel level) =>
            _impostorMeshes != null && _impostorMeshes.Length > (int)level ? _impostorMeshes[(int)level] : null;

        /// <summary>Sets up a view in code (prefab builder, tests). Roof slots are every slot holding a roof material.</summary>
        public void Configure(string designId, Material[] roofMaterials, Renderer[] roofRenderers, GameObject heavyCap,
            MeshFilter plinth, Material poleMaterial, MeshFilter impostor = null, Mesh[] impostorMeshes = null)
        {
            _designId = designId;
            _roofMaterials = roofMaterials;
            _heavyCap = heavyCap;
            _plinth = plinth;
            _poleMaterial = poleMaterial;
            _impostor = impostor;
            _impostorMeshes = impostorMeshes ?? new Mesh[4];
            var renderers = new List<Renderer>();
            var slots = new List<int>();
            foreach (var r in roofRenderers)
            {
                var materials = r.sharedMaterials;
                var found = false;
                for (var s = 0; s < materials.Length && s < 8; s++)
                {
                    if (IsRoofMaterial(materials[s]))
                    {
                        slots.Add(renderers.Count * 8 + s);
                        found = true;
                    }
                }

                if (found)
                {
                    renderers.Add(r);
                }
            }

            _roofRenderers = renderers.ToArray();
            _roofSlots = slots.ToArray();
            _applied = false;
            Apply();
        }

        private uint _nightLights;

        /// <summary>The packed night-light class and seed (renderer user value); 0 = unlit (previews, galleries).</summary>
        public uint NightLights => _nightLights;

        /// <summary>
        /// Gives this built building its night lights (game-play-building-night-lights design D2): the class and seed go into
        /// the user value of every renderer, once, when it is spawned. Previews never call this, so they stay dark.
        /// </summary>
        public void SetNightLights(uint userValue)
        {
            _nightLights = userValue;
            Lighting.NightLightRenderers.Apply(gameObject, userValue);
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

        /// <summary>Checks the placement and, inside the map, stands the venue there. Galleries, tests and previews.</summary>
        public VenuePlacementResult Place(HeightField field, MapProfile profile, IMapRegions regions, float2 centre, float yawDegrees)
        {
            var result = VenuePlacement.Evaluate(field, regions, Design, centre, yawDegrees);
            if (result.Issue != VenuePlacementIssue.OutsideMap)
            {
                PlaceAt(profile, result, centre, yawDegrees);
            }

            return result;
        }

        /// <summary>Floor at the result's floor altitude; a plinth for a valley venue, the pole grid for a mountain one.</summary>
        public void PlaceAt(MapProfile profile, in VenuePlacementResult result, float2 centre, float yawDegrees)
        {
            transform.SetPositionAndRotation(
                new Vector3(centre.x, profile.ToWorldY(result.FloorAltitude), centre.y),
                Quaternion.Euler(0f, yawDegrees, 0f));
            if (result.PlacementClass == VenuePlacementClass.Valley)
            {
                BuildPlinth(math.max(0f, result.FloorAltitude - result.PlinthBottomAltitude));
                SetPoles(System.Array.Empty<VenuePole>(), yawDegrees, profile);
            }
            else
            {
                SetPoles(result.Poles, yawDegrees, profile);
            }
        }

        private void SetPoles(VenuePole[] poles, float yawDegrees, MapProfile profile)
        {
            VenuePoles.Matrices(poles, yawDegrees, profile, out _poleMatrices, out _braceMatrices, out _poleBounds);
        }

        private void BuildPlinth(float depth)
        {
            _plinthDepth = depth;
            if (_plinth == null)
            {
                return;
            }

            if (_plinthMesh == null)
            {
                _plinthMesh = new Mesh { name = "Venue plinth" };
            }

            Services.SkiSchoolView.FillPlinth(_plinthMesh, Design.FullFootprint * 0.5f, depth);
            _plinth.sharedMesh = _plinthMesh;
            if (_plinth.TryGetComponent<MeshRenderer>(out var renderer))
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        /// <summary>
        /// True when the venue is drawn above its impostor level for <paramref name="camera"/> (the LODGroup's own
        /// screen-height rule), so the poles are left out at the distant level (design §5).
        /// </summary>
        public bool ShowsPoles(Camera camera)
        {
            if (_poleMatrices.Length == 0)
            {
                return false;
            }

            if (camera == null || _lodGroup == null)
            {
                return true;
            }

            var lods = _lodGroup.GetLODs();
            if (lods.Length < 2)
            {
                return true;
            }

            var distance = Vector3.Distance(camera.transform.position, transform.TransformPoint(_lodGroup.localReferencePoint));
            if (camera.orthographic)
            {
                return true;
            }

            var relative = _lodGroup.size / (2f * math.max(distance, 0.01f) * math.tan(math.radians(camera.fieldOfView) * 0.5f));
            return relative * QualitySettings.lodBias >= lods[1].screenRelativeTransitionHeight;
        }

        private void Awake()
        {
            _lodGroup = GetComponent<LODGroup>();
        }

        private void OnEnable()
        {
            VenuePoles.Add(this);
            if (_plinth != null && _plinth.sharedMesh == null && _plinthDepth >= 0f && !string.IsNullOrEmpty(_designId))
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
            VenuePoles.Remove(this);
            Registered.Remove(this);
            BuildingSnowViews.Unregister(this);
        }

        private void LateUpdate() => VenuePoles.DrawFrame();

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
                for (var i = 0; i < _roofRenderers.Length; i++)
                {
                    var r = _roofRenderers[i];
                    if (r == null)
                    {
                        continue;
                    }

                    var materials = r.sharedMaterials;
                    var changed = false;
                    foreach (var packed in _roofSlots)
                    {
                        var slot = packed % 8;
                        if (packed / 8 == i && slot < materials.Length && materials[slot] != material)
                        {
                            materials[slot] = material;
                            changed = true;
                        }
                    }

                    if (changed)
                    {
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
