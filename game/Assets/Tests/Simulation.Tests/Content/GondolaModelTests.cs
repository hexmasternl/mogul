using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Editor.Lifts;
using Mogul.Presentation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Gondola;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The gondola exports, prefabs and <see cref="GondolaLiftModelInfo"/> (game-play-gondola-lift tasks 3.1–3.2,
    /// specs/gondola-models): every part per type, bullwheels as wide as the gauge, level platforms at the cabin floor,
    /// tower heads with their sheaves on the cable line, cabins with as many sitting points as seats, doors that open
    /// at least 0.9 m, cabins that pass at least 1.5 m apart, the six cabin colours as palette offsets, triangle budgets,
    /// shared materials only, LFS.
    /// </summary>
    public sealed class GondolaModelTests
    {
        private const float Eps = 0.01f;

        private static GondolaLiftModelInfo Info => AssetDatabase.LoadAssetAtPath<GondolaLiftModelInfo>(GondolaLiftPrefabBuilder.InfoPath);

        private static int Tris(Mesh m) => (int)Enumerable.Range(0, m.subMeshCount).Sum(s => (long)m.GetIndexCount(s)) / 3;

        private static GondolaLiftModelInfo.Kit Kit(string typeId)
        {
            Assert.IsNotNull(Info, GondolaLiftPrefabBuilder.InfoPath);
            var kit = Info.Get(typeId);
            Assert.IsNotNull(kit, typeId);
            return kit;
        }

        private static Mesh Lod(GameObject prefab, int lod) =>
            prefab.GetComponentsInChildren<MeshFilter>(true).First(f => f.name.EndsWith($"_LOD{lod}")).sharedMesh;

        private static Vector3[] SubmeshVertices(Mesh mesh, int submesh)
        {
            var v = mesh.vertices;
            return mesh.GetIndices(submesh).Distinct().Select(i => v[i]).ToArray();
        }

        [Test]
        public void EveryPart_Exists_ForBothTypes_WithTwoLods()
        {
            CollectionAssert.AreEqual(new[] { GondolaLiftCatalogue.Gondola8Id, GondolaLiftCatalogue.Gondola10Id }, Info.Kits.Select(k => k.TypeId).ToArray());
            foreach (var (typeId, kit) in GondolaLiftPrefabBuilder.Types)
            {
                foreach (var part in GondolaLiftPrefabBuilder.TypeParts)
                {
                    Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(GondolaLiftPrefabBuilder.ModelPath(kit, part)), $"{kit} {part} FBX");
                }

                var k = Kit(typeId);
                foreach (var prefab in new[] { k.BaseStation, k.TopStation, k.MidStation, k.Bullwheel })
                {
                    Assert.IsNotNull(prefab, typeId);
                    var lods = prefab.GetComponent<LODGroup>().GetLODs();
                    Assert.AreEqual(GondolaLiftModelInfo.LodCount, lods.Length, prefab.name);
                    Assert.IsTrue(lods.All(l => l.renderers.Length > 0 && l.renderers.All(r => r != null)), prefab.name);
                }

                foreach (var lods in new[] { k.HeadSupport, k.HeadCompression, k.CabinClosed, k.CabinOpen })
                {
                    Assert.AreEqual(GondolaLiftModelInfo.LodCount, lods.Length, typeId);
                    Assert.IsTrue(lods.All(m => m != null), typeId);
                }

                Assert.AreEqual(8, k.ParkingSlots.Length, $"{typeId}: spare cabins on the parking rail");
            }

            Assert.IsTrue(Info.TowerFoundation.All(m => m != null) && Info.TowerMastSegment.All(m => m != null), "shared tower pieces");
        }

        [Test]
        public void Bullwheel_IsAsWideAsTheGauge_AndPlatformsAreLevelWithTheCabinFloor()
        {
            foreach (var (typeId, _) in GondolaLiftPrefabBuilder.Types)
            {
                var k = Kit(typeId);
                var gauge = GondolaLiftCatalogue.Get(typeId).Gauge;
                var wheel = Lod(k.Bullwheel, 0);
                var groove = wheel.vertices.Where(v => Mathf.Abs(v.y - GondolaLiftCatalogue.StationCableHeight) < 0.13f)
                    .Max(v => new Vector2(v.x, v.z).magnitude) - 0.05f;
                Assert.AreEqual(gauge, 2f * groove, Eps, $"{typeId}: wheel groove across = gauge");

                // A cabin's floor passes at grip − 3.6 m = 1.0 m in every station; each has platform tops there.
                var floor = GondolaLiftCatalogue.StationCableHeight - GondolaLiftCatalogue.GripToFloor;
                var edge = gauge / 2f + k.CabinWidth / 2f;
                foreach (var station in new[] { k.BaseStation, k.TopStation, k.MidStation })
                {
                    var top = Lod(station, 0).vertices.Where(v => Mathf.Abs(v.x) > edge && Mathf.Abs(v.x) < edge + 0.2f && v.y > 0.5f && v.y < 1.5f).ToArray();
                    Assert.IsNotEmpty(top, $"{station.name}: platform edge beside the cabin path");
                    Assert.AreEqual(floor, top.Max(v => v.y), 0.05f, $"{station.name}: platform level with the cabin floor");
                }

                var cabinFloor = SubmeshVertices(k.CabinClosed[0], k.BodySubmesh).Min(v => v.y) + 0.12f;
                Assert.AreEqual(-GondolaLiftCatalogue.GripToFloor, cabinFloor, Eps, $"{typeId}: cabin floor 3.6 m under the grip");
            }
        }

        [Test]
        public void TowerHeads_PutTheSheavesOnTheCableLine_ForBothVariants()
        {
            foreach (var (typeId, _) in GondolaLiftPrefabBuilder.Types)
            {
                var k = Kit(typeId);
                var half = GondolaLiftCatalogue.Get(typeId).Gauge / 2f;
                foreach (var head in new[] { k.HeadSupport[0], k.HeadCompression[0] })
                {
                    // Sheaves are the 0.22 m rims along the line (|z| up to 2 m) around x = ±gauge/2.
                    var sheaves = head.vertices.Where(v => Mathf.Abs(Mathf.Abs(v.x) - half) <= 0.08f && Mathf.Abs(v.y) < 0.5f && Mathf.Abs(v.z) > 1.5f).ToArray();
                    Assert.IsNotEmpty(sheaves, head.name);
                    Assert.AreEqual(half, sheaves.Max(v => Mathf.Abs(v.x)) - 0.07f, Eps, head.name);
                    var support = head == k.HeadSupport[0];
                    var cableSide = support ? sheaves.Max(v => v.y) : sheaves.Min(v => v.y);
                    Assert.AreEqual(0f, cableSide, 0.03f, $"{head.name}: the cable rests on the rims at the pivot");
                }
            }
        }

        [Test]
        public void Cabins_HaveASittingPointPerSeat_FiveOrFourPerBench_DoorsOpenAtLeast09m_AndPass15mApart()
        {
            foreach (var (typeId, _) in GondolaLiftPrefabBuilder.Types)
            {
                var k = Kit(typeId);
                var type = GondolaLiftCatalogue.Get(typeId);
                Assert.AreEqual(type.Seats, k.SittingPoints.Length, typeId);
                Assert.AreEqual(type.Seats / 2, k.SittingPoints.Count(p => p.z < 0), $"{typeId}: back bench");
                Assert.AreEqual(type.Seats / 2, k.SittingPoints.Count(p => p.z > 0), $"{typeId}: front bench");
                Assert.IsTrue(k.SittingPoints.All(p => Mathf.Abs(p.x) < k.CabinWidth / 2f), typeId);

                var (lo, hi) = typeId == GondolaLiftCatalogue.Gondola8Id ? (1.9f, 2.2f) : (2.2f, 2.5f);
                Assert.That(k.CabinWidth, Is.InRange(lo, hi), $"{typeId}: cabin width");

                foreach (var lod in new[] { 0, 1 })
                {
                    foreach (var cabin in new[] { k.CabinClosed[lod], k.CabinOpen[lod] })
                    {
                        var across = cabin.bounds.size.x;
                        Assert.GreaterOrEqual(type.Gauge - across, 1.5f, $"{cabin.name}: passing gap");
                        Assert.LessOrEqual(Tris(cabin), lod == 0 ? 1400 : 420, cabin.name);
                    }
                }

                var leaves = SubmeshVertices(k.CabinOpen[0], k.BodySubmesh).Where(v => v.x > k.CabinWidth / 2f + 0.02f).ToArray();
                var opening = leaves.Where(v => v.z > 0f).Min(v => v.z) - leaves.Where(v => v.z < 0f).Max(v => v.z);
                Assert.GreaterOrEqual(opening, 0.9f, $"{typeId}: clear door opening");
                var closed = SubmeshVertices(k.CabinClosed[0], k.BodySubmesh).Where(v => v.x > k.CabinWidth / 2f && v.x < k.CabinWidth / 2f + 0.05f).ToArray();
                Assert.LessOrEqual(closed.Min(v => v.z), -0.49f, $"{typeId}: closed leaves fill the opening");
                Assert.GreaterOrEqual(closed.Max(v => v.z), 0.49f, $"{typeId}: closed leaves fill the opening");
            }
        }

        [Test]
        public void CabinSubmeshes_AreTheSame_InBothPosesAndLods_AndTheBodyIsOnTheFirstColour()
        {
            foreach (var (typeId, kit) in GondolaLiftPrefabBuilder.Types)
            {
                var k = Kit(typeId);
                foreach (var part in new[] { "Cabin_DoorsClosed", "Cabin_DoorsOpen" })
                {
                    for (var lod = 0; lod < GondolaLiftModelInfo.LodCount; lod++)
                    {
                        Assert.AreEqual((k.RoofSubmesh, k.WindowSubmesh, k.BodySubmesh), GondolaLiftPrefabBuilder.CabinSubmeshes(kit, lod, part), $"{kit} {part} LOD{lod}");
                    }
                }

                Assert.IsTrue(new[] { k.RoofSubmesh, k.WindowSubmesh, k.BodySubmesh }.All(s => s > 0), typeId);
            }
        }

        [Test]
        public void ColourOffsets_MoveTheBodyOntoEachCabinColour_InTheOnePaletteTexture()
        {
            var png = new Texture2D(2, 2);
            png.LoadImage(File.ReadAllBytes(Path.Combine(ProjectPaths.Project, ModelImport.PaletteTexturePath)));
            Assert.AreEqual(GondolaCabinColours.Count, Info.ColourOffsets.Length);
            Assert.AreEqual(Vector2.zero, Info.ColourOffsets[0]);
            var body = Kit(GondolaLiftCatalogue.Gondola8Id);
            var uv = body.CabinClosed[0].uv[body.CabinClosed[0].GetIndices(body.BodySubmesh)[0]];
            for (var c = 0; c < GondolaCabinColours.Count; c++)
            {
                var at = uv + Info.ColourOffsets[c];
                Assert.That(at.x, Is.InRange(0f, 1f));
                Assert.That(at.y, Is.InRange(0f, 1f));
                var pixel = png.GetPixel((int)(at.x * png.width), (int)(at.y * png.height));
                var want = GondolaCabinColours.Rgb[c];
                Assert.AreEqual(want.x, pixel.r, 0.02f, GondolaCabinColours.Names[c]);
                Assert.AreEqual(want.y, pixel.g, 0.02f, GondolaCabinColours.Names[c]);
                Assert.AreEqual(want.z, pixel.b, 0.02f, GondolaCabinColours.Names[c]);
            }

            Object.DestroyImmediate(png);
        }

        [Test]
        public void TriangleBudgets_StationsTowersAndCabins()
        {
            foreach (var (typeId, _) in GondolaLiftPrefabBuilder.Types)
            {
                var k = Kit(typeId);
                // Full detail including the Heavy snow cap and the sign (game-art-detail-gondolas design D3).
                var wheel = LodTris(k.Bullwheel, 0);
                Assert.LessOrEqual(LodTris(k.BaseStation, 0) + wheel, 24000, $"{typeId} base");
                Assert.LessOrEqual(LodTris(k.TopStation, 0) + wheel, 24000, $"{typeId} top");
                Assert.LessOrEqual(LodTris(k.MidStation, 0), 20000, $"{typeId} mid");
                foreach (var prefab in new[] { k.BaseStation, k.TopStation, k.MidStation, k.Bullwheel })
                {
                    Assert.LessOrEqual(LodTris(prefab, 1), LodTris(prefab, 0) * 0.3f, $"{prefab.name} LOD1");
                }

                foreach (var head in new[] { k.HeadSupport, k.HeadCompression })
                {
                    var tower40 = Tris(Info.TowerFoundation[0]) + (GondolaLiftCatalogue.MaxTowerHeight - GondolaLiftModelInfo.HeadOffset) * Tris(Info.TowerMastSegment[0]) + Tris(head[0]);
                    Assert.LessOrEqual(tower40, 2400, $"{head[0].name}: 40 m tower");
                    Assert.Less(Tris(head[1]), Tris(head[0]) * 0.35f, head[1].name);
                }
            }
        }

        /// <summary>Triangles of every renderer of a prefab at a LOD: the body, its Heavy snow cap and the sign.</summary>
        private static int LodTris(GameObject prefab, int lod) =>
            prefab.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.EndsWith($"_LOD{lod}")).Sum(f => Tris(f.sharedMesh));

        [Test]
        public void EveryMesh_KeepsBothUvSetsTheAoColour_NothingIsLit_AndTheHeavyCapShowsOnlyAtHeavy()
        {
            foreach (var (_, kit) in GondolaLiftPrefabBuilder.Types)
            {
                foreach (var part in GondolaLiftPrefabBuilder.TypeParts)
                {
                    var meshes = AssetDatabase.LoadAllAssetsAtPath(GondolaLiftPrefabBuilder.ModelPath(kit, part)).OfType<Mesh>().ToArray();
                    Assert.IsNotEmpty(meshes, $"{kit} {part}");
                    foreach (var mesh in meshes)
                    {
                        Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), $"{mesh.name}: Detail UV");
                        Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), $"{mesh.name}: AO colour");
                        var night = new System.Collections.Generic.List<Vector2>();
                        mesh.GetUVs(2, night);
                        Assert.IsTrue(night.All(n => n.x == 0f), $"{mesh.name}: nothing lit at night (seed 0)");
                    }

                    if (!part.StartsWith("Cabin"))
                    {
                        continue;
                    }

                    Assert.IsTrue(meshes.Any(m => m.colors32.Any(c => c.r < 250)), $"{kit} {part}: the AO is baked");
                }

                foreach (var station in new[] { "BaseStation", "TopStation", "MidStation" })
                {
                    var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(GondolaLiftPrefabBuilder.PrefabPath(kit, station)));
                    try
                    {
                        var view = instance.GetComponent<Mogul.Presentation.Lifts.LiftStationSnowView>();
                        Assert.IsNotNull(view, $"{kit} {station}: the buildings' snow switch");
                        Assert.AreEqual(2, view.HeavyCaps.Length, $"{kit} {station}: a cap per LOD");
                        Assert.IsTrue(view.HeavyCaps.All(c => !c.activeSelf), $"{kit} {station}: no cap at Moderate");
                        view.SetSnowLevelOverride(Mogul.Simulation.Snow.BuildingSnowLevel.Heavy);
                        Assert.IsTrue(view.HeavyCaps.All(c => c.activeSelf), $"{kit} {station}: the cap at Heavy");
                        Assert.IsTrue(instance.GetComponentsInChildren<MeshFilter>(true).Any(f => f.name.Contains(TowLiftPrefabBuilder.SignMarker)), $"{kit} {station}: the numbered lift sign");
                    }
                    finally
                    {
                        Object.DestroyImmediate(instance);
                    }
                }
            }
        }

        [Test]
        public void Models_UseOnlyTheDetailRoofAndCabinGlass_AndRoofsCollectSnow()
        {
            var allowed = new[] { ModelImport.DetailMaterialName, ModelImport.CabinGlassMaterialName }
                .Concat(((Mogul.Simulation.Snow.BuildingSnowLevel[])System.Enum.GetValues(typeof(Mogul.Simulation.Snow.BuildingSnowLevel)))
                    .Select(l => Path.GetFileNameWithoutExtension(Mogul.Editor.Buildings.BuildingContent.RoofDetailMaterialPath(l)))).ToArray();
            foreach (var (typeId, kit) in GondolaLiftPrefabBuilder.Types)
            {
                foreach (var part in GondolaLiftPrefabBuilder.TypeParts)
                {
                    var path = GondolaLiftPrefabBuilder.ModelPath(kit, part);
                    Assert.AreEqual(1f, ((ModelImporter)AssetImporter.GetAtPath(path)).globalScale, path);
                    foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<MeshRenderer>())
                    {
                        foreach (var m in r.sharedMaterials)
                        {
                            Assert.IsNotNull(m, r.name);
                            CollectionAssert.Contains(allowed, m.name, r.name);
                            Assert.IsTrue(AssetDatabase.GetAssetPath(m).EndsWith(".mat"), $"{r.name}: {m.name} is the shared asset");
                        }
                    }
                }

                var k = Kit(typeId);
                foreach (var station in new[] { k.BaseStation, k.TopStation, k.MidStation })
                {
                    Assert.Contains(Info.Roof, station.GetComponentsInChildren<MeshRenderer>().SelectMany(r => r.sharedMaterials).ToArray(), station.name);
                }
            }

            Assert.AreEqual(Mogul.Editor.Buildings.BuildingContent.RoofDetailShader, Info.Roof.shader.name, "roofs collect snow");
            Assert.AreEqual(ModelImport.DetailMaterialPath, AssetDatabase.GetAssetPath(Info.Palette), "towers and cabins draw with the palette detail material");
            Assert.IsTrue(Info.Palette.enableInstancing, "cabins are drawn instanced");
            Assert.AreEqual("Mogul/Cable", Info.Cable.shader.name, "the shared cable material");
            Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.Transparent, Info.Glass.renderQueue, "windows are see-through");
        }

        [Test]
        public void FbxAndBlend_AreStoredInLfs()
        {
            var attributes = File.ReadAllText(Path.Combine(ProjectPaths.Repository, ".gitattributes"));
            StringAssert.Contains("*.fbx   filter=lfs", attributes);
            StringAssert.Contains("*.blend filter=lfs", attributes);
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPaths.Repository, "art", "blender", "lifts", "gondola", "gondola_lifts.blend")));
        }
    }
}
