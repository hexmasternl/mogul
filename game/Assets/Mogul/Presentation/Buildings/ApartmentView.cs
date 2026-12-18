using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Buildings
{
    /// <summary>
    /// One apartment in the world (apartment design §4–6): shows exactly one of the four snow levels by swapping
    /// the shared roof material on the roof renderers, switching the Heavy cap on or off and choosing the impostor
    /// mesh baked for that level, and stands on poles built from the placement solver. No material instances or
    /// property blocks are created, so the SRP batcher keeps batching every apartment.
    /// </summary>
    public sealed class ApartmentView : MonoBehaviour, IBuildingSnowView
    {
        private static readonly List<ApartmentView> Registered = new List<ApartmentView>();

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

        private BuildingSnowLevel _depthLevel = BuildingSnowLevel.Moderate;
        [Tooltip("A fixed level (gallery, previews) that ignores the snow depth.")]
        [SerializeField] private bool _hasOverride;
        [SerializeField] private BuildingSnowLevel _override;
        private bool _applied;
        private BuildingSnowLevel _shown;

        /// <summary>Every enabled apartment view, for the snow presenter.</summary>
        public static IReadOnlyList<ApartmentView> All => Registered;

        public string DesignId => _designId;

        public ApartmentDesign Design => ApartmentCatalogue.Get(_designId);

        /// <summary>The level being shown: the override if there is one, otherwise the level from the snow depth.</summary>
        public BuildingSnowLevel SnowLevel => _hasOverride ? _override : _depthLevel;

        public BuildingSnowLevel? SnowLevelOverride => _hasOverride ? _override : (BuildingSnowLevel?)null;

        public GameObject HeavyCap => _heavyCap;

        public Transform Poles => _poles;

        public IReadOnlyList<Renderer> RoofRenderers => _roofRenderers;

        public int RoofSlot => _roofSlot;

        public MeshFilter Impostor => _impostor;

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

        /// <summary>Sets a level directly (previews, gallery, debugging), or clears it with null.</summary>
        public void SetSnowLevelOverride(BuildingSnowLevel? level)
        {
            _hasOverride = level.HasValue;
            _override = level ?? default;
            Apply();
        }

        /// <summary>
        /// Checks the placement, and when the solver gives a floor (any result inside the map) moves the apartment
        /// there and builds its poles. <paramref name="centre"/> is the map position (x, z) of the footprint centre.
        /// </summary>
        public ApartmentPlacementResult Place(HeightField field, float2 centre, float yawDegrees)
        {
            var result = ApartmentPlacement.Evaluate(field, Design, centre, yawDegrees);
            if (result.Issue != PlacementIssue.OutsideMap)
            {
                transform.SetPositionAndRotation(
                    new Vector3(centre.x, MapAltitude.ToWorldY(result.FloorAltitude), centre.y),
                    Quaternion.Euler(0f, yawDegrees, 0f));
                BuildPoles(result.Poles);
            }

            return result;
        }

        public int BuildPoles(PoleSpec[] poles) => _poles != null ? ApartmentPoles.Build(_poles, poles, _poleMaterial) : 0;

        /// <summary>Puts the apartment where a placement check put it: floor altitude, yaw and poles as given (a built apartment).</summary>
        public void PlaceAt(float2 centre, float yawDegrees, float floorAltitude, PoleSpec[] poles)
        {
            transform.SetPositionAndRotation(
                new Vector3(centre.x, MapAltitude.ToWorldY(floorAltitude), centre.y),
                Quaternion.Euler(0f, yawDegrees, 0f));
            BuildPoles(poles);
        }

        /// <summary>
        /// True for a build preview (game-play-build-appartments design §3): it is not in <see cref="All"/> nor in the
        /// building snow views, so snow and other systems ignore it.
        /// </summary>
        public bool IsPreview { get; private set; }

        /// <summary>Makes this view a preview; call before it is first enabled, or it is taken out of the lists now.</summary>
        public void MarkAsPreview()
        {
            IsPreview = true;
            Registered.Remove(this);
            BuildingSnowViews.Unregister(this);
        }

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
                    if (_roofSlot < materials.Length && materials[_roofSlot] != material)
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
