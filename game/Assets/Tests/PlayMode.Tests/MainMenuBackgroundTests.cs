using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.UI.MainMenu;
using Mogul.UI.Settings;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>A mouse that is wherever the test says, or absent (touch, no focus, outside the window).</summary>
    public sealed class FakePointer : IMenuPointerSource
    {
        public Vector2? Position { get; set; }

        public bool TryGetPointer(out float x, out float y)
        {
            x = Position?.x ?? 0f;
            y = Position?.y ?? 0f;
            return Position.HasValue;
        }
    }

    /// <summary>Spec main-menu-background in the running menu.</summary>
    public sealed class MainMenuBackgroundTests : MogulUiFixture
    {
        private static MainMenuBackground Background => Menu.Background;

        private static List<(VisualElement Element, float Depth)> Shown(MainMenuBackground bg) =>
            bg.Layers.Where(l => l.Element.parent == bg.StackFor(bg.Theme)).ToList();

        private static float X(VisualElement e) => e.resolvedStyle.translate.x;
        private static float Y(VisualElement e) => e.resolvedStyle.translate.y;

        [UnityTest]
        public IEnumerator LayersAreDrawnBackToFrontInBothStacks()
        {
            Boot();
            yield return LoadMainMenu();

            var expected = ParallaxMotion.Layers.Select(l => l.Name).ToArray();
            CollectionAssert.AreEqual(expected, Background.DayStack.Children().Select(c => c.name).ToArray());
            CollectionAssert.AreEqual(expected, Background.NightStack.Children().Select(c => c.name).ToArray());
            Assert.AreEqual(0, Menu.Root.Q("screen").IndexOf(Background.Root), "the background is drawn first, under the menu");
            foreach (var (element, _) in Background.Layers)
            {
                Assert.IsNotNull(element.resolvedStyle.backgroundImage.vectorImage, $"{element.name} shows its vector image");
            }
        }

        [UnityTest]
        public IEnumerator LayersDriftWithNoInputNearerMoreThanFarther()
        {
            Boot();
            yield return LoadMainMenu();
            Background.Pointer = new FakePointer();
            yield return null;

            var before = Shown(Background).Select(l => new Vector2(X(l.Element), Y(l.Element))).ToArray();
            yield return new WaitForSecondsRealtime(1.5f);
            var layers = Shown(Background);
            var moved = layers.Select((l, i) => (new Vector2(X(l.Element), Y(l.Element)) - before[i]).magnitude).ToArray();

            Assert.Greater(moved[moved.Length - 1], 0.5f, "the foreground drifts on its own");
            Assert.AreEqual(0f, moved[0], 1e-3f, "the sky stays put");
            var offsets = layers.Select(l => new Vector2(X(l.Element), Y(l.Element)).magnitude).ToArray();
            for (var i = 1; i < offsets.Length; i++)
            {
                Assert.GreaterOrEqual(offsets[i], offsets[i - 1] - 1e-3f, layers[i].Element.name);
            }
        }

        [UnityTest]
        public IEnumerator MouseAtRightEdgeShiftsLayersLeftNearerMore()
        {
            Boot();
            yield return LoadMainMenu();
            var pointer = new FakePointer();
            Background.Pointer = pointer;
            Background.Clock = () => 10f; // freeze the drift so only the pointer moves the scene
            yield return new WaitForSecondsRealtime(0.2f);
            var before = Shown(Background).Select(l => X(l.Element)).ToArray();

            pointer.Position = new Vector2(1f, 0f);
            yield return new WaitForSecondsRealtime(0.6f);
            var layers = Shown(Background);
            var previous = 0f;
            for (var i = 0; i < layers.Count; i++)
            {
                var shift = X(layers[i].Element) - before[i];
                if (layers[i].Depth == 0f)
                {
                    Assert.AreEqual(0f, shift, 1e-3f, "the sky does not move");
                    continue;
                }

                Assert.Less(shift, 0f, $"{layers[i].Element.name} moves left");
                Assert.LessOrEqual(shift, previous + 1e-3f, $"{layers[i].Element.name} moves at least as far as the layer behind");
                previous = shift;
            }

            Assert.AreEqual(1f, Background.Motion.PointerX, 0.03f, "eased to the pointer within about half a second");

            pointer.Position = null; // touch, or the mouse left the window
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(0f, Background.Motion.PointerX, 0.03f, "eases back when there is no mouse");
        }

        [UnityTest]
        public IEnumerator BackgroundNeverTakesClicksOrFocus()
        {
            Boot();
            var texture = UseScreenSize(1920, 1080);
            yield return LoadMainMenu();
            yield return Frames(2);

            var newGame = Q("new-game");
            newGame.Focus();
            yield return null;

            foreach (var point in new[] { new Vector2(40, 40), new Vector2(1880, 1040), new Vector2(200, 900) })
            {
                var picked = Menu.Root.panel.Pick(point);
                Assert.IsFalse(picked != null && Background.Root.Contains(picked), $"a background layer was picked at {point}");
                if (picked != null)
                {
                    Click(picked);
                    Click(picked, touch: true);
                }
            }

            yield return null;
            Assert.AreSame(newGame, Menu.Root.focusController.focusedElement, "focus stays where it was");
            Assert.AreEqual(SceneNavigator.MainMenuScene, SceneManager.GetActiveScene().name);
            Assert.IsTrue(Background.Root.Query<VisualElement>().ToList().All(e => !e.focusable && e.pickingMode == PickingMode.Ignore));
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator NightThemeShowsNightSceneFromTheFirstFrame()
        {
            WriteSettings(GameSettings.Default.WithTheme(Theme.Night));
            Boot();
            yield return LoadScene(SceneNavigator.MainMenuScene);
            yield return WaitFor(() => Menu != null && Menu.Background != null, "main menu to start");

            Assert.AreEqual(Theme.Night, Background.Theme);
            Assert.AreEqual(DisplayStyle.Flex, Background.NightStack.style.display.value);
            Assert.AreEqual(1f, Background.NightStack.style.opacity.value);
            Assert.AreEqual(DisplayStyle.None, Background.DayStack.style.display.value, "the Day scene is not drawn");
            Assert.IsFalse(Background.IsCrossFading);
        }

        [UnityTest]
        public IEnumerator SwitchingThemeCrossFadesInUnderASecondWithNoBlankFrame()
        {
            Boot();
            yield return LoadMainMenu();
            Assert.AreEqual(DisplayStyle.None, Background.NightStack.style.display.value);

            App.Settings.Set(App.Settings.Current.WithTheme(Theme.Night));
            Assert.IsTrue(Background.IsCrossFading);
            var start = Time.realtimeSinceStartup;
            while (Background.IsCrossFading)
            {
                Assert.IsTrue(FullyDrawn(Background.DayStack) || FullyDrawn(Background.NightStack), "an opaque scene is drawn every frame");
                Assert.Less(Time.realtimeSinceStartup - start, 1f, "the cross-fade finishes in under a second");
                yield return null;
            }

            Assert.IsTrue(FullyDrawn(Background.NightStack));
            Assert.AreEqual(DisplayStyle.None, Background.DayStack.style.display.value, "the Day scene is no longer drawn");
        }

        [UnityTest]
        public IEnumerator ResizingRefitsEveryLayerWithNoGap()
        {
            Boot();
            var wide = UseScreenSize(1920, 1080);
            yield return LoadMainMenu();
            yield return Frames(2);
            AssertLayersCoverScreen("16:9");

            var square = new RenderTexture(1440, 1080, 0);
            App.Ui.Panel.targetTexture = square;
            yield return null;
            AssertLayersCoverScreen("4:3 in the frame after the resize");
            Assert.AreEqual(4f / 3f, Background.Fit.ScreenWidth / Background.Fit.ScreenHeight, 0.01f, "fitted to the new shape");

            Object.Destroy(wide);
            Object.Destroy(square);
        }

        [UnityTest]
        public IEnumerator LeavingTheMenuRemovesTheBackground()
        {
            Boot();
            yield return LoadMainMenu();

            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && GameUi != null, "Game scene");
            yield return null;

            Assert.IsNull(Menu);
            foreach (var document in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                Assert.IsNull(document.rootVisualElement?.Q("background"), $"{document.name} still holds the menu background");
            }
        }

        private static bool FullyDrawn(VisualElement stack) =>
            stack.style.display.value == DisplayStyle.Flex && Mathf.Approximately(stack.style.opacity.value, 1f);

        private static void AssertLayersCoverScreen(string when)
        {
            var screen = Menu.Root.panel.visualTree.worldBound;
            foreach (var (element, _) in Shown(Background))
            {
                AssertInside(element.worldBound, screen, $"{when}: screen inside {element.name}");
            }
        }
    }
}
