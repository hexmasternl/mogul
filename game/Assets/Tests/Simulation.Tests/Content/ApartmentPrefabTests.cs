using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Lighting;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The apartment prefabs, prefab set and impostor atlas (apartment tasks 5.2–5.3) at the look-and-feel detail level
    /// (game-art-detail-apartments 5.1): budgets 10,000 / 12,000 / 16,000 / 22,000 with LOD1 within 30 %, shared
    /// materials only, props on LOD0 only, icicles and banks only in the Heavy cap, glass recessed at least 10 cm.
    /// </summary>
    public sealed class ApartmentPrefabTests
    {
        private static IEnumerable<string> Ids => ApartmentCatalogue.All.Select(d => d.Id);

        private static int Budget(ApartmentDesign d) => d.Size switch
        {
            ApartmentSize.Small => 10000,
            ApartmentSize.Medium => 12000,
            ApartmentSize.Double => 16000,
            _ => 22000,
        };

        private static int Triangles(IEnumerable<Renderer> renderers) => renderers
            .Select(r => r.GetComponent<MeshFilter>()?.sharedMesh)
            .Where(m => m != null)
            .Sum(m => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s)) / 3);

        private static ApartmentView Prefab(string id)
        {
            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPrefabBuilder.PrefabSetPath);
            Assert.IsNotNull(set, "prefab set");
            var view = set.Get(id);
            Assert.IsNotNull(view, $"{id} has a prefab");
            return view;
        }

        [Test]
        public void PrefabSet_MapsEveryCatalogueId()
        {
            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPrefabBuilder.PrefabSetPath);
            Assert.IsNotNull(set);
            CollectionAssert.AreEquivalent(Ids.ToArray(), set.Entries.Select(e => e.DesignId).ToArray());
            foreach (var e in set.Entries)
            {
                Assert.AreEqual(e.DesignId, e.Prefab.DesignId);
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void Prefab_HasTheChildren_AndLodsAt25And4Percent(string id)
        {
            var view = Prefab(id);
            foreach (var child in new[] { "Body", "SnowCap_Heavy", "Poles", "Impostor" })
            {
                Assert.IsNotNull(view.transform.Find(child), child);
            }

            Assert.AreSame(view.transform.Find("SnowCap_Heavy").gameObject, view.HeavyCap);
            var lods = view.GetComponent<LODGroup>().GetLODs();
            Assert.AreEqual(3, lods.Length);
            Assert.AreEqual(0.25f, lods[0].screenRelativeTransitionHeight, 1e-4f);
            Assert.AreEqual(0.04f, lods[1].screenRelativeTransitionHeight, 1e-4f);
            Assert.AreSame(view.Impostor.GetComponent<Renderer>(), lods[2].renderers.Single());
        }

        [TestCaseSource(nameof(Ids))]
        public void Prefab_KeepsTheTriangleBudgets(string id)
        {
            var design = ApartmentCatalogue.Get(id);
            var lods = Prefab(id).GetComponent<LODGroup>().GetLODs();
            var lod0 = Triangles(lods[0].renderers);
            var lod1 = Triangles(lods[1].renderers);
            Assert.LessOrEqual(lod0, Budget(design), "LOD0 with the Heavy cap");
            Assert.LessOrEqual(lod1, Budget(design) * 0.3f, "LOD1 with the Heavy cap");
            foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
            {
                var mesh = Prefab(id).ImpostorMesh(level);
                Assert.IsNotNull(mesh, $"impostor at {level}");
                Assert.LessOrEqual(mesh.triangles.Length / 3, 12, "impostor");
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void Prefab_UsesOnlyPaletteAndRoofMaterials(string id)
        {
            var view = Prefab(id);
            var allowed = new HashSet<string>(new[] { "MogulPaletteDetail", "ApartmentImpostor" }
                .Concat(System.Enum.GetNames(typeof(BuildingSnowLevel)).Select(l => "BuildingRoofDetail_" + l)));
            foreach (var r in view.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, $"{r.name} has a missing material");
                    Assert.IsTrue(allowed.Contains(m.name), $"{r.name} uses {m.name}");
                }
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void Prefab_WallsFitTheFootprint(string id)
        {
            var design = ApartmentCatalogue.Get(id);
            var view = Prefab(id);
            // Plinth bands, corner boards and the Double's pilaster stand up to 0.15 m proud of the wall line.
            var half = new Vector2(design.FootprintM.x, design.FootprintM.y) / 2f + Vector2.one * 0.16f;
            var body = MeshOf(view, "Body", "_LOD0");
            var v = body.vertices;
            var t = body.triangles;
            var colours = body.colors;
            var uv = body.uv;
            var walls = 0;
            for (var i = 0; i < t.Length; i += 3)
            {
                var a = v[t[i]];
                var b = v[t[i + 1]];
                var c = v[t[i + 2]];
                var cross = Vector3.Cross(b - a, c - a);
                var area = cross.magnitude / 2f;
                // Wall faces: vertical, planks_h / plaster / cut stone (shingle) on the timber, plaster, stone or
                // roughcast swatch; not balconies, decks, props or trim.
                if (area < 0.2f || Mathf.Abs(cross.normalized.y) > 0.05f || !IsWall(colours[t[i]].g, uv[t[i]]))
                {
                    continue;
                }

                walls++;
                foreach (var p in new[] { a, b, c })
                {
                    Assert.LessOrEqual(Mathf.Abs(p.x), half.x, $"wall vertex {p} outside the footprint (x)");
                    Assert.LessOrEqual(Mathf.Abs(p.z), half.y, $"wall vertex {p} outside the footprint (z)");
                }
            }

            Assert.Greater(walls, 0, "found large wall faces");
        }

        // --- detail level (game-art-detail-apartments 5.1) --------------------------------------------------------

        /// <summary>Detail kind indices (mogul_blender.KIND_NAMES), stored in the AO colour's G as index / 255.</summary>
        private const int PlanksH = 1, Plaster = 4, Shingle = 5, LogEnds = 6, Snow = 9, Fabric = 10;

        /// <summary>The palette cell of a swatch index (mogul_blender.SWATCHES).</summary>
        private static Vector2 Swatch(int index) => new Vector2((index % 8 + 0.5f) / 8f, (index / 8 + 0.5f) / 8f);

        private static readonly Vector2 Glass = Swatch(20);

        private static readonly Vector2[] WallSwatches = { Swatch(8), Swatch(18), Swatch(19), Swatch(26) }; // timber, plaster, stone, concrete

        private static bool IsKind(float g, int kind) => Mathf.Abs(g * 255f - kind) < 0.5f;

        private static bool IsWall(float g, Vector2 uv) =>
            (IsKind(g, PlanksH) || IsKind(g, Plaster) || IsKind(g, Shingle)) && WallSwatches.Any(s => (s - uv).sqrMagnitude < 1e-5f);

        private static bool HasKind(Mesh mesh, int kind) => mesh.colors.Any(c => IsKind(c.g, kind));

        private static readonly Vector2 SnowShade = Swatch(1);

        /// <summary>Icicles: the Blender-only `ice` kind reaches the game as `plain` on the snow-shade swatch.</summary>
        private static bool HasIce(Mesh mesh)
        {
            var colours = mesh.colors;
            var uv = mesh.uv;
            return Enumerable.Range(0, colours.Length).Any(i => IsKind(colours[i].g, 0) && (uv[i] - SnowShade).sqrMagnitude < 1e-5f);
        }

        private static Mesh MeshOf(ApartmentView view, string child, string suffix) =>
            view.transform.Find(child).GetComponentsInChildren<MeshFilter>(true)
                .First(f => f.name.EndsWith(suffix) && !f.name.Contains("_SnowCap_Bank")).sharedMesh;

        /// <summary>(kind, seed, lean, pane) per vertex from NightLight (UV2) and NightPane (UV3) (game-art-detail-night-look 4.1).</summary>
        private static (NightPartKind Kind, float Seed, float Lean, Vector2 Pane)[] NightOf(Mesh mesh)
        {
            var night = new List<Vector2>();
            var pane = new List<Vector2>();
            mesh.GetUVs(2, night);
            mesh.GetUVs(3, pane);
            Assert.That(night.Count, Is.EqualTo(mesh.vertexCount), $"{mesh.name}: NightLight in UV2");
            Assert.That(pane.Count, Is.EqualTo(mesh.vertexCount), $"{mesh.name}: NightPane in UV3");
            return night.Select((n, i) => (NightLightRules.Decode(n.x, n.y, out var lean), n.x, lean, pane[i])).ToArray();
        }

        [TestCaseSource(nameof(Ids))]
        public void Prefab_CarriesWindowsLanternsAndLightPools(string id)
        {
            var view = Prefab(id);
            var lod0 = NightOf(MeshOf(view, "Body", "_LOD0"));
            var lod1 = NightOf(MeshOf(view, "Body", "_LOD1"));
            var kinds0 = lod0.Select(v => v.Kind).Distinct().ToArray();
            Assert.That(kinds0, Is.SupersetOf(new[] { NightPartKind.Window, NightPartKind.Entrance, NightPartKind.Pool }), "LOD0 night parts");
            Assert.That(kinds0, Has.No.Member(NightPartKind.Neon));
            var kinds1 = lod1.Select(v => v.Kind).Distinct().ToArray();
            Assert.That(kinds1, Is.SupersetOf(new[] { NightPartKind.Window, NightPartKind.Entrance }), "LOD1 keeps the lantern glass");
            Assert.That(kinds1, Has.No.Member(NightPartKind.Pool), "pools are LOD0 only");

            var lanterns = lod0.Where(v => v.Kind == NightPartKind.Entrance).Select(v => v.Seed).ToHashSet();
            Assert.That(lod0.Where(v => v.Kind == NightPartKind.Pool).All(v => lanterns.Contains(v.Seed)), "every pool carries its lantern's seed");
            Assert.That(lod0.Where(v => v.Kind == NightPartKind.Pool).Any(v => (v.Pane - new Vector2(0.5f, 0.5f)).sqrMagnitude < 1e-4f), "pool centre at (0.5, 0.5)");
            var panes = lod0.Where(v => v.Kind == NightPartKind.Window).Select(v => v.Pane).ToArray();
            Assert.That(panes.Min(p => p.x), Is.EqualTo(0f).Within(1e-3f));
            Assert.That(panes.Max(p => p.y), Is.EqualTo(1f).Within(1e-3f), "windows carry pane coordinates");
            var lean = id.IndexOf("luxurious", System.StringComparison.OrdinalIgnoreCase) >= 0 ? NightLightRules.LeanWarm : 0f;
            Assert.That(lod0.Where(v => v.Kind != NightPartKind.None).All(v => Mathf.Abs(v.Lean - lean) < 1e-3f), $"warmth lean {lean}");
        }
        [TestCaseSource(nameof(Ids))]
        public void Prefab_PropsOnlyOnLod0(string id)
        {
            var view = Prefab(id);
            Assert.IsTrue(HasKind(MeshOf(view, "Body", "_LOD0"), LogEnds), "a firewood stack (log ends) on LOD0");
            Assert.IsTrue(HasKind(MeshOf(view, "Body", "_LOD0"), Fabric), "a door mat on LOD0");
            var lod1 = MeshOf(view, "Body", "_LOD1");
            Assert.IsFalse(HasKind(lod1, LogEnds), "no firewood on LOD1");
            Assert.IsFalse(HasKind(lod1, Fabric), "no door mat on LOD1");
        }

        [TestCaseSource(nameof(Ids))]
        public void Prefab_IciclesAndBanksOnlyInTheHeavyCap(string id)
        {
            var view = Prefab(id);
            foreach (var body in view.transform.Find("Body").GetComponentsInChildren<MeshFilter>(true))
            {
                Assert.IsFalse(HasKind(body.sharedMesh, Snow) || HasIce(body.sharedMesh), $"{body.name}: no snow or ice in the body");
            }

            Assert.IsTrue(HasIce(MeshOf(view, "SnowCap_Heavy", "_SnowCap_LOD0")), "icicles in the Heavy cap");
            Assert.IsFalse(HasIce(MeshOf(view, "SnowCap_Heavy", "_SnowCap_LOD1")), "no icicles on LOD1");
            Assert.That(view.SnowBanks.Count, Is.GreaterThanOrEqualTo(2), "banks");
            foreach (var bank in view.SnowBanks)
            {
                Assert.IsTrue(bank.transform.IsChildOf(view.HeavyCap.transform), $"{bank.name} switches with the Heavy cap");
                Assert.IsTrue(HasKind(bank.GetComponent<MeshFilter>().sharedMesh, Snow), $"{bank.name} is snow");
            }

            var lod0 = view.GetComponent<LODGroup>().GetLODs()[0].renderers;
            CollectionAssert.IsSubsetOf(view.SnowBanks.ToArray(), lod0, "banks only on LOD0");
        }

        [TestCaseSource(nameof(Ids))]
        public void Prefab_GlassIsRecessedTenCentimetres(string id)
        {
            var design = ApartmentCatalogue.Get(id);
            // Every pane (windows, door lights) lies at least 10 cm inside the outer wall planes of the footprint.
            var inner = new Vector2(design.FootprintM.x, design.FootprintM.y) / 2f - Vector2.one * (0.1f - 1e-3f);
            var mesh = MeshOf(Prefab(id), "Body", "_LOD0");
            var v = mesh.vertices;
            var uv = mesh.uv;
            var glass = 0;
            for (var i = 0; i < v.Length; i++)
            {
                if ((uv[i] - Glass).sqrMagnitude > 1e-5f)
                {
                    continue;
                }

                glass++;
                Assert.LessOrEqual(Mathf.Abs(v[i].x), inner.x, $"glass vertex {v[i]} (x)");
                Assert.LessOrEqual(Mathf.Abs(v[i].z), inner.y, $"glass vertex {v[i]} (z)");
            }

            Assert.Greater(glass, 0, "glazing found");
        }

        [Test]
        public void Atlas_Has32Cells_OneForEveryDesignAndLevel()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(ApartmentPrefabBuilder.AtlasPath);
            Assert.IsNotNull(atlas);
            Assert.AreEqual(ApartmentPrefabBuilder.Columns * ApartmentPrefabBuilder.CellSize, atlas.width);
            Assert.AreEqual(ApartmentPrefabBuilder.Rows * ApartmentPrefabBuilder.CellSize, atlas.height);
            Assert.AreEqual(32, ApartmentPrefabBuilder.Columns * ApartmentPrefabBuilder.Rows);
            Assert.AreEqual(8, ApartmentCatalogue.All.Count);

            var meshes = new HashSet<Mesh>();
            for (var i = 0; i < ApartmentCatalogue.All.Count; i++)
            {
                var view = Prefab(ApartmentCatalogue.All[i].Id);
                foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
                {
                    var mesh = view.ImpostorMesh(level);
                    meshes.Add(mesh);
                    var cell = ApartmentPrefabBuilder.Cell(i, level);
                    foreach (var uv in mesh.uv)
                    {
                        var px = new Vector2(uv.x * atlas.width, uv.y * atlas.height);
                        Assert.IsTrue(px.x >= cell.xMin && px.x <= cell.xMax && px.y >= cell.yMin && px.y <= cell.yMax,
                            $"{view.DesignId} {level}: uv {uv} outside its cell");
                    }
                }
            }

            Assert.AreEqual(32, meshes.Count, "one impostor card per cell");
        }
    }
}
