using System.IO;
using System.Linq;
using Mogul.Editor.Lifts;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Simulation.Lifts.Chair;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The chairlift exports and <see cref="ChairLiftModelInfo"/> (chair task 4.7): every part per type, bullwheel =
    /// gauge, head sheaves at ±gauge/2, sitting points, triangle caps per part and LOD, allowed materials, LFS.
    /// </summary>
    public sealed class ChairLiftKitTests
    {
        private static ChairLiftModelInfo Info => AssetDatabase.LoadAssetAtPath<ChairLiftModelInfo>(ChairLiftPrefabBuilder.InfoPath);

        private static int Tris(Mesh m) => (int)Enumerable.Range(0, m.subMeshCount).Sum(s => (long)m.GetIndexCount(s)) / 3;

        private static float Gauge(string kit) => ChairLiftCatalogue.Get(ChairLiftPrefabBuilder.Types.Single(t => t.Kit == kit).TypeId).Gauge;

        [Test]
        public void EveryPart_Exists_ForEveryType()
        {
            Assert.IsNotNull(Info, ChairLiftPrefabBuilder.InfoPath);
            Assert.AreEqual(3, Info.Kits.Length);
            foreach (var (typeId, kit) in ChairLiftPrefabBuilder.Types)
            {
                var k = Info.Get(typeId);
                Assert.IsNotNull(k.BaseStation, kit);
                Assert.IsNotNull(k.TopStation, kit);
                Assert.IsNotNull(k.Bullwheel, kit);
                foreach (var lods in new[] { k.HeadSupport, k.HeadCompression, k.ChairBarUp, k.ChairBarDown })
                {
                    Assert.AreEqual(ChairLiftModelInfo.LodCount, lods.Length);
                    Assert.IsTrue(lods.All(m => m != null), kit);
                }

                foreach (var part in ChairLiftPrefabBuilder.TypeParts)
                {
                    Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(ChairLiftPrefabBuilder.ModelPath(kit, part)), part);
                }
            }

            Assert.IsTrue(Info.TowerFoundation.All(m => m != null) && Info.TowerMastSegment.All(m => m != null));
            Assert.IsNotNull(Info.Palette);
            Assert.IsNotNull(Info.Cable);
        }

        [Test]
        public void Bullwheel_IsTheGauge_AndHeadSheaves_SitAtHalfTheGauge()
        {
            foreach (var (typeId, kit) in ChairLiftPrefabBuilder.Types)
            {
                var gauge = Gauge(kit);
                var wheel = ChairLiftPrefabBuilder.LoadMesh(kit, "Bullwheel", 0);
                // The rim reaches 5 cm beyond the cable groove.
                Assert.AreEqual(gauge, wheel.bounds.size.x - 0.1f, 0.01f, $"{kit} bullwheel");
                Assert.AreEqual(gauge, wheel.bounds.size.z - 0.1f, 0.01f, $"{kit} bullwheel");
                Assert.AreEqual(ChairLiftCatalogue.StationCableHeight - 0.12f, wheel.bounds.min.y, 0.01f, "groove at the station cable height");

                foreach (var head in new[] { "TowerHead_Support", "TowerHead_Compression" })
                {
                    var mesh = ChairLiftPrefabBuilder.LoadMesh(kit, head, 0);
                    // Sheaves: the vertices 0.13-0.47 m from the cable point vertically, near x = ±gauge/2.
                    var sheaves = mesh.vertices.Where(v => Mathf.Abs(Mathf.Abs(v.x) - gauge / 2) < 0.08f && Mathf.Abs(v.z) < 0.99f && Mathf.Abs(v.y) < 0.41f).ToArray();
                    Assert.Greater(sheaves.Length, 0, $"{kit} {head}");
                    Assert.AreEqual(gauge / 2, sheaves.Average(v => Mathf.Abs(v.x)), 0.01f, $"{kit} {head} sheaves at ±gauge/2");
                    var above = head.EndsWith("Compression");
                    Assert.AreEqual(above, sheaves.Average(v => v.y) > 0f, $"{kit} {head}: sheaves {(above ? "above" : "under")} the cable");
                }
            }
        }

        [TestCase("Double", 2, 1.1f, 1.3f)]
        [TestCase("Triple", 3, 1.6f, 1.9f)]
        [TestCase("Quad", 4, 2.1f, 2.5f)]
        public void Chairs_HaveTheirSittingPointsAndSeatWidth(string kit, int seats, float min, float max)
        {
            var typeId = ChairLiftPrefabBuilder.Types.Single(t => t.Kit == kit).TypeId;
            var k = Info.Get(typeId);
            Assert.AreEqual(seats, k.SittingPoints.Length);
            foreach (var p in k.SittingPoints)
            {
                Assert.AreEqual(-2.7f, p.y, 0.01f, "on the seat, 2.7 m under the grip");
            }

            Assert.That(k.SeatWidth, Is.InRange(min, max));
            var place = k.SeatWidth / seats;
            var ordered = k.SittingPoints.OrderBy(p => p.x).ToArray();
            for (var i = 1; i < ordered.Length; i++)
            {
                Assert.AreEqual(place, ordered[i].x - ordered[i - 1].x, 0.05f, "one in the middle of each place");
            }

            Assert.GreaterOrEqual(Gauge(kit) - k.SeatWidth, 1.5f, "passing chairs at least 1.5 m apart");
            Assert.AreEqual(2.7f, Info.GripToSeat, 1e-4f);
        }

        [Test]
        public void TriangleCaps_PerPartAndLod()
        {
            var chairCaps = new System.Collections.Generic.Dictionary<string, int> { ["Double"] = 220, ["Triple"] = 260, ["Quad"] = 300 };
            foreach (var (_, kit) in ChairLiftPrefabBuilder.Types)
            {
                var wheel = Tris(ChairLiftPrefabBuilder.LoadMesh(kit, "Bullwheel", 0));
                foreach (var station in new[] { "BaseStation", "TopStation" })
                {
                    Assert.LessOrEqual(Tris(ChairLiftPrefabBuilder.LoadMesh(kit, station, 0)) + wheel, 6000, $"{kit} {station}");
                }

                var tower20 = Tris(Info.TowerFoundation[0]) + (20 - ChairLiftModelInfo.HeadOffset) * Tris(Info.TowerMastSegment[0])
                              + Tris(ChairLiftPrefabBuilder.LoadMesh(kit, "TowerHead_Support", 0));
                Assert.LessOrEqual(tower20, 900, $"{kit} 20 m tower");
                foreach (var chair in new[] { "Chair_BarUp", "Chair_BarDown" })
                {
                    Assert.LessOrEqual(Tris(ChairLiftPrefabBuilder.LoadMesh(kit, chair, 0)), chairCaps[kit], $"{kit} {chair}");
                }

                foreach (var part in ChairLiftPrefabBuilder.TypeParts)
                {
                    var lod0 = Tris(ChairLiftPrefabBuilder.LoadMesh(kit, part, 0));
                    var lod1 = Tris(ChairLiftPrefabBuilder.LoadMesh(kit, part, 1));
                    Assert.LessOrEqual(lod1, 0.3f * lod0, $"{kit} {part} LOD1");
                }
            }
        }

        [Test]
        public void Models_UseOnlyPaletteAndRoofMaterials_AtScaleOne()
        {
            var parts = ChairLiftPrefabBuilder.Types.SelectMany(t => ChairLiftPrefabBuilder.TypeParts.Select(p => (t.Kit, p)))
                .Concat(ChairLiftPrefabBuilder.SharedParts.Select(p => ((string)null, p)));
            foreach (var (kit, part) in parts)
            {
                var path = ChairLiftPrefabBuilder.ModelPath(kit, part);
                Assert.AreEqual(1f, ((ModelImporter)AssetImporter.GetAtPath(path)).globalScale, path);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        Assert.IsTrue(m.name == "MogulPalette" || m.name == "MogulRoofSlate", $"{r.name}: {m.name}");
                    }
                }
            }
        }

        [Test]
        public void FbxAndBlend_AreStoredInLfs()
        {
            var attributes = File.ReadAllText(Path.Combine(ProjectPaths.Repository, ".gitattributes"));
            StringAssert.Contains("*.fbx   filter=lfs", attributes);
            StringAssert.Contains("*.blend filter=lfs", attributes);
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPaths.Repository, "art", "blender", "lifts", "chair", "chair_lifts.blend")));
        }
    }
}
