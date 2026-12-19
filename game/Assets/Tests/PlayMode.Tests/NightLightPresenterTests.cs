using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Mogul.Presentation.Lighting;
using Mogul.Simulation.Lighting;
using Mogul.Simulation.Time;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The night-light globals follow the daylight presenter's time (game-play-building-night-lights task 3.2).</summary>
    public sealed class NightLightPresenterTests
    {
        private GameObject _sunObject;
        private DaylightPresenter _daylight;
        private NightLightPresenter _presenter;
        private readonly List<Object> _owned = new List<Object>();
        private AmbientMode _mode;
        private Color _sky, _equator, _ground, _fog;

        [SetUp]
        public void SetUp()
        {
            _mode = RenderSettings.ambientMode;
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
            _fog = RenderSettings.fogColor;
            _sunObject = new GameObject("Test Sun");
            var sun = _sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            _daylight = _sunObject.AddComponent<DaylightPresenter>();
            _daylight.Sun = sun;
            _presenter = _sunObject.AddComponent<NightLightPresenter>();
            _presenter.Daylight = _daylight;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_sunObject);
            foreach (var o in _owned)
            {
                Object.Destroy(o);
            }

            _owned.Clear();
            RenderSettings.ambientMode = _mode;
            RenderSettings.ambientSkyColor = _sky;
            RenderSettings.ambientEquatorColor = _equator;
            RenderSettings.ambientGroundColor = _ground;
            RenderSettings.fogColor = _fog;
        }

        /// <summary>Game seconds of a local (winter, standard time) date and time.</summary>
        public static long At(int year, int month, int day, int hour, int minute) =>
            (long)(new System.DateTime(year, month, day, hour, minute, 0) - GameClockSettings.Epoch).TotalSeconds;

        [UnityTest]
        public IEnumerator Globals_FollowAPinnedDaylightTime()
        {
            var evening = At(2026, 11, 1, 20, 30);
            _daylight.PinnedGameSeconds = evening;
            yield return null;
            yield return null;

            var sun = Shader.GetGlobalVector(NightLightGlobals.Sun);
            Assert.That(sun.x, Is.EqualTo((float)SunPosition.At(evening).ElevationDeg).Within(0.01f));
            Assert.That(sun.y, Is.EqualTo(8.5f).Within(0.01f), "20:30 is 8.5 hours since noon");
            Assert.That(sun.z, Is.EqualTo(1f));
            Assert.That(Shader.GetGlobalVector(NightLightGlobals.TuningA), Is.EqualTo(new Vector4(0f, -5f, 1f, 0.5f)));
            // game-art-detail-night-look 2.2: the window look is bound globally, once, with the tuning.
            Assert.That(Shader.GetGlobalColor(NightLightGlobals.Warm), Is.EqualTo(NightLightSettings.Warm.linear));
            Assert.That(Shader.GetGlobalColor(NightLightGlobals.Neutral), Is.EqualTo(NightLightSettings.Neutral.linear));
            Assert.That(Shader.GetGlobalVector(NightLightGlobals.Parts), Is.EqualTo(NightLightGlobals.PartsVector(null)));
            Assert.That(Shader.GetGlobalTexture(NightLightGlobals.InteriorAtlas), Is.Not.Null, "an interior sheet (white without settings)");

            var night = At(2026, 11, 2, 1, 0);
            _daylight.PinnedGameSeconds = night + 0.5;
            yield return null;
            sun = Shader.GetGlobalVector(NightLightGlobals.Sun);
            Assert.That(sun.y, Is.EqualTo(13f).Within(0.01f), "01:00 is 13 hours since noon");
            Assert.That(_presenter.SunElevationDeg, Is.EqualTo((float)SunPosition.At(night + 0.5).ElevationDeg).Within(0.01f));

            _presenter.enabled = false;
            Assert.That(Shader.GetGlobalVector(NightLightGlobals.Sun).z, Is.EqualTo(0f), "no presenter, no lights");
        }

        [UnityTest]
        public IEnumerator UpdateCost_DoesNotDependOnTheBuildingCount()
        {
            _daylight.PinnedGameSeconds = At(2026, 11, 1, 20, 30);
            yield return null;
            var empty = Measure();

            var mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            for (var i = 0; i < 200; i++)
            {
                var go = new GameObject("Building " + i);
                _owned.Add(go);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().SetShaderUserValue(NightLightRules.Pack(NightLightClass.Accommodation, NightLightRules.BuildingSeed(1, i)));
            }

            yield return null;
            var full = Measure();
            UnityEngine.Debug.Log($"[NightLights] presenter update: {empty * 1000.0:0.000} µs with 0 buildings, {full * 1000.0:0.000} µs with 200");
            Assert.That(full, Is.LessThan(empty * 3.0 + 0.005), "per-frame cost independent of the building count");
        }

        [UnityTest]
        public IEnumerator ScreenshotAtNoon_OverrideOnLightsUp_AutoTurnsThemOff()
        {
            _daylight.PinnedGameSeconds = At(2026, 12, 21, 12, 0);
            yield return null;
            Assert.That(NightLightDebug.Current, Is.SameAs(_presenter), "the presenter registers for the debug panel");
            Assert.That(_presenter.Override, Is.EqualTo(NightLightOverride.Auto));
            var seed = NightLightRules.BuildingSeed(1, 1);
            float LitWindows()
            {
                var g = Shader.GetGlobalVector(NightLightGlobals.Sun);
                return Enumerable.Range(1, 100).Count(w => NightLightRules.Level(NightLightClass.Accommodation, seed, w / 100f, g.x, g.y) > 0.5f)
                       + Enumerable.Range(1, 100).Count(w => NightLightRules.Level(NightLightClass.ValleyVenue, seed, w / 100f, g.x, g.y) > 0.5f);
            }

            Assert.That(LitWindows(), Is.EqualTo(0), "noon, Auto: dark");

            NightLightDebug.Current.CycleOverride();
            yield return null;
            Assert.That(_presenter.Override, Is.EqualTo(NightLightOverride.On));
            Assert.That(LitWindows(), Is.GreaterThan(100), "On: accommodation (evening share) and food and drink lit at noon");

            NightLightDebug.Current.CycleOverride();
            yield return null;
            Assert.That(_presenter.Override, Is.EqualTo(NightLightOverride.Off));
            Assert.That(LitWindows(), Is.EqualTo(0), "Off: everything unlit");

            NightLightDebug.Current.CycleOverride();
            yield return null;
            Assert.That(_presenter.Override, Is.EqualTo(NightLightOverride.Auto));
            Assert.That(LitWindows(), Is.EqualTo(0), "back to Auto at noon: off again");

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var panel = Mogul.UI.Game.SnowDebugPanel.Attach(new UnityEngine.UIElements.VisualElement());
            Assert.That(UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Button>(panel.Root, Mogul.UI.Game.SnowDebugPanel.NightLightCycleName), Is.Not.Null,
                "the debug panel has the cycle button next to the building snow override");
#endif
        }

        /// <summary>Mean milliseconds of one presenter update (Apply with the daylight's values).</summary>
        private double Measure()
        {
            const int runs = 2000;
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < runs; i++)
            {
                _presenter.Apply((float)_daylight.SunAngles.ElevationDeg, 8.5f);
            }

            return watch.Elapsed.TotalMilliseconds / runs;
        }

        [UnityTest]
        public IEnumerator InteriorAtlas_IsBoundFromTheSettings()
        {
            var settings = ScriptableObject.CreateInstance<NightLightSettings>();
            _owned.Add(settings);
            var atlas = new Texture2D(8, 8);
            _owned.Add(atlas);
            settings.InteriorAtlas = atlas;
            settings.WarmColour = Color.red;
            _presenter.Settings = settings;
            yield return null;
            yield return null;
            Assert.That(Shader.GetGlobalTexture(NightLightGlobals.InteriorAtlas), Is.SameAs(atlas));
            Assert.That(Shader.GetGlobalColor(NightLightGlobals.Warm), Is.EqualTo(Color.red.linear));
        }    }
}
