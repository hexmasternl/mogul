using System.Collections;
using Mogul.Presentation.Lighting;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The scene lighting follows the game calendar (game-hud-time-of-day task 3.2, daylight-cycle spec).</summary>
    public sealed class DaylightPresenterTests
    {
        private GameObject _sunObject;
        private DaylightPresenter _presenter;
        private DaylightSettings _settings;
        private Light _sun;
        private Color _sky, _equator, _ground, _fog;
        private AmbientMode _mode;

        [SetUp]
        public void SetUp()
        {
            _mode = RenderSettings.ambientMode;
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
            _fog = RenderSettings.fogColor;

            _settings = ScriptableObject.CreateInstance<DaylightSettings>();
            _sunObject = new GameObject("Test Sun");
            _sun = _sunObject.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _presenter = _sunObject.AddComponent<DaylightPresenter>();
            _presenter.Sun = _sun;
            _presenter.Settings = _settings;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_sunObject);
            Object.Destroy(_settings);
            RenderSettings.ambientMode = _mode;
            RenderSettings.ambientSkyColor = _sky;
            RenderSettings.ambientEquatorColor = _equator;
            RenderSettings.ambientGroundColor = _ground;
            RenderSettings.fogColor = _fog;
        }

        private static long At(int year, int month, int day, int hour, int minute)
        {
            var calendar = new GameCalendar((long)(new System.DateTime(year, month, day, hour, minute, 0) - GameClockSettings.Epoch).TotalSeconds);
            if (calendar.IsSummerTime)
            {
                calendar.Set(calendar.GameSeconds - 3600);
            }

            return calendar.GameSeconds;
        }

        private static float Luminance(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        [UnityTest]
        public IEnumerator At2000On1November_TheSunGivesNoLight_AndTheAmbientIsAtNight()
        {
            _presenter.PinnedGameSeconds = At(2026, 11, 1, 20, 0);
            yield return null;

            Assert.AreEqual(0f, _sun.intensity);
            Assert.AreEqual(LightShadows.None, _sun.shadows);
            Assert.AreEqual(_settings.Night.AmbientSky, RenderSettings.ambientSkyColor);
            Assert.AreEqual(_settings.Night.Fog, RenderSettings.fogColor);
            Assert.Greater(Luminance(RenderSettings.ambientSkyColor), 0.1f, "the terrain stays readable at night");
        }

        [UnityTest]
        public IEnumerator At1000On1December_TheLightComesFromTheSouthEast_Below20Degrees_AndCastsShadows()
        {
            _presenter.PinnedGameSeconds = At(2026, 12, 1, 10, 0);
            yield return null;

            var toSun = -_sun.transform.forward;
            Assert.Greater(toSun.x, 0f, "from the east");
            Assert.Less(toSun.z, 0f, "from the south");
            Assert.That(Mathf.Asin(toSun.y) * Mathf.Rad2Deg, Is.InRange(0f, 20f), "low in the sky");
            Assert.Greater(_sun.intensity, 0f);
            Assert.AreNotEqual(LightShadows.None, _sun.shadows);
        }

        [UnityTest]
        public IEnumerator At1700_TheSunIsUpOn1November_AndDownOn21December()
        {
            _presenter.PinnedGameSeconds = At(2026, 11, 1, 17, 0);
            yield return null;
            Assert.Greater(_sun.intensity, 0f, "1 November 17:00");

            _presenter.PinnedGameSeconds = At(2026, 12, 21, 17, 0);
            yield return null;
            Assert.AreEqual(0f, _sun.intensity, "21 December 17:00");
        }

        [Test]
        public void ThreeDegreesBelowTheHorizon_TheAmbientLiesBetweenNightAndDay()
        {
            var twilight = _settings.PaletteAt(-3f);
            var night = Luminance(_settings.Night.AmbientSky);
            var day = Luminance(_settings.Day.AmbientSky);

            Assert.That(Luminance(twilight.AmbientSky), Is.GreaterThan(night).And.LessThan(day));
            Assert.AreEqual(0f, _settings.IntensityAt(-3f), "no direct light");
            Assert.AreEqual(_settings.MaxIntensity, _settings.IntensityAt(30f), 1e-4f);
            Assert.AreEqual(_settings.GoldenHourSunColour, _settings.SunColourAt(5f), "golden at low sun");
        }

        [Test]
        public void OverANightFastForward_TheLightNeverCuts()
        {
            // Frames at 60 fps through the night and into the morning, interpolated between steps as the presenter does.
            var step = FixedStepClock.DefaultStepSeconds;
            var calendar = new GameCalendar(At(2026, 11, 1, 20, 50));
            var previousIntensity = float.NaN;
            var previousAmbient = float.NaN;
            var maxIntensityJump = 0f;
            var maxAmbientJump = 0f;
            var accumulated = 0.0;
            while (calendar.LocalDateTime < new System.DateTime(2026, 11, 2, 9, 0, 0))
            {
                accumulated += 1.0 / 60.0;
                while (accumulated >= step)
                {
                    accumulated -= step;
                    calendar.Advance(step);
                }

                _presenter.Apply(GameCalendar.Interpolate(calendar.GameSeconds, step, (float)(accumulated / step)));
                var ambient = Luminance(RenderSettings.ambientSkyColor);
                if (!float.IsNaN(previousIntensity))
                {
                    maxIntensityJump = Mathf.Max(maxIntensityJump, Mathf.Abs(_sun.intensity - previousIntensity));
                    maxAmbientJump = Mathf.Max(maxAmbientJump, Mathf.Abs(ambient - previousAmbient));
                }

                previousIntensity = _sun.intensity;
                previousAmbient = ambient;
            }

            Assert.Greater(_sun.intensity, 0f, "morning light at the end");
            Assert.Less(maxIntensityJump, 0.1f, "sun intensity changes smoothly frame to frame");
            Assert.Less(maxAmbientJump, 0.05f, "ambient changes smoothly frame to frame");
        }
    }
}
