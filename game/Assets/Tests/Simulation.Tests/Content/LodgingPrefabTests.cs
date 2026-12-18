using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings.Lodging;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The lodging prefabs, prefab set and impostor atlas (game-play-chalets-guesthouses-hostels tasks 3.1–3.3,
    /// lodging-models spec): nine designs by id, LOD0 / LOD1 / impostor, triangle budgets with Heavy snow, shared
    /// materials, real size (walls in the footprint, roof overhang, level heights), front towards +Z and the four
    /// snow levels.
    /// </summary>
    public sealed class LodgingPrefabTests
    {
        private const float RoofReachM = 1.2f;

        private static IEnumerable<string> DesignIds => LodgingPrefabBuilder.Designs.Select(d => d.Id);

        private static LodgingPrefabSet Set => AssetDatabase.LoadAssetAtPath<LodgingPrefabSet>(LodgingPrefabBuilder.SetPath);

        private static int Triangles(IEnumerable<Renderer> renderers) => renderers
            .Select(r => r.GetComponent<MeshFilter>()?.sharedMesh)
            .Where(m => m != null)
            .Sum(m => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s)) / 3);

        private static LodgingModelView Model(string id)
        {
            Assert.IsNotNull(Set, "lodging prefab set");
            var view = Set.Get(id);
            Assert.IsNotNull(view, $"{id} has a prefab");
            return view;
        }

        private static Mesh Lod0(LodgingModelView view) =>
            view.transform.Find("Body").GetComponentsInChildren<MeshFilter>(true).First(f => f.name.EndsWith("_LOD0")).sharedMesh;

        private static IEnumerable<MeshFilter> AllMeshes(LodgingModelView view) =>
            view.transform.Find("Body").GetComponentsInChildren<MeshFilter>(true)
                .Concat(view.transform.Find("SnowCap_Heavy").GetComponentsInChildren<MeshFilter>(true));

        [Test]
        public void Set_MapsTheNineDesignIds_InOrder()
        {
            var ids = new[]
            {
                "chalet.small", "chalet.medium", "chalet.large", "guesthouse.small", "guesthouse.medium",
                "guesthouse.large", "hostel.small", "hostel.medium", "hostel.large",
            };
            CollectionAssert.AreEqual(ids, DesignIds.ToArray(), "builder table");
            CollectionAssert.AreEqual(ids, Set.Entries.Select(e => e.DesignId).ToArray(), "prefab set");
            foreach (var e in Set.Entries)
            {
                Assert.IsNotNull(e.Prefab, e.DesignId);
                Assert.AreEqual(e.DesignId, e.Prefab.DesignId);
            }

            Assert.AreEqual(9, Set.Entries.Select(e => e.Prefab).Distinct().Count(), "one model per design");
            Assert.IsNull(Set.Get("chalet.huge"));
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_HasTheChildren_AndLodsAt25And4Percent_ThenTheImpostor(string id)
        {
            var view = Model(id);
            foreach (var child in new[] { "Body", "SnowCap_Heavy", "Poles", "Impostor" })
            {
                Assert.IsNotNull(view.transform.Find(child), child);
            }

            Assert.AreSame(view.transform.Find("Poles"), view.Poles);
            Assert.AreEqual(0, view.Poles.childCount, "poles come from the placement, none in the prefab");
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
            var budget = LodgingPrefabBuilder.Get(id).TriangleBudget;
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

        [Test]
        public void HostelLarge_WithHeavySnow_StaysWithin20000Triangles()
        {
            var lods = Model("hostel.large").GetComponent<LODGroup>().GetLODs();
            Assert.LessOrEqual(Triangles(lods[0].renderers), 20000);
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_UsesOnlyTheDetailMaterial_AndTheSharedRoofMaterial(string id)
        {
            var view = Model(id);
            var roofs = Enumerable.Range(0, 4).Select(l => view.RoofMaterial((BuildingSnowLevel)l)).ToArray();
            CollectionAssert.AllItemsAreNotNull(roofs, "the four snow-level roof materials");
            foreach (var r in view.transform.Find("Body").GetComponentsInChildren<Renderer>(true)
                         .Concat(view.transform.Find("SnowCap_Heavy").GetComponentsInChildren<Renderer>(true)))
            {
                foreach (var m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, $"{r.name} has a missing material");
                    Assert.IsTrue(m.name == "MogulPaletteDetail" || roofs.Contains(m), $"{r.name}: {m.name}");
                }
            }

            Assert.AreEqual(2, view.RoofRenderers.Count, "LOD0 and LOD1 carry the roof slot");
        }

        /// <summary>
        /// Real size (game-art-detail-lodging): the lowest roof-slab edge sits one eave overhang below the eave of
        /// `Levels` levels of 2.8–3.2 m; the roof slabs and the Heavy cap reach at most 1.2 m past the footprint;
        /// everything below the eave zone (walls, props, trim) stands in the footprint, except the light pools on the
        /// ground in front of the lanterns; the snow banks are ground snow and are left out.
        /// </summary>
        [TestCaseSource(nameof(DesignIds))]
        public void Model_HasRealSize_WallsInTheFootprint_RoofOverhangAndLevelHeights(string id)
        {
            var design = LodgingPrefabBuilder.Get(id);
            var half = design.FootprintM * 0.5f;
            var view = Model(id);
            var mesh = Lod0(view);
            var v = mesh.vertices;
            var eave = design.Levels * 3f;

            var roof = mesh.GetTriangles(view.RoofSlot).Select(i => v[i]).Where(p => p.y > eave - 1.5f).ToArray();
            Assert.IsNotEmpty(roof, "roof slabs");
            var low = roof.Min(p => p.y);
            Assert.That(low, Is.InRange(design.Levels * 2.8f - 1.1f, design.Levels * 3.2f), $"roof edge {low:F2} m for {design.Levels} levels");
            Assert.LessOrEqual(roof.Max(p => Mathf.Abs(p.x)) - half.x, RoofReachM + 0.01f, "roof reach (x)");
            Assert.LessOrEqual(roof.Max(p => Mathf.Abs(p.z)) - half.y, RoofReachM + 0.01f, "roof reach (z)");

            foreach (var f in AllMeshes(view).Where(f => !f.name.Contains("_SnowCap_Bank")))
            {
                var m = f.sharedMesh;
                var night = new List<Vector2>();
                m.GetUVs(2, night);
                var w = m.vertices;
                for (var i = 0; i < w.Length; i++)
                {
                    if (night.Count == w.Length && Mathf.FloorToInt(night[i].y) == (int)Mogul.Simulation.Lighting.NightPartKind.Pool)
                    {
                        continue; // light pools lie on the ground in front of the lantern
                    }

                    var p = w[i];
                    var roofSnow = f.name.Contains("_SnowCap_"); // the cap, its lip and the icicles hang from the eaves
                    var limit = p.y < eave - 1.2f && !roofSnow ? 0.01f : RoofReachM + 0.01f;
                    Assert.LessOrEqual(Mathf.Abs(p.x), half.x + limit, $"{f.name} x at {p}");
                    Assert.LessOrEqual(Mathf.Abs(p.z), half.y + limit, $"{f.name} z at {p}");
                }
            }

            Assert.AreEqual(-0.3f, mesh.bounds.min.y, 0.02f, "floor slab under the floor, no plinth");
        }

        private static (Mogul.Simulation.Lighting.NightPartKind Kind, float Seed, float Lean)[] NightOf(Mesh mesh)
        {
            var night = new List<Vector2>();
            mesh.GetUVs(2, night);
            Assert.That(night.Count, Is.EqualTo(mesh.vertexCount), $"{mesh.name}: NightLight in UV2");
            return night.Select(n => (Mogul.Simulation.Lighting.NightLightRules.Decode(n.x, n.y, out var lean), n.x, lean)).ToArray();
        }

        /// <summary>Windows, entrance lanterns on both LODs, light pools on LOD0 with their lantern's seed, and the
        /// warmth lean of the type: chalets warm, guesthouses default, hostels neutral (game-art-detail-lodging 4.3).</summary>
        [TestCaseSource(nameof(DesignIds))]
        public void Model_CarriesWindowsLanternsAndLightPools(string id)
        {
            var view = Model(id);
            var body = view.transform.Find("Body").GetComponentsInChildren<MeshFilter>(true);
            var lod0 = NightOf(body.First(f => f.name.EndsWith("_LOD0")).sharedMesh);
            var lod1 = NightOf(body.First(f => f.name.EndsWith("_LOD1")).sharedMesh);
            var kinds0 = lod0.Select(x => x.Kind).Distinct().ToArray();
            Assert.That(kinds0, Is.SupersetOf(new[] { Mogul.Simulation.Lighting.NightPartKind.Window,
                Mogul.Simulation.Lighting.NightPartKind.Entrance, Mogul.Simulation.Lighting.NightPartKind.Pool }), "LOD0 night parts");
            Assert.That(kinds0, Has.No.Member(Mogul.Simulation.Lighting.NightPartKind.Neon));
            var kinds1 = lod1.Select(x => x.Kind).Distinct().ToArray();
            Assert.That(kinds1, Is.SupersetOf(new[] { Mogul.Simulation.Lighting.NightPartKind.Window,
                Mogul.Simulation.Lighting.NightPartKind.Entrance }), "LOD1 keeps the windows and the lantern glass");
            Assert.That(kinds1, Has.No.Member(Mogul.Simulation.Lighting.NightPartKind.Pool), "pools are LOD0 only");
            var lanterns = lod0.Where(x => x.Kind == Mogul.Simulation.Lighting.NightPartKind.Entrance).Select(x => x.Seed).ToHashSet();
            Assert.That(lod0.Where(x => x.Kind == Mogul.Simulation.Lighting.NightPartKind.Pool).All(x => lanterns.Contains(x.Seed)),
                "every pool carries its lantern's seed");
            var lean = id.StartsWith("chalet") ? Mogul.Simulation.Lighting.NightLightRules.LeanWarm
                : id.StartsWith("hostel") ? Mogul.Simulation.Lighting.NightLightRules.LeanNeutral : 0f;
            Assert.That(lod0.Where(x => x.Kind != Mogul.Simulation.Lighting.NightPartKind.None).All(x => Mathf.Abs(x.Lean - lean) < 1e-3f),
                $"warmth lean {lean}");
        }

        /// <summary>The Heavy banks sit under the cap, switch with it and are part of LOD0 only.</summary>
        [TestCaseSource(nameof(DesignIds))]
        public void Model_HasSnowBanksInTheHeavyCap(string id)
        {
            var view = Model(id);
            Assert.That(view.SnowBanks.Count, Is.GreaterThanOrEqualTo(2), "banks");
            var lod0 = view.GetComponent<LODGroup>().GetLODs()[0].renderers;
            foreach (var bank in view.SnowBanks)
            {
                Assert.IsTrue(bank.transform.IsChildOf(view.HeavyCap.transform), $"{bank.name} switches with the Heavy cap");
                CollectionAssert.Contains(lod0, bank, $"{bank.name} on LOD0");
            }
        }

        /// <summary>The entrance zone (chalet deck, guesthouse step, hostel forecourt) collects snow at floor level and lies to +Z.</summary>
        [TestCaseSource(nameof(DesignIds))]
        public void Model_FacesTheFrontToPlusZ(string id)
        {
            var design = LodgingPrefabBuilder.Get(id);
            var view = Model(id);
            var mesh = Lod0(view);
            var v = mesh.vertices;
            var tris = mesh.GetTriangles(view.RoofSlot);
            var floorZone = new List<Vector3>();
            var front = float.MinValue;
            for (var t = 0; t < tris.Length; t += 3)
            {
                var (a, b, c) = (v[tris[t]], v[tris[t + 1]], v[tris[t + 2]]);
                var n = Vector3.Cross(b - a, c - a).normalized;
                var centre = (a + b + c) / 3f;
                if (n.y > 0.99f && Mathf.Abs(centre.y) < 0.05f)
                {
                    floorZone.Add(centre);
                    front = Mathf.Max(front, Mathf.Max(a.z, Mathf.Max(b.z, c.z)));
                }
            }

            Assert.IsNotEmpty(floorZone, "snow-collecting entrance zone at floor level");
            Assert.That(floorZone.All(p => p.z > 0f), "all of it in front (+Z)");
            Assert.AreEqual(design.FootprintM.y * 0.5f, front, 0.05f, "it reaches the front edge");
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_ShowsTheFourSnowLevels(string id)
        {
            var instance = Object.Instantiate(Model(id));
            try
            {
                Assert.AreEqual(BuildingSnowLevel.Moderate, instance.SnowLevel, "Moderate before any snow has fallen");
                foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
                {
                    instance.SetSnowLevelOverride(level);
                    Assert.AreEqual(level, instance.SnowLevel);
                    Assert.AreEqual(level == BuildingSnowLevel.Heavy, instance.HeavyCap.activeSelf, $"{level}: cap");
                    foreach (var r in instance.RoofRenderers)
                    {
                        CollectionAssert.Contains(r.sharedMaterials, instance.RoofMaterial(level), $"{level}: roof");
                    }

                    Assert.AreSame(instance.ImpostorMesh(level), instance.Impostor.sharedMesh, $"{level}: impostor");
                }

                instance.SetSnowLevelOverride(null);
                instance.SetSnowLevel(BuildingSnowLevel.Light);
                Assert.AreEqual(BuildingSnowLevel.Light, instance.SnowLevel, "the depth level once the override is cleared");
            }
            finally
            {
                Object.DestroyImmediate(instance.gameObject);
            }
        }

        [Test]
        public void Model_BuildsPolesFromAPlacement()
        {
            var instance = Object.Instantiate(Model("chalet.medium"));
            try
            {
                var poles = new[] { new Mogul.Simulation.Accommodation.Apartments.PoleSpec(new Unity.Mathematics.float2(-5f, -4f), new Unity.Mathematics.float2(100f, 200f), 1497.5f, 2.5f, false) };
                Assert.AreEqual(1, instance.BuildPoles(poles));
                Assert.Greater(instance.Poles.childCount, 0);
            }
            finally
            {
                Object.DestroyImmediate(instance.gameObject);
            }
        }
    }
}
