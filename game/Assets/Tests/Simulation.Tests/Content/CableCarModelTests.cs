using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Editor.Lifts;
using Mogul.Presentation.Lifts.CableCar;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The cable car exports, prefabs and <see cref="CableCarModelInfo"/> (game-play-cable-car task 5.2,
    /// cable-car-models spec): every part and pose per type, standing points per cabin, cabin floors, tracks 12 m apart
    /// at stations and towers, saddles where the ropes pass, triangle caps per part and LOD, allowed materials, LFS.
    /// </summary>
    public sealed class CableCarModelTests
    {
        private const float Eps = 0.01f;

        private static CableCarModelInfo Info => AssetDatabase.LoadAssetAtPath<CableCarModelInfo>(CableCarPrefabBuilder.InfoPath);

        private static int Tris(Mesh m) => (int)Enumerable.Range(0, m.subMeshCount).Sum(s => (long)m.GetIndexCount(s)) / 3;

        private static int Tris(Mesh[] lods, int lod) => Tris(lods[lod]);

        private static CableCarModelInfo.Kit Kit(string typeId)
        {
            Assert.IsNotNull(Info, CableCarPrefabBuilder.InfoPath);
            var kit = Info.Get(typeId);
            Assert.IsNotNull(kit, typeId);
            return kit;
        }

        private static IEnumerable<CableCarModelInfo.Station> Stations(CableCarModelInfo.Kit kit) => new[] { kit.Base, kit.Top };

        [Test]
        public void EveryPartAndPose_Exists_ForEveryType()
        {
            Assert.IsNotNull(Info, CableCarPrefabBuilder.InfoPath);
            CollectionAssert.AreEqual(new[] { "lift.cablecar.80", "lift.cablecar.100", "lift.cablecar.150" }, Info.Kits.Select(k => k.TypeId).ToArray());
            foreach (var (typeId, kit, size) in CableCarPrefabBuilder.Types)
            {
                var k = Kit(typeId);
                Assert.AreEqual(size, k.CabinSize, typeId);
                foreach (var part in CableCarPrefabBuilder.TypeParts)
                {
                    Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(CableCarPrefabBuilder.ModelPath(kit, part)), $"{kit} {part} FBX");
                }

                foreach (var prefab in new[] { k.Base.Prefab, k.Top.Prefab, k.CabinDoorsClosed, k.CabinDoorsOpen })
                {
                    Assert.IsNotNull(prefab, typeId);
                    var group = prefab.GetComponent<LODGroup>();
                    Assert.IsNotNull(group, $"{prefab.name} LODGroup");
                    var lods = group.GetLODs();
                    Assert.AreEqual(CableCarModelInfo.LodCount, lods.Length, prefab.name);
                    Assert.IsTrue(lods.All(l => l.renderers.Length > 0 && l.renderers.All(r => r != null)), prefab.name);
                }

                foreach (var (prefab, doors) in new[] { (k.CabinDoorsClosed, "Doors_Closed"), (k.CabinDoorsOpen, "Doors_Open") })
                {
                    var lods = prefab.GetComponent<LODGroup>().GetLODs();
                    for (var l = 0; l < lods.Length; l++)
                    {
                        var meshes = lods[l].renderers.Select(r => r.GetComponent<MeshFilter>().sharedMesh.name).ToArray();
                        CollectionAssert.Contains(meshes, $"CableCar_{kit}_Cabin_LOD{l}", $"{prefab.name} LOD{l}");
                        CollectionAssert.Contains(meshes, $"CableCar_{kit}_{doors}_LOD{l}", $"{prefab.name} LOD{l}");
                    }

                    Assert.AreEqual(k.StandingPoints.Length, prefab.GetComponentsInChildren<Transform>(true).Count(t => t.name.Contains("_Stand_")), prefab.name);
                }

                foreach (var lods in new[] { k.Cabin, k.DoorsClosed, k.DoorsOpen })
                {
                    Assert.AreEqual(CableCarModelInfo.LodCount, lods.Length, typeId);
                    Assert.IsTrue(lods.All(m => m != null), typeId);
                }

                Assert.AreEqual(4, k.Top.PlinthOutline.Length, "top plinth outline");
                Assert.AreEqual(0, k.Base.PlinthOutline.Length, "base stands on the ground");
            }

            foreach (var part in CableCarPrefabBuilder.SharedParts)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(CableCarPrefabBuilder.PrefabPath(null, part)), part);
            }

            Assert.IsNotNull(Info.Bullwheel);
            foreach (var lods in new[] { Info.BullwheelMeshes, Info.TowerFoot, Info.TowerSection, Info.TowerHead })
            {
                Assert.AreEqual(CableCarModelInfo.LodCount, lods.Length);
                Assert.IsTrue(lods.All(m => m != null));
            }

            Assert.IsNotNull(Info.Palette);
            Assert.IsNotNull(Info.Cable);
            Assert.IsNotNull(Info.Cover);
            Assert.IsNotNull(Info.Roof);
        }

        [TestCase("lift.cablecar.80", 80, 26f, 28f)]
        [TestCase("lift.cablecar.100", 100, 32f, 35f)]
        [TestCase("lift.cablecar.150", 150, 48f, 52f)]
        public void Cabins_HaveAStandingPointPerPerson_OnTheirFloor(string typeId, int people, float minFloor, float maxFloor)
        {
            var k = Kit(typeId);
            Assert.AreEqual(people, k.StandingPoints.Length, "standing points");
            var cabin = k.Cabin[0];
            var b = cabin.bounds;
            foreach (var p in k.StandingPoints)
            {
                Assert.AreEqual(0f, p.y, Eps, "on the floor");
                Assert.Less(Mathf.Abs(p.x), k.CabinSize2D.y / 2 - 0.3f, "inside the side walls");
                Assert.Less(Mathf.Abs(p.z), k.CabinSize2D.x / 2 - 0.4f, "inside the end walls");
            }

            var nearest = k.StandingPoints.Min(p => k.StandingPoints.Where(q => q != p).Min(q => Vector3.Distance(p, q)));
            Assert.GreaterOrEqual(nearest, 0.4f, "no two people on one spot");

            // Floor: the upward faces of the palette submesh at y = 0.
            var verts = cabin.vertices;
            var tri = cabin.GetTriangles(0);
            var floor = 0f;
            for (var i = 0; i < tri.Length; i += 3)
            {
                Vector3 a = verts[tri[i]], c = verts[tri[i + 1]], d = verts[tri[i + 2]];
                var n = Vector3.Cross(c - a, d - a);
                if (Mathf.Abs(a.y) < 1e-3f && Mathf.Abs(c.y) < 1e-3f && Mathf.Abs(d.y) < 1e-3f && Mathf.Abs(n.normalized.y) > 0.99f)
                {
                    floor += n.magnitude / 2;
                }
            }

            Assert.That(floor, Is.InRange(minFloor, maxFloor), "floor area");
            Assert.AreEqual(0f, Vector3.Distance(new Vector3(0f, CableCarModelInfo.Hanger, 0f), k.HangerPivot), Eps, "hanger on the track ropes 6 m above the floor");
            Assert.AreEqual(b.size.z, k.CabinSize2D.x, 0.5f, "length along the line");
            Assert.AreEqual(1, k.CoverSubmesh, "glass submesh");
            foreach (var mesh in k.Cabin.Concat(k.DoorsClosed).Concat(k.DoorsOpen))
            {
                Assert.AreEqual(2, mesh.subMeshCount, mesh.name);
            }
        }

        [Test]
        public void Doors_CloseInTheWall_AndOpenCabinsPass_AtLeast3mApart()
        {
            foreach (var (typeId, _, _) in CableCarPrefabBuilder.Types)
            {
                var k = Kit(typeId);
                var half = k.CabinSize2D.y / 2;
                Assert.IsTrue(k.DoorsClosed[0].vertices.All(v => Mathf.Abs(Mathf.Abs(v.x) - half) <= 0.041f), $"{typeId} closed doors in the wall");
                Assert.IsTrue(k.DoorsOpen[0].vertices.All(v => Mathf.Abs(v.x) > half), $"{typeId} open doors outside the wall");
                var widest = 2 * Mathf.Max(k.DoorsOpen[0].vertices.Max(v => Mathf.Abs(v.x)),
                    k.Cabin[0].vertices.Where(v => v.y < 2.8f).Max(v => Mathf.Abs(v.x)));
                Assert.GreaterOrEqual(CableCarModelInfo.TrackSpacing - widest, 3f, $"{typeId} passing cabins");
            }
        }

        [Test]
        public void Tracks_Are12mApart_AndSaddlesSitWhereTheRopesPass()
        {
            static float Gap(Vector3[] sorted) => (sorted.Skip(sorted.Length / 2).Average(p => p.x) - sorted.Take(sorted.Length / 2).Average(p => p.x));

            foreach (var (typeId, _, _) in CableCarPrefabBuilder.Types)
            {
                var k = Kit(typeId);
                foreach (var s in Stations(k))
                {
                    Assert.AreEqual(4, s.TrackSaddles.Length);
                    Assert.AreEqual(2, s.HaulSaddles.Length);
                    Assert.AreEqual(2, s.StopPoints.Length);
                    Assert.AreEqual(CableCarModelInfo.TrackSpacing, s.StopPoints[1].x - s.StopPoints[0].x, Eps, "stops");
                    Assert.AreEqual(CableCarModelInfo.TrackSpacing, Gap(s.TrackSaddles), Eps, "saddles");
                    Assert.AreEqual(CableCarModelInfo.TrackSpacing, s.HaulSaddles[1].x - s.HaulSaddles[0].x, Eps, "haul");
                    Assert.AreEqual(2 * CableCarModelInfo.TrackRopeHalfGauge, s.TrackSaddles[1].x - s.TrackSaddles[0].x, Eps, "rope gauge");
                    foreach (var stop in s.StopPoints)
                    {
                        Assert.AreEqual(CableCarModelInfo.PlatformHeight, stop.y, Eps, "cabin floor at the platform");
                        Assert.AreEqual(0f, stop.z, Eps);
                    }

                    foreach (var saddle in s.TrackSaddles)
                    {
                        Assert.AreEqual(CableCarModelInfo.PlatformHeight + CableCarModelInfo.Hanger, saddle.y, Eps, "saddle = platform + hanger");
                    }

                    foreach (var haul in s.HaulSaddles)
                    {
                        Assert.AreEqual(CableCarModelInfo.PlatformHeight + CableCarModelInfo.Hanger + CableCarModelInfo.HaulRopeAbove, haul.y, Eps);
                    }

                    Assert.AreEqual(s.HaulSaddles[0].y, s.BullwheelPivot.y, Eps, "bullwheel at haul rope height");
                }

                // The station's rope support is right above the stopped cabins, at the line point (CableCarPath).
                foreach (var s in Stations(k))
                {
                    Assert.IsTrue(s.TrackSaddles.Concat(s.HaulSaddles).All(p => Mathf.Abs(p.z) < Eps), "saddles at the line point");
                    for (var t = 0; t < 2; t++)
                    {
                        Assert.AreEqual(s.StopPoints[t].x, (s.TrackSaddles[2 * t].x + s.TrackSaddles[2 * t + 1].x) / 2, Eps, "saddles over the stop");
                    }
                }

                Assert.IsTrue(k.Top.PlinthOutline.All(p => Mathf.Abs(p.y) < Eps), "plinth at the deck bottom");
                var plinth = new Bounds(k.Top.PlinthOutline[0], Vector3.zero);
                foreach (var p in k.Top.PlinthOutline)
                {
                    plinth.Encapsulate(p);
                }

                Assert.AreEqual(CableCarModelInfo.TopWidth, plinth.size.x, Eps, "plinth across");
                Assert.AreEqual(CableCarModelInfo.TopLength, plinth.size.z, Eps, "plinth along the line");
                Assert.AreEqual(CableCarModelInfo.TopFootprint.center.y, plinth.center.z, Eps, "plinth = top footprint");
                Assert.AreEqual(0f, k.Top.Prefab.GetComponentsInChildren<MeshFilter>().Min(f => f.sharedMesh.bounds.min.y), Eps, "deck bottom");
            }

            Assert.AreEqual(4, Info.TowerSaddles.Length);
            Assert.AreEqual(CableCarModelInfo.TrackSpacing, Gap(Info.TowerSaddles), Eps, "tower saddles");
            Assert.IsTrue(Info.TowerSaddles.All(p => Mathf.Abs(p.y) < Eps && Mathf.Abs(p.z) < Eps), "tower saddles on the saddle line");
            Assert.AreEqual(CableCarModelInfo.TrackSpacing, Info.TowerHaulRollers[1].x - Info.TowerHaulRollers[0].x, Eps);
            // The saddle shoes' top is the saddle line: the highest galvanised vertex over each track rope is at y = 0.
            var head = Info.TowerHead[0].vertices;
            foreach (var saddle in Info.TowerSaddles)
            {
                var shoe = head.Where(v => Mathf.Abs(v.x - saddle.x) <= 0.121f && Mathf.Abs(v.z) < 2f && v.y < 0.5f).ToArray();
                Assert.Greater(shoe.Length, 0, $"shoe at x = {saddle.x}");
                Assert.AreEqual(0f, shoe.Max(v => v.y), Eps, $"shoe at x = {saddle.x}");
            }

            // The bullwheel is 4 m across (CableCarLayout.BullwheelDiameter); deflection sheaves bring the haul rope in.
            Assert.AreEqual(CableCarModelInfo.BullwheelRadius + 0.08f, Info.BullwheelMeshes[0].bounds.extents.x, Eps, "bullwheel rim");
            for (var h = 15; h <= 60; h += 5)
            {
                Assert.AreEqual(h, CableCarModelInfo.TowerSections(h) * CableCarModelInfo.TowerSectionHeight + CableCarModelInfo.TowerHeadDrop, 1e-4f, $"{h} m tower");
            }

            Assert.AreEqual(CableCarModelInfo.TowerSectionHeight, Info.TowerSection[0].bounds.size.y, Eps, "section height");
            Assert.AreEqual(-CableCarModelInfo.TowerHeadDrop, Info.TowerHead[0].bounds.min.y, 0.2f, "head lattice reaches 5 m down");
        }

        [Test]
        public void Stations_FitTheFootprintsTheLineReserves_AtTheLinePoint()
        {
            foreach (var (typeId, _, _) in CableCarPrefabBuilder.Types)
            {
                var k = Kit(typeId);
                foreach (var (s, footprint, access, sunk) in new[]
                         {
                             (k.Base, CableCarModelInfo.BaseFootprint, CableCarModelInfo.BaseAhead - CableCarModelInfo.BaseLength - 10f, 0.3f),
                             (k.Top, CableCarModelInfo.TopFootprint, CableCarModelInfo.TopLength - CableCarModelInfo.TopAhead + 8f, 0f),
                         })
                {
                    var name = s.Prefab.name;
                    foreach (var filter in s.Prefab.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var b = filter.sharedMesh.bounds;
                        Assert.GreaterOrEqual(b.min.x, footprint.xMin - Eps, $"{filter.name} across");
                        Assert.LessOrEqual(b.max.x, footprint.xMax + Eps, $"{filter.name} across");
                        Assert.GreaterOrEqual(b.min.z, footprint.yMin - Eps, $"{filter.name} behind");
                        Assert.LessOrEqual(b.max.z, footprint.yMax + Eps, $"{filter.name} ahead");
                    }

                    Assert.AreEqual(footprint.xMin, s.Bounds.min.x, 0.5f, $"{name} fills its width");
                    Assert.AreEqual(footprint.yMin, s.Bounds.min.z, 0.5f, $"{name} fills its length behind");
                    Assert.AreEqual(footprint.yMax, s.Bounds.max.z, 0.5f, $"{name} fills its length ahead");
                    // The base's slab is sunk 0.3 m into the ground (uneven terrain); the top stands on its deck bottom (the plinth top).
                    Assert.AreEqual(-sunk, s.Bounds.min.y, Eps, $"{name} stands on its ground / deck bottom");
                    Assert.AreEqual(0f, Vector2.Distance(new Vector2(s.Access.x, s.Access.z), new Vector2(0f, access)), Eps, $"{name} entrance / exit (LiftEnds)");
                    Assert.IsTrue(footprint.Contains(new Vector2(s.BullwheelPivot.x, s.BullwheelPivot.z)), $"{name} bullwheel");
                    foreach (var stop in s.StopPoints)
                    {
                        Assert.AreEqual(0f, stop.z, Eps, $"{name}: cabins stop at the line point");
                        Assert.AreEqual(CableCarModelInfo.TrackSpacing / 2, Mathf.Abs(stop.x), Eps);
                    }
                }

                Assert.AreEqual(CableCarModelInfo.TopFootprint, Rect.MinMaxRect(k.Top.PlinthOutline.Min(p => p.x), k.Top.PlinthOutline.Min(p => p.z),
                    k.Top.PlinthOutline.Max(p => p.x), k.Top.PlinthOutline.Max(p => p.z)), "plinth outline = top footprint");
            }

            // The sizes match the line's (CableCarLayout, when the simulation has it).
            var layout = System.Type.GetType("Mogul.Simulation.Lifts.CableCar.CableCarLayout, Mogul.Simulation");
            if (layout != null)
            {
                float Const(string n) => System.Convert.ToSingle(layout.GetField(n).GetValue(null));
                Assert.AreEqual(Const("BaseLength"), CableCarModelInfo.BaseLength);
                Assert.AreEqual(Const("BaseWidth"), CableCarModelInfo.BaseWidth);
                Assert.AreEqual(Const("BaseAhead"), CableCarModelInfo.BaseAhead);
                Assert.AreEqual(Const("TopLength"), CableCarModelInfo.TopLength);
                Assert.AreEqual(Const("TopWidth"), CableCarModelInfo.TopWidth);
                Assert.AreEqual(Const("TopAhead"), CableCarModelInfo.TopAhead);
                Assert.AreEqual(Const("PlatformHeight"), CableCarModelInfo.PlatformHeight);
                Assert.AreEqual(Const("Hanger"), CableCarModelInfo.Hanger);
                Assert.AreEqual(Const("TrackSpacing"), CableCarModelInfo.TrackSpacing);
                Assert.AreEqual(Const("BullwheelDiameter"), 2 * CableCarModelInfo.BullwheelRadius);
            }

            var ends = System.Type.GetType("Mogul.Simulation.Slopes.LiftEnds, Mogul.Simulation");
            if (ends != null)
            {
                Assert.AreEqual(10f, System.Convert.ToSingle(ends.GetField("EntranceBehindBase").GetValue(null)));
                Assert.AreEqual(8f, System.Convert.ToSingle(ends.GetField("ExitBeyondTop").GetValue(null)));
            }
        }

        [Test]
        public void TriangleCaps_PerPartAndLod()
        {
            var wheel = Tris(Info.BullwheelMeshes, 0);
            int Tower(int h, int lod) => Tris(Info.TowerFoot, lod) + CableCarModelInfo.TowerSections(h) * Tris(Info.TowerSection, lod) + Tris(Info.TowerHead, lod);

            // game-art-detail-cable-cars 1.2: station incl. its bullwheel, snow and sign 24,000; 60 m tower 4,500; cabin
            // with one door pose 3,500; LOD1 at most 30 %.
            Assert.LessOrEqual(Tower(60, 0), 4500, "60 m tower");
            foreach (var lods in new[] { Info.BullwheelMeshes, Info.TowerFoot, Info.TowerSection, Info.TowerHead })
            {
                Assert.LessOrEqual(Tris(lods, 1), 0.3f * Tris(lods, 0), lods[0].name);
            }

            foreach (var (typeId, _, _) in CableCarPrefabBuilder.Types)
            {
                var k = Kit(typeId);
                foreach (var s in Stations(k))
                {
                    int StationTris(int l) => s.Prefab.GetComponentsInChildren<MeshFilter>(true)
                        .Where(f => f.name.EndsWith($"_LOD{l}")).Sum(f => Tris(f.sharedMesh));
                    Assert.LessOrEqual(StationTris(0) + wheel, 24000, s.Prefab.name);
                    Assert.LessOrEqual(StationTris(1), 0.3f * StationTris(0), $"{s.Prefab.name} LOD1");
                }

                foreach (var doors in new[] { k.DoorsClosed, k.DoorsOpen })
                {
                    Assert.LessOrEqual(Tris(k.Cabin, 0) + Tris(doors, 0), 3500, $"{typeId} cabin with {doors[0].name}");
                    Assert.LessOrEqual(Tris(doors, 1), 0.3f * Tris(doors, 0), $"{doors[0].name} LOD1");
                }

                Assert.LessOrEqual(Tris(k.Cabin, 1), 0.3f * Tris(k.Cabin, 0), $"{typeId} cabin LOD1");
                // The longest line's models: both stations with their wheels, three 60 m towers, both cabins; the ropes
                // the view generates must fit in the rest of the 80,000 (game-art-detail-cable-cars 1.2).
                int Body(GameObject prefab) => prefab.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.EndsWith("_LOD0")).Sum(f => Tris(f.sharedMesh));
                var line = Body(k.Base.Prefab) + Body(k.Top.Prefab) + 2 * wheel + 3 * Tower(60, 0) + 2 * (Tris(k.Cabin, 0) + Tris(k.DoorsClosed, 0));
                Assert.LessOrEqual(line, 70000, $"{typeId} line models leave at least 10,000 for the ropes");
            }
        }

        [Test]
        public void EveryMesh_KeepsBothUvSetsTheAoColour_NothingIsLit_AndTheHeavyCapShowsOnlyAtHeavy()
        {
            var parts = CableCarPrefabBuilder.Types.SelectMany(t => CableCarPrefabBuilder.TypeParts.Select(p => (t.Kit, p)))
                .Concat(CableCarPrefabBuilder.SharedParts.Select(p => ((string)null, p)));
            foreach (var (kit, part) in parts)
            {
                var meshes = AssetDatabase.LoadAllAssetsAtPath(CableCarPrefabBuilder.ModelPath(kit, part)).OfType<Mesh>().ToArray();
                Assert.IsNotEmpty(meshes, $"{kit} {part}");
                foreach (var mesh in meshes)
                {
                    Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), $"{mesh.name}: Detail UV");
                    Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), $"{mesh.name}: AO colour");
                    var night = new List<Vector2>();
                    mesh.GetUVs(2, night);
                    Assert.IsTrue(night.All(n => n.x == 0f), $"{mesh.name}: nothing lit at night (seed 0)");
                }

                Assert.IsTrue(meshes.Any(m => m.colors32.Any(c => c.r < 250)), $"{kit} {part}: the AO is baked");
            }

            foreach (var (typeId, _, _) in CableCarPrefabBuilder.Types)
            {
                foreach (var s in Stations(Kit(typeId)))
                {
                    var instance = Object.Instantiate(s.Prefab);
                    try
                    {
                        var view = instance.GetComponent<Mogul.Presentation.Lifts.LiftStationSnowView>();
                        Assert.IsNotNull(view, $"{s.Prefab.name}: the buildings' snow switch");
                        Assert.AreEqual(2, view.HeavyCaps.Length, $"{s.Prefab.name}: a cap per LOD");
                        Assert.IsTrue(view.HeavyCaps.All(c => !c.activeSelf), $"{s.Prefab.name}: no cap at Moderate");
                        view.SetSnowLevelOverride(Mogul.Simulation.Snow.BuildingSnowLevel.Heavy);
                        Assert.IsTrue(view.HeavyCaps.All(c => c.activeSelf), $"{s.Prefab.name}: the cap at Heavy");
                        Assert.IsTrue(instance.GetComponentsInChildren<MeshFilter>(true).Any(f => f.name.Contains(TowLiftPrefabBuilder.SignMarker)), $"{s.Prefab.name}: the lift sign");
                    }
                    finally
                    {
                        Object.DestroyImmediate(instance);
                    }
                }
            }
        }

        [Test]
        public void Models_UseOnlyTheDetailMaterialsRoofAndGlass_AtScaleOne_AndStationRoofsCollectSnow()
        {
            var allowed = new[] { ModelImport.DetailMaterialName, ModelImport.CoverMaterialName }
                .Concat(((Mogul.Simulation.Snow.BuildingSnowLevel[])System.Enum.GetValues(typeof(Mogul.Simulation.Snow.BuildingSnowLevel)))
                    .Select(l => Path.GetFileNameWithoutExtension(Mogul.Editor.Buildings.BuildingContent.RoofDetailMaterialPath(l)))).ToArray();
            var parts = CableCarPrefabBuilder.Types.SelectMany(t => CableCarPrefabBuilder.TypeParts.Select(p => (t.Kit, p)))
                .Concat(CableCarPrefabBuilder.SharedParts.Select(p => ((string)null, p)));
            foreach (var (kit, part) in parts)
            {
                var path = CableCarPrefabBuilder.ModelPath(kit, part);
                Assert.AreEqual(1f, ((ModelImporter)AssetImporter.GetAtPath(path)).globalScale, path);
                foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<MeshRenderer>())
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        Assert.IsNotNull(m, r.name);
                        CollectionAssert.Contains(allowed, m.name, r.name);
                        Assert.IsTrue(AssetDatabase.IsMainAsset(m) || AssetDatabase.GetAssetPath(m).EndsWith(".mat"), $"{r.name}: {m.name} is the shared asset");
                    }
                }
            }

            foreach (var (typeId, _, _) in CableCarPrefabBuilder.Types)
            {
                var k = Kit(typeId);
                foreach (var s in Stations(k))
                {
                    var materials = s.Prefab.GetComponentsInChildren<MeshRenderer>().SelectMany(r => r.sharedMaterials).ToArray();
                    Assert.Contains(Info.Roof, materials, $"{s.Prefab.name} roof slot");
                }

                var glass = k.CabinDoorsClosed.GetComponentsInChildren<MeshRenderer>().SelectMany(r => r.sharedMaterials).Distinct().ToArray();
                Assert.Contains(Info.Cover, glass, $"{typeId} cabin glass");
            }

            StringAssert.StartsWith("Mogul/SnowLit", Info.Roof.shader.name, "roof collects snow");
            Assert.AreEqual("Mogul/Cable", Info.Cable.shader.name, "ropes use the shared cable material");
            Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.Transparent, Info.Cover.renderQueue, "glass is transparent");
        }

        [Test]
        public void FbxAndBlend_AreStoredInLfs()
        {
            var attributes = File.ReadAllText(Path.Combine(ProjectPaths.Repository, ".gitattributes"));
            StringAssert.Contains("*.fbx   filter=lfs", attributes);
            StringAssert.Contains("*.blend filter=lfs", attributes);
            Assert.IsTrue(File.Exists(Path.Combine(ProjectPaths.Repository, "art", "blender", "lifts", "cablecar", "cablecar.blend")));
            foreach (var (_, kit, _) in CableCarPrefabBuilder.Types)
            {
                foreach (var part in CableCarPrefabBuilder.TypeParts)
                {
                    Assert.IsTrue(File.Exists(Path.Combine(ProjectPaths.Project, CableCarPrefabBuilder.ModelPath(kit, part))), part);
                }
            }
        }
    }
}
