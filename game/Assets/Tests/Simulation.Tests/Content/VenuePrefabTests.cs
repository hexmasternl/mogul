using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings.FoodAndDrink;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The 11 venue prefabs (assets-restaurants-and-bars tasks 4.3–4.4; food-and-drink-models spec), iterating the
    /// catalogue: every id has a prefab in the set, LOD0/LOD1 budgets hold, walls and deck fit the footprints, only
    /// palette and roof materials are used, the impostor has at most 12 triangles, and the atlas has 44 cells.
    /// </summary>
    public sealed class VenuePrefabTests
    {
        private static IEnumerable<string> Ids => VenueCatalogue.All.Select(d => d.Id);

        private static VenuePrefabSet Set => AssetDatabase.LoadAssetAtPath<VenuePrefabSet>(VenuePrefabBuilder.PrefabSetPath);

        private static VenueView Prefab(string id)
        {
            var set = Set;
            Assert.IsNotNull(set, "VenuePrefabSet");
            var prefab = set.Get(id);
            Assert.IsNotNull(prefab, $"{id} prefab in the set");
            return prefab;
        }

        private static int Triangles(IEnumerable<Renderer> renderers) => renderers
            .Select(r => r.GetComponent<MeshFilter>()?.sharedMesh)
            .Where(m => m != null)
            .Sum(m => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s)) / 3);

        /// <summary>Design decision 7 of game-art-detail-food-and-drink: bar 20,000 (the Karaoke Bar too), valley restaurant or
        /// dancing 32,000, mountain 45,000, slopeside 55,000.</summary>
        private static int Budget(in VenueDesign d) => d.PlacementClass == VenuePlacementClass.Slopeside ? 55000
            : d.PlacementClass == VenuePlacementClass.Mountain ? 45000
            : d.Kind == VenueKind.Bar || d.Id == "venue.bar.karaoke" ? 20000 : 32000;

        [Test]
        public void Set_HasEveryCatalogueId_AndNothingElse()
        {
            CollectionAssert.AreEquivalent(Ids.ToArray(), Set.Entries.Select(e => e.DesignId).ToArray());
            foreach (var e in Set.Entries)
            {
                Assert.AreEqual(e.DesignId, e.Prefab.DesignId, $"{e.DesignId}: the prefab's view knows its design");
                Assert.AreEqual(VenuePrefabBuilder.PrefabPath(e.DesignId), AssetDatabase.GetAssetPath(e.Prefab));
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void Prefab_HasBodyCapAndALodGroupWithThreeLevels(string id)
        {
            var view = Prefab(id);
            Assert.IsNotNull(view.transform.Find("Body"), "Body");
            Assert.IsNotNull(view.transform.Find("SnowCap_Heavy"), "SnowCap_Heavy");
            Assert.IsFalse(view.HeavyCap.activeSelf, "off at the start (Moderate)");
            var lods = view.GetComponent<LODGroup>().GetLODs();
            Assert.AreEqual(3, lods.Length);
            for (var i = 0; i < 3; i++)
            {
                Assert.IsTrue(lods[i].renderers.Length > 0 && lods[i].renderers.All(r => r != null), $"LOD{i}");
            }

            Assert.AreEqual(VenueCatalogue.Get(id).PlacementClass == VenuePlacementClass.Valley, view.Plinth != null,
                "valley venues have a plinth, mountain venues poles");
        }

        [TestCaseSource(nameof(Ids))]
        public void Budgets_Hold_WithHeavySnow(string id)
        {
            var design = VenueCatalogue.Get(id);
            var lods = Prefab(id).GetComponent<LODGroup>().GetLODs();
            var lod0 = Triangles(lods[0].renderers);
            var lod1 = Triangles(lods[1].renderers);
            var distant = Triangles(lods[2].renderers);
            Assert.LessOrEqual(lod0, Budget(design), "LOD0 with the Heavy cap");
            Assert.LessOrEqual(lod1, Budget(design) * 0.25f, "LOD1 within 25 % of the LOD0 budget (as service buildings and ski school)");
            Assert.LessOrEqual(distant, 12, "impostor");
            Debug.Log($"{id}: LOD0 {lod0}, LOD1 {lod1}, impostor {distant} triangles");
        }

        [TestCaseSource(nameof(Ids))]
        public void WallsAndDeck_FitTheFootprints(string id)
        {
            var design = VenueCatalogue.Get(id);
            var view = Prefab(id);
            var body = view.transform.Find("Body").GetComponentsInChildren<MeshFilter>(true).First(f => f.name.EndsWith("_LOD0")).sharedMesh;
            var b = body.bounds;
            var full = design.FullFootprint;
            const float eaves = 1.5f; // roof overhangs, signs and parasols may reach a little beyond the walls
            Assert.LessOrEqual(b.size.x, full.x + 2f * eaves, "width");
            Assert.LessOrEqual(b.size.z, full.y + 2f * eaves, "depth");
            Assert.GreaterOrEqual(b.size.x, full.x - 1f, "uses the footprint width");
            Assert.GreaterOrEqual(b.size.z, full.y - 1f, "uses the footprint depth");
            Assert.AreEqual(0f, b.center.x, 1f, "centred across");
            Assert.AreEqual(0f, b.center.z, 1.5f, "centred along the full footprint");
            Assert.GreaterOrEqual(b.min.y, -0.61f, "the floor is at the pivot; at most the 0.6 m beam frame below it");
        }

        [TestCaseSource(nameof(Ids))]
        public void OnlyPaletteAndRoofMaterials(string id)
        {
            var palette = AssetDatabase.LoadAssetAtPath<Material>(VenuePrefabBuilder.PaletteMaterialPath);
            var detail = AssetDatabase.LoadAssetAtPath<Material>(VenuePrefabBuilder.DetailMaterialPath);
            var view = Prefab(id);
            var roofs = System.Enum.GetValues(typeof(BuildingSnowLevel)).Cast<BuildingSnowLevel>().Select(view.RoofMaterial).ToArray();
            foreach (var r in view.transform.Find("Body").GetComponentsInChildren<Renderer>(true)
                         .Concat(view.HeavyCap.GetComponentsInChildren<Renderer>(true)))
            {
                foreach (var m in r.sharedMaterials)
                {
                    Assert.IsTrue(m == palette || m == detail || roofs.Contains(m), $"{r.name} uses {(m != null ? m.name : "null")}");
                }
            }

            Assert.IsNotEmpty(view.RoofRenderers, "the roof slot is found");
        }


        [TestCaseSource(nameof(Ids))]
        public void Body_UsesTheSharedDetailMaterial_AndLod0HandsOverAt120m(string id)
        {
            var view = Prefab(id);
            var detail = AssetDatabase.LoadAssetAtPath<Material>(VenuePrefabBuilder.DetailMaterialPath);
            var body0 = view.transform.Find("Body").GetComponentsInChildren<MeshRenderer>(true).First(r => r.name.EndsWith("_LOD0"));
            Assert.Contains(detail, body0.sharedMaterials, "converted body on MogulPaletteDetail");
            var mesh = body0.GetComponent<MeshFilter>().sharedMesh;
            var uv = new List<Vector2>();
            mesh.GetUVs(1, uv);
            Assert.AreEqual(mesh.vertexCount, uv.Count, "UV set Detail");
            Assert.AreEqual(mesh.vertexCount, mesh.colors.Length, "AO colour");
            var group = view.GetComponent<LODGroup>();
            var lods = group.GetLODs();
            var lod0 = VenuePrefabBuilder.HeightsFor(group.size)[0];
            Assert.AreEqual(lod0, lods[0].screenRelativeTransitionHeight, 1e-4f);
            var distance = group.size / (2f * lods[0].screenRelativeTransitionHeight * Mathf.Tan(30f * Mathf.Deg2Rad));
            Assert.AreEqual(VenuePrefabBuilder.Lod0Distance, distance, 15f, "LOD0 switch at about 120 m (game camera, 60° FOV)");
        }

        [TestCase(VenueCatalogue.PartyAlmId, 14)]
        [TestCase(VenueCatalogue.SnowLoungeId, 8)]
        [TestCase(VenueCatalogue.LegacyApresSkiDancingId, 6)]
        public void PartyVenue_CarriesItsAnchorsAndDanceArea(string id, int lamps)
        {
            var anchors = Prefab(id).transform.Find(VenuePrefabBuilder.PartyAnchorsName);
            Assert.IsNotNull(anchors, "PartyAnchors");
            var names = anchors.Cast<Transform>().Select(t => t.name).ToArray();
            Assert.Contains("PartyAnchor_DJ", names);
            Assert.AreEqual(lamps, names.Count(n => n.StartsWith("PartyAnchor_Lamp_")), "lamps");
            Assert.Contains("PartyArea_0", names);
        }
        [Test]
        public void Atlas_HasACellPerDesignAndSnowLevel()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(VenuePrefabBuilder.AtlasPath);
            Assert.IsNotNull(atlas);
            Assert.AreEqual(VenuePrefabBuilder.Columns * VenuePrefabBuilder.CellSize, atlas.width);
            Assert.AreEqual(VenuePrefabBuilder.Rows * VenuePrefabBuilder.CellSize, atlas.height);
            Assert.GreaterOrEqual(VenuePrefabBuilder.Columns * VenuePrefabBuilder.Rows, Ids.Count() * 4);
            var meshes = AssetDatabase.LoadAllAssetsAtPath(VenuePrefabBuilder.ImpostorMeshesPath).OfType<Mesh>().ToArray();
            Assert.AreEqual(Ids.Count() * 4, meshes.Length, "one impostor mesh per design and level");
            foreach (var id in Ids)
            {
                var view = Prefab(id);
                var distinct = System.Enum.GetValues(typeof(BuildingSnowLevel)).Cast<BuildingSnowLevel>()
                    .Select(view.ImpostorMesh).Distinct().ToArray();
                Assert.AreEqual(4, distinct.Length, $"{id}: one impostor mesh per level");
                Assert.IsTrue(distinct.All(m => m != null && m.triangles.Length / 3 <= 12));
            }
        }
    }
}
