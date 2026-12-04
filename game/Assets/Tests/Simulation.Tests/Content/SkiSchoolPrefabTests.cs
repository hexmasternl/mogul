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
    /// The ski school prefabs (assets-ski-school task 3.5; ski-school-models spec): every prefab exists, has a LODGroup
    /// with three levels, keeps the triangle budgets and uses only shared materials; the garden keeps its catalogue
    /// frame and the instructors their heights.
    /// </summary>
    public sealed class SkiSchoolPrefabTests
    {
        private static IEnumerable<string> PrefabNames => SkiSchoolPrefabBuilder.PrefabNames;

        private static IEnumerable<string> InstructorNames => SkiSchoolPrefabBuilder.Instructors.Select(i => i.Prefab);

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
            SkiSchoolPrefabBuilder.Garden => 12000,
            SkiSchoolPrefabBuilder.School => 6000,
            _ => 1500,
        };

        [Test]
        public void PrefabList_IsTheGarden_TheSchool_AndFourInstructorVariants()
        {
            CollectionAssert.AreEqual(
                new[] { "SkiGarden", "SkiSchool", "Instructor_MaleSkis", "Instructor_FemaleBoard", "Instructor_FemaleSkis", "Instructor_MaleBoard" },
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
        public void Prefab_UsesOnlySharedMaterials(string name)
        {
            var allowed = new HashSet<string>(new[] { "MogulPalette", "SkiSchoolImpostor" }
                .Concat(System.Enum.GetNames(typeof(BuildingSnowLevel)).Select(l => "BuildingRoof_" + l)));
            foreach (var r in Prefab(name).GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, $"{r.name} has a missing material");
                    Assert.IsTrue(allowed.Contains(m.name), $"{r.name} uses {m.name}");
                    Assert.IsTrue(AssetDatabase.Contains(m), $"{r.name}: {m.name} is a shared asset, not an instance");
                    StringAssert.StartsWith("Assets/Mogul/Content/Materials/", AssetDatabase.GetAssetPath(m), m.name);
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
            var belt = conveyor.vertices.Where(v => Mathf.Abs(v.x - from.x) < 0.49f && Mathf.Abs(v.z) < 14f).ToArray();
            Assert.AreEqual(0.25f, belt.Max(v => v.y), 0.03f, "low belt, about 0.25 m");

            var boards = garden.transform.Find("Boards").GetComponentsInChildren<MeshRenderer>().Where(r => r.name.EndsWith("_LOD0")).ToArray();
            Assert.AreEqual(SkiSchoolCatalogue.GardenBoards, boards.Length);
            foreach (var r in boards)
            {
                var p = r.transform.localPosition;
                Assert.IsTrue(Mathf.Abs(p.x) < 10f && Mathf.Abs(p.z) < 20f, $"{r.name} inside the garden at {p}");
                Assert.Greater(p.x, from.x + 1f, $"{r.name} clear of the conveyor");
            }
        }

        [Test]
        public void School_FitsItsFootprint_AndStartsOnModerate()
        {
            var school = Prefab(SkiSchoolPrefabBuilder.School);
            var body = school.transform.Find("Body").GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD0")).sharedMesh;
            foreach (var v in body.vertices)
            {
                Assert.LessOrEqual(Mathf.Abs(v.x), SkiSchoolCatalogue.SchoolWidthM / 2f + 0.01f, $"vertex {v}");
                Assert.LessOrEqual(Mathf.Abs(v.z), SkiSchoolCatalogue.SchoolDepthM / 2f + 0.01f, $"vertex {v}");
            }

            Assert.IsFalse(school.transform.Find("SnowCap_Heavy").gameObject.activeSelf, "no Heavy cap at the start");
            var renderer = school.transform.Find("Body").GetComponentsInChildren<MeshRenderer>().First(r => r.name.EndsWith("_LOD0"));
            Assert.IsTrue(renderer.sharedMaterials.Any(m => m.name == "BuildingRoof_Moderate"), "roof slot on Moderate");
            var meshes = AssetDatabase.LoadAllAssetsAtPath(SkiSchoolPrefabBuilder.ImpostorMeshesPath).OfType<Mesh>().ToArray();
            Assert.AreEqual(4, meshes.Length, "one impostor mesh per snow level");
        }

        [TestCaseSource(nameof(InstructorNames))]
        public void Instructor_IsAtRealHeight_WithItsPropBeside(string name)
        {
            var prefab = Prefab(name);
            var lods = prefab.GetComponent<LODGroup>().GetLODs();
            var body = lods[0].renderers.First(r => r.transform.parent.name == "Body").GetComponent<MeshFilter>().sharedMesh.bounds;
            var (min, max) = name.Contains("Female") ? (1.63f, 1.73f) : (1.75f, 1.85f);
            Assert.That(body.size.y, Is.InRange(min, max), "height");
            Assert.AreEqual(0f, body.min.y, 0.01f, "standing on the pivot");
            Assert.AreEqual(2, lods[0].renderers.Length, "body and prop");
            var prop = lods[0].renderers.First(r => r.transform.parent.name == "Prop").GetComponent<MeshFilter>().sharedMesh.bounds;
            Assert.AreEqual(0f, prop.min.y, 0.01f, "prop stands on the ground");
            Assert.Less(MeshBounds(lods[0].renderers).size.x, 1.2f, "prop held beside the body");
        }
    }
}
