using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>Synthetic terrain and lines for the chairlift view tests.</summary>
    public static class ChairViewLines
    {
        public const float Spacing = 4f;

        public static ChairLiftModelInfo LoadInfo()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<ChairLiftModelInfo>("Assets/Mogul/Content/Prefabs/Lifts/Chair/ChairLiftModelInfo.asset");
#else
            return null;
#endif
        }

        /// <summary>A 2.4 × 2.4 km field whose altitude is <paramref name="altitude"/>(x, z).</summary>
        public static HeightField Field(Func<float, float, float> altitude)
        {
            const int size = 601;
            var field = new HeightField(size, size, Spacing);
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    field[x, z] = altitude(x * Spacing, z * Spacing);
                }
            }

            return field;
        }

        /// <summary>A slope rising northwards at <paramref name="degrees"/>.</summary>
        public static HeightField Slope(float degrees) => Field((x, z) => 1400f + z * math.tan(math.radians(degrees)));

        /// <summary>A straight line north from (1200, 200) with the given towers.</summary>
        public static ChairLift Lift(string typeId, float length, HeightField field, params ChairTower[] towers) =>
            new ChairLift(1, ChairCablePath.Build(new ChairLiftLine(typeId, new float2(1200f, 200f), new float2(1200f, 200f + length), towers), field));

        /// <summary>A line with towers every ~<paramref name="spacing"/> m, all <paramref name="height"/> m.</summary>
        public static ChairLift Even(string typeId, float length, HeightField field, float spacing = 200f, int height = 10)
        {
            var count = math.max(0, (int)math.ceil(length / spacing) - 1);
            return Lift(typeId, length, field, Enumerable.Range(1, count).Select(i => new ChairTower(length * i / (count + 1), height)).ToArray());
        }
    }

    /// <summary>ChairLiftView (chair task 5.1): stations, merged towers and turning bullwheels.</summary>
    public sealed class ChairLiftViewTests
    {
        private const int Pixels = 256;
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            Shader.SetGlobalFloat("_MogulNewSnowCm", 0f);
            foreach (var o in _created)
            {
                if (o != null)
                {
                    Object.Destroy(o);
                }
            }

            _created.Clear();
        }

        private T Track<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        [UnityTest]
        public IEnumerator Double_At3Point2_TurnsItsWheelsAt15Rpm_UpSideUphill()
        {
            var lift = ChairViewLines.Even(ChairLiftCatalogue.DoubleId, 600f, ChairViewLines.Slope(20f));
            var view = Track(ChairLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, ChairViewLines.LoadInfo(), lift).gameObject).GetComponent<ChairLiftView>();
            lift.Start();
            lift.SetTargetSpeed(3.2f);
            for (var i = 0; i < 80; i++)
            {
                ChairLiftSystem.Step(lift, 0.1f);
            }

            Assert.AreEqual(3.2f, lift.State.Speed, 1e-3f);
            Assert.AreEqual(15.3f, lift.WheelRpm, 0.05f, "3.2 / (2π × 2 m) × 60");

            // The point of the base wheel's groove on the up side (+X) must move up the line (+Z of the station).
            foreach (var station in new[] { view.BaseStation, view.TopStation })
            {
                view.UpdateWheels(1f);
                var wheel = station.transform.Find("Bullwheel");
                var upSide = station.transform.TransformPoint(new Vector3(lift.Path.Radius, ChairLiftCatalogue.StationCableHeight, 0f));
                var groove = wheel.InverseTransformPoint(upSide); // the bit of the wheel now on the up side
                var before = wheel.TransformPoint(groove);
                var angleBefore = view.WheelAngleDegrees;
                ChairLiftSystem.Step(lift, 0.1f);
                view.UpdateWheels(1f);
                var after = wheel.TransformPoint(groove);
                var forward = station.transform.forward;
                Assert.Greater(Vector3.Dot(after - before, forward), 0.25f, $"{station.name}: up side moves uphill");
                var turned = Mathf.DeltaAngle(angleBefore, view.WheelAngleDegrees);
                Assert.AreEqual(-15.28f * 360f / 60f * 0.1f, turned, 0.05f, $"{station.name}: degrees per 0.1 s step");
                Assert.AreEqual(Vector3.zero, wheel.localPosition);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator Stations_SitAtTheLineEnds_AndHeads_AtEveryTowerHeight()
        {
            var towers = new[]
            {
                new ChairTower(150f, 8), new ChairTower(300f, 14, ChairTowerHead.Compression), new ChairTower(450f, 20),
            };
            var lift = ChairViewLines.Lift(ChairLiftCatalogue.TripleId, 600f, ChairViewLines.Slope(18f), towers);
            var info = ChairViewLines.LoadInfo();
            var view = Track(ChairLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, info, lift).gameObject).GetComponent<ChairLiftView>();
            yield return null;

            Assert.AreEqual(lift.Path.BaseGroundAltitude - Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor, view.BaseStation.transform.position.y, 0.01f);
            Assert.AreEqual(lift.Path.TopGroundAltitude - Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor, view.TopStation.transform.position.y, 0.01f);
            Assert.AreEqual(1200f, view.TopStation.transform.position.x, 0.01f);
            Assert.AreEqual(800f, view.TopStation.transform.position.z, 0.01f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, view.BaseStation.transform.eulerAngles.y), 0.01f, "facing up the line (north)");

            Assert.AreEqual(ChairLiftModelInfo.LodCount, view.TowerMeshes.Length);
            Assert.AreEqual(1, view.GetComponentsInChildren<MeshRenderer>().Count(r => r.enabled && r.name.StartsWith("Towers_")), "one tower mesh drawn");
            var kit = info.Get(ChairLiftCatalogue.TripleId);
            var vertices = view.TowerMeshes[0].vertices;
            for (var i = 0; i < towers.Length; i++)
            {
                var ground = view.TowerGround(i);
                var head = view.TowerHead(i);
                Assert.AreEqual(ground.y + towers[i].Height, head.y, 1e-3f);
                Assert.AreEqual(lift.Path.Supports[i + 1].Altitude, head.y, 1e-3f, "head pivot at the cable point");
                var near = vertices.Where(v => Mathf.Abs(v.z - ground.z) < 2f).ToArray();
                var headMesh = towers[i].Head == ChairTowerHead.Compression ? kit.HeadCompression[0] : kit.HeadSupport[0];
                Assert.AreEqual(head.y + headMesh.bounds.max.y, near.Max(v => v.y), 0.01f, $"tower {i}: head on top");
                Assert.LessOrEqual(near.Min(v => v.y), ground.y + 0.01f, $"tower {i}: stands on the ground");
                // The mast is continuous: there is a vertex at every whole metre from the ground to the head socket.
                var mast = near.Where(v => Mathf.Abs(v.x - ground.x) < 0.4f).Select(v => v.y - ground.y).ToArray();
                for (var k = 0; k <= towers[i].Height - ChairLiftModelInfo.HeadOffset; k++)
                {
                    Assert.IsTrue(mast.Any(y => Mathf.Abs(y - k) < 0.01f), $"tower {i}: mast at {k} m");
                }
            }

            view.SetTowerLod(1);
            Assert.IsTrue(view.GetComponentsInChildren<MeshRenderer>().Single(r => r.enabled && r.name.StartsWith("Towers_")).name.EndsWith("LOD1"));
        }

        [UnityTest]
        public IEnumerator TallMast_Tapers_LadderKeepsItsWidth_AndSignsShowTheLiftNumber()
        {
            var towers = new[] { new ChairTower(300f, 20) };
            var lift = ChairViewLines.Lift(ChairLiftCatalogue.QuadId, 600f, ChairViewLines.Slope(15f), towers);
            var view = Track(ChairLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, ChairViewLines.LoadInfo(), lift).gameObject).GetComponent<ChairLiftView>();
            yield return null;

            // The line runs north, so the ladder is on the mast's south (-Z) face: measure the mast on its north half.
            var ground = view.TowerGround(0);
            var vertices = view.TowerMeshes[0].vertices.Where(v => Mathf.Abs(v.z - ground.z) < 1f && v.y < ground.y + 18.5f).ToArray();
            float Radius(float at) => vertices.Where(v => Mathf.Abs(v.y - ground.y - at) < 0.01f && v.z > ground.z && Mathf.Abs(v.x - ground.x) < 0.4f)
                .Max(v => new Vector2(v.x - ground.x, v.z - ground.z).magnitude);
            var foot = Radius(2f);
            var top = Radius(18f);
            Assert.AreEqual(0.34f * ChairLiftModelInfo.MastScale(2), foot, 0.01f, "mast radius at 2 m");
            Assert.AreEqual(foot * Mathf.Pow(ChairLiftModelInfo.MastTaper, 16), top, 0.01f, "the mast narrows evenly");

            // Ladder rails: the outermost vertices on the south face stay 0.45 m apart at the foot and at the top.
            float LadderWidth(float at)
            {
                // The rails are 1 m quads (vertices only at the segment joints): take the joints at at ± 0.5 m.
                var rails = vertices.Where(v => v.z < ground.z - 0.35f && Mathf.Abs(v.y - ground.y - at) < 0.55f).ToArray();
                return rails.Max(v => v.x) - rails.Min(v => v.x);
            }

            Assert.AreEqual(0.45f, LadderWidth(2.5f), 0.01f, "ladder at the foot");
            Assert.AreEqual(0.45f, LadderWidth(16.5f), 0.01f, "ladder at the top, unscaled");
            Assert.AreEqual(lift.Id, view.SignNumber, "the lift signs show the lift's number");
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator StationRoofs_UseSnowLit_AndWhitenWithTheBuildingSnowLevel()
        {
            var lift = ChairViewLines.Even(ChairLiftCatalogue.QuadId, 600f, ChairViewLines.Slope(15f));
            var view = Track(ChairLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, ChairViewLines.LoadInfo(), lift).gameObject).GetComponent<ChairLiftView>();
            Shader.SetGlobalVector("_MogulSnowColour", Color.white);
            Shader.SetGlobalVector("_MogulSnowShadeColour", new Color(0.9f, 0.93f, 1f, 1f));
            var light = Track(new GameObject("Test Sun")).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(75f, 30f, 0f);
            yield return null;

            foreach (var station in new[] { view.BaseStation, view.TopStation })
            {
                // The detailed stations carry the buildings' snow switch (game-art-detail-chair-lifts): the roofs follow the
                // building snow level (BuildingRoofDetail_*), bare at None and white at Moderate.
                var snowView = station.GetComponent<Mogul.Presentation.Lifts.LiftStationSnowView>();
                var renderers = station.GetComponentsInChildren<MeshRenderer>().Where(r => r.name != "Bullwheel").ToArray();
                Assert.IsTrue(renderers.SelectMany(r => r.sharedMaterials).Any(m => m.shader.name.StartsWith("Mogul/SnowLit")), $"{station.name}: SnowLit (detail) roof slot");
                var bounds = renderers[0].bounds;
                foreach (var r in renderers)
                {
                    bounds.Encapsulate(r.bounds);
                }

                var cam = Track(new GameObject("Test Camera")).AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.z) * 1.05f;
                cam.transform.SetPositionAndRotation(bounds.center + Vector3.up * 80f, Quaternion.Euler(90f, view.BaseStation.transform.eulerAngles.y, 0f));
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.magenta;
                cam.farClipPlane = 200f;
                cam.enabled = false;

                snowView.SetSnowLevelOverride(Mogul.Simulation.Snow.BuildingSnowLevel.None);
                var clear = WhiteShare(Render(cam, $"chair-{station.name}-none.png"));
                snowView.SetSnowLevelOverride(Mogul.Simulation.Snow.BuildingSnowLevel.Moderate);
                var snowed = WhiteShare(Render(cam, $"chair-{station.name}-moderate.png"));
                Assert.Greater(snowed, clear + 0.05f, $"{station.name}: the roofs collect snow ({clear:P0} → {snowed:P0})");
            }
        }

        private static float WhiteShare(Color[] pixels)
        {
            int white = 0, total = 0;
            foreach (var c in pixels)
            {
                if (c.r > 0.9f && c.b > 0.9f && c.g < 0.1f)
                {
                    continue;
                }

                total++;
                var min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                var max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                if (min > 0.55f && max - min < 0.2f)
                {
                    white++;
                }
            }

            return total == 0 ? 0f : (float)white / total;
        }

        private Color[] Render(Camera cam, string file)
        {
            var rt = Track(new RenderTexture(Pixels, Pixels, 24, RenderTextureFormat.ARGB32));
            cam.targetTexture = rt;
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = Track(new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false));
            texture.ReadPixels(new Rect(0, 0, Pixels, Pixels), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;
            var dir = Path.Combine(Application.dataPath, "..", "..", "Builds", "TestResults");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, file), texture.EncodeToPNG());
            return texture.GetPixels();
        }
#endif
    }
}
