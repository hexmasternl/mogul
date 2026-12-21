#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Lighting;
using Mogul.Presentation.Session;
using Mogul.Presentation.Slopes;
using Mogul.Presentation.Weather;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Time;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// A built slope looks like the terrain's snow beside it (game-play-slope-snow-markers task 1.3): at noon on sunlit
    /// and shaded ground, at night (sun more than 6° down) no brighter than that snow, and always full snow, also where
    /// the terrain beside it is bare. Renders the real Game scene from above and writes day, dusk and night pictures to
    /// Builds/TestResults for a human look.
    /// </summary>
    public sealed class SlopeSnowLookTests : SaveFixture
    {
        private const int Pixels = 768;
        private readonly List<Object> _created = new List<Object>();

        [UnityTearDown]
        public IEnumerator LeaveTheGame()
        {
            foreach (var o in _created)
            {
                Object.Destroy(o);
            }

            _created.Clear();
            yield return LeaveToEmptyScene();
        }

        private T Track<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        /// <summary>Game time at a local hour on 15 January (winter time, so no daylight-saving shift).</summary>
        private static long At(int hour, int minute) =>
            (long)(new System.DateTime(2027, 1, 15, hour, minute, 0) - GameClockSettings.Epoch).TotalSeconds;

        [UnityTest]
        public IEnumerator SlopeSnow_MatchesTerrainSnow_ByDayAndNight_AndStaysFullOnBareGround()
        {
            yield return NewGame();
            SimulationRunner.Current.GameSpeed = 0f;
            Game.InPlayArea = _ => true;
            Game.BalanceTaler = 5_000_000;
            yield return WaitFor(() => Object.FindAnyObjectByType<SlopeNetworkView>() != null, "the slope view");

            var slope = BuildALongSlope();
            yield return null;
            yield return null;

            var daylight = Object.FindAnyObjectByType<DaylightPresenter>();
            Assert.IsNotNull(daylight, "the Game scene has a daylight presenter");
            var cam = TopCamera(slope);
            var samples = SamplePairs(slope);

            daylight.PinnedGameSeconds = At(12, 30);
            yield return null;
            yield return null;
            var day = Render(cam, "slope-snow-day.png");

            daylight.PinnedGameSeconds = At(17, 0);
            yield return null;
            yield return null;
            Render(cam, "slope-snow-dusk.png");

            daylight.PinnedGameSeconds = At(22, 0);
            yield return null;
            yield return null;
            Assert.Less(daylight.SunAngles.ElevationDeg, -6.0, "22:00 in January is night");
            var night = Render(cam, "slope-snow-night.png");

            // Noon: pick the pairs whose terrain shows snow (bright, not green or brown), on sunlit and shaded faces.
            var dayDiffs = new List<float>();
            var snowPairs = new List<(Vector2Int Strip, Vector2Int Ground)>();
            foreach (var (strip, ground) in samples)
            {
                var g = Pixel(day, ground);
                if (!IsSnow(g))
                {
                    continue;
                }

                snowPairs.Add((strip, ground));
                dayDiffs.Add(Difference(Pixel(day, strip), g));
            }

            if (snowPairs.Count < 6)
            {
                Assert.Inconclusive($"only {snowPairs.Count} snowy ground samples beside the slope");
            }

            Assert.That(Median(dayDiffs), Is.LessThan(0.08f), "at noon the slope has the colour and brightness of the snow beside it");

            var nightExcess = snowPairs.Select(p => Luminance(Pixel(night, p.Strip)) - Luminance(Pixel(night, p.Ground))).ToList();
            Assert.That(Median(nightExcess), Is.LessThan(0.03f), "at night the slope is no brighter than the snow beside it");
            Assert.That(Median(snowPairs.Select(p => Luminance(Pixel(night, p.Strip))).ToList()),
                Is.LessThan(0.5f * Median(snowPairs.Select(p => Luminance(Pixel(day, p.Strip))).ToList())), "the slope darkens at night");

            // Bare ground beside it: a snow mask with no cover anywhere; the slope still shows full snow.
            var mask = Shader.GetGlobalTexture(SnowGlobals.Mask);
            var bounds = Shader.GetGlobalVector(SnowGlobals.MaskBounds);
            var newSnow = Shader.GetGlobalFloat(SnowGlobals.NewSnowCm);
            daylight.PinnedGameSeconds = At(12, 30);
            yield return null;
            try
            {
                Shader.SetGlobalTexture(SnowGlobals.Mask, Texture2D.blackTexture);
                Shader.SetGlobalFloat(SnowGlobals.NewSnowCm, 0f); // no new snow either, so the ground is really bare
                Shader.SetGlobalVector(SnowGlobals.MaskBounds, new Vector4(0f, 0f, MapAltitude.MapSize, MapAltitude.MapSize));
                var bare = Render(cam, "slope-snow-bare-ground.png");
                var stripChange = snowPairs.Select(p => Difference(Pixel(bare, p.Strip), Pixel(day, p.Strip))).ToList();
                var changed = day.Where((c, i) => Difference(c, bare[i]) > 0.1f).Count();
                Assert.That(changed, Is.GreaterThan(day.Length / 200), "the terrain in view shows bare ground (high ground may still look white from its snow layer)");
                Assert.That(Median(stripChange), Is.LessThan(0.03f), "the slope still shows full snow over bare ground");
            }
            finally
            {
                Shader.SetGlobalTexture(SnowGlobals.Mask, mask);
                Shader.SetGlobalVector(SnowGlobals.MaskBounds, bounds);
                Shader.SetGlobalFloat(SnowGlobals.NewSnowCm, newSnow);
            }
        }

        /// <summary>The CPU cost the marker poles may add to a frame (ms): two instanced draws for every slope together.</summary>
        public const double MarkerBudgetMs = 0.5;

        /// <summary>
        /// game-play-slope-snow-markers task 4.1: a T-bar with two slopes sharing an end zone, the clock at Fastest while
        /// the light goes from noon to night. The markers stay within their frame budget (two draw calls for all
        /// slopes), and at no time of day is a slope brighter than the snow beside it.
        /// </summary>
        [UnityTest]
        public IEnumerator TBarWithTwoSlopesSharingAnEndZone_NoonToNightAtFastest_WithinBudget_NeverBrighterThanSnow()
        {
            yield return NewGame();
            Game.InPlayArea = _ => true;
            Game.BalanceTaler = 5_000_000;
            yield return WaitFor(() => Object.FindAnyObjectByType<SlopeNetworkView>() != null, "the slope view");
            Assert.AreEqual(1, BuildTowLifts(1), "a T-bar or button lift is built");
            var first = BuildSlopeBesideALift();
            if (first == null)
            {
                Assert.Inconclusive("no slope fits beside the lift");
            }

            var shared = Game.SlopeNetwork.FindZone(first.EndZoneId);
            Slope second = null;
            foreach (var ends in Game.LiftEnds())
            {
                var up = math.normalize(ends.Exit - ends.Entrance);
                var side = new float2(up.y, -up.x);
                foreach (var offset in new[] { -60f, 60f, -100f, 100f, -140f, 140f })
                {
                    var result = Game.BuildSlope(new SlopeRequest(ends.Exit + side * offset + up * 30f, SlopeLimits.ZoneDefault, shared.Centre, shared.Diameter,
                        null, SlopeLimits.WidthDefault, 0, shared.Id));
                    if (result.Built)
                    {
                        second = result.Slope;
                        break;
                    }
                }

                if (second != null)
                {
                    break;
                }
            }

            if (second == null)
            {
                Assert.Inconclusive("no second slope into the shared end zone fits");
            }

            yield return null;
            var view = Object.FindAnyObjectByType<SlopeNetworkView>();
            Assert.AreEqual(second.EndZoneId, first.EndZoneId, "the slopes share their end zone");
            Assert.AreEqual(2, view.Markers.Sets.Count, "both slopes have markers");

            var daylight = Object.FindAnyObjectByType<DaylightPresenter>();
            var cam = TopCamera(first, second);
            var samples = SamplePairs(first);
            samples.AddRange(SamplePairs(second));

            SimulationRunner.Current.GameSpeed = 300f; // Fastest
            var markerMs = new List<double>();
            var watch = new System.Diagnostics.Stopwatch();
            var excess = new List<float>();
            var hours = new[] { (12, 0), (14, 0), (16, 0), (17, 0), (18, 0), (20, 0), (22, 0) };
            foreach (var (hour, minute) in hours)
            {
                daylight.PinnedGameSeconds = At(hour, minute);
                for (var frame = 0; frame < 10; frame++)
                {
                    yield return null;
                    watch.Restart();
                    view.Markers.Draw(); // the same submission LateUpdate makes, timed on its own
                    watch.Stop();
                    markerMs.Add(watch.Elapsed.TotalMilliseconds);
                    // One instanced draw per mesh for all slopes: pole and plate per LOD band in use (2 or 4), and the
                    // direction signs' post, board and arrow (game-art-detail-infrastructure 6.1, 6.3).
                    Assert.That(view.Markers.LastDrawCalls, Is.InRange(2, 7), "one instanced draw per mesh for all slopes");
                }

                var pixels = Render(cam, $"slope-markers-{hour:00}{minute:00}.png");
                var snowy = samples.Where(p => IsSnowShade(Pixel(pixels, p.Ground))).ToList();
                if (snowy.Count >= 6)
                {
                    excess.Add(Median(snowy.Select(p => Luminance(Pixel(pixels, p.Strip)) - Luminance(Pixel(pixels, p.Ground))).ToList()));
                }
            }

            SimulationRunner.Current.GameSpeed = 0f;
            markerMs.Sort();
            var median = markerMs[markerMs.Count / 2];
            Debug.Log($"[SlopeMarkers] marker draw median {median:0.000} ms over {markerMs.Count} frames, {view.Markers.PoleCount} poles; excess per hour {string.Join(", ", excess.Select(e => e.ToString("0.000")))}");
            Assert.LessOrEqual(median, MarkerBudgetMs, "the markers stay within their frame budget");
            if (excess.Count == 0)
            {
                Assert.Inconclusive("no snowy ground beside the slopes to compare with");
            }

            Assert.That(excess.Max(), Is.LessThan(0.03f), "at no time of day is a slope brighter than the snow beside it");
        }

        /// <summary>Snow at any time of day: not green or brown, and not black (the magenta background is excluded too).</summary>
        private static bool IsSnowShade(Color c) => Luminance(c) > 0.02f && c.b >= c.r - 0.03f && c.b >= c.g - 0.05f && c.g >= c.r * 0.6f;

        /// <summary>A slope of 150–350 m running downhill somewhere on the map, clear of the slopes already built.</summary>
        internal static Slope BuildALongSlope()
        {
            var field = Game.Field;
            var candidates = new List<float2>();
            for (var z = 600f; z < MapAltitude.MapSize - 600f; z += 160f)
            {
                for (var x = 600f; x < MapAltitude.MapSize - 600f; x += 160f)
                {
                    candidates.Add(new float2(x, z));
                }
            }

            var tries = 0;
            foreach (var start in candidates.OrderByDescending(p => field.SteepnessAt(p.x, p.y) is var s && s > 12f && s < 28f ? s : -1f).Take(80))
            {
                var fall = field.FallDirectionAt(start.x, start.y);
                if (math.lengthsq(fall) < 0.5f)
                {
                    continue;
                }

                foreach (var length in new[] { 300f, 220f, 160f })
                {
                    var end = start + fall * length;
                    if (Game.SlopeNetwork.ZoneAt(start) != null || Game.SlopeNetwork.ZoneAt(end) != null || ++tries > 200)
                    {
                        continue;
                    }

                    var result = Game.BuildSlope(new SlopeRequest(start, SlopeLimits.ZoneDefault, end, SlopeLimits.ZoneDefault));
                    if (result.Built)
                    {
                        return result.Slope;
                    }
                }
            }

            Assert.Inconclusive($"no slope could be built ({tries} tries)");
            return null;
        }

        private Camera TopCamera(params Slope[] slopes)
        {
            var min = slopes[0].Outline.Min;
            var max = slopes[0].Outline.Max;
            foreach (var s in slopes)
            {
                min = math.min(min, s.Outline.Min);
                max = math.max(max, s.Outline.Max);
            }

            var centre = (min + max) * 0.5f;
            var top = 0f;
            foreach (var s in slopes)
            {
                foreach (var h in s.Profile.Heights)
                {
                    top = math.max(top, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(h));
                }
            }

            var size = math.cmax(max - min) * 0.5f + 40f;
            var cam = Track(new GameObject("Slope look camera")).AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.transform.SetPositionAndRotation(new Vector3(centre.x, top + 150f, centre.y), Quaternion.Euler(90f, 0f, 0f));
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 1500f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.magenta;
            cam.enabled = false;
            cam.targetTexture = Track(new RenderTexture(Pixels, Pixels, 24, RenderTextureFormat.ARGB32));
            return cam;
        }

        /// <summary>Pixel pairs along the run every 8 m: the strip's centre line and the ground 6 m outside each edge.</summary>
        private static List<(Vector2Int Strip, Vector2Int Ground)> SamplePairs(Slope slope)
        {
            var cam = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c => c.name == "Slope look camera");
            var field = Game.Field;
            var sections = Game.SlopeNetwork.SectionsOf(slope);
            var profile = slope.Profile;
            var pairs = new List<(Vector2Int, Vector2Int)>();
            for (var along = sections.OfficialStart + 10f; along < sections.OfficialEnd - 10f; along += 8f)
            {
                var p = profile.PointAt(along);
                var dir = math.normalizesafe(profile.PointAt(along + 1f) - profile.PointAt(along - 1f));
                var right = new float2(dir.y, -dir.x);
                foreach (var side in new[] { -1f, 1f })
                {
                    var q = p + right * side * (slope.HalfWidth + 6f);
                    pairs.Add((ToPixel(cam, field, p, SlopeNetworkView.Raise), ToPixel(cam, field, q, 0f)));
                }
            }

            return pairs;
        }

        private static Vector2Int ToPixel(Camera cam, HeightField field, float2 p, float raise)
        {
            var world = SlopeMeshes.OnGround(field, Mogul.Simulation.Terrain.MapProfile.Base, p, raise);
            var screen = cam.WorldToViewportPoint(world);
            return new Vector2Int(Mathf.Clamp((int)(screen.x * Pixels), 0, Pixels - 1), Mathf.Clamp((int)(screen.y * Pixels), 0, Pixels - 1));
        }

        private Color[] Render(Camera cam, string file)
        {
            var fog = RenderSettings.fog;
            RenderSettings.fog = false; // the camera hangs high above the slope; fog would wash out what is compared
            cam.Render();
            RenderSettings.fog = fog;
            var previous = RenderTexture.active;
            RenderTexture.active = cam.targetTexture;
            var texture = Track(new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false));
            texture.ReadPixels(new Rect(0, 0, Pixels, Pixels), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            var dir = Path.Combine(Application.dataPath, "..", "..", "Builds", "TestResults");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, file), texture.EncodeToPNG());
            return texture.GetPixels();
        }

        /// <summary>The average over a 3×3 block, so single tree or pole pixels count less.</summary>
        private static Color Pixel(Color[] pixels, Vector2Int at)
        {
            var sum = Color.clear;
            var n = 0;
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    var x = Mathf.Clamp(at.x + dx, 0, Pixels - 1);
                    var y = Mathf.Clamp(at.y + dy, 0, Pixels - 1);
                    sum += pixels[y * Pixels + x];
                    n++;
                }
            }

            return sum / n;
        }

        /// <summary>Snow: bright and either neutral or blue-tinted (token `snow` to `sky`), not grass, rock or trees.</summary>
        private static bool IsSnow(Color c) => Luminance(c) > 0.45f && c.b >= c.r - 0.03f && c.b >= c.g - 0.05f;

        private static float Luminance(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        private static float Difference(Color a, Color b) => Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Max(Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b)));

        private static float Median(List<float> values)
        {
            values.Sort();
            return values.Count == 0 ? 0f : values[values.Count / 2];
        }
    }
}
#endif
