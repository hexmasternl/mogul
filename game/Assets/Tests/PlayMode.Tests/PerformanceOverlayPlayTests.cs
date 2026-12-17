using System.Collections;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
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
    /// <summary>The performance overlay in the game scene (game-ui-performance-overlay task 4.1).</summary>
    public sealed class PerformanceOverlayPlayTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static PerformanceOverlay Overlay => GameUi.PerformanceOverlay;

        private static Button CameraToggle => GameUi.Root.Q<Button>(CameraDebugPanel.ToggleName);

        private IEnumerator EnterANewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && GameUi != null && GameUi.PerformanceOverlay != null
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true } && CameraRig.Current != null, "Game scene");
            yield return null;
        }

        private IEnumerator OpenTheCameraReadOut()
        {
            Click(CameraToggle, touch: true);
            yield return null;
            Assert.IsTrue(GameUi.CameraDebug.IsOpen, "the toggle opens the read-out");
            yield return null; // layout
        }

        /// <summary>Scenarios "Open the camera read-out", "Close the camera read-out" and "Hidden overlay".</summary>
        [UnityTest]
        public IEnumerator OpeningAndClosingTheCameraReadOut_ShowsAndHidesTheOverlay()
        {
            yield return EnterANewGame();
            Assert.IsFalse(Overlay.IsVisible, "hidden when a game is entered");
            Assert.That(Overlay.Root.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(Overlay.Sampler.RecordersRunning, Is.Zero, "no recorders while hidden");

            yield return OpenTheCameraReadOut();
            Assert.IsTrue(Overlay.IsVisible);
            Assert.That(Overlay.Root.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(Overlay.Sampler.RecordersRunning, Is.GreaterThan(0));

            Click(CameraToggle, touch: true);
            yield return null;
            Assert.IsFalse(Overlay.IsVisible);
            Assert.That(Overlay.Root.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(Overlay.Sampler.RecordersRunning, Is.Zero, "the recorders stop when hidden");

            var writes = Overlay.LabelWrites;
            var refreshes = Overlay.TimedRefreshes;
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(Overlay.TimedRefreshes, Is.EqualTo(refreshes), "no timed refresh while hidden");
            Assert.That(Overlay.LabelWrites, Is.EqualTo(writes), "no figure updated while hidden");
        }

        /// <summary>Scenarios "Frame figures present", "CPU and memory figures present", "Rendering and screen figures present".</summary>
        [UnityTest]
        public IEnumerator EveryFigureShowsAValueOrNotAvailable()
        {
            yield return EnterANewGame();
            yield return OpenTheCameraReadOut();
            yield return new WaitForSecondsRealtime(0.6f);
            foreach (var name in PerformanceOverlay.FigureNames)
            {
                var label = Overlay.Figure(name);
                Assert.That(label, Is.Not.Null, name);
                Assert.That(label.text, Is.Not.Empty, name);
            }

            StringAssert.EndsWith(" fps", Overlay.Figure(PerformanceOverlay.FpsName).text, "the editor reports a frame rate");
            StringAssert.EndsWith(" MB", Overlay.Figure(PerformanceOverlay.MemoryName).text, "the editor reports total memory");
            StringAssert.StartsWith("Resolution ", Overlay.Figure(PerformanceOverlay.ResolutionName).text);
        }

        /// <summary>Scenario "Frame rate changes": the figures follow within one second.</summary>
        [UnityTest]
        public IEnumerator TheFiguresRefreshWithinOneSecond()
        {
            yield return EnterANewGame();
            yield return OpenTheCameraReadOut();
            var refreshes = Overlay.TimedRefreshes;
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(Overlay.TimedRefreshes - refreshes, Is.GreaterThanOrEqualTo(2), "at least twice a second");

            // Feed a steady 30 fps second: the next refresh shows it.
            for (var i = 0; i < 40; i++)
            {
                Overlay.Sampler.Frames.Add(1f / 30f);
            }

            var sample = Overlay.Sampler.Sample();
            Overlay.Apply(sample);
            Assert.That(sample.Fps, Is.EqualTo(30.0).Within(0.5));
            StringAssert.Contains("30.0 fps", Overlay.Figure(PerformanceOverlay.FpsName).text);
            Assert.IsTrue(Overlay.Figure(PerformanceOverlay.FrameAverageName).ClassListContains(PerformanceOverlay.WarnClass), "33.3 ms is over the 60 fps budget");
        }

        /// <summary>Scenario "Unchanged values".</summary>
        [UnityTest]
        public IEnumerator AnUnchangedRefresh_WritesNoLabels()
        {
            yield return EnterANewGame();
            yield return OpenTheCameraReadOut();
            var sample = Overlay.Sampler.Sample();
            Overlay.Apply(sample);
            var writes = Overlay.LabelWrites;
            Overlay.Apply(sample);
            Assert.That(Overlay.LabelWrites, Is.EqualTo(writes));
        }

        /// <summary>Scenario "Tap through the overlay", and the overlay sits top-left below the top bar, clear of the debug stack.</summary>
        [UnityTest]
        public IEnumerator TheOverlayIgnoresPicking_AndSitsTopLeftBelowTheTopBar()
        {
            yield return EnterANewGame();
            yield return OpenTheCameraReadOut();
            yield return new WaitForSecondsRealtime(0.3f);
            var bounds = Overlay.Root.worldBound;
            Assert.That(bounds.width, Is.GreaterThan(0f), "laid out");
            var picked = Overlay.Root.panel.Pick(bounds.center);
            Assert.That(picked == null || !Overlay.Root.Contains(picked) && picked != Overlay.Root, Is.True, $"picked {picked?.name}");

            Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(GameUi.Hud.TopBar.worldBound.yMax), "below the top bar");
            Assert.That(bounds.xMin, Is.LessThan(GameUi.Root.worldBound.center.x), "on the left");
            Assert.IsFalse(bounds.Overlaps(CameraToggle.worldBound), "clear of the debug stack");
            Assert.IsFalse(bounds.Overlaps(GameUi.CameraControlsPanel.Strip.worldBound), "clear of the camera controls");
        }
    }
}
