#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// Hotel tasks 6.1–6.3: the assembler's budgets and LODs, rebuilding without leaks, the plinth on uneven ground,
    /// and the snow levels by shared materials on every LOD.
    /// </summary>
    public sealed class HotelViewTests
    {
        public const string KitPath = "Assets/Mogul/Content/Prefabs/Buildings/Hotels/HotelKitSet.asset";

        private readonly List<Object> _created = new List<Object>();

        private sealed class AllValley : IMapRegions
        {
            public MapRegion Classify(float x, float z) => MapRegion.Valley;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created.Where(o => o != null))
            {
                Object.Destroy(o);
            }

            _created.Clear();
        }

        public static HotelKitSet Kit() => AssetDatabase.LoadAssetAtPath<HotelKitSet>(KitPath);

        private static HotelLayout Layout(HotelSize size, HotelVariant variant, HotelShape shape, int left, int right) =>
            new HotelLayout(HotelCatalogue.Get(size, variant), shape, left, right);

        private HotelView Make(in HotelLayout layout)
        {
            var go = new GameObject("Hotel");
            _created.Add(go);
            var view = go.AddComponent<HotelView>();
            view.Configure(Kit(), layout);
            return view;
        }

        private static int Tris(Mesh m) => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s) / 3);

        [TestCase(HotelVariant.Regular, HotelShape.Straight)]
        [TestCase(HotelVariant.Luxurious, HotelShape.Angled)]
        [TestCase(HotelVariant.Regular, HotelShape.Angled)]
        [TestCase(HotelVariant.Luxurious, HotelShape.Straight)]
        public void WidestLarge_StaysWithinTheBudgets(HotelVariant variant, HotelShape shape)
        {
            var layout = Layout(HotelSize.Large, variant, shape, 8, 8);
            var meshes = HotelAssembler.Build(layout, Kit());
            try
            {
                var lod0 = Tris(meshes.Body[0]) + Tris(meshes.Cap[0]);
                var lod1 = Tris(meshes.Body[1]) + Tris(meshes.Cap[1]);
                var modules = HotelGeometry.Build(layout).Modules.Length;
                var lod2 = Tris(meshes.Body[2]);
                TestContext.WriteLine($"{layout}: LOD0 {lod0:N0} incl. cap, LOD1 {lod1:N0} ({(float)lod1 / lod0:P0}), LOD2 {lod2} for {modules} modules");
                Assert.LessOrEqual(lod0, 200000, "game-art-detail-hotels D2: the widest Large with Heavy snow");
                Assert.LessOrEqual(lod1, lod0 / 4);
                Assert.LessOrEqual(lod2, 64 * modules);
                foreach (var body in meshes.Body)
                {
                    Assert.AreEqual(2, body.subMeshCount, body.name);
                    Assert.AreEqual(UnityEngine.Rendering.IndexFormat.UInt32, body.indexFormat);
                }

                Assert.Greater(meshes.Body[0].GetIndexCount(1), 0u, "roof triangles in submesh 1");
                // 20 stories without the roof: 4.5 + 19 × 3.2 = 65.3 m (spec: 61–70 m).
                Assert.AreEqual(65.3f, HotelAssembler.WallTop(layout.Design), 1e-3f);
            }
            finally
            {
                meshes.Dispose();
            }
        }

        [UnityTest]
        public IEnumerator View_HasOneBodyRendererPerLod_AndRebuildsWithoutLeaking()
        {
            var view = Make(Layout(HotelSize.Medium, HotelVariant.Regular, HotelShape.Straight, 2, 2));
            yield return null;
            var lods = view.Group.GetLODs();
            Assert.AreEqual(3, lods.Length);
            Assert.AreEqual(0.2f, lods[0].screenRelativeTransitionHeight, 1e-4f);
            Assert.AreEqual(0.05f, lods[1].screenRelativeTransitionHeight, 1e-4f);
            Assert.AreEqual(0.005f, lods[2].screenRelativeTransitionHeight, 1e-4f);
            Assert.AreEqual(view.Meshes.Body[0].bounds.size.y, view.Group.size, 1e-3f, "LODs switch by the hotel's height, not its width");
            Assert.Less(view.Group.size, view.Meshes.Body[0].bounds.size.x);
            for (var lod = 0; lod < 3; lod++)
            {
                Assert.AreEqual(1, lods[lod].renderers.Count(r => r == view.Body(lod)), $"one body renderer at LOD{lod}");
                Assert.AreEqual(2, view.Body(lod).sharedMaterials.Length);
            }

            var old = view.Meshes.Body.Concat(view.Meshes.Cap).ToArray();
            view.SetLayout(view.Layout.WithSections(HotelSide.Right, 1, out _));
            Assert.AreEqual(3, view.Layout.RightSections);
            Assert.AreSame(view.Meshes.Body[0], view.Body(0).GetComponent<MeshFilter>().sharedMesh);
            yield return null;
            Assert.IsTrue(old.All(m => m == null), "the old meshes are destroyed");
            Assert.AreEqual(5, view.transform.childCount, "no extra renderers after a rebuild");
        }

        [UnityTest]
        public IEnumerator Plinth_ReachesBelowTheGround_AlongTheWholeOutline()
        {
            // A valley floor varying by 1 m: a slow tilt plus a ripple.
            var field = new HeightField(301, 301, 2f);
            for (var z = 0; z < 301; z++)
            {
                for (var x = 0; x < 301; x++)
                {
                    field[x, z] = Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor + 0.5f + 0.35f * math.sin(x * 2f / 23f) + 0.15f * math.cos(z * 2f / 17f);
                }
            }

            var view = Make(Layout(HotelSize.Small, HotelVariant.Regular, HotelShape.Angled, 2, 1));
            var at = new float2(300f, 300f);
            var result = view.Place(field, Mogul.Simulation.Terrain.MapProfile.Base, new AllValley(), at, 30f);
            Assert.IsTrue(result.IsValid, result.Issue.ToString());
            yield return null;

            var mesh = view.Body(0).GetComponent<MeshFilter>().sharedMesh;
            var uvs = mesh.uv;
            var vertices = mesh.vertices;
            var stone = Enumerable.Range(0, vertices.Length).Where(i => (uvs[i] - HotelAssembler.StoneUv).sqrMagnitude < 1e-8f
                                                                       && vertices[i].y < -1e-3f).ToArray();
            Assert.Greater(stone.Length, 0, "plinth bottom vertices");
            var floorY = view.transform.position.y;
            Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(result.FloorAltitude), floorY, 1e-3f, "floor at the highest ground point");
            foreach (var i in stone)
            {
                var world = view.transform.TransformPoint(vertices[i]);
                var ground = Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(world.x, world.z));
                Assert.LessOrEqual(world.y, ground, $"plinth bottom at {world} is below the ground {ground}");
            }

            // Along the outline, sample between the corners too: the bottom is one level below the lowest ground.
            var bottom = floorY + stone.Select(i => vertices[i].y).Min();
            foreach (var p in result.Outline)
            {
                Assert.Less(bottom, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(p.x, p.y)));
            }

            var tops = Enumerable.Range(0, vertices.Length).Where(i => (uvs[i] - HotelAssembler.StoneUv).sqrMagnitude < 1e-8f
                                                                      && math.abs(vertices[i].y) < 1e-3f).ToArray();
            Assert.Greater(tops.Length, 0, "plinth top at the floor");
        }

        [UnityTest]
        public IEnumerator SnowLevels_SwapSharedRoofMaterialsAndTheCap_OnEveryLod()
        {
            var kit = Kit();
            var view = Make(Layout(HotelSize.Small, HotelVariant.Luxurious, HotelShape.Straight, 1, 1));
            yield return null;
            foreach (BuildingSnowLevel level in System.Enum.GetValues(typeof(BuildingSnowLevel)))
            {
                view.SetSnowLevelOverride(level);
                for (var lod = 0; lod < 3; lod++)
                {
                    var materials = view.Body(lod).sharedMaterials;
                    Assert.AreSame(kit.Palette, materials[0], $"{level} LOD{lod} palette");
                    Assert.AreSame(kit.RoofMaterials[(int)level], materials[1], $"{level} LOD{lod} roof");
                }

                for (var lod = 0; lod < 2; lod++)
                {
                    Assert.AreEqual(level == BuildingSnowLevel.Heavy, view.Cap(lod).enabled, $"{level} cap LOD{lod}");
                    Assert.AreSame(kit.Palette, view.Cap(lod).sharedMaterial);
                }
            }

            view.SetSnowLevelOverride(null);
            view.SetSnowLevel(BuildingSnowLevel.Light);
            Assert.AreEqual(BuildingSnowLevel.Light, view.SnowLevel);
            Assert.AreSame(kit.RoofMaterials[(int)BuildingSnowLevel.Light], view.Body(2).sharedMaterials[1]);
        }

        [UnityTest]
        public IEnumerator AddOns_LeaveTheMeshesUntouched()
        {
            var view = Make(Layout(HotelSize.Medium, HotelVariant.Regular, HotelShape.Angled, 1, 2));
            yield return null;
            var meshes = view.Meshes.Body.ToArray();
            Assert.IsTrue(view.SetAddOn(HotelAddOn.SwimmingPool, true));
            Assert.IsTrue(view.SetAddOn(HotelAddOn.Bar, true));
            Assert.IsFalse(view.SetAddOn(HotelAddOn.Nightclub, true), "Luxurious only");
            Assert.AreEqual(HotelAddOn.SwimmingPool | HotelAddOn.Bar, view.AddOns);
            yield return null;
            CollectionAssert.AreEqual(meshes, view.Meshes.Body);
            Assert.IsTrue(meshes.All(m => m != null));
        }
        /// <summary>game-art-detail-hotels 2.2, D6: the merged body and cap keep the palette UV, the Detail UV, the
        /// night data and the baked AO colour of every piece.</summary>
        [Test]
        public void MergedBody_KeepsTheDetailUv_AoColour_AndNightData()
        {
            var meshes = HotelAssembler.Build(Layout(HotelSize.Medium, HotelVariant.Luxurious, HotelShape.Angled, 2, 3), Kit());
            try
            {
                foreach (var mesh in new[] { meshes.Body[0], meshes.Body[1], meshes.Cap[0] })
                {
                    var count = mesh.vertexCount;
                    var detail = new List<Vector2>();
                    var night = new List<Vector2>();
                    mesh.GetUVs(1, detail);
                    mesh.GetUVs(2, night);
                    Assert.AreEqual(count, detail.Count, mesh.name + " Detail UV");
                    Assert.AreEqual(count, night.Count, mesh.name + " NightLight UV");
                    Assert.AreEqual(count, mesh.colors.Length, mesh.name + " AO colour");
                    Assert.Greater(detail.Max(d => Mathf.Abs(d.x)), 1f, mesh.name + " Detail UV in metres");
                    Assert.IsTrue(mesh.colors.Any(c => c.r < 0.95f), mesh.name + " baked AO");
                }

                var seeds = new List<Vector2>();
                meshes.Body[0].GetUVs(2, seeds);
                var lit = seeds.Where(s => s.x > 0f).ToArray();
                Assert.Greater(lit.Length, 0, "lit glazing seeds");
                Assert.IsTrue(lit.All(s => s.y >= 1f), "the night kind code is kept with the shifted seed");
                Assert.Greater(lit.Select(s => Mathf.RoundToInt(s.x * 65536f)).Distinct().Count(), 200,
                    "repeated floors and modules light differently (per-placement seed shift)");
            }
            finally
            {
                meshes.Dispose();
            }
        }

        /// <summary>game-art-detail-hotels 2.3, D3: the Guest variant per module and floor comes from the hotel's
        /// position and layout only, so a saved and loaded hotel (the same layout at the same position) builds the
        /// same meshes; neighbouring floors differ and all three variants appear.</summary>
        [Test]
        public void GuestVariants_FollowPositionAndLayout_AndNeighbouringFloorsDiffer()
        {
            var layout = Layout(HotelSize.Large, HotelVariant.Regular, HotelShape.Straight, 3, 4);
            var at = new float2(812.4f, 1290.7f);
            var seed = HotelAssembler.FacadeSeed(layout, at);
            Assert.AreEqual(seed, HotelAssembler.FacadeSeed(Layout(HotelSize.Large, HotelVariant.Regular, HotelShape.Straight, 3, 4), at));
            Assert.AreNotEqual(seed, HotelAssembler.FacadeSeed(layout, at + new float2(20f, 0f)));
            Assert.AreNotEqual(seed, HotelAssembler.FacadeSeed(Layout(HotelSize.Large, HotelVariant.Regular, HotelShape.Straight, 4, 4), at));
            var all = new List<HotelPiece>();
            for (var m = 0; m < 9; m++)
            {
                var floors = HotelAssembler.GuestVariants(seed, m, 19);
                CollectionAssert.AreEqual(floors, HotelAssembler.GuestVariants(seed, m, 19));
                for (var n = 1; n < floors.Length; n++)
                {
                    Assert.AreNotEqual(floors[n - 1], floors[n], $"module {m} floors {n - 1} and {n}");
                }

                all.AddRange(floors);
            }

            CollectionAssert.IsSupersetOf(all, HotelKitSet.GuestVariants);
            var plain = all.Count(p => p == HotelPiece.Guest) / (float)all.Count;
            Assert.That(plain, Is.InRange(0.3f, 0.6f), "A about half the time");

            var a = HotelAssembler.Build(layout, Kit(), null, at, 30f);
            var b = HotelAssembler.Build(layout, Kit(), null, at, 30f);
            try
            {
                CollectionAssert.AreEqual(a.Body[0].vertices, b.Body[0].vertices, "same hotel, same facade");
                CollectionAssert.AreEqual(a.Body[0].colors, b.Body[0].colors);
            }
            finally
            {
                a.Dispose();
                b.Dispose();
            }
        }

        /// <summary>game-art-detail-hotels 2.4, D7: LOD2 has at most 64 triangles per module and samples only shared
        /// palette cells and detail kinds, with window columns on the glass cell.</summary>
        [TestCase(HotelVariant.Regular, HotelShape.Straight)]
        [TestCase(HotelVariant.Luxurious, HotelShape.Angled)]
        public void Lod2_AtMost64TrianglesPerModule_OnSharedCells(HotelVariant variant, HotelShape shape)
        {
            var layout = Layout(HotelSize.Large, variant, shape, 8, 8);
            var meshes = HotelAssembler.Build(layout, Kit());
            try
            {
                var far = meshes.Body[2];
                var modules = HotelGeometry.Build(layout).Modules.Length;
                Assert.LessOrEqual(Tris(far), 64 * modules);
                foreach (var uv in far.uv)
                {
                    var cx = uv.x * 8f - 0.5f;
                    var cy = uv.y * 8f - 0.5f;
                    Assert.AreEqual(Mathf.Round(cx), cx, 1e-4f, "UV0 on a palette cell centre");
                    Assert.AreEqual(Mathf.Round(cy), cy, 1e-4f, "UV0 on a palette cell centre");
                }

                var kinds = far.colors.Select(c => Mathf.RoundToInt(c.g * 255f)).Distinct().ToArray();
                CollectionAssert.IsSubsetOf(kinds, new[] { HotelAssembler.KindPlain, HotelAssembler.KindPlaster, HotelAssembler.KindShingle, HotelAssembler.KindGlass });
                Assert.Contains(HotelAssembler.KindGlass, kinds, "window columns on the glass cell");
                Assert.IsTrue(far.uv.Contains(HotelAssembler.GlassUv));
            }
            finally
            {
                meshes.Dispose();
            }
        }

    }
}
#endif
