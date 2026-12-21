#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using Mogul.Presentation.Lifts.CableCar;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The cable car view (game-play-cable-car task 6.1): the plinth meets steep ground with no gap, the ropes pass over
    /// every saddle, a 3,500 m line with three towers stays within 80,000 triangles at full detail, and the cabins follow
    /// the simulation with doors, swing and riders.
    /// </summary>
    public sealed class CableCarViewTests
    {
        public const string InfoPath = "Assets/Mogul/Content/Prefabs/Lifts/CableCar/CableCarModelInfo.asset";
        public const int TriangleCap = 80000;   // the 3,500 m line at full detail (game-art-detail-cable-cars 1.2)

        private static readonly float2 Base = new float2(1000f, 200f);

        private GameObject _root;

        private static CableCarModelInfo Info => AssetDatabase.LoadAssetAtPath<CableCarModelInfo>(InfoPath);

        [SetUp]
        public void MakeRoot() => _root = new GameObject("cable car view test");

        [TearDown]
        public void DropRoot() => Object.DestroyImmediate(_root);

        /// <summary>A valley floor at 1,500 m rising evenly to a top station whose footprint lies on a 40° face.</summary>
        private static Func<float, float, float> Ground(float length) => (x, z) =>
        {
            var a = z - Base.y;
            var top = 1500f + length * 0.5f;
            return a < length ? 1500f + math.max(0f, a) * 0.5f : top + (a - length) * math.tan(math.radians(40f));
        };

        private static CableCarPath Path(string typeId, float length, params float[] towers)
        {
            var ground = Ground(length);
            var line = new CableCarLine(typeId, Base, Base + new float2(0f, length),
                towers.Select(a => new CableCarTower(a, 40)).ToArray());
            return CableCarPath.Build(line, ground);
        }

        [Test]
        public void Info_HasEveryType()
        {
            Assert.IsNotNull(Info, InfoPath);
            foreach (var type in CableCarCatalogue.All)
            {
                Assert.IsNotNull(Info.Get(type.Id), type.Id);
            }
        }

        [Test]
        public void Plinth_MeetsThe40DegreeGround_WithNoGap()
        {
            var length = 2000f;
            var ground = Ground(length);
            var view = CableCarView.CreatePreview(Mogul.Simulation.Terrain.MapProfile.Base, _root.transform, Info, Path(CableCarCatalogue.CableCar100Id, length), ground);
            var deck = view.Path.TopGroundAltitude;
            var samples = view.PlinthSamples().ToList();
            Assert.Greater(samples.Count, 40);
            var range = samples.Max(s => ground(s.Bottom.x, s.Bottom.z)) - samples.Min(s => ground(s.Bottom.x, s.Bottom.z));
            Assert.GreaterOrEqual(range, 18f, "the footprint spans steep ground");
            Assert.LessOrEqual(range, 25f);
            var below = 0;
            foreach (var (bottom, top) in samples)
            {
                var g = ground(bottom.x, bottom.z);
                Assert.AreEqual(deck, top.y, 1e-3f, "the plinth starts at the deck");
                Assert.LessOrEqual(bottom.y, g - CableCarView.PlinthBury + 1e-3f, $"no gap at ({bottom.x:0.0}, {bottom.z:0.0})");
                if (g < deck - 1f)
                {
                    below++;
                }
            }

            Assert.Greater(below, 0, "part of the deck stands above the ground, skirted down to it");
            Assert.Greater(view.PlinthMesh.triangles.Length / 3, 0);
        }

        /// <summary>game-art-detail-cable-cars 5.3: the generated plinth carries UV1 in metres, the stone kind and the foot
        /// weathering, so its texture has the same scale on a 4 m and a 20 m plinth.</summary>
        [Test]
        public void Plinth_HasTheSameTextureScale_OnA4mAndA20mPlinth_WithTheStoneKindAndFootWeathering()
        {
            var outline = new[] { new Vector3(0f, 0f, 0f), new Vector3(16f, 0f, 0f), new Vector3(16f, 0f, 24f), new Vector3(0f, 0f, 24f) };
            var scales = new float[2];
            var heights = new[] { 4f, 20f };
            for (var h = 0; h < heights.Length; h++)
            {
                var deck = 1000f;
                var ground = deck - heights[h];
                var mesh = CableCarView.PlinthGeometry(outline, deck, (x, z) => ground);
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), "Detail UV");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), "AO colour");
                var v = mesh.vertices;
                var uv1 = new System.Collections.Generic.List<Vector2>();
                mesh.GetUVs(1, uv1);
                var c = mesh.colors32;
                // Texture scale: Detail UV units per metre, down the wall and along it.
                var down = (uv1[0].y - uv1[2].y) / (v[0].y - v[2].y);
                var acrossUv = uv1[3].x - uv1[0].x;
                var across = Vector3.Distance(new Vector3(v[3].x, 0f, v[3].z), new Vector3(v[0].x, 0f, v[0].z));
                Assert.AreEqual(1f, acrossUv / across, 1e-4f, $"{heights[h]} m plinth: 1 Detail UV unit per metre along");
                scales[h] = down;
                Assert.IsTrue(c.All(col => col.g == CableCarView.PlinthKind), "the stone detail kind on every vertex");
                Assert.AreEqual(255, c[0].r, 1, "full light at the deck edge");
                Assert.AreEqual(255, c[1].r, 1, "full light from 0.6 m above the ground");
                Assert.Less(c[2].r, (int)(CableCarView.PlinthFootAo * 255f), "the foot is weathered darker (buried below the ground)");
                var atGround = Mathf.Lerp(c[2].r, c[1].r, (ground - v[2].y) / (v[1].y - v[2].y)) / 255f;
                Assert.AreEqual(CableCarView.PlinthFootAo, atGround, 0.02f, "84 % at the ground");
            }

            Assert.AreEqual(scales[0], scales[1], 1e-4f, "same texture scale on a 4 m and a 20 m plinth");
            Assert.AreEqual(1f, scales[0], 1e-4f, "1 Detail UV unit per metre down the wall");
        }

        /// <summary>game-art-detail-cable-cars 5.2: the merged towers keep the Detail UV and the AO colour on one detail
        /// material per LOD; the stations carry only the detail materials and the cabin glass, and their Heavy caps show
        /// only at Heavy.</summary>
        [Test]
        public void MergedTowersKeepTheDetailChannels_StationsUseTheDetailMaterials_AndShowTheHeavyCapOnlyAtHeavy()
        {
            var path = Path(CableCarCatalogue.CableCar100Id, 2400f, 800f, 1600f);
            var view = CableCarView.CreatePreview(Mogul.Simulation.Terrain.MapProfile.Base, _root.transform, Info, path, Ground(2400f));
            Assert.AreEqual(CableCarModelInfo.LodCount, view.TowerMeshes.Length);
            foreach (var mesh in view.TowerMeshes)
            {
                Assert.AreEqual(1, mesh.subMeshCount, $"{mesh.name}: one draw per LOD");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), $"{mesh.name}: Detail UV kept");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), $"{mesh.name}: AO colour kept");
                Assert.IsTrue(mesh.colors32.Any(c => c.r < 250), $"{mesh.name}: the baked AO survives the merge");
            }

            foreach (var r in view.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("Towers_") || r.name == "Plinth"))
            {
                Assert.AreEqual(Info.Palette, r.sharedMaterial, $"{r.name}: the palette detail material");
            }

            Assert.AreEqual("Mogul/PaletteDetail", Info.Palette.shader.name, "the palette detail material");
            var allowedRoofs = new[] { "Mogul/SnowLitDetail" };
            foreach (var station in new[] { view.BaseStation, view.TopStation })
            {
                var materials = station.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.transform.IsChildOf(station.transform.Find("Bullwheel")))
                    .SelectMany(r => r.sharedMaterials).Distinct().ToArray();
                foreach (var m in materials)
                {
                    Assert.IsTrue(m == Info.Palette || m.shader.name == "Mogul/PaletteDetail" || allowedRoofs.Any(s => m.shader.name.StartsWith(s)),
                        $"{station.name}: {m.name} ({m.shader.name}) is a detail material");
                }

                var snow = station.GetComponent<Mogul.Presentation.Lifts.LiftStationSnowView>();
                Assert.IsNotNull(snow, $"{station.name}: the snow switch");
                Assert.IsNotEmpty(snow.HeavyCaps);
                foreach (var level in (Mogul.Simulation.Snow.BuildingSnowLevel[])Enum.GetValues(typeof(Mogul.Simulation.Snow.BuildingSnowLevel)))
                {
                    snow.SetSnowLevelOverride(level);
                    var heavy = level == Mogul.Simulation.Snow.BuildingSnowLevel.Heavy;
                    Assert.IsTrue(snow.HeavyCaps.All(c => c.activeSelf == heavy), $"{station.name}: Heavy cap at {level} = {heavy}");
                }
            }
        }

        [Test]
        public void Ropes_PassOverEverySaddle()
        {
            var view = CableCarView.CreatePreview(Mogul.Simulation.Terrain.MapProfile.Base, _root.transform, Info, Path(CableCarCatalogue.CableCar100Id, 2400f, 700f, 1500f), Ground(2400f));
            Assert.AreEqual(6, view.RopeLines.Count, "four track ropes and two haul ropes");
            var frame = view.Path.Line.Frame;
            foreach (var (along, saddle) in view.Path.Supports)
            {
                for (var r = 0; r < 4; r++)
                {
                    var hit = view.RopeLines[r].Any(p => math.abs(frame.ToLocal(new float2(p.x, p.z)).y - along) < 0.01f && math.abs(p.y - saddle) < 0.01f);
                    Assert.IsTrue(hit, $"track rope {r} over the saddle at {along:0} m");
                }

                for (var r = 4; r < 6; r++)
                {
                    var hit = view.RopeLines[r].Any(p => math.abs(frame.ToLocal(new float2(p.x, p.z)).y - along) < 0.01f
                                                          && math.abs(p.y - saddle - CableCarModelInfo.HaulRopeAbove) < 0.01f);
                    Assert.IsTrue(hit, $"haul rope {r} over the rollers at {along:0} m");
                }
            }

            // Tracks 12 m apart, each rope 0.5 m either side of its track centre.
            var xs = view.RopeLines.Take(4).Select(l => frame.ToLocal(new float2(l[1].x, l[1].z)).x).OrderBy(x => x).ToArray();
            CollectionAssert.AreEqual(new[] { -6.5f, -5.5f, 5.5f, 6.5f }, xs.Select(x => (float)Math.Round(x, 2)).ToArray());
        }

        [Test]
        public void LongestLineWithThreeTowers_StaysWithinTheTriangleBudget()
        {
            var path = Path(CableCarCatalogue.CableCar150Id, 3130f, 780f, 1565f, 2350f);
            Assert.AreEqual(3500.0, path.Length, 60.0, "a 3,500 m cabin path");
            var view = CableCarView.Create(Mogul.Simulation.Terrain.MapProfile.Base, _root.transform, Info, new CableCar(1, path), Ground(3130f));
            var triangles = view.FullDetailTriangles();
            Debug.Log($"[CableCarView] 3,500 m Cable car 150 with 3 towers: {triangles} triangles at full detail");
            Assert.LessOrEqual(triangles, TriangleCap);
            Assert.AreEqual(2, view.TowerMeshes.Length, "towers merged per LOD");
        }

        [UnityTest]
        public IEnumerator Cabins_FollowTheSimulation_DoorsSwingWheelAndRiders()
        {
            var path = Path(CableCarCatalogue.CableCar100Id, 1600f);
            var car = new CableCar(1, path);
            var view = CableCarView.Create(Mogul.Simulation.Terrain.MapProfile.Base, _root.transform, Info, car, Ground(1600f));
            view.Refresh();
            Assert.IsTrue(view.CabinsOpen[0].activeSelf && !view.CabinsClosed[0].activeSelf, "dwelling: doors open");
            Assert.Less(Vector3.Distance(view.CabinPivots[0].localPosition, (Vector3)car.CabinPosition(0) + Vector3.up * CableCarModelInfo.Hanger), 1e-3f);
            car.SetRiders(0, 37);
            Assert.AreEqual(37, view.RiderCount(0));

            for (var i = 0; i < 150 * 30; i++)
            {
                CableCarSystem.Step(car, 1.0 / 30.0);
            }

            view.Refresh();
            yield return null;
            Assert.AreEqual(CableCarPhase.Travel, car.State.Phase);
            Assert.IsTrue(view.CabinsClosed[0].activeSelf && !view.CabinsOpen[0].activeSelf, "travelling: doors closed");
            Assert.Less(Vector3.Distance(view.CabinPivots[1].localPosition, (Vector3)car.CabinPosition(1) + Vector3.up * CableCarModelInfo.Hanger), 1e-3f);
            Assert.AreNotEqual(0f, view.WheelAngleDegrees, "the bullwheels turn with the haul rope");
            Assert.Less(Quaternion.Angle(view.BaseWheel.localRotation, Quaternion.Euler(0f, view.WheelAngleDegrees, 0f)), 0.1f);
            Assert.Less(Quaternion.Angle(view.TopWheel.localRotation, view.BaseWheel.localRotation), 0.1f, "both wheels turn together");
            Assert.AreNotEqual(0f, car.Swing[0], "the cabin swings while it accelerates");
            var yaw = Quaternion.Euler(0f, path.Line.Frame.YawDegrees, 0f);
            Assert.Less(Quaternion.Angle(view.CabinPivots[0].localRotation, yaw * Quaternion.Euler(car.Swing[0] * Mathf.Rad2Deg, 0f, 0f)), 0.01f,
                "about its carriage");
        }
    }
}
#endif
