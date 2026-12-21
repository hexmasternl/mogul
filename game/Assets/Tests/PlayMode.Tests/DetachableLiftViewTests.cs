using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Lifts.Detachable;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>Synthetic lines for the detachable lift view tests (on the chair tests' synthetic terrain).</summary>
    public static class DetachableViewLines
    {
        public static DetachableLiftModelInfo LoadInfo()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<DetachableLiftModelInfo>("Assets/Mogul/Content/Prefabs/Lifts/Detachable/DetachableLiftModelInfo.asset");
#else
            return null;
#endif
        }

        /// <summary>A straight line north from (1200, 200) with the given towers.</summary>
        public static DetachableLift Lift(string typeId, float length, HeightField field, params ChairTower[] towers) =>
            new DetachableLift(1, DetachableCablePath.Build(new DetachableLiftLine(typeId, new float2(1200f, 200f), new float2(1200f, 200f + length), towers), field));

        /// <summary>A line with towers every ~<paramref name="spacing"/> m, all <paramref name="height"/> m.</summary>
        public static DetachableLift Even(string typeId, float length, HeightField field, float spacing = 250f, int height = 12)
        {
            var count = math.max(0, (int)math.ceil(length / spacing) - 1);
            return Lift(typeId, length, field, Enumerable.Range(1, count).Select(i => new ChairTower(length * i / (count + 1), height)).ToArray());
        }
    }

    /// <summary>
    /// DetachableLiftView (detachable tasks 5.1–5.4): terminals, merged towers, turning bullwheels, the cable loop,
    /// the instanced chairs in their poses and the swing weighted by the rail.
    /// </summary>
    public sealed class DetachableLiftViewTests
    {
        private const float Dt = 0.1f;
        private const int Pixels = 256;
        private const int CableLayer = 31;
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            Shader.SetGlobalFloat("_MogulNewSnowCm", 0f);
            foreach (var o in _created.Where(o => o != null))
            {
                Object.Destroy(o);
            }

            _created.Clear();
        }

        private T Track<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        private DetachableLiftView View(DetachableLift lift) =>
            Track(DetachableLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, DetachableViewLines.LoadInfo(), lift).gameObject).GetComponent<DetachableLiftView>();

        /// <summary>The world matrix chair <paramref name="chair"/> was drawn with by the last PlaceChairs (forced LOD 0).</summary>
        private static Matrix4x4 MatrixOf(DetachableLiftView view, int chair)
        {
            var chairs = view.Chairs;
            var pose = chairs.DrawnPose(chair);
            var n = Enumerable.Range(0, chair).Count(i => chairs.DrawnPose(i) == pose);
            return chairs.Matrix(DetachableChairDrawer.Bucket(pose, 0), n);
        }

        private static Vector3 SimulatedGrip(DetachableLiftView view, int chair) =>
            view.transform.TransformPoint((Vector3)view.Lift.Track.Evaluate(view.Lift.ChairX(chair)).Position);

        // --- 5.1 terminals, towers and wheels -------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Quad_At5_TurnsItsWheelsAt17Rpm_UpSideUphill()
        {
            var lift = DetachableViewLines.Even(DetachableLiftCatalogue.QuadId, 1000f, ChairViewLines.Slope(20f));
            var view = View(lift);
            lift.Start();
            for (var i = 0; i < 120; i++)
            {
                DetachableLiftSystem.Step(lift, Dt);
            }

            Assert.AreEqual(5f, lift.State.Speed, 1e-3f);
            Assert.AreEqual(17.05f, lift.WheelRpm, 0.05f, "5.0 / (2π × 2.8 m) × 60");
            foreach (var terminal in new[] { view.BaseTerminal, view.TopTerminal })
            {
                view.UpdateWheels(1f);
                var wheel = terminal.transform.Find("Bullwheel");
                var upSide = terminal.transform.TransformPoint(new Vector3(lift.Path.Radius, DetachableLiftCatalogue.StationCableHeight, 0f));
                var groove = wheel.InverseTransformPoint(upSide);
                var before = wheel.TransformPoint(groove);
                var angleBefore = view.WheelAngleDegrees;
                DetachableLiftSystem.Step(lift, Dt);
                view.UpdateWheels(1f);
                var after = wheel.TransformPoint(groove);
                Assert.Greater(Vector3.Dot(after - before, terminal.transform.forward), 0.4f, $"{terminal.name}: up side moves uphill");
                Assert.AreEqual(-17.05f * 360f / 60f * Dt, Mathf.DeltaAngle(angleBefore, view.WheelAngleDegrees), 0.05f, $"{terminal.name}: degrees per step");
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator Terminals_SitAtTheLineEnds_AndHeads_AtEveryTowerHeight()
        {
            var towers = new[] { new ChairTower(250f, 8), new ChairTower(500f, 25, ChairTowerHead.Compression), new ChairTower(750f, 16) };
            var lift = DetachableViewLines.Lift(DetachableLiftCatalogue.SixId, 1000f, ChairViewLines.Slope(18f), towers);
            var info = DetachableViewLines.LoadInfo();
            var view = View(lift);
            yield return null;

            Assert.AreEqual(lift.Path.BaseGroundAltitude - Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor, view.BaseTerminal.transform.position.y, 0.01f);
            Assert.AreEqual(lift.Path.TopGroundAltitude - Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor, view.TopTerminal.transform.position.y, 0.01f);
            Assert.AreEqual(1200f, view.TopTerminal.transform.position.x, 0.01f);
            Assert.AreEqual(1200f, view.TopTerminal.transform.position.z, 0.01f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, view.BaseTerminal.transform.eulerAngles.y), 0.01f, "facing up the line");

            Assert.AreEqual(1, view.GetComponentsInChildren<MeshRenderer>().Count(r => r.enabled && r.name.StartsWith("Towers_")), "one tower mesh drawn");
            var kit = info.Get(DetachableLiftCatalogue.SixId);
            var vertices = view.TowerMeshes[0].vertices;
            for (var i = 0; i < towers.Length; i++)
            {
                var ground = view.TowerGround(i);
                var head = view.TowerHead(i);
                Assert.AreEqual(lift.Path.Supports[i + DetachableCablePath.FirstTower].Altitude, head.y, 1e-3f, "head pivot at the cable point");
                var near = vertices.Where(v => Mathf.Abs(v.z - ground.z) < 2f).ToArray();
                var headMesh = towers[i].Head == ChairTowerHead.Compression ? kit.HeadCompression[0] : kit.HeadSupport[0];
                Assert.AreEqual(head.y + headMesh.bounds.max.y, near.Max(v => v.y), 0.01f, $"tower {i}: head on top");
                Assert.LessOrEqual(near.Min(v => v.y), ground.y + 0.01f, $"tower {i}: stands on the ground");
                var mast = near.Where(v => Mathf.Abs(v.x - ground.x) < 0.5f).Select(v => v.y - ground.y).ToArray();
                for (var k = 0; k <= towers[i].Height - DetachableLiftModelInfo.HeadOffset; k++)
                {
                    Assert.IsTrue(mast.Any(y => Mathf.Abs(y - k) < 0.01f), $"tower {i}: mast at {k} m");
                }
            }

            view.SetTowerLod(1);
            Assert.IsTrue(view.GetComponentsInChildren<MeshRenderer>().Single(r => r.enabled && r.name.StartsWith("Towers_")).name.EndsWith("LOD1"));
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator TerminalRoofs_UseSnowLit_AndWhitenWithTheBuildingSnowLevel_AndSignsShowTheLiftNumber()
        {
            var lift = DetachableViewLines.Even(DetachableLiftCatalogue.EightId, 1000f, ChairViewLines.Slope(15f));
            var view = View(lift);
            Shader.SetGlobalVector("_MogulSnowColour", Color.white);
            Shader.SetGlobalVector("_MogulSnowShadeColour", new Color(0.9f, 0.93f, 1f, 1f));
            var light = Track(new GameObject("Test Sun")).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(75f, 30f, 0f);
            yield return null;

            Assert.AreEqual(lift.Id, view.SignNumber, "the terminals' lift signs show the lift's number");
            foreach (var terminal in new[] { view.BaseTerminal, view.TopTerminal })
            {
                // The detailed terminals carry the buildings' snow switch (game-art-detail-detachable-lifts 4.1): the
                // curved roof follows the building snow level (BuildingRoofDetail_*), bare at None, white at Moderate.
                var snowView = terminal.GetComponent<Mogul.Presentation.Lifts.LiftStationSnowView>();
                Assert.IsNotNull(snowView, $"{terminal.name}: snow switch");
                var renderers = terminal.GetComponentsInChildren<MeshRenderer>().Where(r => !r.transform.IsChildOf(terminal.transform.Find("Bullwheel"))).ToArray();
                Assert.IsTrue(renderers.SelectMany(r => r.sharedMaterials).Any(m => m.shader.name.StartsWith("Mogul/SnowLit")), $"{terminal.name}: SnowLit (detail) roof slot");
                var bounds = renderers[0].bounds;
                foreach (var r in renderers)
                {
                    bounds.Encapsulate(r.bounds);
                }

                var cam = Track(new GameObject("Test Camera")).AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.z) * 1.05f;
                cam.transform.SetPositionAndRotation(bounds.center + Vector3.up * 80f, Quaternion.Euler(90f, 0f, 0f));
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.magenta;
                cam.farClipPlane = 200f;
                cam.enabled = false;
                snowView.SetSnowLevelOverride(Mogul.Simulation.Snow.BuildingSnowLevel.None);
                var clear = WhiteShare(Render(cam, Pixels, Pixels, $"detachable-{terminal.name}-none.png"));
                snowView.SetSnowLevelOverride(Mogul.Simulation.Snow.BuildingSnowLevel.Moderate);
                var snowed = WhiteShare(Render(cam, Pixels, Pixels, $"detachable-{terminal.name}-moderate.png"));
                Assert.Greater(snowed, clear + 0.05f, $"{terminal.name}: the roof collects snow ({clear:P0} → {snowed:P0})");
            }
        }
#endif

        // --- 5.2 cable ------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Cable_IsOneClosedLoop_ThroughEverySheaveAndBothWheels()
        {
            var lift = DetachableViewLines.Even(DetachableLiftCatalogue.QuadId, 1200f, ChairViewLines.Slope(20f));
            var view = View(lift);
            yield return null;

            Assert.AreEqual("Mogul/Cable", view.Cable.sharedMaterial.shader.name);
            var mesh = view.Cable.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(1, mesh.subMeshCount);
            var points = mesh.vertexCount / 2;
            var indices = mesh.GetIndices(0);
            Assert.AreEqual(points * 6, indices.Length, "a ring of quads, the last joining the first");
            Assert.AreEqual(points, TowCableMesh.Simplify(lift.Loop).Length);

            var r = view.Path.Radius;
            var frame = lift.Line.Frame;
            var vertices = mesh.vertices;
            var centres = Enumerable.Range(0, points).Select(i => (vertices[2 * i] + vertices[2 * i + 1]) * 0.5f).ToArray();
            for (var i = 0; i < lift.Line.Towers.Count; i++)
            {
                var (along, altitude) = view.Path.Supports[i + DetachableCablePath.FirstTower];
                foreach (var side in new[] { r, -r })
                {
                    var sheave = frame.ToMap(new float2(side, along));
                    var p = new Vector3(sheave.x, altitude, sheave.y);
                    var nearest = Enumerable.Range(0, points).Min(k => ToSegment(p, centres[k], centres[(k + 1) % points]));
                    Assert.LessOrEqual(nearest, 0.1f, $"tower {i}, {(side > 0 ? "up" : "down")} side");
                }
            }

            var local = centres.Select(v => frame.ToLocal(new float2(v.x, v.z))).ToArray();
            Assert.AreEqual(-r, local.Min(p => p.y), 0.05f, "around the base wheel");
            Assert.AreEqual(lift.Line.HorizontalLength + r, local.Max(p => p.y), 0.05f, "around the top wheel");
            Assert.AreEqual(r, local.Max(p => p.x), 0.02f, "up side");
            Assert.AreEqual(-r, local.Min(p => p.x), 0.02f, "down side");
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator Cable_IsAnUnbrokenLine_AtTheGameCameraDistance()
        {
            var lift = DetachableViewLines.Even(DetachableLiftCatalogue.SixId, 1000f, ChairViewLines.Slope(20f));
            var view = View(lift);
            view.Cable.gameObject.layer = CableLayer;
            yield return null;

            const int width = 1280, height = 720;
            var line = lift.Line;
            var baseWheel = view.transform.TransformPoint(new Vector3(line.BaseGround.x, view.Path.Supports[0].Altitude, line.BaseGround.y));
            var topWheel = view.transform.TransformPoint(new Vector3(line.TopGround.x, view.Path.Supports[view.Path.Supports.Count - 1].Altitude, line.TopGround.y));
            var mid = Vector3.Lerp(baseWheel, topWheel, 0.5f);
            var across = new Vector3(line.Frame.Right.x, 0f, line.Frame.Right.y);
            var cam = Track(new GameObject("Cable camera")).AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = 60f;
            cam.aspect = (float)width / height;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 2000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.cullingMask = 1 << CableLayer;
            cam.transform.position = mid + across * 600f + Vector3.up * 60f;
            cam.transform.LookAt(mid);
            var texture = RenderTexture2D(cam, width, height);
            var review = Path.Combine(Application.dataPath, "..", "..", "art", "blender", "lifts", "detachable", "unity_cable_six_1000m_from_600m.png");
            File.WriteAllBytes(review, texture.EncodeToPNG());

            var pixels = texture.GetPixels32();
            var a = cam.WorldToViewportPoint(baseWheel).x * width;
            var b = cam.WorldToViewportPoint(topWheel).x * width;
            var from = Mathf.Max(0, (int)Mathf.Min(a, b) + 4);
            var to = Mathf.Min(width - 1, (int)Mathf.Max(a, b) - 4);
            Assert.Greater(to - from, 400, "the line spans the image");
            var gaps = 0;
            for (var x = from; x <= to; x++)
            {
                var dark = false;
                for (var y = 0; y < height && !dark; y++)
                {
                    var p = pixels[y * width + x];
                    dark = p.r < 160 && p.g < 160 && p.b < 160;
                }

                gaps += dark ? 0 : 1;
            }

            Assert.AreEqual(0, gaps, "every column between the wheels shows cable");
        }
#endif

        // --- 5.3 chairs -----------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Seats_StayLevel_OnA40DegreeSpan_AndGripsAreTheSimulationPositions()
        {
            var lift = DetachableViewLines.Even(DetachableLiftCatalogue.EightId, 1000f, ChairViewLines.Slope(40f));
            var view = View(lift);
            view.ForceChairLod = 0;
            yield return null;

            for (var step = 0; step < 50; step++)
            {
                DetachableLiftSystem.Step(lift, Dt);
                view.PlaceChairs(Vector3.zero, 1f, false);
                for (var i = 0; i < lift.ChairCount; i++)
                {
                    var m = MatrixOf(view, i);
                    Assert.AreEqual(0f, Vector3.Angle(m.GetColumn(1), Vector3.up), 0.01f, $"chair {i} hangs plumb (no swing yet)");
                    Assert.Less(Vector3.Distance(m.GetColumn(3), SimulatedGrip(view, i)), 0.05f, $"chair {i} at its grip");
                }
            }
        }

        [UnityTest]
        public IEnumerator Chairs_FaceTheNewDirection_AfterEachTurnaround()
        {
            var lift = DetachableViewLines.Even(DetachableLiftCatalogue.QuadId, 1000f, ChairViewLines.Slope(20f));
            var view = View(lift);
            view.ForceChairLod = 0;
            yield return null;

            var uphill = new Vector3(lift.Line.Frame.Forward.x, 0f, lift.Line.Frame.Forward.y);
            var track = lift.Track;
            var checkedUp = 0;
            var checkedDown = 0;
            for (var step = 0; step < 100; step++)
            {
                DetachableLiftSystem.Step(lift, Dt);
                view.PlaceChairs(Vector3.zero, 1f, false);
                for (var i = 0; i < lift.ChairCount; i++)
                {
                    var x = view.Chairs.DrawnX(i);
                    var facing = (Vector3)MatrixOf(view, i).GetColumn(2);
                    if (x > 0.5 && x < lift.Loop.UpEnd - 0.5)
                    {
                        Assert.Greater(Vector3.Dot(facing, uphill), 0.999f, $"chair {i} at {x:0.0} faces uphill");
                        checkedUp++;
                    }
                    else if (x > lift.Loop.TopWheelEnd + 0.5 && x < lift.Loop.DownEnd - 0.5)
                    {
                        Assert.Less(Vector3.Dot(facing, uphill), -0.999f, $"chair {i} at {x:0.0} faces downhill");
                        checkedDown++;
                    }
                }
            }

            Assert.Greater(checkedUp, 1000);
            Assert.Greater(checkedDown, 1000);
        }

        [UnityTest]
        public IEnumerator Poses_MatchTheSimulation_AndEachNonEmptyBucket_IsOneDrawCallPerSubmesh()
        {
            var lift = DetachableViewLines.Even(DetachableLiftCatalogue.SixId, 1000f, ChairViewLines.Slope(20f));
            var view = View(lift);
            view.ForceChairLod = 0;
            lift.SetCovers(true);
            yield return null;

            var seen = new HashSet<DetachableChairPose>();
            var wantsCover = true;
            for (var step = 0; step < 1500; step++)
            {
                DetachableLiftSystem.Step(lift, Dt);
                for (var i = 0; i < lift.ChairCount; i++)
                {
                    var x = lift.ChairX(i);
                    if (lift.RidersOn(i) == 0 && x >= lift.Track.LoadLineX && x < lift.Track.LoadLineX + 1.0)
                    {
                        lift.SetRiders(i, 1 + step % 6, wantsCover);
                        wantsCover = !wantsCover;
                    }
                }

                if (step == 1000)
                {
                    lift.SetCovers(false);
                }

                if (step % 5 != 0)
                {
                    continue;
                }

                view.PlaceChairs(Vector3.zero, 1f, true);
                var chairs = view.Chairs;
                for (var i = 0; i < lift.ChairCount; i++)
                {
                    Assert.AreEqual(lift.PoseOf(i, chairs.DrawnX(i)), chairs.DrawnPose(i), $"chair {i} at {chairs.DrawnX(i):0.0}");
                    seen.Add(chairs.DrawnPose(i));
                }

                var expected = 0;
                for (var b = 0; b < DetachableChairDrawer.Buckets; b++)
                {
                    if (chairs.Count(b) > 0)
                    {
                        expected += DetachableLiftModelInfo.Kit.HasCover((DetachableChairPose)(b / DetachableLiftModelInfo.LodCount)) ? 2 : 1;
                    }
                }

                Assert.AreEqual(expected, chairs.DrawCalls, "one call per non-empty bucket, plus one for its covers");
                Assert.AreEqual(lift.ChairCount, Enumerable.Range(0, DetachableChairDrawer.Buckets).Sum(chairs.Count));
            }

            Assert.AreEqual(DetachableLiftModelInfo.PoseCount, seen.Count, "every pose drawn: " + string.Join(", ", seen));
        }

        // --- 5.4 swing ------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator StopFrom5_SwingsCableChairsForward_NotRailChairs_AndIsStillWithin10Seconds()
        {
            var lift = DetachableViewLines.Even(DetachableLiftCatalogue.QuadId, 1000f, ChairViewLines.Slope(20f));
            var view = View(lift);
            view.ForceChairLod = 0;
            yield return null;

            for (var i = 0; i < 400; i++)
            {
                DetachableLiftSystem.Step(lift, Dt);
                view.StepSwing(Dt);
            }

            Assert.AreEqual(5f, lift.State.Speed, 1e-3f);
            Assert.Less(Mathf.Abs(view.Swing.Theta), 1e-3f, "steady at full speed");

            lift.Stop();
            var maxForward = 0f;
            var maxAbs = 0f;
            var standstill = -1;
            for (var step = 0; step < 400; step++)
            {
                DetachableLiftSystem.Step(lift, Dt);
                view.StepSwing(Dt);
                view.PlaceChairs(Vector3.zero, 1f, false);
                var track = lift.Track;
                for (var i = 0; i < lift.ChairCount; i++)
                {
                    var m = MatrixOf(view, i);
                    var x = view.Chairs.DrawnX(i);
                    var hanger = (Vector3)m.GetColumn(1);
                    var forward = Vector3.ProjectOnPlane(m.GetColumn(2), Vector3.up).normalized;
                    // Positive: the seat (below the grip) swings towards the travel direction.
                    var angle = Mathf.Asin(Mathf.Clamp(-Vector3.Dot(hanger, forward), -1f, 1f)) * Mathf.Rad2Deg;
                    if (track.SwingWeight(x) == 0f)
                    {
                        Assert.AreEqual(0f, angle, 1e-3f, $"chair {i} on the rail at {x:0.0} does not swing");
                    }
                    else if (track.SwingWeight(x) == 1f)
                    {
                        Assert.AreEqual(view.Swing.Theta * Mathf.Rad2Deg, angle, 0.01f, $"chair {i} on the cable takes the lift's swing");
                        maxForward = Mathf.Max(maxForward, angle);
                        maxAbs = Mathf.Max(maxAbs, Mathf.Abs(angle));
                    }

                    Assert.Less(Vector3.Distance(m.GetColumn(3), SimulatedGrip(view, i)), 0.05f, $"chair {i} grip unchanged");
                }

                if (standstill < 0 && lift.State.Speed == 0f)
                {
                    standstill = step;
                }

                if (standstill >= 0 && step == standstill + (int)(10f / Dt))
                {
                    Assert.Less(Mathf.Abs(view.Swing.Theta) * Mathf.Rad2Deg, 0.2f, "still 10 s after standstill");
                    Assert.Less(Mathf.Abs(view.Swing.Omega) * Mathf.Rad2Deg, 0.5f, "no motion left");
                }
            }

            Assert.GreaterOrEqual(standstill, 0, "the lift stopped");
            Assert.Greater(maxForward, 1f, "cable chairs swing forward on a stop");
            Assert.LessOrEqual(maxAbs, 10f + 1e-3f, "never beyond 10°");
            Debug.Log($"[DetachableSwing] stop from 5.0 m/s: max forward {maxForward:0.00}°, standstill after {standstill * Dt:0.0} s");
        }

        // --- helpers --------------------------------------------------------------------------------------------

        private static float ToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            var d = b - a;
            var t = Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 1e-8f));
            return Vector3.Distance(p, a + d * t);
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

        private Texture2D RenderTexture2D(Camera cam, int width, int height)
        {
            var rt = Track(new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32));
            cam.targetTexture = rt;
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = Track(new Texture2D(width, height, TextureFormat.RGBA32, false));
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;
            return texture;
        }

        private Color[] Render(Camera cam, int width, int height, string file)
        {
            var texture = RenderTexture2D(cam, width, height);
            var dir = Path.Combine(Application.dataPath, "..", "..", "Builds", "TestResults");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, file), texture.EncodeToPNG());
            return texture.GetPixels();
        }
    }
}
