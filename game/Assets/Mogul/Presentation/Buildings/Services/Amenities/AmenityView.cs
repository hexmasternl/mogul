using System.Collections.Generic;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// One amenity in the world (amenity-models spec, game-play-guest-amenities task 3.2): a small alpine-style building
    /// made in code from the shared palette — a stone plinth, timber body, pitched roof with a snow layer that follows the
    /// four building snow levels, a door on the front edge and a sign in the kind's colour (blue pass office, green locker
    /// room, white-on-teal toilets) — with two levels of detail (the details drop out at 10 % of the screen). The model is
    /// the placeholder drawn when no prefab set is given (edit-mode tests); with a set, the Blender model from
    /// <see cref="AmenityPrefabSet"/> is shown instead (assets-amenity-models task 3.1), and it draws the plinth and
    /// follows the snow levels itself. The placeholder stays within the footprint and the
    /// triangle budget.
    /// </summary>
    public sealed class AmenityView : MonoBehaviour, IBuildingSnowView
    {
        /// <summary>Triangle budget of the detailed level (amenity-models spec).</summary>
        public const int TriangleBudget = 1500;

        /// <summary>The shared palette: one material per colour name, used by every amenity view.</summary>
        private static readonly Dictionary<string, Material> Palette = new Dictionary<string, Material>();

        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Renderer> _details = new List<Renderer>();
        private readonly List<Transform> _snow = new List<Transform>();
        private Transform _plinth;
        private BuildingSnowLevel _depthLevel;
        private BuildingSnowLevel? _override;

        public string DesignId { get; private set; }

        public AmenityDesign Design => AmenityCatalogue.Get(DesignId);

        public int AmenityId { get; set; }

        public IReadOnlyList<Renderer> Renderers => _renderers;

        public BuildingSnowLevel SnowLevel => Model != null ? Model.SnowLevel : _override ?? _depthLevel;

        public BuildingSnowLevel? SnowLevelOverride => Model != null ? Model.SnowLevelOverride : _override;

        /// <summary>The Blender model, or null when the placeholder is drawn.</summary>
        public AmenityModelView Model { get; private set; }

        public LODGroup Lods { get; private set; }

        public float PlinthDepthM => Model != null ? Mathf.Max(0f, Model.PlinthDepth) : _plinth != null ? _plinth.localScale.y : 0f;

        public static AmenityView Create(Transform parent, string designId, AmenityPrefabSet prefabs = null, bool preview = false)
        {
            var design = AmenityCatalogue.Get(designId);
            var go = new GameObject(design.Name);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<AmenityView>();
            view.DesignId = designId;
            var prefab = prefabs != null ? prefabs.Get(designId) : null;
            if (prefab != null)
            {
                view.UseModel(prefab, preview);
            }
            else
            {
                view.Build(design);
            }

            if (preview)
            {
                view.SetSnowLevelOverride(BuildingSnowLevel.None);
            }

            return view;
        }

        /// <summary>
        /// Shows the prefab's model: a preview is marked before the model is first enabled (so it never joins the
        /// building snow views), colliders are switched off and the model's renderers are gathered for the preview tint.
        /// </summary>
        private void UseModel(AmenityModelView prefab, bool preview)
        {
            var active = gameObject.activeSelf;
            gameObject.SetActive(false);
            Model = Instantiate(prefab, transform);
            Model.name = prefab.name;
            if (preview)
            {
                Model.MarkAsPreview();
            }

            foreach (var collider in Model.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }

            Model.GetComponentsInChildren(true, _renderers);
            Lods = Model.GetComponent<LODGroup>();
            gameObject.SetActive(active);
        }

        /// <summary>The triangles of the detailed level.</summary>
        public int Triangles
        {
            get
            {
                var n = 0;
                foreach (var r in _renderers)
                {
                    if (r != null && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null)
                    {
                        n += f.sharedMesh.triangles.Length / 3;
                    }
                }

                return n;
            }
        }

        private static Color SignColour(AmenityKind kind) => kind switch
        {
            AmenityKind.PassOffice => new Color(0.13f, 0.35f, 0.75f),
            AmenityKind.Lockers => new Color(0.18f, 0.55f, 0.3f),
            _ => new Color(0.1f, 0.55f, 0.6f),
        };

        private void Build(in AmenityDesign design)
        {
            var w = design.FootprintM.x;
            var d = design.FootprintM.y;
            var wallH = design.Kind == AmenityKind.Toilets ? 2.6f : 3f;
            var bodyW = w - 0.8f;
            var bodyD = d - 1.4f;
            var bodyZ = -0.3f;

            _plinth = Box("Plinth", new Vector3(0f, -0.5f, 0f), new Vector3(w - 0.2f, 1f, d - 0.2f), "Amenity stone", new Color(0.52f, 0.52f, 0.54f), false).transform;
            Box("Body", new Vector3(0f, wallH * 0.5f, bodyZ), new Vector3(bodyW, wallH, bodyD), "Amenity timber", new Color(0.55f, 0.37f, 0.22f), false);
            var half = (bodyD + 0.4f) * 0.5f;
            var rise = half * 0.6f;
            var slope = math.degrees(math.atan2(rise, half));
            var length = math.sqrt(half * half + rise * rise);
            foreach (var side in new[] { -1f, 1f })
            {
                var roof = Box(side < 0f ? "Roof back" : "Roof front", new Vector3(0f, wallH + rise * 0.5f, bodyZ + side * half * 0.5f),
                    new Vector3(bodyW + 0.4f, 0.2f, length), "Amenity roof", new Color(0.24f, 0.25f, 0.3f), false);
                roof.transform.localRotation = Quaternion.Euler(side * slope, 0f, 0f);
                var snow = Box(side < 0f ? "Snow back" : "Snow front", new Vector3(0f, wallH + rise * 0.5f + 0.15f, bodyZ + side * half * 0.5f),
                    new Vector3(bodyW + 0.3f, 0.1f, length - 0.1f), "Amenity snow", new Color(0.95f, 0.97f, 1f), true);
                snow.transform.localRotation = roof.transform.localRotation;
                _snow.Add(snow.transform);
            }

            var front = bodyZ + bodyD * 0.5f;
            Box("Door", new Vector3(0f, 1.05f, front + 0.03f), new Vector3(1.2f, 2.1f, 0.1f), "Amenity door", new Color(0.3f, 0.2f, 0.12f), true);
            Box("Sign", new Vector3(0f, wallH - 0.45f, front + 0.08f), new Vector3(math.min(bodyW * 0.6f, 3.5f), 0.6f, 0.1f),
                "Amenity sign " + design.Kind, SignColour(design.Kind), true);
            if (design.Kind == AmenityKind.PassOffice)
            {
                // Two ticket windows either side of the door.
                foreach (var x in new[] { -bodyW * 0.3f, bodyW * 0.3f })
                {
                    Box("Ticket window", new Vector3(x, 1.4f, front + 0.03f), new Vector3(1.2f, 0.9f, 0.08f), "Amenity window", new Color(0.62f, 0.8f, 0.92f), true);
                }
            }

            Lods = gameObject.AddComponent<LODGroup>();
            var all = _renderers.ToArray();
            var basic = _renderers.FindAll(r => !_details.Contains(r)).ToArray();
            Lods.SetLODs(new[] { new LOD(0.1f, all), new LOD(0.02f, basic) });
            Lods.RecalculateBounds();
            ApplySnow();
        }

        public void PlaceAt(MapProfile profile, float2 centre, float yawDegrees, float floorAltitude, float minGroundAltitude)
        {
            transform.SetPositionAndRotation(new Vector3(centre.x, profile.ToWorldY(floorAltitude), centre.y), Quaternion.Euler(0f, yawDegrees, 0f));
            var depth = math.max(0f, floorAltitude - minGroundAltitude) + ServiceBuildingView.PlinthBelowM;
            if (Model != null)
            {
                Model.BuildPlinth(depth);
                return;
            }

            var scale = _plinth.localScale;
            _plinth.localScale = new Vector3(scale.x, depth, scale.z);
            _plinth.localPosition = new Vector3(_plinth.localPosition.x, -depth * 0.5f, _plinth.localPosition.z);
        }

        public static float MinGroundAltitude(HeightField field, in AmenityDesign design, float2 centre, float yawDegrees) =>
            ServiceBuildingPlacement.Evaluate(field, null, design.FootprintM, false, centre, yawDegrees, null, null).MinGroundAltitude;

        public void SetSnowLevel(BuildingSnowLevel level)
        {
            _depthLevel = level;
            if (Model != null)
            {
                Model.SetSnowLevel(level);
                return;
            }

            ApplySnow();
        }

        public void SetSnowLevelOverride(BuildingSnowLevel? level)
        {
            _override = level;
            if (Model != null)
            {
                Model.SetSnowLevelOverride(level);
                return;
            }

            ApplySnow();
        }

        /// <summary>No snow hides the layer; Light, Moderate and Heavy thicken it (5, 15 and 30 cm).</summary>
        private void ApplySnow()
        {
            var level = SnowLevel;
            var thickness = level switch { BuildingSnowLevel.Light => 0.05f, BuildingSnowLevel.Moderate => 0.15f, BuildingSnowLevel.Heavy => 0.3f, _ => 0f };
            foreach (var s in _snow)
            {
                s.gameObject.SetActive(thickness > 0f);
                var scale = s.localScale;
                s.localScale = new Vector3(scale.x, math.max(0.01f, thickness), scale.z);
            }
        }

        // With a model, the model registers itself; this view then stays out of the building snow views.
        private void OnEnable()
        {
            if (Model == null)
            {
                BuildingSnowViews.Register(this);
            }
        }

        private void OnDisable() => BuildingSnowViews.Unregister(this);

        private Renderer Box(string name, Vector3 at, Vector3 size, string material, Color colour, bool detail)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var collider = go.GetComponent<Collider>();
            if (Application.isPlaying)
            {
                Destroy(collider);
            }
            else
            {
                DestroyImmediate(collider);
            }

            go.transform.SetParent(transform, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = MaterialOf(material, colour);
            _renderers.Add(renderer);
            if (detail)
            {
                _details.Add(renderer);
            }

            return renderer;
        }

        /// <summary>The palette material <paramref name="name"/>, shared by every amenity (made once).</summary>
        public static Material MaterialOf(string name, Color colour)
        {
            if (Palette.TryGetValue(name, out var material) && material != null)
            {
                return material;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { name = name, color = colour };
            Palette[name] = material;
            return material;
        }
    }
}
