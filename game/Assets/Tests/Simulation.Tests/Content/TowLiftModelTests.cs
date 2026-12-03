using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Editor.Lifts;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>The exported tow lift kits and their prefabs (tow lifts task 4.5, spec tow-lift-models).</summary>
    public sealed class TowLiftModelTests
    {
        public static IEnumerable<string> Kits => TowLiftPrefabBuilder.Types.Select(t => t.Kit);

        private static float Gauge(string kit) => TowLiftCatalogue.Get(TowLiftPrefabBuilder.Types.First(t => t.Kit == kit).TypeId).Gauge;

        private static Mesh Mesh(string kit, string part, int lod)
        {
            var mesh = TowLiftPrefabBuilder.LoadMesh(kit, part, lod);
            Assert.IsNotNull(mesh, TowLiftPrefabBuilder.MeshName(kit, part, lod));
            return mesh;
        }

        private static int Triangles(Mesh mesh) => Enumerable.Range(0, mesh.subMeshCount).Sum(s => (int)mesh.GetIndexCount(s)) / 3;

        private static int Triangles(string kit, int lod, params string[] parts) => parts.Sum(p => Triangles(Mesh(kit, p, lod)));

        [TestCaseSource(nameof(Kits))]
        public void EveryPart_HasLod0AndLod1_AndAPrefab(string kit)
        {
            foreach (var part in TowLiftPrefabBuilder.Parts)
            {
                Mesh(kit, part, 0);
                Mesh(kit, part, 1);
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(TowLiftPrefabBuilder.PrefabPath(kit, part)), part);
            }
        }

        [TestCaseSource(nameof(Kits))]
        public void Bullwheel_DiameterIsTheGauge(string kit)
        {
            // The wheel is its own part (the lift view spins it), pivot on the ground under the axis like the stations.
            var wheel = Mesh(kit, "Bullwheel", 0);
            var rim = wheel.vertices.Select(v => new Vector2(v.x, v.z).magnitude).Max();
            var groove = rim - 0.06f; // the cable groove is 6 cm inside the rim's outer edge
            Assert.AreEqual(Gauge(kit), 2f * groove, 0.01f, "the cables leave the wheel a gauge apart");
            Assert.AreEqual(4.5f, wheel.bounds.center.y, 0.05f, "groove at 4.5 m");
            Assert.AreEqual(0f, wheel.bounds.center.x, 0.01f, "centred on the axis");
            Assert.AreEqual(0f, wheel.bounds.center.z, 0.01f, "centred on the axis");
            foreach (var station in new[] { "BaseStation", "TopStation" })
            {
                var inWheel = Mesh(kit, station, 0).vertices.Count(v => Mathf.Abs(v.y - 4.5f) < 0.12f && new Vector2(v.x, v.z).magnitude is > 0.5f and < 1.7f);
                Assert.AreEqual(0, inWheel, $"{station} leaves the wheel out");
            }
        }

        [TestCaseSource(nameof(Kits))]
        public void BaseStation_FacesUpTheLine_WithTheLoadingAreaOnTheUpSide(string kit)
        {
            // Pivot on the wheel axis, +Z up the line, +X towards the up cable: the pad runs from 5.8 m behind the
            // wheel (plus the 0.1 m motor house overhang) to 3.8 m in front, and reaches further to +X (loading
            // deck and fence) than to -X.
            var bounds = Mesh(kit, "BaseStation", 0).bounds;
            Assert.AreEqual(-5.9f, bounds.min.z, 0.05f);
            Assert.AreEqual(3.8f, bounds.max.z, 0.05f);
            Assert.Greater(bounds.max.x, -bounds.min.x + 0.5f, "loading area on the +X (up cable) side");
            Assert.AreEqual(0f, bounds.min.y, 0.01f, "stands on the ground");
        }

        [TestCaseSource(nameof(Kits))]
        public void PoleHead_SheavesAtPlusMinusHalfGauge_TopsAtThePivot(string kit)
        {
            var head = Mesh(kit, "PoleHead", 0);
            Assert.AreEqual(0f, head.bounds.max.y, 0.01f, "sheave tops at the cable point");
            var tops = head.vertices.Where(v => v.y > -0.1f).ToArray();
            Assert.AreEqual(Gauge(kit) / 2f, tops.Where(v => v.x > 0f).Average(v => v.x), 0.01f, "up side");
            Assert.AreEqual(-Gauge(kit) / 2f, tops.Where(v => v.x < 0f).Average(v => v.x), 0.01f, "down side");
            var mast = Mesh(kit, "PoleMast", 0).bounds;
            Assert.AreEqual(0f, mast.min.y, 1e-3f);
            Assert.AreEqual(1f, mast.max.y, 1e-3f, "a 1 m unit tube");
        }

        [TestCaseSource(nameof(Kits))]
        public void Budgets_AndLod1AtMost30Percent(string kit)
        {
            foreach (var station in new[] { "BaseStation", "TopStation" })
            {
                AssertBudget(station, Triangles(kit, 0, station, "Bullwheel"), Triangles(kit, 1, station, "Bullwheel"), 4000);
            }

            var pole = new[] { "PoleFoundation", "PoleMast", "PoleHead" };
            AssertBudget("pole", Triangles(kit, 0, pole), Triangles(kit, 1, pole), 600);
            foreach (var carrier in new[] { "CarrierEmpty", "CarrierRidden" })
            {
                AssertBudget(carrier, Triangles(kit, 0, carrier), Triangles(kit, 1, carrier), 150);
            }

            static void AssertBudget(string what, int lod0, int lod1, int cap)
            {
                Assert.LessOrEqual(lod0, cap, what);
                Assert.LessOrEqual(lod1, 0.3f * lod0, $"{what} LOD1 {lod1} of {lod0}");
            }
        }

        [Test]
        public void LongestTBar_StaysWithin60000Triangles()
        {
            const string kit = "TBar";
            var stations = Triangles(kit, 0, "BaseStation", "TopStation", "Bullwheel", "Bullwheel");
            var pole = Triangles(kit, 0, "PoleFoundation", "PoleMast", "PoleHead");
            var carrier = Mathf.Max(Triangles(kit, 0, "CarrierEmpty"), Triangles(kit, 0, "CarrierRidden"));
            const int poles = 49 + TowLineSolver.MaxInserts;
            const int carriers = 150;
            const int cable = 2000;
            Assert.LessOrEqual(stations + poles * pole + carriers * carrier + cable, 60000);
        }

        [TestCaseSource(nameof(Kits))]
        public void Carriers_DiscOrBarSize_AndRiddenHeight(string kit)
        {
            var end = Mesh(kit, "CarrierEnd", 0).bounds;
            if (kit == "Button")
            {
                Assert.That(end.size.x, Is.InRange(0.25f, 0.35f), "disc diameter");
            }
            else
            {
                Assert.That(end.size.x, Is.InRange(0.9f, 1.1f), "bar width");
            }

            // Ridden pose under a 6 m cable: the lowest point (disc rim or bar seat) 0.6-0.9 m above the snow.
            var ridden = Mesh(kit, "CarrierRidden", 0).bounds;
            Assert.That(6f + ridden.min.y, Is.InRange(0.55f, 0.9f));
            var empty = Mesh(kit, "CarrierEmpty", 0).bounds;
            Assert.That(-empty.min.y, Is.InRange(1.3f, 1.8f), "empty: about 1.5 m below the cable");
        }

        [TestCaseSource(nameof(Kits))]
        public void OnlyThePaletteAndTheSnowRoofMaterials(string kit)
        {
            var allowed = new[] { ModelImport.PaletteMaterialPath, ModelImport.RoofMaterialPath("MogulRoofSlate") };
            foreach (var part in TowLiftPrefabBuilder.Parts)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(TowLiftPrefabBuilder.ModelPath(kit, part));
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var material in renderer.sharedMaterials)
                    {
                        CollectionAssert.Contains(allowed, AssetDatabase.GetAssetPath(material), $"{part}: {material?.name}");
                    }
                }
            }

            var roof = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.RoofMaterialPath("MogulRoofSlate"));
            Assert.AreEqual("Mogul/SnowLit", roof.shader.name, "hut roofs collect snow");
            var station = AssetDatabase.LoadAssetAtPath<GameObject>(TowLiftPrefabBuilder.ModelPath(kit, "BaseStation"));
            Assert.IsTrue(station.GetComponentsInChildren<Renderer>().Any(r => r.sharedMaterials.Contains(roof)), "the hut roof uses it");
        }

        [Test]
        public void PrefabSet_HasEveryKitMesh()
        {
            var set = AssetDatabase.LoadAssetAtPath<TowLiftPrefabSet>(TowLiftPrefabBuilder.SetPath);
            Assert.IsNotNull(set);
            Assert.IsNotNull(set.Palette);
            Assert.AreEqual("Mogul/Cable", set.Cable.shader.name);
            foreach (var type in TowLiftCatalogue.All)
            {
                var kit = set.Get(type.Id);
                Assert.IsNotNull(kit, type.Id);
                Assert.IsNotNull(kit.BaseStation);
                Assert.IsNotNull(kit.TopStation);
                Assert.IsNotNull(kit.Bullwheel);
                foreach (var meshes in new[] { kit.PoleFoundation, kit.PoleMast, kit.PoleHead, kit.CarrierHead, kit.CarrierRod, kit.CarrierEnd, kit.CarrierEmpty })
                {
                    Assert.AreEqual(TowLiftPrefabSet.LodCount, meshes.Length);
                    Assert.IsTrue(meshes.All(m => m != null), type.Id);
                }
            }
        }

        [Test]
        public void ModelsAndBlendFiles_AreStoredInLfs()
        {
            var attributes = File.ReadAllLines(Path.Combine(ProjectPaths.Repository, ".gitattributes"));
            foreach (var pattern in new[] { "*.fbx", "*.blend" })
            {
                Assert.IsTrue(attributes.Any(l => l.StartsWith(pattern + " ") && l.Contains("filter=lfs")), pattern);
            }

            Assert.IsTrue(File.Exists(Path.Combine(ProjectPaths.Repository, "art", "blender", "lifts", "tow", "tow_lifts.blend")));
        }
    }
}
