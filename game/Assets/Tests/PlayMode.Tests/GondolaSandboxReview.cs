#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Presentation.Lifts.Gondola;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Terrain;
using Mogul.Tools.Dev;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Debug = UnityEngine.Debug;

namespace Mogul.Tests
{
    /// <summary>
    /// Gondola task 3.3 in GondolaSandbox.unity: one line per type, the Gondola 10 with a mid-station. The cable is one
    /// closed loop through the mid-station on both sides; cabins leave the cable, slow to station speed with their
    /// doors open and hang plumb on the rail in all three stations; a colour change shows on every cabin at once with
    /// the same materials; station and cabin roofs use the snow-collecting material; a 5,000 m Gondola 10 with a
    /// mid-station stays within 340,000 triangles at full detail (game-art-detail-gondolas design D3); the dev panel works by mouse and touch. Writes the
    /// figures to art/blender/lifts/gondola/sandbox_profile.txt and review renders to art/blender/lifts/gondola/sandbox_*.png.
    /// </summary>
    public sealed class GondolaSandboxReview : MogulUiFixture
    {
        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/GondolaSandbox.unity";
        public const int LongestTriangleCap = 340000;

        private static readonly string ArtFolder = Path.Combine(Application.dataPath, "..", "..", "art", "blender", "lifts", "gondola");

        [UnityTearDown]
        public IEnumerator Leave() => LeaveToEmptyScene();

        private static GondolaLiftSandbox Sandbox => Object.FindAnyObjectByType<GondolaLiftSandbox>();

        private static DevFreeCamera FreeCamera => Object.FindAnyObjectByType<DevFreeCamera>();

        private static IEnumerator LookAt(Vector3 focus, float distance, float yaw, float pitch)
        {
            var camera = FreeCamera;
            camera.Focus = focus;
            camera.Distance = distance;
            camera.Yaw = yaw;
            camera.Pitch = pitch;
            camera.Apply();
            yield return null;
        }

        private static Vector3 OnLine(GondolaLift lift, float along, float above = 0f)
        {
            var p = lift.Line.Frame.ToMap(new float2(0f, along));
            var loader = SimulationRunner.Current.Loader;
            return new Vector3(p.x, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(loader.Heights.AltitudeAt(p.x, p.y)) + above, p.y);
        }

        private static void Capture(string file)
        {
            var camera = Camera.main;
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            foreach (var view in Sandbox.Views)
            {
                view.PlaceCabins(camera.transform.position, SimulationRunner.Current.Alpha, true);
            }

            Object.FindAnyObjectByType<BaseMapLoader>().Trees.Submit(camera);
            var previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            texture.Apply();
            RenderTexture.active = null;
            camera.targetTexture = previous;
            File.WriteAllBytes(Path.Combine(ArtFolder, file), texture.EncodeToPNG());
            Object.Destroy(texture);
            Object.Destroy(target);
        }

        /// <summary>A 6 × 6 km slope rising northwards at <paramref name="degrees"/>.</summary>
        private static HeightField Slope(float degrees)
        {
            const int size = 751;
            const float spacing = 8f;
            var field = new HeightField(size, size, spacing);
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    field[x, z] = 1000f + z * spacing * math.tan(math.radians(degrees));
                }
            }

            return field;
        }

        /// <summary>A 5,000 m Gondola 10 north from (1000, 200) with a mid-station halfway and towers about every 300 m.</summary>
        public static GondolaLift Longest()
        {
            const float length = 5000f;
            const float mid = 2500f;
            var towers = new List<ChairTower>();
            for (var along = 300f; along < length - 60f; along += 300f)
            {
                if (math.abs(along - mid) < GondolaTrackLayout.MidHalfLength + 10f)
                {
                    continue;
                }

                towers.Add(new ChairTower(along, 20));
            }

            var line = new GondolaLiftLine(GondolaLiftCatalogue.Gondola10Id, new float2(1000f, 200f), new float2(1000f, 200f + length), towers, mid);
            return new GondolaLift(99, GondolaCablePath.Build(line, Slope(10f)));
        }

        [UnityTest]
        public IEnumerator TwoGondolas_RunThroughEveryStation_RecolourAtOnce_AndStayWithinTheirBudgets()
        {
            Boot();
            yield return LoadMainMenu();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return WaitFor(() => Sandbox != null && Sandbox.IsBuilt && Sandbox.Panel != null && FreeCamera != null, "the gondola sandbox");
            yield return null;

            var sandbox = Sandbox;
            var session = SimulationRunner.Current.Session;
            Assert.AreEqual(2, sandbox.Lifts.Count);
            Assert.AreEqual(2, session.Lifts.GondolaLifts.Count, "registered with the session");
            CollectionAssert.AreEquivalent(new[] { GondolaLiftCatalogue.Gondola8Id, GondolaLiftCatalogue.Gondola10Id }, sandbox.Lifts.Select(l => l.Type.Id).ToArray(), "one line per type");
            var ten = sandbox.Views.Single(v => v.Lift.HasMidStation);
            var eight = sandbox.Views.Single(v => !v.Lift.HasMidStation);
            Assert.IsNotNull(ten.MidStation, "the mid-station is drawn");
            Assert.IsNull(eight.MidStation);
            Assert.Greater(sandbox.ClearedTrees, 0, "the corridors are cleared of trees");

            // Closed cable loop, through the mid-station hall on both sides at the cable height.
            foreach (var view in sandbox.Views)
            {
                var loop = view.Lift.Loop;
                Assert.Less(math.distance(loop.SampleAt(0), loop.SampleAt(loop.SampleCount - 1)), 60f, $"{view.name}: the loop closes (no gap from the last sample back to the first)");
                for (var i = 1; i < loop.SampleCount; i++)
                {
                    Assert.Less(math.distance(loop.SampleAt(i - 1), loop.SampleAt(i)), 60f, $"{view.name}: no gap in the cable at sample {i}");
                }

                Assert.IsTrue(view.Cable.enabled);
                Assert.Greater(view.CableMesh.vertexCount, 100, "the cable ribbon");
            }

            var midCable = ten.Lift.Path.MidGroundAltitude + GondolaLiftCatalogue.StationCableHeight;
            foreach (var up in new[] { true, false })
            {
                var x = GondolaCablePath.ArcAt(ten.Lift.Loop, ten.Lift.Line.Frame, ten.Lift.Line.MidStationAlong, up);
                var p = ten.Lift.Loop.Evaluate(x).Position;
                Assert.AreEqual(midCable, p.y, 0.05f, $"cable through the mid-station hall on the {(up ? "up" : "down")} side");
                var local = ten.Lift.Line.Frame.ToLocal(new float2(p.x, p.z));
                Assert.AreEqual(up ? ten.Lift.Path.Radius : -ten.Lift.Path.Radius, local.x, 0.05f, "on its side of the line");
            }

            // Run until every station holds cabins, then check them: off the cable, slow, doors open, plumb on the rail.
            SimulationRunner.Current.GameSpeed = 1f;
            yield return new WaitForSeconds(4f);
            foreach (var view in sandbox.Views)
            {
                var lift = view.Lift;
                Assert.Greater(lift.State.Speed, 1f, $"{view.name} runs");
                view.ForceCabinLod = 0;
                view.PlaceCabins(Vector3.zero, 1f, false);
                var stations = lift.Track.Stations;
                Assert.AreEqual(lift.HasMidStation ? 4 : 2, stations.Count, "slow stretches: base, (mid up), top, (mid down)");
                for (var s = 0; s < stations.Count; s++)
                {
                    var inside = Enumerable.Range(0, lift.CabinCount).Where(i => Within(lift.Track, view.Cabins.DrawnX(i), stations[s])).ToArray();
                    Assert.IsNotEmpty(inside, $"{view.name}: cabins in station stretch {s}");
                    var slowest = inside.Min(i => lift.Track.FactorAt(view.Cabins.DrawnX(i)));
                    Assert.AreEqual(GondolaLiftCatalogue.StationSpeedFactor, slowest, 1e-4f, $"{view.name}: station speed in stretch {s}");
                    var open = inside.Where(i => view.Cabins.DrawnDoors(i) == GondolaDoorPose.Open).ToArray();
                    Assert.IsNotEmpty(open, $"{view.name}: doors open in stretch {s}");
                    foreach (var i in open)
                    {
                        var m = view.Cabins.CabinMatrix(i);
                        Assert.Greater(Vector3.Dot(((Vector3)m.GetColumn(1)).normalized, Vector3.up), 0.9999f, $"{view.name}: cabin {i} plumb on the rail");
                        var grip = view.transform.TransformPoint((Vector3)lift.Track.Evaluate(view.Cabins.DrawnX(i)).Position);
                        Assert.Less(Vector3.Distance(grip, m.GetColumn(3)), 0.01f, "on the rail");
                    }
                }

                view.ForceCabinLod = -1;
            }

            // The panel by mouse and by touch; Colour ▸ recolours every cabin of the selected lift at once.
            var panel = sandbox.Panel;
            foreach (var button in panel.Query<Button>().ToList())
            {
                Assert.GreaterOrEqual(button.worldBound.height, 44f, button.name);
                Assert.GreaterOrEqual(button.worldBound.width, 44f, button.name);
            }

            Button B(string name) => panel.Q<Button>(name);
            var selected = sandbox.SelectedLift;
            Click(B(GondolaLiftSandbox.StopName));
            Assert.IsFalse(selected.State.Running, "Stop by mouse");
            Click(B(GondolaLiftSandbox.StartName), touch: true);
            Assert.IsTrue(selected.State.Running, "Start by touch");
            var speed = selected.State.TargetSpeed;
            Click(B(GondolaLiftSandbox.SlowerName), touch: true);
            Assert.AreEqual(speed - GondolaLiftSandbox.SpeedStep, selected.State.TargetSpeed, 1e-4f, "Speed − by touch");
            Click(B(GondolaLiftSandbox.FasterName));
            Assert.AreEqual(speed, selected.State.TargetSpeed, 1e-4f, "Speed + by mouse");

            var selectedView = sandbox.Views.Single(v => v.Lift == selected);
            selectedView.PlaceCabins(Vector3.zero, 1f, true);
            var materials = selectedView.Cabins.Materials;
            var drawCalls = selectedView.Cabins.DrawCalls;
            var colour = selected.CabinColour;
            for (var step = 1; step <= 3; step++)
            {
                Click(B(GondolaLiftSandbox.ColourName), touch: step % 2 == 0);
                var expected = (colour + step) % GondolaCabinColours.Count;
                Assert.AreEqual(expected, selected.CabinColour, "Colour ▸");
                selectedView.PlaceCabins(Vector3.zero, 1f, true);
                Assert.AreEqual(expected, selectedView.Cabins.DrawnColour, "every cabin is drawn in the new colour");
                Assert.AreEqual(sandbox.Info.ColourOffsets[expected], selectedView.Cabins.DrawnOffset, "through the palette offset");
                Assert.AreEqual(materials, selectedView.Cabins.Materials, "no new material");
                Assert.AreEqual(drawCalls, selectedView.Cabins.DrawCalls, "the same draws");
            }

            // Roofs collect snow: stations and cabin roofs use the shared detail roof material.
            Assert.AreEqual("Mogul/SnowLitDetail", sandbox.Info.Roof.shader.name);
            foreach (var view in sandbox.Views)
            {
                foreach (var station in new[] { view.BaseStation, view.TopStation, view.MidStation }.Where(s => s != null))
                {
                    var used = station.GetComponentsInChildren<MeshRenderer>().SelectMany(r => r.sharedMaterials).ToArray();
                    Assert.Contains(sandbox.Info.Roof, used, $"{station.name} roof");
                }
            }

            var kit = sandbox.Info.Get(ten.Lift.Type.Id);
            Assert.That(kit.RoofSubmesh, Is.InRange(1, kit.CabinClosed[0].subMeshCount - 1), "cabin roof submesh drawn with the roof material");

            // A 5,000 m Gondola 10 with a mid-station at full detail.
            var longest = Longest();
            var longestView = GondolaLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, sandbox.Info, longest);
            longestView.enabled = false;
            var longestTris = longestView.FullDetailTriangles();
            var cabins = longest.CabinCount;
            Object.Destroy(longestView.gameObject);

            var report = new StringBuilder();
            report.AppendLine("Gondola sandbox (game-play-gondola-lift 3.3)");
            foreach (var view in sandbox.Views)
            {
                var lift = view.Lift;
                report.AppendLine($"  {lift.Type.DisplayName}: {lift.Line.HorizontalLength:0} m, {lift.Line.Towers.Count} towers (heights {string.Join(", ", lift.Line.Towers.Select(t => t.Height + (t.Head == ChairTowerHead.Compression ? "C" : "")))}), "
                                  + $"{(lift.HasMidStation ? "mid-station at " + lift.Line.MidStationAlong.ToString("0") + " m" : "no mid-station")}, {lift.CabinCount} cabins, "
                                  + $"full detail {view.FullDetailTriangles():N0} triangles");
            }

            report.AppendLine($"  trees cleared from the corridors: {sandbox.ClearedTrees}");
            report.AppendLine($"  5,000 m Gondola 10 with a mid-station (synthetic): {longest.Line.Towers.Count} towers, {cabins} cabins, {longestTris:N0} triangles at full detail (cap {LongestTriangleCap:N0})");
            File.WriteAllText(Path.Combine(ArtFolder, "sandbox_profile.txt"), report.ToString());
            Debug.Log("[GondolaSandbox] " + report);
            Assert.LessOrEqual(longestTris, LongestTriangleCap, report.ToString());

            // Review renders from close up and the game camera distances.
            var yaw = ten.Lift.Line.Frame.YawDegrees;
            var mid = ten.Lift.Line.MidStationAlong;
            Shader.SetGlobalFloat("_MogulNewSnowCm", 20f);
            yield return LookAt(OnLine(ten.Lift, mid, 4f), 60f, yaw + 230f, 25f);
            Capture("sandbox_ten_mid_close.png");
            yield return LookAt(OnLine(ten.Lift, mid, 4f), 350f, yaw + 230f, 40f);
            Capture("sandbox_ten_mid_350m.png");
            yield return LookAt(OnLine(ten.Lift, 10f, 4f), 70f, yaw + 210f, 30f);
            Capture("sandbox_ten_base_close.png");
            yield return LookAt(OnLine(ten.Lift, ten.Lift.Line.HorizontalLength - 10f, 4f), 70f, yaw + 200f, 30f);
            Capture("sandbox_ten_top_close.png");
            yield return LookAt(OnLine(eight.Lift, 0f, 4f), 150f, eight.Lift.Line.Frame.YawDegrees + 215f, 40f);
            Capture("sandbox_eight_base_150m.png");
            var tower = eight.Lift.Line.Towers.Count / 2;
            yield return LookAt(eight.TowerHead(tower) + eight.transform.position, 45f, eight.Lift.Line.Frame.YawDegrees + 100f, 12f);
            Capture("sandbox_eight_tower_cabins.png");
            yield return LookAt(OnLine(ten.Lift, mid), 2200f, yaw + 80f, 45f);
            Capture("sandbox_overview.png");
            Shader.SetGlobalFloat("_MogulNewSnowCm", 0f);
        }

        private static bool Within(Mogul.Simulation.Lifts.Detachable.DetachableTrack track, double x, (double SlowStart, double SlowEnd) stretch)
        {
            x = track.WrapX(x);
            return stretch.SlowStart <= stretch.SlowEnd
                ? x >= stretch.SlowStart && x <= stretch.SlowEnd
                : x >= stretch.SlowStart || x <= stretch.SlowEnd;
        }
    }
}
#endif
