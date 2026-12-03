using System.Collections;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Weather;
using Mogul.Simulation.Snow;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>Snowfall in the Game scene (task 7.3): particles while it snows, cover that builds up and stays.</summary>
    public sealed class SnowPresenterTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && SnowPresenter.Current != null &&
                                       Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }, "Game scene with snow");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SnowfallShowsParticlesBuildsCoverAndStopsCleanly()
        {
            yield return NewGame();
            var snow = SnowPresenter.Current;
            Assert.That(SnowControls.Current, Is.SameAs(snow));
            Assert.That(snow.RateCmPerHour, Is.Zero, "not snowing at the start");
            Assert.That(snow.ParticleCount, Is.Zero);
            Assert.That(SnowGlobals.NewSnow, Is.Zero);

            // 0 → 2 cm/h: flakes appear and the new-snow depth rises (2 cm/h at 1 game hour per 6 s ≈ 0.33 cm/s).
            snow.SetRate(2f);
            yield return Seconds(1.5f);
            Assert.That(snow.ParticleCount, Is.GreaterThan(100), $"flakes are falling (playing {snow.Particles.isPlaying}, emitting {snow.Particles.isEmitting}, rate {snow.Particles.emission.rateOverTime.constant})");
            var early = SnowGlobals.NewSnow;
            Assert.That(early, Is.GreaterThan(0.2f));
            yield return Seconds(1.5f);
            Assert.That(SnowGlobals.NewSnow, Is.GreaterThan(early + 0.3f), "the cover keeps building up");
            Assert.That(snow.NewSnowCm, Is.EqualTo(SnowGlobals.NewSnow).Within(0.01f));

            // Heavy snow emits more.
            var light = snow.Particles.emission.rateOverTime.constant;
            snow.SetRate(4f);
            Assert.That(snow.Particles.emission.rateOverTime.constant, Is.EqualTo(light * 2f).Within(0.01f));

            // Back to 0: no flakes within 5 s, and the snow on the ground stays.
            snow.SetRate(0f);
            var settled = SnowGlobals.NewSnow;
            var time = 0f;
            while (snow.ParticleCount > 0 && time < 5f)
            {
                time += Time.deltaTime;
                yield return null;
            }

            Assert.That(snow.ParticleCount, Is.Zero, $"particles left after {time:F1} s");
            Assert.That(SnowGlobals.NewSnow, Is.EqualTo(settled).Within(0.01f), "the cover stays");

            snow.ResetSnow();
            yield return null;
            Assert.That(SnowGlobals.NewSnow, Is.Zero);
        }

        [UnityTest]
        public IEnumerator TheFlakesFollowTheCamera()
        {
            yield return NewGame();
            var snow = SnowPresenter.Current;
            snow.SetRate(1f);
            yield return null;
            var camera = Camera.main.transform.position;
            Assert.That(Vector3.Distance(snow.Particles.transform.position, camera), Is.LessThan(SnowPresenter.Volume.y));
            Assert.That(snow.Particles.main.startLifetime.constantMax, Is.LessThanOrEqualTo(SnowPresenter.MaxLifetime));
            Assert.That(snow.Particles.main.simulationSpace, Is.EqualTo(ParticleSystemSimulationSpace.World));
        }

        private static IEnumerator Seconds(float seconds)
        {
            var end = Time.time + seconds;
            while (Time.time < end)
            {
                yield return null;
            }
        }
    }
}
