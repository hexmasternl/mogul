using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The retail prefabs, prefab set and impostor atlas (game-play-ski-rental-and-shop task 2.1, retail-models spec), on
    /// the detailed models (game-art-detail-retail 5.1): budgets 10,000 / 6,000 and LOD1 30 %, shared detail materials,
    /// both UV sets and the AO colour, no window seed, props and display items on LOD0 only, icicles and banks only in
    /// the Heavy cap, ground-floor glass recessed at least 10 cm.
    /// </summary>
    public sealed class RetailPrefabTests
    {
        private static IEnumerable<string> DesignIds => RetailCatalogue.All.Select(d => d.Id);

        private static RetailPrefabSet Set => AssetDatabase.LoadAssetAtPath<RetailPrefabSet>(RetailPrefabBuilder.SetPath);

        private static int Triangles(IEnumerable<Renderer> renderers) => renderers
            .Select(r => r.GetComponent<MeshFilter>()?.sharedMesh)
            .Where(m => m != null)
            .Sum(m => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s)) / 3);

        private static RetailModelView Model(string id)
        {
            Assert.IsNotNull(Set, "retail prefab set");
            var view = Set.Get(id);
            Assert.IsNotNull(view, $"{id} has a prefab");
            return view;
        }

        [Test]
        public void Set_MapsEveryCatalogueId_InOrder()
        {
            CollectionAssert.AreEqual(DesignIds.ToArray(), Set.Entries.Select(e => e.DesignId).ToArray());
            foreach (var e in Set.Entries)
            {
                Assert.IsNotNull(e.Prefab, e.DesignId);
                Assert.AreEqual(e.DesignId, e.Prefab.DesignId);
            }
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_HasTheChildren_AndLodsAt25And4Percent_ThenTheImpostor(string id)
        {
            var view = Model(id);
            foreach (var child in new[] { "Body", "SnowCap_Heavy", "Plinth", "Impostor" })
            {
                Assert.IsNotNull(view.transform.Find(child), child);
            }

            Assert.AreSame(view.transform.Find("SnowCap_Heavy").gameObject, view.HeavyCap);
            Assert.IsFalse(view.HeavyCap.activeSelf, "Moderate at the start: no Heavy cap");
            var lods = view.GetComponent<LODGroup>().GetLODs();
            Assert.AreEqual(3, lods.Length);
            Assert.AreEqual(0.25f, lods[0].screenRelativeTransitionHeight, 1e-4f);
            Assert.AreEqual(0.04f, lods[1].screenRelativeTransitionHeight, 1e-4f);
            Assert.AreSame(view.Impostor.GetComponent<Renderer>(), lods[2].renderers.Single());
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_KeepsTheTriangleBudgets_WithHeavySnow(string id)
        {
            var budget = RetailPrefabBuilder.TriangleBudget(RetailCatalogue.Get(id));
            var lods = Model(id).GetComponent<LODGroup>().GetLODs();
            Assert.LessOrEqual(Triangles(lods[0].renderers), budget, "LOD0 with the Heavy cap");
            Assert.LessOrEqual(Triangles(lods[1].renderers), budget * 0.3f, "LOD1 within 30%");
            foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
            {
                var mesh = Model(id).ImpostorMesh(level);
                Assert.IsNotNull(mesh, $"impostor {level}");
                Assert.LessOrEqual(mesh.triangles.Length / 3, 12, $"impostor {level}");
            }
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_UsesOnlyTheSharedDetailMaterials_AndTheDetailRoof(string id)
        {
            var view = Model(id);
            var roofs = BuildingContent.LoadRoofMaterialsFor(view.RoofMaterial(BuildingSnowLevel.Moderate));
            foreach (var r in view.transform.Find("Body").GetComponentsInChildren<Renderer>(true)
                         .Concat(view.transform.Find("SnowCap_Heavy").GetComponentsInChildren<Renderer>(true)))
            {
                foreach (var m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, $"{r.name} has a missing material");
                    var detail = m.shader != null && m.shader.name == Mogul.Editor.Import.ModelImport.DetailShaderName;
                    Assert.IsTrue(detail || roofs.Contains(m), $"{r.name}: {m.name} is a shared detail or detail roof material");
                    Assert.IsTrue(AssetDatabase.Contains(m), $"{r.name}: {m.name} is a shared asset, not an instance");
                    StringAssert.StartsWith("Assets/Mogul/Content/Materials/", AssetDatabase.GetAssetPath(m), m.name);
                }
            }

            StringAssert.StartsWith("BuildingRoofDetail", view.RoofMaterial(BuildingSnowLevel.Moderate).name, "the detail roof");
            Assert.AreEqual(2, view.RoofRenderers.Count, "LOD0 and LOD1 carry the roof slot");
        }

        // --- the detailed models (game-art-detail-retail 5.1) ----------------------------------------------------------

        /// <summary>The palette cell of a swatch index (mogul_blender.SWATCHES).</summary>
        private static Vector2 Swatch(int index) => new Vector2((index % 8 + 0.5f) / 8f, (index / 8 + 0.5f) / 8f);

        private static readonly Vector2 Glass = Swatch(20), SnowShade = Swatch(1), LitWarm = Swatch(43);

        /// <summary>Display and prop colours used nowhere on LOD1: lemon, turquoise, pink, lime.</summary>
        private static readonly Vector2[] DisplayColours = { Swatch(49), Swatch(50), Swatch(51), Swatch(52) };

        private static readonly Vector2[] WallSwatches = { Swatch(8), Swatch(18) }; // timber, plaster

        private const int PlanksH = 1, Plaster = 4, Snow = 9;

        private static bool IsKind(float g, int kind) => Mathf.Abs(g * 255f - kind) < 0.5f;

        private static bool Near(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-5f;

        private static Mesh MeshOf(RetailModelView view, string child, string suffix) =>
            view.transform.Find(child).GetComponentsInChildren<MeshFilter>(true).First(f => f.name.EndsWith(suffix)).sharedMesh;

        private static bool HasKind(Mesh mesh, int kind) => mesh.colors.Any(c => IsKind(c.g, kind));

        /// <summary>Icicles: the Blender-only `ice` kind reaches the game as `plain` on the snow-shade swatch.</summary>
        private static bool HasIce(Mesh mesh)
        {
            var colours = mesh.colors;
            var uv = mesh.uv;
            return Enumerable.Range(0, colours.Length).Any(i => IsKind(colours[i].g, 0) && Near(uv[i], SnowShade));
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_KeepsBothUvSetsAndTheAoColour(string id)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(RetailPrefabBuilder.ModelPath(id)).OfType<Mesh>().ToArray();
            Assert.AreEqual(4, meshes.Length, "LOD0, LOD1 and their Heavy caps");
            foreach (var mesh in meshes)
            {
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0), $"{mesh.name}: palette UV");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), $"{mesh.name}: Detail UV");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), $"{mesh.name}: AO colour");
                Assert.IsTrue(mesh.colors32.Any(c => c.r < 250), $"{mesh.name}: the AO is baked (not all white)");
            }
        }

        /// <summary>Retail never lights (building-night-lights): no face carries a night kind or a window seed, and
        /// no `lit-warm` (lit) swatch is used.</summary>
        [TestCaseSource(nameof(DesignIds))]
        public void Model_HasNoWindowSeed_AndNoLitFace(string id)
        {
            foreach (var mesh in AssetDatabase.LoadAllAssetsAtPath(RetailPrefabBuilder.ModelPath(id)).OfType<Mesh>())
            {
                var night = new List<Vector2>();
                mesh.GetUVs(2, night);
                Assert.That(night.All(n => n == Vector2.zero), $"{mesh.name}: no night kind or seed in NightLight (UV2)");
                Assert.IsFalse(mesh.uv.Any(u => Near(u, LitWarm)), $"{mesh.name}: no lit-warm face");
            }

            Assert.IsTrue(MeshOf(Model(id), "Body", "_LOD0").uv.Any(u => Near(u, Glass)), "the glass is there, just never lit");
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_PropsAndDisplayItemsOnlyOnLod0(string id)
        {
            var view = Model(id);
            var lod0 = MeshOf(view, "Body", "_LOD0").uv;
            var lod1 = MeshOf(view, "Body", "_LOD1").uv;
            Assert.IsTrue(lod0.Any(u => DisplayColours.Any(c => Near(u, c))), "skis, boards or jackets on LOD0");
            Assert.IsFalse(lod1.Any(u => DisplayColours.Any(c => Near(u, c))), "no display items or prop colours on LOD1");
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_IciclesAndBanksOnlyAtHeavy(string id)
        {
            var view = Model(id);
            foreach (var body in view.transform.Find("Body").GetComponentsInChildren<MeshFilter>(true))
            {
                Assert.IsFalse(HasKind(body.sharedMesh, Snow) || HasIce(body.sharedMesh), $"{body.name}: no snow or ice in the body");
            }

            var cap0 = MeshOf(view, "SnowCap_Heavy", "_SnowCap_LOD0");
            Assert.IsTrue(HasIce(cap0), "icicles in the Heavy cap");
            Assert.IsTrue(cap0.vertices.Any(v => v.y < 0.2f && v.y > -0.1f), "banks on the ground in the Heavy cap");
            Assert.IsFalse(HasIce(MeshOf(view, "SnowCap_Heavy", "_SnowCap_LOD1")), "no icicles on LOD1");
            Assert.IsFalse(MeshOf(view, "SnowCap_Heavy", "_SnowCap_LOD1").vertices.Any(v => v.y < 0.2f), "no banks on LOD1");
            CollectionAssert.Contains(view.GetComponent<LODGroup>().GetLODs()[0].renderers,
                view.HeavyCap.transform.GetComponentsInChildren<Renderer>(true).First(r => r.name.EndsWith("_SnowCap_LOD0")));
        }

        /// <summary>Every ground-floor pane (display windows, windows, door lights) lies at least 10 cm inside the
        /// outer faces of the ground-floor walls (plaster or planks between 1 and 2.5 m).</summary>
        [TestCaseSource(nameof(DesignIds))]
        public void Model_DisplayGlassIsRecessedTenCentimetres(string id)
        {
            var mesh = MeshOf(Model(id), "Body", "_LOD0");
            var v = mesh.vertices;
            var uv = mesh.uv;
            var colours = mesh.colors;
            var walls = Enumerable.Range(0, v.Length)
                .Where(i => v[i].y > 1f && v[i].y < 2.5f && (IsKind(colours[i].g, PlanksH) || IsKind(colours[i].g, Plaster))
                            && WallSwatches.Any(s => Near(uv[i], s)))
                .Select(i => v[i]).ToArray();
            Assert.IsNotEmpty(walls, "ground-floor walls found");
            var lo = new Vector2(walls.Min(p => p.x), walls.Min(p => p.z));
            var hi = new Vector2(walls.Max(p => p.x), walls.Max(p => p.z));
            var glass = Enumerable.Range(0, v.Length).Where(i => Near(uv[i], Glass) && v[i].y < 2.5f).Select(i => v[i]).ToArray();
            Assert.IsNotEmpty(glass, "ground-floor glazing found");
            foreach (var p in glass)
            {
                var inside = Mathf.Min(p.x - lo.x, hi.x - p.x, p.z - lo.y, hi.y - p.z);
                Assert.GreaterOrEqual(inside, 0.1f - 1e-3f, $"glass vertex {p} lies {inside:0.000} m inside the walls");
            }
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_FitsItsFootprint_WithTheForecourtToTheFront(string id)
        {
            var design = RetailCatalogue.Get(id);
            var half = new Vector2(design.FootprintM.x, design.FootprintM.y) * 0.5f;
            var view = Model(id);
            // The body only: props stand inside it, the Heavy lip and the banks never count as footprint (retail-models spec).
            foreach (var f in view.transform.Find("Body").GetComponentsInChildren<MeshFilter>(true))
            {
                var b = f.sharedMesh.bounds;
                Assert.LessOrEqual(b.max.x, half.x + 0.01f, f.name);
                Assert.GreaterOrEqual(b.min.x, -half.x - 0.01f, f.name);
                Assert.LessOrEqual(b.max.z, half.y + 0.01f, f.name);
                Assert.GreaterOrEqual(b.min.z, -half.y - 0.01f, f.name);
            }

            // The forecourt slab reaches the front edge (+Z) at floor level; the building stands behind it.
            var body = view.transform.Find("Body").GetComponentsInChildren<MeshFilter>(true).First(f => f.name.EndsWith("_LOD0")).sharedMesh;
            Assert.AreEqual(half.y, body.bounds.max.z, 0.05f, "forecourt at the front edge");
            Assert.AreEqual(-0.25f, body.bounds.min.y, 0.01f, "forecourt slab under the floor");
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_ShowsTheFourSnowLevels(string id)
        {
            var instance = Object.Instantiate(Model(id));
            try
            {
                foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
                {
                    instance.SetSnowLevelOverride(level);
                    Assert.AreEqual(level == BuildingSnowLevel.Heavy, instance.HeavyCap.activeSelf, $"{level}: cap");
                    foreach (var r in instance.RoofRenderers)
                    {
                        Assert.AreSame(instance.RoofMaterial(level), r.sharedMaterials[instance.RoofSlot], $"{level}: roof");
                    }

                    Assert.AreSame(instance.ImpostorMesh(level), instance.Impostor.sharedMesh, $"{level}: impostor");
                }
            }
            finally
            {
                Object.DestroyImmediate(instance.gameObject);
            }
        }

        [Test]
        public void View_UsesThePrefab_AndBuildsThePlinthWhenPlaced()
        {
            var parent = new GameObject("Retail test");
            try
            {
                var view = RetailView.Create(parent.transform, RetailCatalogue.SkiRentalId, Set);
                Assert.IsNotNull(view.Model, "the model, not the placeholder");
                Assert.AreEqual(RetailCatalogue.SkiRentalId, view.Model.DesignId);
                CollectionAssert.IsNotEmpty(view.Renderers);
                view.PlaceAt(Mogul.Simulation.Terrain.MapProfile.Base, new Unity.Mathematics.float2(10f, 20f), 90f, 1500f, 1498f);
                Assert.AreEqual(2f + ServiceBuildingView.PlinthBelowM, view.PlinthDepthM, 1e-4f);
                Assert.IsNotNull(view.Model.Plinth.sharedMesh, "plinth mesh");

                var fallback = RetailView.Create(parent.transform, RetailCatalogue.SlopeSideShopId);
                Assert.IsNull(fallback.Model, "without a prefab set the placeholder is drawn");
                CollectionAssert.IsNotEmpty(fallback.Renderers);
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }
    }
}
