using System.Collections.Generic;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Services;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// One service building in the world (design §6): shows exactly one of the four snow levels like
    /// <see cref="ApartmentView"/> (the shared roof material on the roof slot, the Heavy cap, the impostor baked for
    /// that level; no material instances), stands at its floor altitude on a stone plinth along its footprint that
    /// reaches <see cref="PlinthBelowM"/> below the lowest ground (as hotels), and holds its parked vehicles under
    /// <c>Vehicles</c> at their parking spots, at floor height.
    /// </summary>
    public sealed class ServiceBuildingView : MonoBehaviour, IBuildingSnowView
    {
        public const float PlinthBelowM = HotelAssembler.PlinthBelowM;

        private static readonly List<ServiceBuildingView> Registered = new List<ServiceBuildingView>();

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
        [Tooltip("Parent of the parked vehicles.")]
        [SerializeField] private Transform _vehicleRoot;

        [Tooltip("A fixed level (gallery, previews) that ignores the snow depth.")]
        [SerializeField] private bool _hasOverride;
        [SerializeField] private BuildingSnowLevel _override;
        [Tooltip("How far the plinth reaches below the floor; kept so the plinth is rebuilt when a saved scene opens.")]
        [SerializeField] private float _plinthDepth = -1f;

        private BuildingSnowLevel _depthLevel = BuildingSnowLevel.Moderate;
        private readonly List<ServiceVehicleView> _vehicles = new List<ServiceVehicleView>();
        private Mesh _plinthMesh;
        private bool _applied;
        private BuildingSnowLevel _shown;

        /// <summary>Every enabled service building view (not previews).</summary>
        public static IReadOnlyList<ServiceBuildingView> All => Registered;

        public string DesignId => _designId;

        /// <summary>The session's id of the building shown (<see cref="BuiltServiceBuilding.Id"/>), 0 for previews and galleries.</summary>
        public int BuildingId { get; set; }

        public ServiceBuildingDesign Design => ServiceBuildingCatalogue.Get(_designId);

        public BuildingSnowLevel SnowLevel => _hasOverride ? _override : _depthLevel;

        public BuildingSnowLevel? SnowLevelOverride => _hasOverride ? _override : (BuildingSnowLevel?)null;

        public GameObject HeavyCap => _heavyCap;

        public IReadOnlyList<Renderer> RoofRenderers => _roofRenderers;

        public int RoofSlot => _roofSlot;

        public MeshFilter Impostor => _impostor;

        public MeshFilter Plinth => _plinth;

        public Transform VehicleRoot => _vehicleRoot;

        /// <summary>Distance from the floor down to the plinth's bottom edge, or −1 before the building is placed.</summary>
        public float PlinthDepth => _plinthDepth;

        /// <summary>The parked vehicles, in parking-spot order.</summary>
        public IReadOnlyList<ServiceVehicleView> Vehicles
        {
            get
            {
                if (_vehicles.Count == 0 && _vehicleRoot != null)
                {
                    _vehicleRoot.GetComponentsInChildren(true, _vehicles);
                }

                return _vehicles;
            }
        }

        /// <summary>
        /// True for a build preview (design §6): not in <see cref="All"/> nor in the building snow views.
        /// </summary>
        public bool IsPreview { get; private set; }

        public Material RoofMaterial(BuildingSnowLevel level) => _roofMaterials[(int)level];

        public Mesh ImpostorMesh(BuildingSnowLevel level) =>
            _impostorMeshes != null && _impostorMeshes.Length > (int)level ? _impostorMeshes[(int)level] : null;

        /// <summary>Sets up a view in code (prefab builder, tests).</summary>
        public void Configure(string designId, Material[] roofMaterials, Renderer[] roofRenderers, int roofSlot,
            GameObject heavyCap, MeshFilter plinth, Transform vehicleRoot, MeshFilter impostor = null, Mesh[] impostorMeshes = null)
        {
            _designId = designId;
            _roofMaterials = roofMaterials;
            _roofRenderers = roofRenderers;
            _roofSlot = roofSlot;
            _heavyCap = heavyCap;
            _plinth = plinth;
            _vehicleRoot = vehicleRoot;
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

        /// <summary>
        /// Checks the placement (no region limit, no built footprints or trees unless given) and, inside the map,
        /// moves the building onto its floor with its plinth. Galleries and tests use this.
        /// </summary>
        public ServiceBuildingPlacementResult Place(HeightField field, MapProfile profile, IMapRegions regions, float2 centre, float yawDegrees,
            IReadOnlyList<BuildingFootprint> built = null, TreeGridIndex trees = null)
        {
            var result = ServiceBuildingPlacement.Evaluate(field, regions, Design, centre, yawDegrees, built, trees);
            if (result.Issue != ServicePlacementIssue.OutsideMap)
            {
                PlaceAt(profile, centre, yawDegrees, result.FloorAltitude, result.MinGroundAltitude);
            }

            return result;
        }

        /// <summary>
        /// Puts the building where a placement check put it: floor and forecourt at <paramref name="floorAltitude"/>,
        /// turned by <paramref name="yawDegrees"/>, the plinth down to <see cref="PlinthBelowM"/> below
        /// <paramref name="minGroundAltitude"/>.
        /// </summary>
        public void PlaceAt(MapProfile profile, float2 centre, float yawDegrees, float floorAltitude, float minGroundAltitude)
        {
            transform.SetPositionAndRotation(
                new Vector3(centre.x, profile.ToWorldY(floorAltitude), centre.y),
                Quaternion.Euler(0f, yawDegrees, 0f));
            BuildPlinth(math.max(0f, floorAltitude - minGroundAltitude) + PlinthBelowM);
        }

        /// <summary>The lowest ground altitude under the footprint, sampled as the placement solver does.</summary>
        public static float MinGroundAltitude(HeightField field, in ServiceBuildingDesign design, float2 centre, float yawDegrees) =>
            ServiceBuildingPlacement.Evaluate(field, null, design, centre, yawDegrees, null, null).MinGroundAltitude;

        /// <summary>
        /// Puts one vehicle at each parking spot of the design: <paramref name="vehicles"/> are the built records (their
        /// ids and spots), or null for one unnamed vehicle per spot (previews, galleries). Replaces any vehicles shown.
        /// </summary>
        public void SpawnVehicles(ServiceVehiclePrefabSet set, IReadOnlyList<BuiltVehicle> vehicles = null)
        {
            ClearVehicles();
            if (_vehicleRoot == null)
            {
                _vehicleRoot = new GameObject("Vehicles").transform;
                _vehicleRoot.SetParent(transform, false);
            }

            var spots = Design.Vehicles;
            var count = vehicles?.Count ?? spots.Count;
            for (var i = 0; i < count; i++)
            {
                var spotIndex = vehicles != null ? vehicles[i].ParkingSpot : i;
                var spot = ServiceBuildingCatalogue.SpotOf(Design, spotIndex); // the design's spots, then a garage's mechanic spots
                var kind = vehicles != null ? vehicles[i].Kind : spot.Kind;
                var prefab = set != null ? set.Get(kind) : null;
                if (prefab == null)
                {
                    Debug.LogError($"No prefab for service vehicle '{ServiceVehicles.IdOf(kind)}'.", this);
                    continue;
                }

                var vehicle = Instantiate(prefab, _vehicleRoot);
                vehicle.name = vehicles != null ? $"{ServiceVehicles.NameOf(kind)} {vehicles[i].Id}" : ServiceVehicles.NameOf(kind);
                vehicle.transform.localPosition = new Vector3(spot.Position.x, 0f, spot.Position.y);
                vehicle.transform.localRotation = Quaternion.Euler(0f, spot.YawDegrees, 0f);
                vehicle.Assign(vehicles != null ? vehicles[i].Id : 0, spotIndex);
                _vehicles.Add(vehicle);
            }
        }

        private void ClearVehicles()
        {
            _vehicles.Clear();
            if (_vehicleRoot == null)
            {
                return;
            }

            for (var i = _vehicleRoot.childCount - 1; i >= 0; i--)
            {
                var child = _vehicleRoot.GetChild(i).gameObject;
                child.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }
        }

        /// <summary>Makes this view a preview; call before it is first enabled, or it is taken out of the lists now.</summary>
        public void MarkAsPreview()
        {
            IsPreview = true;
            Registered.Remove(this);
            BuildingSnowViews.Unregister(this);
        }

        // --- plinth ----------------------------------------------------------------------------------------------

        /// <summary>
        /// The stone plinth: one outward-facing quad per footprint edge from the floor (local Y 0) down to
        /// <paramref name="depth"/>, on the palette's stone swatch (merged into the palette material of the plinth renderer).
        /// </summary>
        private void BuildPlinth(float depth)
        {
            _plinthDepth = depth;
            if (_plinth == null)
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

            if (_plinthMesh == null)
            {
                _plinthMesh = new Mesh { name = "Service building plinth" };
            }

            _plinthMesh.Clear();
            _plinthMesh.vertices = vertices;
            _plinthMesh.normals = normals;
            _plinthMesh.uv = uvs;
            _plinthMesh.triangles = triangles;
            _plinthMesh.RecalculateBounds();
            _plinth.sharedMesh = _plinthMesh;
            if (_plinth.TryGetComponent<MeshRenderer>(out var renderer))
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        // --- lifecycle and snow ------------------------------------------------------------------------------------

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
            if (_plinthMesh != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_plinthMesh);
                }
                else
                {
                    DestroyImmediate(_plinthMesh);
                }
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
