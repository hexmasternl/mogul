using Mogul.Simulation.Services.FoodAndDrink;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Buildings.FoodAndDrink
{
    /// <summary>
    /// Makes venue views for the presenter and the build preview (game-play-food-drink-catalogue-expansion task 3.2, 3.3):
    /// the design's prefab from the <see cref="VenuePrefabSet"/> when it has one, otherwise a code-built placeholder
    /// (a timber block on the building's footprint, a deck on the terrace and the stone plinth) so a design can be
    /// built before its model ships. A preview is marked before it is first enabled, so it never joins the snow views.
    /// </summary>
    public static class VenueViews
    {
        public static VenueView Create(Transform parent, string designId, VenuePrefabSet prefabs = null, bool preview = false)
        {
            var design = VenueCatalogue.Get(designId);
            var prefab = prefabs != null ? prefabs.Get(designId) : null;
            VenueView view;
            if (prefab != null)
            {
                var active = prefab.gameObject.activeSelf;
                prefab.gameObject.SetActive(false);
                view = Object.Instantiate(prefab, parent, false);
                prefab.gameObject.SetActive(active);
                view.name = design.Name;
            }
            else
            {
                var go = new GameObject(design.Name);
                go.SetActive(false);
                go.transform.SetParent(parent, false);
                view = go.AddComponent<VenueView>();
                BuildPlaceholder(view, design);
            }

            if (preview)
            {
                view.MarkAsPreview();
                view.SetSnowLevelOverride(Mogul.Simulation.Snow.BuildingSnowLevel.None);
                foreach (var collider in view.GetComponentsInChildren<Collider>(true))
                {
                    collider.enabled = false;
                }
            }

            view.gameObject.SetActive(true);
            return view;
        }

        private static void BuildPlaceholder(VenueView view, in VenueDesign design)
        {
            var root = view.transform;
            var height = design.PlacementClass == VenuePlacementClass.Valley ? 4.5f : 6f;
            var building = design.BuildingCentre;
            var size = design.BuildingSize;
            Box(root, "Body", new Vector3(building.x, height * 0.5f, building.y), new Vector3(size.x, height, size.y),
                "Venue timber", new Color(0.55f, 0.37f, 0.22f));
            Box(root, "Roof", new Vector3(building.x, height + 0.3f, building.y), new Vector3(size.x + 0.8f, 0.6f, size.y + 0.8f),
                "Venue roof", new Color(0.24f, 0.25f, 0.3f));
            if (design.HasTerrace)
            {
                var terrace = design.TerraceCentre;
                var deck = design.TerraceSize;
                Box(root, "Terrace", new Vector3(terrace.x, 0.1f, terrace.y), new Vector3(deck.x, 0.2f, deck.y),
                    "Venue deck", new Color(0.66f, 0.5f, 0.33f));
            }

            var plinth = new GameObject("Plinth");
            plinth.transform.SetParent(root, false);
            var filter = plinth.AddComponent<MeshFilter>();
            plinth.AddComponent<MeshRenderer>().sharedMaterial = Services.AmenityView.MaterialOf("Venue stone", new Color(0.52f, 0.52f, 0.54f));
            var poles = Services.AmenityView.MaterialOf("Venue pole", new Color(0.35f, 0.3f, 0.26f));
            poles.enableInstancing = true;
            view.Configure(design.Id, new Material[4], new Renderer[0], null, filter, poles);
        }

        private static void Box(Transform parent, string name, Vector3 at, Vector3 size, string material, Color colour)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var collider = go.GetComponent<Collider>();
            if (Application.isPlaying)
            {
                Object.Destroy(collider);
            }
            else
            {
                Object.DestroyImmediate(collider);
            }

            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = new Vector3(math.max(0.1f, size.x), size.y, math.max(0.1f, size.z));
            go.GetComponent<Renderer>().sharedMaterial = Services.AmenityView.MaterialOf(material, colour);
        }
    }
}
