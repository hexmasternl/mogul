using System.Collections;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Weather;
using Mogul.Simulation.Snow;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>The development snow controls (task 7.4), driven through pointer events with mouse and touch.</summary>
    public sealed class SnowDebugControlsTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && GameUi != null && GameUi.SnowDebug != null &&
                                       SnowPresenter.Current != null && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }, "Game scene");
            yield return null;
        }

        private static Button HudButton(string name) => GameUi.Root.Q<Button>(name);

        /// <summary>
        /// A pixel of the game's snow mask (the global the shaders sample) on the mountain (G = 1) whose steepness is
        /// between 42° and 50°: rock at the start, snow-covered after 10 cm (game-snow-cover-steep-ground task 1.5).
        /// </summary>
        private static (float susceptibility, float steepness) SteepMountainProbe()
        {
            var mask = Shader.GetGlobalTexture(SnowGlobals.Mask) as Texture2D;
            Assert.That(mask, Is.Not.Null, "the game's snow mask");
            foreach (var p in mask.GetPixels32())
            {
                var steepness = SnowCoverage.DecodeSteepness(p.b / 255f);
                if (p.g == 255 && steepness > 42f && steepness < 50f)
                {
                    return (p.r / 255f, steepness);
                }
            }

            Assert.Fail("no mountain pixel between 42° and 50°");
            return default;
        }

        private static bool ProbeShowsSnow((float susceptibility, float steepness) probe) =>
            SnowCoverage.Shown(SnowCoverage.Ground(SnowCoverage.GroundBase(0f), probe.susceptibility, probe.steepness, SnowGlobals.NewSnow));

        [UnityTest]
        public IEnumerator TheControlsDriveTheSnowfallWithTheMouse() => Drive(touch: false);

        [UnityTest]
        public IEnumerator TheControlsDriveTheSnowfallByTouch() => Drive(touch: true);

        /// <summary>
        /// The integration walk-through (task 9.2): New game → overview → Heavy snow until the valley is white →
        /// Stop (the snow stays) → Reset → Main menu → New game (fresh snow state), all by tap.
        /// </summary>
        [UnityTest]
        public IEnumerator WalkThroughHeavySnowStopResetAndANewGame()
        {
            yield return NewGame();
            Assert.That(Camera.main.transform.forward.z, Is.GreaterThan(0.5f), "the start view looks north, up the valley");
            Click(HudButton(SnowDebugPanel.ToggleName), touch: true);
            yield return null;
            Click(HudButton(SnowDebugPanel.HeavyName), touch: true);

            // The valley is white once the new snow fills its standing cover up to full (10 cm).
            var full = SnowCoverage.GroundFullCm;
            var waited = 0f;
            while (SnowGlobals.NewSnow < full && waited < 30f)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            Assert.That(SnowGlobals.NewSnow, Is.GreaterThanOrEqualTo(full), $"after {waited:F0} s of heavy snow");
            Assert.That(SnowCoverage.Ground(SnowCoverage.GroundBase(1f), 1f, 0f, SnowGlobals.NewSnow), Is.EqualTo(1f).Within(0.001f), "the valley is white");
            var probe = SteepMountainProbe();
            Assert.That(ProbeShowsSnow(probe), Is.True, $"steep ground ({probe.steepness:F1}°) is buried at {SnowGlobals.NewSnow:F1} cm");

            Click(HudButton(SnowDebugPanel.StopName), touch: true);
            var kept = SnowGlobals.NewSnow;
            yield return new WaitForSeconds(1f);
            Assert.That(SnowGlobals.NewSnow, Is.EqualTo(kept).Within(0.001f), "Stop: the snow stays");

            Click(HudButton(SnowDebugPanel.ResetName), touch: true);
            yield return null;
            Assert.That(SnowGlobals.NewSnow, Is.Zero, "Reset");
            Assert.That(ProbeShowsSnow(probe), Is.False, $"after the reset, steep ground ({probe.steepness:F1}°) reads as rock again");

            Click(GameUi.Root.Q<Button>("main-menu"), touch: true);
            // Leaving saves first on a worker thread; batch-mode frames are short, so allow more than the default 300.
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "main menu", 3000);
            yield return null;
            Click(Q("new-game"), touch: true);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && SnowPresenter.Current != null &&
                                       Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }, "second game");
            yield return null;
            Assert.That(SnowPresenter.Current.RateCmPerHour, Is.Zero, "a new game starts without snowfall");
            Assert.That(SnowGlobals.NewSnow, Is.Zero, "and with the standing cover only");
        }

        private IEnumerator Drive(bool touch)
        {
            yield return NewGame();
            var snow = SnowPresenter.Current;
            var panel = GameUi.SnowDebug;
            Assert.That(panel.IsOpen, Is.False, "closed at the start");

            Click(HudButton(SnowDebugPanel.ToggleName), touch);
            yield return null;
            Assert.That(panel.IsOpen, Is.True, "the toggle opens the panel");
            yield return null; // layout

            foreach (var name in new[] { SnowDebugPanel.ToggleName, SnowDebugPanel.LightName, SnowDebugPanel.HeavyName, SnowDebugPanel.StopName, SnowDebugPanel.ResetName })
            {
                // In panel units, as the main menu's hit-target test measures them.
                var layout = HudButton(name).layout;
                Assert.That(layout.width >= 44f - 0.01f && layout.height >= 44f - 0.01f, Is.True, $"{name} is {layout.size}");
            }

            Click(HudButton(SnowDebugPanel.LightName), touch);
            yield return null;
            Assert.That(snow.RateCmPerHour, Is.EqualTo(1f));

            Click(HudButton(SnowDebugPanel.HeavyName), touch);
            yield return new WaitForSeconds(1f);
            Assert.That(snow.RateCmPerHour, Is.EqualTo(4f));
            Assert.That(snow.NewSnowCm, Is.GreaterThan(0.3f));

            Click(HudButton(SnowDebugPanel.StopName), touch);
            yield return null;
            var kept = snow.NewSnowCm;
            Assert.That(snow.RateCmPerHour, Is.Zero);
            yield return new WaitForSeconds(0.5f);
            Assert.That(snow.NewSnowCm, Is.EqualTo(kept).Within(0.001f), "Stop keeps the snow");
            yield return new WaitForSeconds(0.3f);
            StringAssert.Contains($"{kept:0.0} cm new", GameUi.Root.Q<Label>(SnowDebugPanel.StatusName).text);

            Click(HudButton(SnowDebugPanel.ResetName), touch);
            yield return null;
            Assert.That(snow.NewSnowCm, Is.Zero);
            Assert.That(SnowGlobals.NewSnow, Is.Zero);

            Click(HudButton(SnowDebugPanel.ToggleName), touch);
            yield return null;
            Assert.That(panel.IsOpen, Is.False, "the toggle closes the panel");
        }
    }
}
