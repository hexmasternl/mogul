using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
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
    }
}
