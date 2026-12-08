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
        public void HostelLarge_WithHeavySnow_StaysWithin8000Triangles()
        {
            var lods = Model("hostel.large").GetComponent<LODGroup>().GetLODs();
            Assert.LessOrEqual(Triangles(lods[0].renderers), 8000);
        }

        [TestCaseSource(nameof(DesignIds))]
        public void Model_UsesOnlyThePalette_AndTheSharedRoofMaterial(string id)
        {
            var view = Model(id);
            var roofs = BuildingContent.LoadRoofMaterials();
            foreach (var r in view.transform.Find("Body").GetComponentsInChildren<Renderer>(true)
                         .Concat(view.transform.Find("SnowCap_Heavy").GetComponentsInChildren<Renderer>(true)))
            {
                foreach (var m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, $"{r.name} has a missing material");
                    Assert.IsTrue(m.name == "MogulPalette" || roofs.Contains(m), $"{r.name}: {m.name}");
                }
            }

            Assert.AreEqual(2, view.RoofRenderers.Count, "LOD0 and LOD1 carry the roof slot");
        }

        /// <summary>
        /// Real size: the gable walls give the wall-top (eave) height and the walls' span; the levels are each 2.8–3.2 m,
        /// the walls fit the footprint, the main roof reaches at most 1.2 m past the walls, everything below the eave
        /// zone stands in the footprint and nothing (Heavy cap included) reaches more than 1.2 m past it.
        /// </summary>
        [TestCaseSource(nameof(DesignIds))]
        public void Model_HasRealSize_WallsInTheFootprint_RoofOverhangAndLevelHeights(string id)
        {
            var design = LodgingPrefabBuilder.Get(id);
            var half = design.FootprintM * 0.5f;
            var view = Model(id);
            var mesh = Lod0(view);
            var v = mesh.vertices;

            // Gable triangles: vertical, two corners at the eave and the apex centred above them.
            var gables = new List<(float Eave, float Ridge, Vector3 A, Vector3 B, Vector3 Apex)>();
            var palette = mesh.GetTriangles(view.RoofSlot == 0 ? 1 : 0);
            for (var t = 0; t < palette.Length; t += 3)
            {
                var p = new[] { v[palette[t]], v[palette[t + 1]], v[palette[t + 2]] };
                var n = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
                if (n.magnitude * 0.5f < 5f || Mathf.Abs(n.normalized.y) > 0.05f)
                {
                    continue;
                }

                var order = p.OrderBy(q => q.y).ToArray();
                var (a, b, apex) = (order[0], order[1], order[2]);
                if (Mathf.Abs(a.y - b.y) > 0.01f || apex.y - b.y < 1f)
                {
                    continue;
                }

                var mid = (a + b) * 0.5f;
                if (new Vector2(apex.x - mid.x, apex.z - mid.z).magnitude > 0.05f)
                {
                    continue;
                }

                gables.Add((a.y, apex.y, a, b, apex));
            }

            Assert.GreaterOrEqual(gables.Count, 2, "two gable ends");
            var eave = gables[0].Eave;
            foreach (var g in gables)
            {
                Assert.AreEqual(eave, g.Eave, 0.02f, "one eave height");
            }

            var levelHeight = eave / design.Levels;
            Assert.That(levelHeight, Is.InRange(2.8f, 3.2f), $"{design.Levels} levels of {levelHeight:F2} m");

            // The ridge runs along X or Z: the gables' corners spread across it.
            var acrossX = Mathf.Abs(gables[0].A.x - gables[0].B.x) > Mathf.Abs(gables[0].A.z - gables[0].B.z);
            float Across(Vector3 p) => acrossX ? p.x : p.z;
            float Along(Vector3 p) => acrossX ? p.z : p.x;
            var wallsAcross = (Min: gables.Min(g => Mathf.Min(Across(g.A), Across(g.B))), Max: gables.Max(g => Mathf.Max(Across(g.A), Across(g.B))));
            var wallsAlong = (Min: gables.Min(g => Along(g.Apex)), Max: gables.Max(g => Along(g.Apex)));
            var halfAcross = acrossX ? half.x : half.y;
            var halfAlong = acrossX ? half.y : half.x;
            Assert.GreaterOrEqual(wallsAcross.Min, -halfAcross - 0.01f, "walls fit the footprint");
            Assert.LessOrEqual(wallsAcross.Max, halfAcross + 0.01f, "walls fit the footprint");
            Assert.GreaterOrEqual(wallsAlong.Min, -halfAlong - 0.01f, "walls fit the footprint");
            Assert.LessOrEqual(wallsAlong.Max, halfAlong + 0.01f, "walls fit the footprint");

            // The roof slabs (roof slot, above the eave zone) reach at most 1.2 m past the walls.
            var roof = mesh.GetTriangles(view.RoofSlot).Select(i => v[i]).Where(p => p.y > eave - 1.5f).ToArray();
            Assert.IsNotEmpty(roof, "roof slabs");
            Assert.LessOrEqual(wallsAcross.Min - roof.Min(Across), RoofReachM + 0.01f, "eave overhang");
            Assert.LessOrEqual(roof.Max(Across) - wallsAcross.Max, RoofReachM + 0.01f, "eave overhang");
            Assert.LessOrEqual(wallsAlong.Min - roof.Min(Along), RoofReachM + 0.01f, "gable overhang");
            Assert.LessOrEqual(roof.Max(Along) - wallsAlong.Max, RoofReachM + 0.01f, "gable overhang");

            foreach (var f in AllMeshes(view))
            {
                foreach (var p in f.sharedMesh.vertices)
                {
                    var limit = p.y < eave - 1.2f ? 0.01f : RoofReachM + 0.01f;
                    Assert.LessOrEqual(Mathf.Abs(p.x), half.x + limit, $"{f.name} x at {p}");
                    Assert.LessOrEqual(Mathf.Abs(p.z), half.y + limit, $"{f.name} z at {p}");
                }
            }

            Assert.AreEqual(-0.3f, mesh.bounds.min.y, 0.02f, "floor slab under the floor, no plinth");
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
            for (var t = 0; t < tris.Length; t += 3)
            {
                var (a, b, c) = (v[tris[t]], v[tris[t + 1]], v[tris[t + 2]]);
                var n = Vector3.Cross(b - a, c - a).normalized;
                var centre = (a + b + c) / 3f;
                if (n.y > 0.99f && Mathf.Abs(centre.y) < 0.05f)
                {
                    floorZone.Add(centre);
                }
            }

            Assert.IsNotEmpty(floorZone, "snow-collecting entrance zone at floor level");
            Assert.That(floorZone.All(p => p.z > 0f), "all of it in front (+Z)");
            Assert.AreEqual(design.FootprintM.y * 0.5f, mesh.bounds.max.z, 0.05f, "it reaches the front edge");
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
                        Assert.AreSame(instance.RoofMaterial(level), r.sharedMaterials[instance.RoofSlot], $"{level}: roof");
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
