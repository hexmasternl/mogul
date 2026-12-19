using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The ski school prefabs (assets-ski-school task 3.5; ski-school-models spec; game-art-detail-ski-school 6.1): every
    /// prefab exists, has a LODGroup with three levels, keeps the look-and-feel §5 budgets (school 14,000, garden 20,000)
    /// and uses only the shared detail materials; the garden keeps its catalogue frame and has its figures; the school's
    /// Heavy snow (cap, icicles, banks) switches as one. The instructors are staff figures (game-art-detail-staff-uniforms),
    /// tested with the visitor models.
    /// </summary>
    public sealed class SkiSchoolPrefabTests
    {
        private static IEnumerable<string> PrefabNames => SkiSchoolPrefabBuilder.PrefabNames;

        private static GameObject Prefab(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SkiSchoolPrefabBuilder.PrefabPath(name));
            Assert.IsNotNull(prefab, $"{name} prefab");
            return prefab;
        }

        private static int Triangles(IEnumerable<Renderer> renderers) => renderers
            .Select(r => r.GetComponent<MeshFilter>()?.sharedMesh)
            .Where(m => m != null)
            .Sum(m => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s)) / 3);

        private static Bounds MeshBounds(IEnumerable<Renderer> renderers)
        {
            var list = renderers.ToList();
            var b = list[0].GetComponent<MeshFilter>().sharedMesh.bounds;
            foreach (var r in list)
            {
                b.Encapsulate(r.GetComponent<MeshFilter>().sharedMesh.bounds);
            }

            return b;
        }

        private static int Budget(string name) => name switch
        {
            SkiSchoolPrefabBuilder.Garden => 20000,
            SkiSchoolPrefabBuilder.School => 14000,
            _ => 1500,
        };

        [Test]
        public void PrefabList_IsTheGarden_AndTheSchool()
        {
            // The instructors are staff figures on the visitor figure (game-art-detail-staff-uniforms 3.2).
            CollectionAssert.AreEqual(
                new[] { "SkiGarden", "SkiSchool" },
                PrefabNames.ToArray());
        }

        [TestCaseSource(nameof(PrefabNames))]
        public void Prefab_HasALodGroupWithThreeLevels(string name)
        {
            var group = Prefab(name).GetComponent<LODGroup>();
            Assert.IsNotNull(group, "LODGroup on the root");
            var lods = group.GetLODs();
            Assert.AreEqual(3, lods.Length);
            for (var i = 0; i < 3; i++)
            {
                Assert.IsNotEmpty(lods[i].renderers, $"LOD{i}");
                Assert.IsTrue(lods[i].renderers.All(r => r != null), $"LOD{i} has a missing renderer");
                if (i > 0)
                {
                    Assert.Less(lods[i].screenRelativeTransitionHeight, lods[i - 1].screenRelativeTransitionHeight);
                }
            }

            Assert.Greater(lods[2].screenRelativeTransitionHeight, 0f, "culled below a few pixels");
        }

        [TestCaseSource(nameof(PrefabNames))]
        public void Prefab_UsesOnlySharedDetailMaterials(string name)
        {
            // The detail material, the four detail roof levels and the impostor; only the generated stone plinth stays
            // on the palette (as hotels and service buildings).
            var allowed = new HashSet<string>(new[] { "MogulPaletteDetail", "SkiSchoolImpostor" }
                .Concat(System.Enum.GetNames(typeof(BuildingSnowLevel)).Select(l => "BuildingRoofDetail_" + l)));
            foreach (var r in Prefab(name).GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, $"{r.name} has a missing material");
                    Assert.IsTrue(allowed.Contains(m.name) || (r.name == "Plinth" && m.name == "MogulPalette"), $"{r.name} uses {m.name}");
                    Assert.IsTrue(AssetDatabase.Contains(m), $"{r.name}: {m.name} is a shared asset, not an instance");
                    StringAssert.StartsWith("Assets/Mogul/Content/Materials/", AssetDatabase.GetAssetPath(m), m.name);
                }
            }
        }

        /// <summary>The import keeps the converted channels (game-art-detail-ski-school 4.2): the palette UV, the
        /// <c>Detail</c> UV in UV1 and the baked <c>AO</c> vertex colour on every model mesh.</summary>
        [TestCase("SkiSchool")]
        [TestCase("SkiGarden")]
        public void Model_KeepsBothUvSetsAndTheAoColour(string model)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(SkiSchoolPrefabBuilder.ModelPath(model)).OfType<Mesh>()
                .Where(m => m.name.Contains("_LOD0") || m.name.Contains("_LOD1")).ToArray();
            Assert.IsNotEmpty(meshes, model);
            foreach (var mesh in meshes)
            {
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0), $"{mesh.name}: palette UV");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), $"{mesh.name}: Detail UV");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), $"{mesh.name}: AO colour");
                var colours = mesh.colors32;
                if (!mesh.name.Contains("_Bank")) // a free-standing bank has nothing to occlude it
                {
                    Assert.IsTrue(colours.Any(c => c.r < 250), $"{mesh.name}: the AO is baked (not all white)");
                }
            }
        }

        [TestCaseSource(nameof(PrefabNames))]
        public void Prefab_KeepsTheTriangleBudgets(string name)
        {
            var lods = Prefab(name).GetComponent<LODGroup>().GetLODs();
            var lod0 = Triangles(lods[0].renderers);
            Assert.LessOrEqual(lod0, Budget(name), "LOD0");
            Assert.LessOrEqual(Triangles(lods[1].renderers), lod0 * 0.3f, "LOD1 within 30 % of LOD0");
            var distant = Triangles(lods[2].renderers);
            if (name == SkiSchoolPrefabBuilder.School)
            {
                Assert.LessOrEqual(distant, 12, "impostor");
            }
            else if (name != SkiSchoolPrefabBuilder.Garden)
            {
                Assert.LessOrEqual(distant, 4, "two quads");
            }
        }

        [Test]
        public void Garden_FillsItsFootprint_WithTheConveyorOnTheLeft_AndTheEntranceAtTheBottom()
        {
            var garden = Prefab(SkiSchoolPrefabBuilder.Garden);
            var netting = garden.transform.Find("Netting").GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD0")).sharedMesh;
            var b = netting.bounds;
            Assert.AreEqual(SkiSchoolCatalogue.GardenWidthM, b.size.x, 0.2f, "width along X");
            Assert.AreEqual(SkiSchoolCatalogue.GardenLengthM, b.size.z, 0.2f, "length along Z");
            Assert.AreEqual(0f, b.center.x, 0.05f);
            Assert.AreEqual(0f, b.center.z, 0.05f);
            var bottom = -SkiSchoolCatalogue.GardenLengthM / 2f;
            // The 3 m entrance is at the bottom (-Z): posts stand at x ±1.5 there and nothing lies between them; the top
            // end has no post there (its posts are every 4 m from the corner, at x ±2).
            bool Near(Vector3 v, float z) => Mathf.Abs(v.z - z) < 0.3f;
            Assert.IsFalse(netting.vertices.Any(v => Mathf.Abs(v.x) < 1.4f && Near(v, bottom)), "entrance gap at the bottom (-Z)");
            Assert.IsTrue(netting.vertices.Any(v => Mathf.Abs(Mathf.Abs(v.x) - 1.5f) < 0.1f && Near(v, bottom)), "entrance posts at the bottom");
            Assert.IsFalse(netting.vertices.Any(v => Mathf.Abs(Mathf.Abs(v.x) - 1.5f) < 0.1f && Near(v, -bottom)), "no entrance at the top (+Z)");
            Assert.IsTrue(netting.vertices.Any(v => Mathf.Abs(Mathf.Abs(v.x) - 2f) < 0.1f && Near(v, -bottom)), "netting posts across the top");

            var conveyor = garden.transform.Find("Conveyor").GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD0")).sharedMesh;
            var c = conveyor.bounds;
            var from = SkiSchoolCatalogue.ConveyorBottomLocal;
            var to = SkiSchoolCatalogue.ConveyorTopLocal;
            // Belt and skirt tops along the middle of the run (the stop sign at the top end stands beside the belt).
            var band = conveyor.vertices.Where(v => v.y > 0.2f && v.y < 0.35f && Mathf.Abs(v.z) < 14f).ToArray();
            Assert.IsNotEmpty(band);
            Assert.AreEqual(from.x, (band.Min(v => v.x) + band.Max(v => v.x)) / 2f, 0.05f, "conveyor centre line on the -X side");
            Assert.LessOrEqual(c.min.z, from.y, "loading ramp below the belt's bottom end");
            Assert.GreaterOrEqual(c.max.z, to.y, "unloading ramp above the belt's top end");
            // The belt between the side walls, below the hoops and the canopy (game-art-detail-ski-school 3.2).
            var belt = conveyor.vertices.Where(v => Mathf.Abs(v.x - from.x) < 0.49f && Mathf.Abs(v.z) < 14f && v.y < 0.5f).ToArray();
            Assert.AreEqual(0.25f, belt.Max(v => v.y), 0.03f, "low belt, about 0.25 m");

            var boards = garden.transform.Find("Boards").GetComponentsInChildren<MeshRenderer>().Where(r => r.name.EndsWith("_LOD0")).ToArray();
            Assert.AreEqual(SkiSchoolCatalogue.GardenBoards, boards.Length);
            foreach (var r in boards)
            {
                var p = r.transform.localPosition;
                Assert.IsTrue(Mathf.Abs(p.x) < 10f && Mathf.Abs(p.z) < 20f, $"{r.name} inside the garden at {p}");
                Assert.Greater(p.x, from.x + 1f, $"{r.name} clear of the conveyor");
            }

            var names = boards.Select(r => r.name).ToArray();
            CollectionAssert.Contains(names, "SkiGarden_Board_Arch_LOD0", "Arch replaces Bear");
            Assert.IsFalse(names.Any(n => n.Contains("Bear")), "no Bear board (it reads as a face)");
        }

        /// <summary>Six slalom gates, two arches and a tunnel at LOD0 and LOD1 (design 6), in the skiing area: clear of
        /// the conveyor and at least 3 m in from the entrance at the bottom.</summary>
        [Test]
        public void Garden_HasItsFiguresInTheSkiingArea()
        {
            var garden = Prefab(SkiSchoolPrefabBuilder.Garden);
            var figures = garden.transform.Find("Figures");
            Assert.IsNotNull(figures, "Figures group");
            var expected = new[] { "Arch1", "Arch2", "Gate1", "Gate2", "Gate3", "Gate4", "Gate5", "Gate6", "Tunnel" };
            foreach (var lod in new[] { "_LOD0", "_LOD1" })
            {
                var found = figures.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.EndsWith(lod))
                    .Select(r => r.name.Replace("SkiGarden_Figure_", "").Replace(lod, "")).OrderBy(n => n).ToArray();
                CollectionAssert.AreEqual(expected, found, $"figures at {lod}");
            }

            var lods = garden.GetComponent<LODGroup>().GetLODs();
            var conveyor = SkiSchoolCatalogue.ConveyorBottomLocal.x;
            foreach (var r in figures.GetComponentsInChildren<MeshRenderer>(true))
            {
                var p = r.transform.localPosition;
                Assert.Greater(p.x, conveyor + 1f, $"{r.name} clear of the conveyor");
                Assert.Greater(p.z, -SkiSchoolCatalogue.GardenLengthM / 2f + 3f, $"{r.name} 3 m from the entrance");
                Assert.Less(Mathf.Abs(p.x), SkiSchoolCatalogue.GardenWidthM / 2f, $"{r.name} inside the netting");
                var level = r.name.EndsWith("_LOD0") ? 0 : 1;
                CollectionAssert.Contains(lods[level].renderers, r, $"{r.name} on LOD{level}");
            }
        }

        /// <summary>The Heavy cap (roof, canopy, icicles) and the banks switch together and are off at the start; the
        /// banks are LOD0 only, one per wall side (design 8).</summary>
        [Test]
        public void School_HeavySnow_CapAndBanksSwitchTogether_BanksOnLod0Only()
        {
            var school = Prefab(SkiSchoolPrefabBuilder.School);
            var view = school.GetComponent<Mogul.Presentation.Buildings.Services.SkiSchoolView>();
            Assert.AreEqual(4, view.SnowBanks.Count, "a bank per wall side");
            var lods = school.GetComponent<LODGroup>().GetLODs();
            foreach (var bank in view.SnowBanks)
            {
                Assert.IsTrue(bank.transform.IsChildOf(view.HeavyCap.transform), $"{bank.name} switches with the Heavy cap");
                CollectionAssert.Contains(lods[0].renderers, bank, $"{bank.name} on LOD0");
                CollectionAssert.DoesNotContain(lods[1].renderers, bank, $"{bank.name} not on LOD1");
            }

            Assert.IsFalse(view.HeavyCap.activeSelf, "Heavy off at the start");
            var caps = view.HeavyCap.GetComponentsInChildren<MeshRenderer>(true).Where(r => !view.SnowBanks.Contains(r)).ToArray();
            Assert.AreEqual(2, caps.Length, "the roof cap at LOD0 and LOD1");
            var lod0Cap = caps.First(r => r.name.EndsWith("_LOD0")).GetComponent<MeshFilter>().sharedMesh;
            var body = school.transform.Find("Body").GetComponentsInChildren<MeshFilter>(true).First(f => f.name.EndsWith("_LOD0")).sharedMesh;
            // Icicles hang from the eaves in the cap: the cap reaches below the eave line, well under the roof's top.
            Assert.Less(lod0Cap.bounds.min.y, body.bounds.max.y - 2.5f, "icicles under the eaves in the Heavy cap");
        }

        /// <summary>LOD1 of the school is the simple shell: no props or bevels, within 30 % of LOD0 and no wider.</summary>
        [Test]
        public void School_Lod1_IsTheSimpleShell()
        {
            var school = Prefab(SkiSchoolPrefabBuilder.School);
            var body = school.transform.Find("Body").GetComponentsInChildren<MeshFilter>(true);
            var lod0 = body.First(f => f.name.EndsWith("_LOD0")).sharedMesh;
            var lod1 = body.First(f => f.name.EndsWith("_LOD1")).sharedMesh;
            Assert.Less(lod1.triangles.Length, lod0.triangles.Length * 0.3f, "LOD1 within 30 % of LOD0");
            Assert.LessOrEqual(lod1.bounds.size.x, lod0.bounds.size.x + 0.01f);
            Assert.LessOrEqual(lod1.bounds.size.z, lod0.bounds.size.z + 0.01f);
        }

        [Test]
        public void School_FitsItsFootprint_AndStartsOnModerate()
        {
            var school = Prefab(SkiSchoolPrefabBuilder.School);
            var body = school.transform.Find("Body").GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD0")).sharedMesh;
            foreach (var v in body.vertices)
            {
                // Everything stands in the footprint; only the eave gutters (above 5 m) reach a few cm past its edge.
                var slack = v.y > 5f ? 0.05f : 0.01f;
                Assert.LessOrEqual(Mathf.Abs(v.x), SkiSchoolCatalogue.SchoolWidthM / 2f + slack, $"vertex {v}");
                Assert.LessOrEqual(Mathf.Abs(v.z), SkiSchoolCatalogue.SchoolDepthM / 2f + slack, $"vertex {v}");
            }

            Assert.IsFalse(school.transform.Find("SnowCap_Heavy").gameObject.activeSelf, "no Heavy cap at the start");
            var renderer = school.transform.Find("Body").GetComponentsInChildren<MeshRenderer>().First(r => r.name.EndsWith("_LOD0"));
            Assert.IsTrue(renderer.sharedMaterials.Any(m => m.name == "BuildingRoofDetail_Moderate"), "roof slot on Moderate");
            var meshes = AssetDatabase.LoadAllAssetsAtPath(SkiSchoolPrefabBuilder.ImpostorMeshesPath).OfType<Mesh>().ToArray();
            Assert.AreEqual(4, meshes.Length, "one impostor mesh per snow level");
        }
    }
}
