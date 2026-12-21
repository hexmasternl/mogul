using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Snow;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Lodging
{
    /// <summary>
    /// The model of one lodging design (game-play-chalets-guesthouses-hostels tasks 3.1–3.3, lodging-models spec),
    /// the root of its prefab, keyed by the design id (<c>chalet.small</c> … <c>hostel.large</c>). Shows exactly one of
    /// the four building snow levels like <see cref="ApartmentView"/>: the shared roof material on the roof slot, the
    /// Heavy cap on or off and the impostor baked for that level, with no material instances. Stands on poles built
    /// from a placement result (<see cref="BuildPoles"/>, the apartment poles), so it has no plinth. Children: Body
    /// (LOD0, LOD1), SnowCap_Heavy, Poles and Impostor, switched by the root's LODGroup. Pivot: footprint centre on
    /// the floor, front (entrance, deck) towards +Z.
    /// </summary>
    public sealed class LodgingModelView : MonoBehaviour, IBuildingSnowView
    {
        [SerializeField] private string _designId;
        [Tooltip("Roof materials by snow level: None, Light, Moderate, Heavy.")]
        [SerializeField] private Material[] _roofMaterials = new Material[4];
        [SerializeField] private Renderer[] _roofRenderers = new Renderer[0];
        [SerializeField] private int _roofSlot = 1;
        [SerializeField] private GameObject _heavyCap;
        [SerializeField] private Transform _poles;
        [SerializeField] private Material _poleMaterial;
        [SerializeField] private MeshFilter _impostor;
        [Tooltip("Impostor box per snow level: None, Light, Moderate, Heavy (each maps to its atlas cell).")]
        [SerializeField] private Mesh[] _impostorMeshes = new Mesh[4];
        [Tooltip("Heavy snow banks, one per wall side (game-art-detail-lodging 4.1); LOD0 only.")]
        [SerializeField] private Renderer[] _snowBanks = new Renderer[0];
        [SerializeField] private Vector2 _footprint;

        [Tooltip("A fixed level (gallery, previews, impostor bake) that ignores the snow depth.")]
        [SerializeField] private bool _hasOverride;
        [SerializeField] private BuildingSnowLevel _override;

        private BuildingSnowLevel _depthLevel = BuildingSnowLevel.Moderate;
        private bool _applied;
        private bool _registered;
        private BuildingSnowLevel _shown;

        /// <summary>The lodging design id, e.g. <c>guesthouse.medium</c>.</summary>
        public string DesignId => _designId;

        public BuildingSnowLevel SnowLevel => _hasOverride ? _override : _depthLevel;

        public BuildingSnowLevel? SnowLevelOverride => _hasOverride ? _override : (BuildingSnowLevel?)null;

        public GameObject HeavyCap => _heavyCap;

        /// <summary>Parent of the poles under the floor; empty until <see cref="BuildPoles"/> is called.</summary>
        public Transform Poles => _poles;

        public IReadOnlyList<Renderer> RoofRenderers => _roofRenderers;

        public int RoofSlot => _roofSlot;

        public MeshFilter Impostor => _impostor;

        /// <summary>True for a build preview: never in the building snow views.</summary>
        public bool IsPreview { get; private set; }

        /// <summary>The Heavy snow banks, one per wall side.</summary>
        public IReadOnlyList<Renderer> SnowBanks => _snowBanks;

        /// <summary>Sets the bank renderers and the footprint (width X, depth Z) they are fitted against (prefab builder, tests).</summary>
        public void ConfigureBanks(Renderer[] banks, Vector2 footprint)
        {
            _snowBanks = banks ?? new Renderer[0];
            _footprint = footprint;
        }

        /// <summary>
        /// Shows or hides each Heavy snow bank for a placement, as <see cref="ApartmentView.FitBanks"/>: a side's bank
        /// stays only where no pole holds the floor more than <see cref="ApartmentView.BankMaxFloorHeightM"/> up.
        /// </summary>
        public void FitBanks(PoleSpec[] poles)
        {
            if (_snowBanks == null || _footprint == Vector2.zero)
            {
                return;
            }

            foreach (var bank in _snowBanks)
            {
                if (bank == null || !bank.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null)
                {
                    continue;
                }

                var c = filter.sharedMesh.bounds.center;
                var visible = ApartmentView.BankVisible(new Unity.Mathematics.float2(c.x, c.z), _footprint, poles);
                if (bank.gameObject.activeSelf != visible)
                {
                    bank.gameObject.SetActive(visible);
                }
            }
        }

        public Material RoofMaterial(BuildingSnowLevel level) => _roofMaterials[(int)level];

        public Mesh ImpostorMesh(BuildingSnowLevel level) =>
            _impostorMeshes != null && _impostorMeshes.Length > (int)level ? _impostorMeshes[(int)level] : null;

        /// <summary>Sets up a view in code (prefab builder, tests).</summary>
        public void Configure(string designId, Material[] roofMaterials, Renderer[] roofRenderers, int roofSlot,
            GameObject heavyCap, Transform poles, Material poleMaterial, MeshFilter impostor = null, Mesh[] impostorMeshes = null)
        {
            _designId = designId;
            _roofMaterials = roofMaterials;
            _roofRenderers = roofRenderers;
            _roofSlot = roofSlot;
            _heavyCap = heavyCap;
            _poles = poles;
            _poleMaterial = poleMaterial;
            _impostor = impostor;
            _impostorMeshes = impostorMeshes ?? new Mesh[4];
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

        /// <summary>The level from the snow depth (pushed by the snow presenter); ignored while an override is set.</summary>
        public void SetSnowLevel(BuildingSnowLevel level)
        {
            _depthLevel = level;
            Apply();
        }

        /// <summary>Sets a level directly (previews, gallery, impostor bake), or clears it with null.</summary>
        public void SetSnowLevelOverride(BuildingSnowLevel? level)
        {
            _hasOverride = level.HasValue;
            _override = level ?? default;
            Apply();
        }

        /// <summary>
        /// Replaces the poles with one per visible <paramref name="poles"/> entry, in this model's local frame (pivot at
        /// the footprint centre and floor), as apartments do. Returns the number of poles built.
        /// </summary>
        public int BuildPoles(PoleSpec[] poles) =>
            _poles != null && poles != null ? ApartmentPoles.Build(_poles, poles, _poleMaterial) : 0;

        /// <summary>
        /// Stands the model where its placement put it: pivot at <paramref name="centre"/> on the floor at
        /// <paramref name="floorAltitude"/>, turned by <paramref name="yawDegrees"/>, on <paramref name="poles"/>.
        /// </summary>
        public void PlaceAt(Mogul.Simulation.Terrain.MapProfile profile, Unity.Mathematics.float2 centre, float yawDegrees, float floorAltitude, PoleSpec[] poles)
        {
            transform.SetPositionAndRotation(
                new Vector3(centre.x, profile.ToWorldY(floorAltitude), centre.y),
                Quaternion.Euler(0f, yawDegrees, 0f));
            BuildPoles(poles);
            FitBanks(poles);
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

        private void OnEnable()
        {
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

        /// <summary>The roof slot of one renderer: the slot holding a level material (the FBX importer may order a
        /// converted model's submeshes differently per LOD), else the configured <see cref="RoofSlot"/>.</summary>
        private int RoofSlotOf(Material[] materials)
        {
            for (var i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null && System.Array.IndexOf(_roofMaterials, materials[i]) >= 0)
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

                    var materials = r.sharedMaterials; // a copy; assigning it back creates no instances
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
