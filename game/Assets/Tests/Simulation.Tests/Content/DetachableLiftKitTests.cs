using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Editor.Import;
using Mogul.Editor.Lifts;
using Mogul.Presentation.Lifts;
using Mogul.Presentation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The detachable chairlift exports and <see cref="DetachableLiftModelInfo"/> (detachable task 4.7,
    /// game-art-detail-detachable-lifts 5.1): every part and
    /// pose per type, bullwheel = gauge, rail on the cable line at attach/detach, head sheaves at ±gauge/2, sitting
    /// points, cover submesh, triangle caps per part and LOD (design D8), detail, roof and cover materials, both UV sets
    /// and the AO colour, nothing lit, rung spacing, Heavy snow only at Heavy, LFS.
    /// </summary>
    public sealed class DetachableLiftKitTests
    {
        private static DetachableLiftModelInfo Info => AssetDatabase.LoadAssetAtPath<DetachableLiftModelInfo>(DetachableLiftPrefabBuilder.InfoPath);

        private static int Tris(Mesh m) => (int)Enumerable.Range(0, m.subMeshCount).Sum(s => (long)m.GetIndexCount(s)) / 3;

        private static string TypeId(string kit) => DetachableLiftPrefabBuilder.Types.Single(t => t.Kit == kit).TypeId;

        private static float Gauge(string kit) => DetachableLiftCatalogue.Get(TypeId(kit)).Gauge;

        private static Mesh Load(string kit, string part, int lod = 0) => DetachableLiftPrefabBuilder.LoadMesh(kit, part, lod);

        [Test]
        public void EveryPartAndPose_Exists_ForEveryType()
        {
            Assert.IsNotNull(Info, DetachableLiftPrefabBuilder.InfoPath);
            Assert.AreEqual(3, Info.Kits.Length);
            foreach (var (typeId, kit) in DetachableLiftPrefabBuilder.Types)
            {
                var k = Info.Get(typeId);
                Assert.IsNotNull(k.BaseTerminal, kit);
                Assert.IsNotNull(k.TopTerminal, kit);
                Assert.IsNotNull(k.Bullwheel, kit);
                Assert.AreEqual(DetachableLiftModelInfo.PoseCount * DetachableLiftModelInfo.LodCount, k.Chairs.Length);
                Assert.IsTrue(k.Chairs.All(m => m != null), kit);
                foreach (var lods in new[] { k.HeadSupport, k.HeadCompression })
                {
                    Assert.AreEqual(DetachableLiftModelInfo.LodCount, lods.Length);
                    Assert.IsTrue(lods.All(m => m != null), kit);
                }

                for (var p = 0; p < DetachableLiftModelInfo.PoseCount; p++)
                {
                    var pose = (DetachableChairPose)p;
                    Assert.AreEqual($"Detachable_{kit}_{DetachableLiftPrefabBuilder.ChairParts[p]}_LOD0", k.Chair(pose, 0).name, pose.ToString());
                }

                foreach (var part in DetachableLiftPrefabBuilder.TypeParts)
                {
                    Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(DetachableLiftPrefabBuilder.ModelPath(kit, part)), part);
                }
            }

            Assert.IsTrue(Info.TowerFoundation.All(m => m != null) && Info.TowerMastSegment.All(m => m != null));
            Assert.IsNotNull(Info.Palette);
            Assert.IsNotNull(Info.Cable);
            Assert.IsNotNull(Info.Cover);
        }

        [Test]
        public void Bullwheel_IsTheGauge_RailMeetsTheCableLine_AndHeadSheaves_SitAtHalfTheGauge()
        {
            foreach (var (_, kit) in DetachableLiftPrefabBuilder.Types)
            {
                var gauge = Gauge(kit);
                var wheel = Load(kit, "Bullwheel");
                // The rim reaches 5 cm beyond the cable groove.
                Assert.AreEqual(gauge, wheel.bounds.size.x - 0.1f, 0.01f, $"{kit} bullwheel");
                Assert.AreEqual(gauge, wheel.bounds.size.z - 0.1f, 0.01f, $"{kit} bullwheel");
                Assert.AreEqual(DetachableLiftCatalogue.StationCableHeight - 0.12f, wheel.bounds.min.y, 0.01f, "groove at the station cable height");

                foreach (var terminal in new[] { "BaseTerminal", "TopTerminal" })
                {
                    // The guide rail (0.45 m above the cable) at the attach/detach point 16 m out, on both sides.
                    var rail = Load(kit, terminal).vertices
                        .Where(v => Mathf.Abs(v.y - (DetachableLiftCatalogue.StationCableHeight + 0.45f)) < 0.12f && Mathf.Abs(Mathf.Abs(v.z) - 16f) < 0.01f)
                        .ToArray();
                    foreach (var side in new[] { -1f, 1f })
                    {
                        var xs = rail.Where(v => v.x * side > 0f).Select(v => v.x).ToArray();
                        Assert.Greater(xs.Length, 0, $"{kit} {terminal}");
                        Assert.AreEqual(side * gauge / 2, (xs.Min() + xs.Max()) / 2, 0.01f, $"{kit} {terminal} rail over the cable line");
                    }
                }

                foreach (var head in new[] { "TowerHead_Support", "TowerHead_Compression" })
                {
                    var mesh = Load(kit, head);
                    var sheaves = mesh.vertices.Where(v => Mathf.Abs(Mathf.Abs(v.x) - gauge / 2) < 0.08f && Mathf.Abs(v.z) < 1.4f && Mathf.Abs(v.y) < 0.45f && Mathf.Abs(v.y) > 0.0f).ToArray();
                    Assert.Greater(sheaves.Length, 0, $"{kit} {head}");
                    Assert.AreEqual(gauge / 2, sheaves.Average(v => Mathf.Abs(v.x)), 0.01f, $"{kit} {head} sheaves at ±gauge/2");
                    var above = head.EndsWith("Compression");
                    Assert.AreEqual(above, sheaves.Average(v => v.y) > 0f, $"{kit} {head}: sheaves {(above ? "above" : "under")} the cable");
                }
            }
        }

        [TestCase("Quad", 4, 2.2f, 2.5f)]
        [TestCase("Six", 6, 3.2f, 3.6f)]
        [TestCase("Eight", 8, 4.3f, 4.8f)]
        public void Chairs_HaveTheirSittingPoints_SeatWidth_AndCoverSubmesh(string kit, int seats, float min, float max)
        {
            var k = Info.Get(TypeId(kit));
            Assert.AreEqual(seats, k.SittingPoints.Length);
            foreach (var p in k.SittingPoints)
            {
                Assert.AreEqual(-DetachableLiftCatalogue.GripToSeat, p.y, 0.01f, "on the seat, 2.9 m under the grip");
            }

            Assert.That(k.SeatWidth, Is.InRange(min, max));
            var place = k.SeatWidth / seats;
            var ordered = k.SittingPoints.OrderBy(p => p.x).ToArray();
            for (var i = 1; i < ordered.Length; i++)
            {
                Assert.AreEqual(place, ordered[i].x - ordered[i - 1].x, 0.05f, "one in the middle of each place");
            }

            Assert.AreEqual(DetachableLiftCatalogue.GripToSeat, Info.GripToSeat, 1e-4f);
            Assert.AreEqual(1, k.CoverSubmesh);
            for (var p = 0; p < DetachableLiftModelInfo.PoseCount; p++)
            {
                var pose = (DetachableChairPose)p;
                for (var lod = 0; lod < DetachableLiftModelInfo.LodCount; lod++)
                {
                    var mesh = k.Chair(pose, lod);
                    Assert.AreEqual(DetachableLiftModelInfo.Kit.HasCover(pose) ? 2 : 1, mesh.subMeshCount, $"{pose} LOD{lod}");
                }

                if (DetachableLiftModelInfo.Kit.HasCover(pose))
                {
                    // Covered chairs pass each other at least 1.5 m apart: the gauge minus the cover's width.
                    var cover = k.Chair(pose, 0);
                    var verts = cover.vertices;
                    var xs = cover.GetIndices(k.CoverSubmesh).Select(i => verts[i].x).ToArray();
                    Assert.GreaterOrEqual(Gauge(kit) - (xs.Max() - xs.Min()), 1.5f, $"{kit} {pose}");
                }
            }
        }

        /// <summary>Every mesh of a part at a LOD: the body plus, on terminals, the snow cap and the sign.</summary>
        private static Mesh[] Meshes(string kit, string part, int lod) =>
            AssetDatabase.LoadAllAssetsAtPath(DetachableLiftPrefabBuilder.ModelPath(kit, part)).OfType<Mesh>()
                .Where(m => m.name.EndsWith($"_LOD{lod}")).ToArray();

        private static int Tris(string kit, string part, int lod) => Meshes(kit, part, lod).Sum(Tris);

        private static readonly string[] Terminals = { "BaseTerminal", "TopTerminal" };

        private static IEnumerable<(string Kit, string Part)> AllParts =>
            DetachableLiftPrefabBuilder.Types.SelectMany(t => DetachableLiftPrefabBuilder.TypeParts.Select(p => (t.Kit, p)))
                .Concat(DetachableLiftPrefabBuilder.SharedParts.Select(p => ((string)null, p)));

        [Test]
        public void TriangleCaps_PerPartAndLod()
        {
            // game-art-detail-detachable-lifts design D8 (look-and-feel §5): terminal 18,000 with its wheel, snow and
            // sign; 25 m tower 1,800 with head and foundation; chairs by seats, open and covered; LOD1 30 %.
            var open = new Dictionary<string, int> { ["Quad"] = 600, ["Six"] = 700, ["Eight"] = 800 };
            var covered = new Dictionary<string, int> { ["Quad"] = 800, ["Six"] = 900, ["Eight"] = 1000 };
            foreach (var (typeId, kit) in DetachableLiftPrefabBuilder.Types)
            {
                var wheel0 = Tris(kit, "Bullwheel", 0);
                var wheel1 = Tris(kit, "Bullwheel", 1);
                foreach (var terminal in Terminals)
                {
                    var lod0 = Tris(kit, terminal, 0) + wheel0;
                    Assert.LessOrEqual(lod0, 18000, $"{kit} {terminal} with its wheel, snow and sign");
                    Assert.LessOrEqual(Tris(kit, terminal, 1) + wheel1, 0.3f * lod0, $"{kit} {terminal} LOD1");
                }

                foreach (var head in new[] { "TowerHead_Support", "TowerHead_Compression" })
                {
                    var segments = 25 - DetachableLiftModelInfo.HeadOffset;
                    var tower25 = Tris(Info.TowerFoundation[0]) + segments * Tris(Info.TowerMastSegment[0]) + Tris(Load(kit, head));
                    var tower25Lod1 = Tris(Info.TowerFoundation[1]) + segments * Tris(Info.TowerMastSegment[1]) + Tris(Load(kit, head, 1));
                    Assert.LessOrEqual(tower25, 1800, $"{kit} 25 m tower ({head})");
                    Assert.LessOrEqual(tower25Lod1, 0.3f * tower25, $"{kit} 25 m tower ({head}) LOD1");
                }

                var k = Info.Get(typeId);
                for (var p = 0; p < DetachableLiftModelInfo.PoseCount; p++)
                {
                    var pose = (DetachableChairPose)p;
                    var cap = DetachableLiftModelInfo.Kit.HasCover(pose) ? covered[kit] : open[kit];
                    Assert.LessOrEqual(Tris(k.Chair(pose, 0)), cap, $"{kit} {pose}");
                }

                foreach (var part in DetachableLiftPrefabBuilder.TypeParts)
                {
                    Assert.LessOrEqual(Tris(Load(kit, part, 1)), 0.3f * Tris(Load(kit, part, 0)), $"{kit} {part} LOD1");
                }
            }

            Assert.LessOrEqual(Tris(Info.TowerMastSegment[1]), 0.3f * Tris(Info.TowerMastSegment[0]), "mast LOD1");
        }

        [Test]
        public void Models_UseOnlyTheDetailRoofAndCoverMaterials_AtScaleOne()
        {
            var allowed = new[] { ModelImport.DetailMaterialPath, ModelImport.ChairCoverMaterialPath }
                .Concat(((BuildingSnowLevel[])System.Enum.GetValues(typeof(BuildingSnowLevel))).Select(BuildingContent.RoofDetailMaterialPath)).ToArray();
            foreach (var (kit, part) in AllParts)
            {
                var path = DetachableLiftPrefabBuilder.ModelPath(kit, part);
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
            foreach (var (_, kit) in DetachableLiftPrefabBuilder.Types)
            {
                foreach (var terminal in Terminals)
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(DetachableLiftPrefabBuilder.ModelPath(kit, terminal));
                    Assert.IsTrue(model.GetComponentsInChildren<Renderer>().Any(r => r.sharedMaterials.Contains(roof)), $"{kit} {terminal}: the roofs collect snow");
                }
            }

            var cover = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.ChairCoverMaterialPath);
            Assert.AreSame(cover, Info.Cover);
            Assert.AreEqual(ModelImport.DetailMaterialPath, AssetDatabase.GetAssetPath(Info.Palette), "towers and chairs draw with the palette detail material");
            Assert.IsTrue(Info.Palette.enableInstancing, "chairs are drawn instanced");
            Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.Transparent, cover.renderQueue, "transparent queue");
            Assert.IsFalse(cover.GetShaderPassEnabled("ShadowCaster"), "covers cast no shadows");
            Assert.Less(cover.GetColor("_BaseColor").maxColorComponent, 0.5f, "smoked, not orange (design D6)");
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

            foreach (var (_, kit) in DetachableLiftPrefabBuilder.Types)
            {
                foreach (var part in Terminals.Concat(DetachableLiftPrefabBuilder.ChairParts))
                {
                    Assert.IsTrue(Load(kit, part).colors32.Any(c => c.r < 250), $"{kit} {part}: the AO is baked");
                }

                foreach (var terminal in Terminals)
                {
                    var sign = Meshes(kit, terminal, 0).Single(m => m.name.Contains(TowLiftPrefabBuilder.SignMarker));
                    var glyphs = sign.uv.Select(LiftSignGlyphs.GlyphAt).Distinct().OrderBy(g => g).ToArray();
                    CollectionAssert.AreEqual(new[] { LiftSignGlyphs.TensSlot, LiftSignGlyphs.OnesSlot }.OrderBy(g => g), glyphs, $"{kit} {terminal}: the lift sign's digits");
                }
            }
        }

        [Test]
        public void MastSegment_RungsAreAThirdOfAMetreApart()
        {
            var mast = Info.TowerMastSegment[0];
            Assert.AreEqual(1f, mast.bounds.size.y, 0.01f, "a 1 m piece, stacked unscaled from 6 to 25 m");
            // The rung quads end at x = ±0.2 (the ladder rails' centre lines), in front of the mast face (-Z).
            var rungs = mast.vertices.Where(v => Mathf.Abs(Mathf.Abs(v.x) - 0.2f) < 0.005f && v.z < -0.45f)
                .Select(v => Mathf.Round(v.y * 100f) / 100f).Distinct().OrderBy(y => y).ToArray();
            Assert.AreEqual(6, rungs.Length, "three rungs");
            Assert.AreEqual(1f / 3f, rungs[2] - rungs[0], 0.03f, "rung spacing");
        }

        [Test]
        public void Terminals_ShowTheHeavySnowDecorationOnlyAtHeavy()
        {
            foreach (var (_, kit) in DetachableLiftPrefabBuilder.Types)
            {
                foreach (var terminal in Terminals)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DetachableLiftPrefabBuilder.PrefabPath(kit, terminal));
                    var instance = Object.Instantiate(prefab);
                    try
                    {
                        var view = instance.GetComponent<LiftStationSnowView>();
                        Assert.IsNotNull(view, terminal);
                        Assert.AreEqual(2, view.HeavyCaps.Length, $"{kit} {terminal}: a cap per LOD");
                        Assert.IsTrue(view.HeavyCaps.All(c => !c.activeSelf), $"{kit} {terminal}: no cap at Moderate");
                        view.SetSnowLevelOverride(BuildingSnowLevel.Heavy);
                        Assert.IsTrue(view.HeavyCaps.All(c => c.activeSelf), $"{kit} {terminal}: the cap at Heavy");
                        view.SetSnowLevelOverride(BuildingSnowLevel.Light);
                        Assert.IsTrue(view.HeavyCaps.All(c => !c.activeSelf), $"{kit} {terminal}: no cap at Light");
                    }
                    finally
                    {
                        Object.DestroyImmediate(instance);
                    }
                }
            }

            foreach (var (kit, part) in AllParts.Where(p => !Terminals.Contains(p.Part)))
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
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPaths.Repository, "art", "blender", "lifts", "detachable", "detachable_lifts.blend")));
        }
    }
}
