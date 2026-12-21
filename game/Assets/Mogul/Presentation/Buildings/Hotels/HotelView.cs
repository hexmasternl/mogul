using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Hotels
{
    /// <summary>
    /// One hotel in the scene (design §4, §7): its layout and add-ons, the merged meshes per LOD under a
    /// <see cref="LODGroup"/> (LOD0 above 20% of the screen height, LOD1 above 5%, LOD2 down to 0.5%), and the four
    /// snow levels. A level swaps the roof submesh's shared material on every LOD and shows the Heavy cap only at
    /// Heavy; no material instances are made. Rebuilding (a section change while placing) replaces the meshes and
    /// destroys the old ones.
    /// </summary>
    [ExecuteAlways]
    public sealed class HotelView : MonoBehaviour, IBuildingSnowView
    {
        public static readonly float[] LodHeights = { 0.2f, 0.05f, 0.005f };

        [SerializeField] private HotelKitSet _kit;
        [SerializeField] private string _designId;
        [SerializeField] private HotelShape _shape;
        [SerializeField] private int _leftSections;
        [SerializeField] private int _rightSections;
        [SerializeField] private HotelAddOn _addOns;
        [Tooltip("A fixed level (gallery, previews) that ignores the snow depth.")]
        [SerializeField] private bool _hasOverride;
        [SerializeField] private BuildingSnowLevel _override;

        private BuildingSnowLevel _depthLevel = BuildingSnowLevel.Moderate;
        private HotelMeshes _meshes;
        private readonly MeshRenderer[] _bodies = new MeshRenderer[3];
        private readonly MeshRenderer[] _caps = new MeshRenderer[2];
        private LODGroup _group;
        [Tooltip("The last placement inside the map, kept so the plinth survives saving the scene.")]
        [SerializeField] private bool _placed;
        [SerializeField] private HotelPlacementIssue _issue;
        [SerializeField] private float _floorAltitude;
        [SerializeField] private float _minGroundAltitude;
        [SerializeField] private Vector2[] _outline;
        [SerializeField] private Vector2 _position;
        [SerializeField] private float _yaw;

        public HotelKitSet Kit => _kit;

        public HotelLayout Layout => new HotelLayout(_designId, _shape, _leftSections, _rightSections);

        public HotelDesign Design => HotelCatalogue.Get(_designId);

        /// <summary>Add-ons switched on; they change no mesh (hotel-catalogue spec).</summary>
        public HotelAddOn AddOns => _addOns;

        public HotelMeshes Meshes => _meshes;

        public MeshRenderer Body(int lod) => _bodies[lod];

        public MeshRenderer Cap(int lod) => _caps[lod];

        public LODGroup Group => _group;

        public HotelPlacementResult? Placement => _placed ? new HotelPlacementResult(_issue, _floorAltitude, _minGroundAltitude, OutlineOf(_outline)) : (HotelPlacementResult?)null;

        private static float2[] OutlineOf(Vector2[] points)
        {
            var result = new float2[points?.Length ?? 0];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = points[i];
            }

            return result;
        }

        public BuildingSnowLevel SnowLevel => _hasOverride ? _override : _depthLevel;

        public BuildingSnowLevel? SnowLevelOverride => _hasOverride ? _override : (BuildingSnowLevel?)null;

        /// <summary>Sets the layout and kit and builds the meshes (the build tool's preview and the gallery).</summary>
        public void Configure(HotelKitSet kit, in HotelLayout layout, HotelAddOn addOns = HotelAddOn.None)
        {
            _kit = kit;
            _designId = layout.DesignId;
            _shape = layout.Shape;
            _leftSections = layout.LeftSections;
            _rightSections = layout.RightSections;
            _addOns = addOns;
            Rebuild();
        }

        /// <summary>A new layout (sections or shape) while placing: the meshes are rebuilt.</summary>
        public void SetLayout(in HotelLayout layout) => Configure(_kit, layout, _addOns);

        /// <summary>Switches one add-on; refused (false) when the design does not allow it. Meshes are untouched.</summary>
        public bool SetAddOn(HotelAddOn addOn, bool on)
        {
            if (!HotelAddOns.TrySet(Design, _addOns, addOn, on, out var next))
            {
                return false;
            }

            _addOns = next;
            return true;
        }

        /// <summary>
        /// Checks the placement and, inside the map, moves the hotel there (floor at the highest ground point) and
        /// rebuilds it with its plinth. Returns the check for the preview.
        /// </summary>
        public HotelPlacementResult Place(HeightField field, MapProfile profile, IMapRegions regions, float2 position, float yawDegrees)
        {
            var result = HotelPlacement.Evaluate(field, regions, Layout, position, yawDegrees);
            if (result.Issue != HotelPlacementIssue.OutsideMap)
            {
                _placed = true;
                _issue = result.Issue;
                _floorAltitude = result.FloorAltitude;
                _minGroundAltitude = result.MinGroundAltitude;
                _outline = new Vector2[result.Outline.Length];
                for (var i = 0; i < _outline.Length; i++)
                {
                    _outline[i] = result.Outline[i];
                }

                _position = position;
                _yaw = yawDegrees;
                transform.SetPositionAndRotation(new Vector3(position.x, profile.ToWorldY(result.FloorAltitude), position.y),
                    Quaternion.Euler(0f, yawDegrees, 0f));
                Rebuild();
            }

            return result;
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

        private void OnEnable()
        {
            if (BuildingSnowPresenter.Current != null)
            {
                _depthLevel = BuildingSnowPresenter.Current.Level;
            }

            if (_meshes == null && _kit != null && !string.IsNullOrEmpty(_designId))
            {
                Rebuild();
            }

            Apply();
            BuildingSnowViews.Register(this);
        }

        private void OnDisable() => BuildingSnowViews.Unregister(this);

        private void OnDestroy()
        {
            _meshes?.Dispose();
            _meshes = null;
        }

        private void Rebuild()
        {
            if (_kit == null)
            {
                return;
            }

            var old = _meshes;
            _meshes = HotelAssembler.Build(Layout, _kit, Placement, _position, _yaw);
            EnsureRenderers();
            for (var lod = 0; lod < 3; lod++)
            {
                _bodies[lod].GetComponent<MeshFilter>().sharedMesh = _meshes.Body[lod];
            }

            for (var lod = 0; lod < 2; lod++)
            {
                _caps[lod].GetComponent<MeshFilter>().sharedMesh = _meshes.Cap[lod];
            }

            old?.Dispose();
            _group.RecalculateBounds();
            // The LOD switches are fractions of the screen height (design §7): size the group by the hotel's height,
            // not its largest extent, or a 156 m wide slab keeps LOD0 far into the distance.
            _group.size = _meshes.Body[0].bounds.size.y;
            Apply();
            if (_nightLights != 0u)
            {
                Lighting.NightLightRenderers.Apply(gameObject, _nightLights);
            }
        }

        private void EnsureRenderers()
        {
            if (_group != null && _bodies[0] != null)
            {
                return;
            }

            for (var i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
            }

            for (var lod = 0; lod < 3; lod++)
            {
                _bodies[lod] = Child($"LOD{lod}");
            }

            for (var lod = 0; lod < 2; lod++)
            {
                _caps[lod] = Child($"LOD{lod} SnowCap");
                _caps[lod].sharedMaterial = _kit.Palette;
                // A thin layer on the roof: its shadow is hidden under the roof's own.
                _caps[lod].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // LOD2 is below 5% of the screen height: its shadow is a few pixels, not worth a shadow pass per cascade.
            _bodies[2].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            if (!TryGetComponent(out _group))
            {
                _group = gameObject.AddComponent<LODGroup>();
            }

            _group.SetLODs(new[]
            {
                new LOD(LodHeights[0], new Renderer[] { _bodies[0], _caps[0] }),
                new LOD(LodHeights[1], new Renderer[] { _bodies[1], _caps[1] }),
                new LOD(LodHeights[2], new Renderer[] { _bodies[2] }),
            });
        }

        private MeshRenderer Child(string name)
        {
            var go = new GameObject(name);
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>();
            return go.AddComponent<MeshRenderer>();
        }

        private void Apply()
        {
            if (_kit == null || _bodies[0] == null)
            {
                return;
            }

            var level = SnowLevel;
            var roof = _kit.RoofMaterials[(int)level];
            for (var lod = 0; lod < 3; lod++)
            {
                var materials = _bodies[lod].sharedMaterials;
                if (materials.Length != 2 || materials[0] != _kit.Palette || materials[1] != roof)
                {
                    _bodies[lod].sharedMaterials = new[] { _kit.Palette, roof };
                }
            }

            var heavy = level == BuildingSnowLevel.Heavy;
            for (var lod = 0; lod < 2; lod++)
            {
                _caps[lod].enabled = heavy;
            }
        }
    }
}
