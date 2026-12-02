using System.Collections;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Weather;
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

        [UnityTest]
        public IEnumerator TheControlsDriveTheSnowfallWithTheMouse() => Drive(touch: false);

        [UnityTest]
        public IEnumerator TheControlsDriveTheSnowfallByTouch() => Drive(touch: true);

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
