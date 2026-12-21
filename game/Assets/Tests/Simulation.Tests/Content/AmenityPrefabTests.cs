using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The amenity prefabs, prefab set and impostor atlas (assets-amenity-models task 2.3, amenity-models spec), on the
    /// detailed models (game-art-detail-amenities-services 6.1): budget 6,000 and LOD1 30 %, shared detail materials,
    /// both UV sets and the AO colour, no window seed or light-part tag, props on LOD0 only, icicles and banks only in
    /// the Heavy cap.
    /// </summary>
    public sealed class AmenityPrefabTests
    {
        private static IEnumerable<string> DesignIds => AmenityCatalogue.All.Select(d => d.Id);

        private static AmenityPrefabSet Set => AssetDatabase.LoadAssetAtPath<AmenityPrefabSet>(AmenityPrefabBuilder.SetPath);

        private static int Triangles(IEnumerable<Renderer> renderers) => renderers
            .Select(r => r.GetComponent<MeshFilter>()?.sharedMesh)
            .Where(m => m != null)
            .Sum(m => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s)) / 3);

        private static AmenityModelView Model(string id)
        {
            Assert.IsNotNull(Set, "amenity prefab set");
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
            var budget = AmenityPrefabBuilder.TriangleBudget(AmenityCatalogue.Get(id));
            var lods = Model(id).GetComponent<LODGroup>().GetLODs();
            Assert.LessOrEqual(Triangles(lods[0].renderers), budget, "LOD0 with the Heavy cap");
            Assert.LessOrEqual(Triangles(lods[1].renderers), AmenityPrefabBuilder.Lod1TriangleBudget(AmenityCatalogue.Get(id)), "LOD1 within 30%");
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
                }
            }

            StringAssert.StartsWith("BuildingRoofDetail", view.RoofMaterial(BuildingSnowLevel.Moderate).name, "the detail roof");
            Assert.AreEqual(2, view.RoofRenderers.Count, "LOD0 and LOD1 carry the roof slot");
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_FitsItsFootprint_WithTheForecourtToTheFront(string id)
        {
            var design = AmenityCatalogue.Get(id);
            var half = new Vector2(design.FootprintM.x, design.FootprintM.y) * 0.5f;
            var view = Model(id);
            // The body (props included) within 1 cm; the Heavy lip and the banks within 6 cm (the lip's jitter).
            foreach (var f in view.transform.Find("Body").GetComponentsInChildren<MeshFilter>(true)
                         .Concat(view.transform.Find("SnowCap_Heavy").GetComponentsInChildren<MeshFilter>(true)))
            {
                var b = f.sharedMesh.bounds;
                var tolerance = f.name.Contains("_SnowCap_") ? 0.06f : 0.01f;
                Assert.LessOrEqual(b.max.x, half.x + tolerance, f.name);
                Assert.GreaterOrEqual(b.min.x, -half.x - tolerance, f.name);
                Assert.LessOrEqual(b.max.z, half.y + tolerance, f.name);
                Assert.GreaterOrEqual(b.min.z, -half.y - tolerance, f.name);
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

        // --- the detailed models (game-art-detail-amenities-services 6.1) ---------------------------------------------

        [TestCaseSource(nameof(DesignIds))]
        public void Model_KeepsBothUvSetsAndTheAoColour(string id) =>
            DetailModelChecks.AssertUvSetsAndAo(AmenityPrefabBuilder.ModelPath(id));

        /// <summary>Amenities never light (building-night-lights): no face carries a night kind or a window seed.</summary>
        [TestCaseSource(nameof(DesignIds))]
        public void Model_HasNoWindowSeed_AndNoLightPartTag(string id) =>
            DetailModelChecks.AssertNoNightTag(AmenityPrefabBuilder.ModelPath(id), Model(id).transform);

        /// <summary>Props on LOD0 only: the bins (motor green) and the boot rack, rack skis and locker colours
        /// (turquoise) that LOD1 never shows.</summary>
        [TestCase(AmenityCatalogue.PassOfficeId, DetailModelChecks.MotorGreen)]
        [TestCase(AmenityCatalogue.LockersId, DetailModelChecks.Turquoise)]
        [TestCase(AmenityCatalogue.ToiletsId, DetailModelChecks.MotorGreen)]
        public void Model_PropsOnlyOnLod0(string id, int propSwatch) =>
            DetailModelChecks.AssertSwatchOnLod0Only(Model(id).transform, propSwatch);

        [TestCaseSource(nameof(DesignIds))]
        public void Model_IciclesAndBanksOnlyAtHeavy(string id)
        {
            var view = Model(id);
            DetailModelChecks.AssertIciclesAndBanksOnlyAtHeavy(view.transform);
            CollectionAssert.Contains(view.GetComponent<LODGroup>().GetLODs()[0].renderers,
                view.HeavyCap.transform.GetComponentsInChildren<Renderer>(true).First(r => r.name.EndsWith("_SnowCap_LOD0")));
        }

        [Test]
        public void View_UsesThePrefab_AndBuildsThePlinthWhenPlaced()
        {
            var parent = new GameObject("Amenity test");
            try
            {
                var view = AmenityView.Create(parent.transform, AmenityCatalogue.PassOfficeId, Set);
                Assert.IsNotNull(view.Model, "the model, not the placeholder");
                Assert.AreEqual(AmenityCatalogue.PassOfficeId, view.Model.DesignId);
                CollectionAssert.IsNotEmpty(view.Renderers);
                Assert.IsEmpty(view.GetComponentsInChildren<Collider>(true).Where(c => c.enabled), "no live colliders");
                view.PlaceAt(Mogul.Simulation.Terrain.MapProfile.Base, new Unity.Mathematics.float2(10f, 20f), 90f, 1500f, 1498f);
                Assert.AreEqual(2f + ServiceBuildingView.PlinthBelowM, view.PlinthDepthM, 1e-4f);
                Assert.IsNotNull(view.Model.Plinth.sharedMesh, "plinth mesh");
                view.SetSnowLevelOverride(BuildingSnowLevel.Heavy);
                Assert.IsTrue(view.Model.HeavyCap.activeSelf, "the model follows the snow level");
                Assert.AreEqual(BuildingSnowLevel.Heavy, view.SnowLevel);

                var preview = AmenityView.Create(parent.transform, AmenityCatalogue.ToiletsId, Set, preview: true);
                Assert.IsTrue(preview.Model.IsPreview, "a preview model stays out of the snow views");
                Assert.AreEqual(BuildingSnowLevel.None, preview.SnowLevel);

                var fallback = AmenityView.Create(parent.transform, AmenityCatalogue.LockersId);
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
