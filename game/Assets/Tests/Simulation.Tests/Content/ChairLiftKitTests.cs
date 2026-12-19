using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Editor.Import;
using Mogul.Editor.Lifts;
using Mogul.Presentation.Lifts;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The chairlift exports, prefabs and <see cref="ChairLiftModelInfo"/> (chair task 4.7; detail level
    /// game-art-detail-chair-lifts 6.1): every part per type, bullwheel = gauge, head sheaves at ±gauge/2, seat height,
    /// sitting points and passing gap, budgets per part and LOD with the snow caps and signs, only the shared detail
    /// materials, both UV sets and the AO colour, nothing lit, Heavy snow only at Heavy, LFS.
    /// </summary>
    public sealed class ChairLiftKitTests
    {
        private static ChairLiftModelInfo Info => AssetDatabase.LoadAssetAtPath<ChairLiftModelInfo>(ChairLiftPrefabBuilder.InfoPath);

        private static int Tris(Mesh m) => (int)Enumerable.Range(0, m.subMeshCount).Sum(s => (long)m.GetIndexCount(s)) / 3;

        private static float Gauge(string kit) => ChairLiftCatalogue.Get(ChairLiftPrefabBuilder.Types.Single(t => t.Kit == kit).TypeId).Gauge;

        private static readonly string[] Stations = { "BaseStation", "TopStation" };

        /// <summary>Every mesh of a part at a LOD: the body plus, on stations, the snow cap and the sign.</summary>
        private static Mesh[] Meshes(string kit, string part, int lod) =>
            AssetDatabase.LoadAllAssetsAtPath(ChairLiftPrefabBuilder.ModelPath(kit, part)).OfType<Mesh>()
                .Where(m => m.name.EndsWith($"_LOD{lod}")).ToArray();

        private static int Tris(string kit, string part, int lod) => Meshes(kit, part, lod).Sum(Tris);

        private static IEnumerable<(string Kit, string Part)> AllParts =>
            ChairLiftPrefabBuilder.Types.SelectMany(t => ChairLiftPrefabBuilder.TypeParts.Select(p => (t.Kit, p)))
                .Concat(ChairLiftPrefabBuilder.SharedParts.Select(p => ((string)null, p)));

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
            Assert.IsTrue(Info.TowerLadder.Length == ChairLiftModelInfo.LodCount && Info.TowerLadder.All(m => m != null), "Tower_Ladder");
            Assert.AreEqual(ModelImport.DetailMaterialPath, AssetDatabase.GetAssetPath(Info.Palette), "towers and chairs draw with the palette detail material");
            Assert.IsTrue(Info.Palette.enableInstancing, "chairs stay instanced");
            Assert.IsNotNull(Info.Cable);
        }

        [Test]
        public void Bullwheel_IsTheGauge_AndHeadSheaves_SitAtHalfTheGauge()
        {
            foreach (var (_, kit) in ChairLiftPrefabBuilder.Types)
            {
                var gauge = Gauge(kit);
                var wheel = ChairLiftPrefabBuilder.LoadMesh(kit, "Bullwheel", 0);
                // The rim reaches 5 cm beyond the cable groove; the rim's lowest edge is 12 cm under the groove.
                Assert.AreEqual(gauge, wheel.bounds.size.x - 0.1f, 0.01f, $"{kit} bullwheel");
                Assert.AreEqual(gauge, wheel.bounds.size.z - 0.1f, 0.01f, $"{kit} bullwheel");
                var rim = wheel.vertices.Where(v => new Vector2(v.x, v.z).magnitude > gauge / 2 - 0.1f).ToArray();
                Assert.AreEqual(ChairLiftCatalogue.StationCableHeight - 0.12f, rim.Min(v => v.y), 0.01f, "groove at the station cable height");

                foreach (var head in new[] { "TowerHead_Support", "TowerHead_Compression" })
                {
                    var mesh = ChairLiftPrefabBuilder.LoadMesh(kit, head, 0);
                    // Sheaves: the vertices within 0.41 m of the cable point vertically, near x = ±gauge/2.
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

        [TestCase("Double")]
        [TestCase("Triple")]
        [TestCase("Quad")]
        public void Seat_PassesHalfAMetreAboveTheLoadingAreaAndTheUnloadingEdge(string kit)
        {
            var r = Gauge(kit) / 2;
            var seat = ChairLiftCatalogue.StationCableHeight - ChairLiftCatalogue.GripToSeat;
            var loading = ChairLiftPrefabBuilder.LoadMesh(kit, "BaseStation", 0).vertices
                .Where(v => Mathf.Abs(v.x - r) < 1.3f && Mathf.Abs(v.z - 3f) < 0.5f && v.y < 0.3f).Max(v => v.y);
            Assert.That(seat - loading, Is.InRange(0.45f, 0.55f), "seat above the loading area at the load line");
            var edge = ChairLiftPrefabBuilder.LoadMesh(kit, "TopStation", 0).vertices
                .Where(v => Mathf.Abs(v.x - r) < 1f && Mathf.Abs(v.z + 4f) < 0.08f && v.y < 0.5f).Max(v => v.y);
            Assert.That(seat - edge, Is.InRange(0.45f, 0.55f), "seat above the unloading ramp's top edge");
        }

        [Test]
        public void TriangleCaps_PerPartAndLod()
        {
            var chairCaps = new Dictionary<string, int> { ["Double"] = 450, ["Triple"] = 520, ["Quad"] = 600 };
            foreach (var (_, kit) in ChairLiftPrefabBuilder.Types)
            {
                var wheel0 = Tris(kit, "Bullwheel", 0);
                var wheel1 = Tris(kit, "Bullwheel", 1);
                foreach (var station in Stations)
                {
                    var lod0 = Tris(kit, station, 0) + wheel0;
                    Assert.LessOrEqual(lod0, 12000, $"{kit} {station} with its wheel, snow and sign");
                    Assert.LessOrEqual(Tris(kit, station, 1) + wheel1, 0.3f * lod0, $"{kit} {station} LOD1");
                }

                foreach (var head in new[] { "TowerHead_Support", "TowerHead_Compression" })
                {
                    var segments = 20 - ChairLiftModelInfo.HeadOffset;
                    var tower20 = Tris(Info.TowerFoundation[0]) + segments * (Tris(Info.TowerMastSegment[0]) + Tris(Info.TowerLadder[0]))
                                  + Tris(ChairLiftPrefabBuilder.LoadMesh(kit, head, 0));
                    var tower20Lod1 = Tris(Info.TowerFoundation[1]) + segments * Tris(Info.TowerMastSegment[1])
                                      + Tris(ChairLiftPrefabBuilder.LoadMesh(kit, head, 1));
                    Assert.LessOrEqual(tower20, 1400, $"{kit} 20 m tower ({head})");
                    Assert.LessOrEqual(tower20Lod1, 0.3f * tower20, $"{kit} 20 m tower ({head}) LOD1");
                }

                foreach (var part in new[] { "TowerHead_Support", "TowerHead_Compression", "Chair_BarUp", "Chair_BarDown" })
                {
                    var lod0 = Tris(ChairLiftPrefabBuilder.LoadMesh(kit, part, 0));
                    Assert.LessOrEqual(Tris(ChairLiftPrefabBuilder.LoadMesh(kit, part, 1)), 0.3f * lod0, $"{kit} {part} LOD1");
                    if (part.StartsWith("Chair"))
                    {
                        Assert.LessOrEqual(lod0, chairCaps[kit], $"{kit} {part}");
                    }
                }
            }
        }

        [Test]
        public void Models_UseOnlyTheSharedDetailAndSnowRoofMaterials_AtScaleOne()
        {
            var allowed = new[] { ModelImport.DetailMaterialPath }
                .Concat(((BuildingSnowLevel[])System.Enum.GetValues(typeof(BuildingSnowLevel))).Select(BuildingContent.RoofDetailMaterialPath)).ToArray();
            foreach (var (kit, part) in AllParts)
            {
                var path = ChairLiftPrefabBuilder.ModelPath(kit, part);
                Assert.AreEqual(1f, ((ModelImporter)AssetImporter.GetAtPath(path)).globalScale, path);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        CollectionAssert.Contains(allowed, AssetDatabase.GetAssetPath(m), $"{r.name}: {m?.name}");
                    }
                }
            }

            var roof = AssetDatabase.LoadAssetAtPath<Material>(BuildingContent.RoofDetailMaterialPath(BuildingSnowLevel.Moderate));
            foreach (var (_, kit) in ChairLiftPrefabBuilder.Types)
            {
                foreach (var station in Stations)
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(ChairLiftPrefabBuilder.ModelPath(kit, station));
                    Assert.IsTrue(model.GetComponentsInChildren<Renderer>().Any(r => r.sharedMaterials.Contains(roof)), $"{kit} {station}: the roofs collect snow");
                }
            }
        }

        [Test]
        public void EveryMesh_KeepsBothUvSetsTheAoColour_AndNothingIsLit()
        {
            foreach (var (kit, part) in AllParts)
            {
                foreach (var mesh in Meshes(kit, part, 0).Concat(Meshes(kit, part, 1)))
                {
                    Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), $"{mesh.name}: Detail UV");
                    Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), $"{mesh.name}: AO colour");
                    var night = new List<Vector2>();
                    mesh.GetUVs(2, night);
                    Assert.IsTrue(night.All(n => n.x == 0f), $"{mesh.name}: no lit window or lamp (seed 0)");
                }
            }

            foreach (var (_, kit) in ChairLiftPrefabBuilder.Types)
            {
                foreach (var station in Stations)
                {
                    var body = ChairLiftPrefabBuilder.LoadMesh(kit, station, 0);
                    Assert.IsTrue(body.colors32.Any(c => c.r < 250), $"{kit} {station}: the AO is baked");
                    var sign = Meshes(kit, station, 0).Single(m => m.name.Contains(TowLiftPrefabBuilder.SignMarker));
                    var glyphs = sign.uv.Select(LiftSignGlyphs.GlyphAt).Distinct().OrderBy(g => g).ToArray();
                    CollectionAssert.AreEqual(new[] { LiftSignGlyphs.TensSlot, LiftSignGlyphs.OnesSlot }.OrderBy(g => g), glyphs, $"{kit} {station}: the lift sign's digits");
                }
            }
        }

        [Test]
        public void Ladder_RungsAreAThirdOfAMetreApart()
        {
            var ladder = Info.TowerLadder[0];
            Assert.AreEqual(1f, ladder.bounds.size.y, 0.01f, "a 1 m piece");
            Assert.AreEqual(0.45f, ladder.bounds.size.x, 0.02f, "rails 0.4 m apart, 5 cm wide");
            // The rung quads end at x = ±0.2 (the rails' centre lines); the rails' edges are at ±0.175 and ±0.225.
            var rungs = ladder.vertices.Where(v => Mathf.Abs(Mathf.Abs(v.x) - 0.2f) < 0.005f).Select(v => Mathf.Round(v.y * 100f) / 100f)
                .Distinct().OrderBy(y => y).ToArray();
            Assert.AreEqual(6, rungs.Length, "three rungs");
            Assert.AreEqual(1f / 3f, rungs[2] - rungs[0], 0.03f, "rung spacing");
        }

        [Test]
        public void Stations_ShowTheHeavySnowDecorationOnlyAtHeavy()
        {
            foreach (var (_, kit) in ChairLiftPrefabBuilder.Types)
            {
                foreach (var station in Stations)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChairLiftPrefabBuilder.PrefabPath(kit, station));
                    var instance = Object.Instantiate(prefab);
                    try
                    {
                        var view = instance.GetComponent<LiftStationSnowView>();
                        Assert.IsNotNull(view, station);
                        Assert.AreEqual(2, view.HeavyCaps.Length, $"{kit} {station}: a cap per LOD");
                        Assert.IsTrue(view.HeavyCaps.All(c => !c.activeSelf), $"{kit} {station}: no cap at Moderate");
                        view.SetSnowLevelOverride(BuildingSnowLevel.Heavy);
                        Assert.IsTrue(view.HeavyCaps.All(c => c.activeSelf), $"{kit} {station}: the cap at Heavy");
                        view.SetSnowLevelOverride(BuildingSnowLevel.Light);
                        Assert.IsTrue(view.HeavyCaps.All(c => !c.activeSelf), $"{kit} {station}: no cap at Light");
                    }
                    finally
                    {
                        Object.DestroyImmediate(instance);
                    }
                }
            }

            foreach (var (kit, part) in AllParts.Where(p => !Stations.Contains(p.Part)))
            {
                Assert.IsFalse(Meshes(kit, part, 0).Any(m => m.name.Contains(TowLiftPrefabBuilder.SnowCapMarker)), $"{part}: no snow on towers and chairs");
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
