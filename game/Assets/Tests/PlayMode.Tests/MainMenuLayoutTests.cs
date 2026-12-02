using System.Collections;
using System.Collections.Generic;
using Mogul.UI.MainMenu;
using Mogul.UI.Settings;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>Spec main-menu: centred menu, readable over the scene, version in the bottom-right corner.</summary>
    public sealed class MainMenuLayoutTests : MogulUiFixture
    {
        // A notch-like safe area on a 1280×720 screen: 120 px cut on the left, 30 right, 60 top, 40 bottom.
        private static readonly Rect InsetSafeArea = new(120, 40, 1280 - 120 - 30, 720 - 60 - 40);

        /// <summary>The safe area's content box (inside its padding), in panel coordinates.</summary>
        private static Rect SafeContent()
        {
            var safe = Menu.Root.Q<SafeAreaContainer>("safe-area");
            return safe.LocalToWorld(safe.contentRect);
        }

        private static Rect MenuGroup => Menu.Root.Q("menu-frame").worldBound;

        [UnityTest]
        public IEnumerator MenuIsCentredAt1080p()
        {
            Boot();
            var texture = UseScreenSize(1920, 1080);
            yield return LoadMainMenu();
            yield return Frames(2);

            AssertCentred();
            Assert.IsTrue(MenuGroup.Contains(Menu.Root.Q<Label>("title").worldBound.center), "the title is part of the centred group");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator MenuIsCentredOnAnInsetSafeArea()
        {
            Boot();
            var texture = UseScreenSize(1280, 720);
            App.Ui.SafeAreaSource = () => new SafeAreaInfo(InsetSafeArea, new Vector2(1280, 720));
            yield return LoadMainMenu();
            yield return Frames(3);

            var screen = Menu.Root.panel.visualTree.worldBound;
            Assert.Greater(Mathf.Abs(SafeContent().center.x - screen.center.x), 10f, "the safe area is off-centre");
            AssertCentred();
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator MenuIsCentredWithoutQuit()
        {
            Boot(mobile: true);
            var texture = UseScreenSize(1920, 1080);
            yield return LoadMainMenu();
            yield return Frames(2);

            Assert.IsNull(Q("quit"));
            AssertCentred();
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator MenuStaysFullyVisibleAtSmallSizeAndLargestScale()
        {
            WriteSettings(GameSettings.Default.WithUiScale(GameSettings.AllowedUiScales[GameSettings.AllowedUiScales.Count - 1]));
            Boot();
            var texture = UseScreenSize(1280, 720);
            yield return LoadMainMenu();
            yield return Frames(3);

            AssertInside(SafeContent(), MenuGroup, "menu group");
            AssertCentred();
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator PanelHasDuskTitleBarWithGoldTitleOverSurfaceBody()
        {
            Boot();
            yield return LoadMainMenu();

            Assert.AreEqual(MainMenuTests.Hex("#13345c"), Menu.Root.Q("title-bar").resolvedStyle.backgroundColor, "dusk");
            Assert.AreEqual(MainMenuTests.Hex("#f5b942"), Menu.Root.Q<Label>("title").resolvedStyle.color, "gold");
            Assert.AreEqual(MainMenuTests.Hex("#eaf3fc"), Menu.Root.Q("menu-panel").resolvedStyle.backgroundColor, "surface-200");
        }

        [UnityTest]
        public IEnumerator VersionIsShownBottomRightInsideTheSafeArea()
        {
            Boot();
            var texture = UseScreenSize(1280, 720);
            App.Ui.SafeAreaSource = () => new SafeAreaInfo(InsetSafeArea, new Vector2(1280, 720));
            yield return LoadMainMenu();
            yield return Frames(3);

            var version = Menu.Root.Q<Label>("version");
            Assert.AreEqual(VersionText.Format(Application.version), version.text);
            Assert.AreEqual("v0.0.0-dev", version.text, "the project's own version outside a tagged build");
            Assert.IsTrue(version.ClassListContains("caption"));

            var safe = SafeContent();
            Assert.AreEqual(safe.xMax - 24f, version.worldBound.xMax, 1f, "space-6 from the right of the safe area");
            Assert.AreEqual(safe.yMax - 24f, version.worldBound.yMax, 1f, "space-6 from the bottom of the safe area");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator VersionNeverTakesFocus()
        {
            Boot();
            yield return LoadMainMenu();

            var version = Menu.Root.Q<Label>("version");
            Assert.IsFalse(version.canGrabFocus);
            Assert.AreEqual(PickingMode.Ignore, version.pickingMode);

            var focus = Menu.Root.focusController;
            Q("new-game").Focus();
            foreach (var direction in new[]
                     {
                         NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Down, NavigationMoveEvent.Direction.Down,
                         NavigationMoveEvent.Direction.Next, NavigationMoveEvent.Direction.Next, NavigationMoveEvent.Direction.Next,
                         NavigationMoveEvent.Direction.Previous, NavigationMoveEvent.Direction.Up,
                     })
            {
                using (var evt = NavigationMoveEvent.GetPooled(direction))
                {
                    ((VisualElement)focus.focusedElement).SendEvent(evt);
                }

                yield return null;
                Assert.AreNotSame(version, focus.focusedElement, $"after {direction}");
            }
        }

        [UnityTest]
        public IEnumerator MenuTextMeetsContrastInDayAndNight()
        {
            Boot();
            yield return LoadMainMenu();

            foreach (var theme in new[] { Theme.Day, Theme.Night })
            {
                App.Settings.Set(App.Settings.Current.WithTheme(theme));
                yield return Frames(2);

                var texts = new List<VisualElement> { Menu.Root.Q<Label>("title"), Menu.Root.Q<Label>("version") };
                texts.AddRange(Menu.Root.Q("actions").Query<Button>().ToList().FindAll(b => !string.IsNullOrEmpty(b.text)));
                texts.AddRange(Menu.Root.Q("actions").Query<Label>().ToList());
                foreach (var text in texts)
                {
                    var ratio = Contrast.Ratio(Contrast.EffectiveText(text), Contrast.Behind(text));
                    Assert.GreaterOrEqual(ratio, 4.5f, $"{theme}: {text.name} '{(text as TextElement)?.text}' is {ratio:0.00}:1");
                }
            }
        }

        [UnityTest]
        public IEnumerator EveryActionHasANameAndCaptionAtTheSameHeight()
        {
            Boot();
            var texture = UseScreenSize(1920, 1080);
            yield return LoadMainMenu();
            yield return Frames(2);

            var actions = Menu.Root.Q("actions").Query<Button>(className: "menu-action").ToList();
            Assert.AreEqual(4, actions.Count);
            foreach (var action in actions)
            {
                var label = action.Q<Label>($"{action.name}-label");
                var caption = action.Q<Label>($"{action.name}-caption");
                Assert.IsFalse(string.IsNullOrWhiteSpace(label?.text), $"{action.name} has a name");
                Assert.IsFalse(string.IsNullOrWhiteSpace(caption?.text), $"{action.name} has a caption");
                Assert.Greater(label.resolvedStyle.fontSize, caption.resolvedStyle.fontSize, $"{action.name}: the name is larger");
                Assert.Less(label.worldBound.center.y, caption.worldBound.center.y, $"{action.name}: the caption is below the name");
                Assert.AreEqual(PickingMode.Ignore, label.pickingMode, "a tap on the text reaches the button");
                Assert.AreEqual(PickingMode.Ignore, caption.pickingMode, "a tap on the text reaches the button");
                Assert.AreEqual(actions[0].worldBound.height, action.worldBound.height, 0.5f, $"{action.name} is as tall as {actions[0].name}");
            }

            Object.Destroy(texture);
        }

        private static void AssertCentred()
        {
            var safe = SafeContent();
            var group = MenuGroup;
            Assert.AreEqual(safe.center.x, group.center.x, 1f, $"horizontal centre: group {group}, safe area {safe}");
            Assert.AreEqual(safe.center.y, group.center.y, 1f, $"vertical centre: group {group}, safe area {safe}");
        }
    }

    /// <summary>WCAG 2 contrast for resolved UI Toolkit colours.</summary>
    internal static class Contrast
    {
        /// <summary>The background colour directly behind an element: its own, or its nearest ancestor's.</summary>
        public static Color Behind(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
            {
                var c = e.resolvedStyle.backgroundColor;
                if (c.a > 0.99f)
                {
                    return c;
                }
            }

            return Color.white;
        }

        /// <summary>Text colour after the opacity of the element and its ancestors, blended over what is behind it.</summary>
        public static Color EffectiveText(VisualElement element)
        {
            var alpha = element.resolvedStyle.color.a;
            for (var e = element; e != null; e = e.parent)
            {
                alpha *= e.resolvedStyle.opacity;
            }

            return Color.Lerp(Behind(element), element.resolvedStyle.color, alpha);
        }

        public static float Ratio(Color a, Color b)
        {
            var la = Luminance(a);
            var lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        private static float Luminance(Color c)
        {
            static float Channel(float v) => v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
            return 0.2126f * Channel(c.r) + 0.7152f * Channel(c.g) + 0.0722f * Channel(c.b);
        }
    }
}
