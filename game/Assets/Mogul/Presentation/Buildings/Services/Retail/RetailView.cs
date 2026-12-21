using System.Collections.Generic;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// A retail building in the world (game-play-ski-rental-and-shop): the design's model from the
    /// <see cref="RetailPrefabSet"/> (task 2.1: palette atlas and shared roof material, LODs with an impostor, the four
    /// snow levels, a stone plinth) in the building frame (front and forecourt toward +Z). Without a prefab set (edit-mode
    /// tests, scenes not set up yet) it falls back to a placeholder built from boxes: a timber body on a stone plinth, a
    /// dark pitched roof, a sign over the entrance (blue for rentals, red for shops), a ski rack beside the door of a
    /// rental and a shop window on a shop, and the forecourt.
    /// </summary>
    public sealed class RetailView : MonoBehaviour
    {
        /// <summary>Depth of the forecourt in front of the body, as a share of the footprint depth.</summary>
        public const float ForecourtShare = 0.3f;

        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        private readonly List<Renderer> _renderers = new List<Renderer>();
        private Transform _plinth;

        public string DesignId { get; private set; }

        public RetailDesign Design => RetailCatalogue.Get(DesignId);

        /// <summary>The built building's id; 0 for previews.</summary>
        public int BuildingId { get; set; }

        public IReadOnlyList<Renderer> Renderers => _renderers;

        /// <summary>The design's model (prefab instance), or null when the placeholder boxes are shown.</summary>
        public RetailModelView Model { get; private set; }

        /// <summary>The height of the plinth below the floor, in metres (0 until placed).</summary>
        public float PlinthDepthM => Model != null ? Mathf.Max(0f, Model.PlinthDepth) : _plinth != null ? _plinth.localScale.y : 0f;

        /// <summary>
        /// Makes the model of <paramref name="designId"/> under <paramref name="parent"/>, at the origin: the prefab from
        /// <paramref name="prefabs"/> when it has one, otherwise the placeholder. A <paramref name="preview"/> model keeps
        /// out of the building snow views.
        /// </summary>
        public static RetailView Create(Transform parent, string designId, RetailPrefabSet prefabs = null, bool preview = false)
        {
            var design = RetailCatalogue.Get(designId);
            var go = new GameObject(design.Name);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<RetailView>();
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

            return view;
        }

        private void UseModel(RetailModelView prefab, bool preview)
        {
            var active = gameObject.activeSelf;
            gameObject.SetActive(false); // mark a preview before its model is first enabled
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
            gameObject.SetActive(active);
        }

        private void Build(in RetailDesign design)
        {
            var w = design.FootprintM.x;
            var d = design.FootprintM.y;
            var court = d * ForecourtShare;
            var bodyDepth = d - court;
            var bodyZ = -d * 0.5f + bodyDepth * 0.5f;
            var wallH = design.ValleyOnly ? 4.2f : 3.2f;
            var rental = design.Kind == RetailKind.Rental;

            _plinth = Box("Plinth", new Vector3(0f, -0.5f, bodyZ), new Vector3(w - 0.4f, 1f, bodyDepth - 0.4f), "Retail stone", new Color(0.52f, 0.52f, 0.54f)).transform;
            Box("Forecourt", new Vector3(0f, -0.05f, d * 0.5f - court * 0.5f), new Vector3(w, 0.1f, court), "Retail forecourt", new Color(0.88f, 0.9f, 0.94f));
            Box("Body", new Vector3(0f, wallH * 0.5f, bodyZ), new Vector3(w - 1f, wallH, bodyDepth - 1f), "Retail timber", new Color(0.55f, 0.37f, 0.22f));

            // Pitched roof: two slabs meeting over the ridge (along X), overhanging the walls.
            var half = (bodyDepth + 0.6f) * 0.5f;
            var rise = half * 0.55f;
            var slope = math.degrees(math.atan2(rise, half));
            var length = math.sqrt(half * half + rise * rise);
            foreach (var side in new[] { -1f, 1f })
            {
                var roof = Box(side < 0f ? "Roof back" : "Roof front",
                    new Vector3(0f, wallH + rise * 0.5f, bodyZ + side * half * 0.5f),
                    new Vector3(w + 0.6f, 0.25f, length), "Retail roof", new Color(0.24f, 0.25f, 0.3f));
                roof.transform.localRotation = Quaternion.Euler(side * slope, 0f, 0f); // positive pitch lowers the +Z end
            }

            var front = bodyZ + (bodyDepth - 1f) * 0.5f;
            Box("Door", new Vector3(0f, 1.1f, front + 0.03f), new Vector3(1.4f, 2.2f, 0.1f), "Retail door", new Color(0.3f, 0.2f, 0.12f));
            Box("Sign", new Vector3(0f, wallH - 0.6f, front + 0.1f), new Vector3(math.min(w * 0.5f, 5f), 0.8f, 0.12f),
                rental ? "Retail rental sign" : "Retail shop sign", rental ? new Color(0.13f, 0.35f, 0.75f) : new Color(0.78f, 0.18f, 0.16f));
            if (rental)
            {
                // Ski rack: a rail on two posts, with a row of skis leaning on it.
                var rackX = w * 0.25f;
                Box("Ski rack", new Vector3(rackX, 1.1f, front + 0.6f), new Vector3(2.4f, 0.1f, 0.1f), "Retail rack", new Color(0.2f, 0.2f, 0.22f));
                for (var i = 0; i < 5; i++)
                {
                    Box("Ski", new Vector3(rackX - 1f + i * 0.5f, 0.85f, front + 0.5f), new Vector3(0.08f, 1.7f, 0.04f), "Retail skis",
                        new Color(0.9f, 0.75f, 0.15f));
                }
            }
            else
            {
                Box("Shop window", new Vector3(-w * 0.25f, 1.5f, front + 0.03f), new Vector3(math.min(w * 0.3f, 3f), 1.4f, 0.08f), "Retail window",
                    new Color(0.62f, 0.8f, 0.92f));
            }
        }

        /// <summary>
        /// Puts the building where a placement check put it: floor and forecourt at <paramref name="floorAltitude"/>,
        /// turned by <paramref name="yawDegrees"/>, the plinth down to <see cref="ServiceBuildingView.PlinthBelowM"/>
        /// below <paramref name="minGroundAltitude"/>.
        /// </summary>
        public void PlaceAt(MapProfile profile, float2 centre, float yawDegrees, float floorAltitude, float minGroundAltitude)
        {
            transform.SetPositionAndRotation(
                new Vector3(centre.x, profile.ToWorldY(floorAltitude), centre.y),
                Quaternion.Euler(0f, yawDegrees, 0f));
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

        /// <summary>The lowest ground altitude under the footprint, sampled as the placement check does.</summary>
        public static float MinGroundAltitude(HeightField field, in RetailDesign design, float2 centre, float yawDegrees) =>
            ServiceBuildingPlacement.Evaluate(field, null, design.FootprintM, false, centre, yawDegrees, null, null).MinGroundAltitude;

        private Renderer Box(string name, Vector3 at, Vector3 size, string material, Color colour)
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
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Lit(material, colour);
            _renderers.Add(renderer);
            return renderer;
        }

        private static Material Lit(string name, Color colour)
        {
            if (Materials.TryGetValue(name, out var material) && material != null)
            {
                return material;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", colour);
            Materials[name] = material;
            return material;
        }
    }
}
