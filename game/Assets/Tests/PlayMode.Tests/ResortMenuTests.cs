using System.Collections;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Views;
using Mogul.UI.Build;
using Mogul.UI.Hud;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Resort pill, the Resort menu and the Resort settings panel (game-hud-resort-menu tasks 2.1–4.2).</summary>
    public sealed class ResortMenuTests : HudFixture
    {
        private static ResortMenuController Menu => GameUi.ResortMenu;

        private static ResortSettingsPanel Settings => GameUi.ResortSettings;

        private static VisualElement Focused => (VisualElement)HudRoot.focusController.focusedElement;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        /// <summary>
        /// A point where <paramref name="element"/> is the topmost pickable element. The panel turns a pointer down and up
        /// into a ClickEvent on whatever it picks at the event position, so a tap meant for the dismiss layer must not land
        /// on a menu entry or a HUD control drawn above it.
        /// </summary>
        private static Vector2 PointOnlyOn(VisualElement element)
        {
            var bounds = element.worldBound;
            foreach (var (u, v) in new[] { (0.75f, 0.5f), (0.75f, 0.75f), (0.5f, 0.75f), (0.25f, 0.75f), (0.75f, 0.25f), (0.5f, 0.5f) })
            {
                var p = new Vector2(bounds.x + bounds.width * u, bounds.y + bounds.height * v);
                if (element.panel.Pick(p) == element)
                {
                    return p;
                }
            }

            Assert.Fail($"no point where {element.name} is on top");
            return default;
        }

        /// <summary>A mouse click or a touch tap at <paramref name="position"/> (panel coordinates) sent to <paramref name="element"/>.</summary>
        private static void TapAt(VisualElement element, Vector2 position, bool touch)
        {
            if (touch)
            {
                var t = new Touch { fingerId = 0, position = position, phase = TouchPhase.Began };
                Send(PointerDownEvent.GetPooled(t), element);
                t.phase = TouchPhase.Ended;
                Send(PointerUpEvent.GetPooled(t), element);
                return;
            }

            Send(PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = position, button = 0, clickCount = 1 }), element);
            Send(PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = position, button = 0, clickCount = 1 }), element);
        }

        private IEnumerator NewGameWith(ISaveCatalog catalog)
        {
            Boot(catalog: catalog);
            yield return LoadMainMenu();
            ClickNewGame();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }
                                       && Hud != null && GameUi.Game != null, "Game scene with a session");
            UseClearedScreenSize(1920, 1080);
            yield return Frames(3);
        }

        private IEnumerator NewGameWithOpenMenu(bool touch = false)
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            yield return Frames(3);
            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen, "the menu opened");
        }

        // ---------- 2.1 New game identity ----------

        [UnityTest]
        public IEnumerator NewGame_IsNewResort()
        {
            yield return NewGameWith(new EmptySaveCatalog());
            Assert.AreEqual(new ResortIdentity("New Resort", "new-resort"), GameUi.Game.Resort);
        }

        [UnityTest]
        public IEnumerator NewGame_WhenNewResortIsSaved_GetsTheNextSlug()
        {
            yield return NewGameWith(new OneSaveCatalog { Slugs = new[] { "new-resort" } });
            // The New game screen suggests a name whose slug is free, so it can be started (game-play-new-game-setup).
            Assert.AreEqual(new ResortIdentity("New Resort 2", "new-resort-2"), GameUi.Game.Resort);
        }

        // ---------- 3.2 Pill placement and size ----------

        [UnityTest]
        public IEnumerator Pill_SitsDirectlyLeftOfTheTimePill_AndIsABigEnoughButton()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            yield return Frames(3);
            var pill = Menu.Pill.worldBound;
            // The time pill now sits between the Resort and weather pills (game-hud-time-of-day time-pill spec).
            var time = Hud.TimePill.worldBound;
            var weather = Hud.WeatherPill.worldBound;
            var visitors = Hud.VisitorsPill.worldBound;
            Assert.That(pill.xMax, Is.LessThanOrEqualTo(time.xMin + 0.5f), "left of the time pill");
            Assert.That(time.xMin - pill.xMax, Is.LessThan(24f), "directly left (one pill gap)");
            Assert.That(pill.center.y, Is.EqualTo(time.center.y).Within(2f), "on the same row");
            Assert.That(time.xMax, Is.LessThanOrEqualTo(weather.xMin + 0.5f), "time left of weather");
            Assert.That(weather.xMax, Is.LessThanOrEqualTo(visitors.xMin + 0.5f), "weather still left of visitors");
            Assert.That(pill.width, Is.GreaterThanOrEqualTo(44f));
            Assert.That(pill.height, Is.GreaterThanOrEqualTo(44f));
            Assert.IsNotNull(Menu.Pill.Q<Label>(className: "resort-pill__caption"));
            Assert.AreEqual("Resort", Menu.Pill.Q<Label>(className: "resort-pill__caption").text);
            Assert.IsTrue(Menu.Chevron.ClassListContains("hud-icon--chevron"), "a chevron");
        }

        // ---------- 3.3 Open and close ----------

        [UnityTest]
        public IEnumerator Tap_OpensTheMenuBelowThePill_WithSettingsFirst([Values(false, true)] bool touch)
        {
            yield return NewGameWithOpenMenu(touch);
            Assert.IsTrue(IsShown(Menu.Menu), "the menu shows");
            Assert.IsTrue(Menu.Chevron.ClassListContains(ResortMenuController.ChevronOpenClass), "the chevron points up");
            Assert.IsTrue(Menu.Pill.ClassListContains(ResortMenuController.SelectedClass), "the pill looks selected");
            Assert.AreEqual(ResortMenuController.SettingsId, Menu.Entries[0].Id, "Settings first");
            var first = Menu.EntryButton(ResortMenuController.SettingsId);
            Assert.AreEqual("Settings", first.Q<Label>().text);
            Assert.IsNotNull(first.Q(className: "hud-icon--settings"), "with an icon");
            Assert.That(first.worldBound.height, Is.GreaterThanOrEqualTo(44f), "entry height");
            Assert.That(first.worldBound.width, Is.GreaterThanOrEqualTo(44f), "entry width");
            var pill = Menu.Pill.worldBound;
            var menu = Menu.Menu.worldBound;
            Assert.That(menu.yMin, Is.GreaterThanOrEqualTo(pill.yMax - 0.5f), "below the pill");
            Assert.That(menu.xMax, Is.EqualTo(pill.xMax).Within(1f), "under its right edge");
            Assert.That(menu.width, Is.GreaterThanOrEqualTo(pill.width - 0.5f), "at least as wide as the pill");
        }

        [UnityTest]
        public IEnumerator TapThePillAgain_ClosesIt([Values(false, true)] bool touch)
        {
            yield return NewGameWithOpenMenu(touch);
            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.IsFalse(Menu.IsOpen, "closed");
            yield return WaitFor(() => !IsShown(Menu.Menu), "the menu to hide");
            Assert.IsFalse(Menu.Chevron.ClassListContains(ResortMenuController.ChevronOpenClass), "the chevron points down");
        }

        [UnityTest]
        public IEnumerator Hover_DoesNotOpenTheMenu()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            yield return Frames(3);
            var position = Menu.Pill.worldBound.center;
            var move = new Event { type = EventType.MouseMove, mousePosition = position };
            Send(PointerMoveEvent.GetPooled(move), Menu.Pill);
            yield return Settle();
            Assert.IsFalse(Menu.IsOpen);
            Assert.IsFalse(IsShown(Menu.Menu));
        }

        [UnityTest]
        public IEnumerator TapOutside_ClosesTheMenu_AndDoesNotReachTheWorld([Values(false, true)] bool touch)
        {
            yield return NewGameWithOpenMenu(touch);
            var outside = new Vector2(HudRoot.worldBound.center.x, HudRoot.worldBound.center.y);
            Assert.IsTrue(IsShown(Menu.Dismiss), "the dismiss layer catches taps");
            Assert.IsTrue(GameUi.PointerQuery.IsOverUiAt(outside), "a tap in the middle of the world counts as UI while the menu is open");
            TapAt(Menu.Dismiss, PointOnlyOn(Menu.Dismiss), touch);
            yield return Settle();
            Assert.IsFalse(Menu.IsOpen);
            Assert.IsFalse(IsShown(Menu.Dismiss));
            Assert.IsFalse(GameUi.PointerQuery.IsOverUiAt(outside), "the world is the camera's again");
        }

        [UnityTest]
        public IEnumerator Escape_ClosesTheMenu()
        {
            yield return NewGameWithOpenMenu();
            Send(NavigationCancelEvent.GetPooled(), Focused ?? Menu.Menu);
            yield return Settle();
            Assert.IsFalse(Menu.IsOpen);
        }

        [UnityTest]
        public IEnumerator ChoosingSettings_ClosesTheMenu_AndOpensTheSettingsPanel([Values(false, true)] bool touch)
        {
            yield return NewGameWithOpenMenu(touch);
            Click(Menu.EntryButton(ResortMenuController.SettingsId), touch);
            yield return Settle();
            Assert.IsFalse(Menu.IsOpen, "the menu closed");
            Assert.IsTrue(Settings.IsOpen, "the settings panel opened");
        }

        // ---------- 3.4 One popup at a time ----------

        [UnityTest]
        public IEnumerator OpeningTheMenu_CollapsesTheDrawer()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            var feed = new PlaceholderNotificationFeed();
            Hud.UseNotifications(feed);
            feed.Raise(NotificationSeverity.Info, "Lift opened", "Details.");
            yield return Settle();
            Click(Hud.Drawer.Pill.TitleButton);
            yield return Settle();
            Assert.IsTrue(Hud.Drawer.DrawerVisible, "the drawer is expanded");
            Click(Menu.Pill);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen);
            Assert.IsFalse(Hud.Notifications.IsOpen, "the drawer collapsed");
            Assert.IsFalse(Hud.Drawer.DrawerVisible);
        }

        [UnityTest]
        public IEnumerator TappingBuild_ClosesTheMenu_AndOpensTheRow()
        {
            yield return NewGameWithOpenMenu();
            Click(GameUi.BuildMenu.BuildButton);
            yield return Settle();
            Assert.IsFalse(Menu.IsOpen, "the menu closed");
            Assert.IsTrue(GameUi.BuildMenu.IsOpen, "the build row opened");
        }

        [UnityTest]
        public IEnumerator OpeningTheDrawer_ClosesTheMenu()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            var feed = new PlaceholderNotificationFeed();
            Hud.UseNotifications(feed);
            feed.Raise(NotificationSeverity.Info, "Lift opened", "Details.");
            yield return Settle();
            Click(Menu.Pill);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen);
            Click(Hud.Drawer.Pill.TitleButton);
            yield return Settle();
            Assert.IsTrue(Hud.Notifications.IsOpen, "the drawer opened");
            Assert.IsFalse(Menu.IsOpen, "the menu closed");
        }

        // ---------- 4.1 Resort settings panel ----------

        private IEnumerator OpenSettings(ISaveCatalog catalog = null)
        {
            yield return NewGameWith(catalog ?? new EmptySaveCatalog());
            Click(Menu.Pill);
            yield return Settle();
            Click(Menu.EntryButton(ResortMenuController.SettingsId));
            yield return Settle();
            Assert.IsTrue(Settings.IsOpen);
        }

        private static void Type(string text) => Settings.NameField.value = text;

        [UnityTest]
        public IEnumerator Open_ShowsTheNameFocusedAndSelected_AndTheSaveFile()
        {
            yield return NewGameWith(new EmptySaveCatalog());
            GameUi.Game.Rename("Alpenrose", new string[0]);
            Click(Menu.Pill);
            yield return Settle();
            Click(Menu.EntryButton(ResortMenuController.SettingsId));
            yield return Settle();
            Assert.IsFalse(Menu.IsOpen);
            Assert.AreEqual("Resort settings", HudRoot.Q<Label>("resort-settings-title").text);
            Assert.AreEqual("Alpenrose", Settings.NameField.value);
            Assert.AreEqual("Save file: alpenrose.mgl", Settings.SaveFile.text);
            Assert.IsTrue(Focused == Settings.NameField || Focused?.GetFirstAncestorOfType<TextField>() == Settings.NameField, "the field is focused");
            Assert.AreEqual("Alpenrose".Length, System.Math.Abs(Settings.NameField.cursorIndex - Settings.NameField.selectIndex), "the whole text is selected");
            Assert.IsTrue(App.Ui.IsTextInputFocused, "the UI knows a text field is focused");
            var panel = HudRoot.Q("resort-settings-frame").worldBound;
            var safe = HudRoot.Q("safe-area").worldBound;
            Assert.That(panel.center.x, Is.EqualTo(safe.center.x).Within(2f), "centred");
            Assert.That(panel.center.y, Is.EqualTo(safe.center.y).Within(2f), "centred");
            foreach (var button in new[] { Settings.ApplyButton, Settings.CancelButton })
            {
                Assert.That(button.worldBound.width, Is.GreaterThanOrEqualTo(44f));
                Assert.That(button.worldBound.height, Is.GreaterThanOrEqualTo(44f));
            }
        }

        [UnityTest]
        public IEnumerator Preview_FollowsTyping_AndShowsTheSuffix()
        {
            yield return OpenSettings(new OneSaveCatalog { Slugs = new[] { "alpenrose" } });
            Type("Zürs am Arlberg");
            Assert.AreEqual("Save file: zurs-am-arlberg.mgl", Settings.SaveFile.text);
            Type("Alpenrose");
            Assert.AreEqual("Save file: alpenrose-2.mgl", Settings.SaveFile.text);
            Click(Settings.ApplyButton);
            yield return Settle();
            Assert.AreEqual("alpenrose-2", GameUi.Game.Resort.Slug, "Apply gives what the preview showed");
        }

        [UnityTest]
        public IEnumerator Apply_RenamesAndCloses([Values(false, true)] bool touch)
        {
            yield return OpenSettings();
            Type("Alpenrose");
            Click(Settings.ApplyButton, touch);
            yield return Settle();
            Assert.IsFalse(Settings.IsOpen);
            Assert.AreEqual(new ResortIdentity("Alpenrose", "alpenrose"), GameUi.Game.Resort);
            Assert.IsFalse(App.Ui.IsTextInputFocused, "no text field is focused any more");
        }

        [UnityTest]
        public IEnumerator Enter_Applies()
        {
            yield return OpenSettings();
            Type("Alpenrose");
            Send(KeyDownEvent.GetPooled('\n', KeyCode.Return, EventModifiers.None), Settings.NameField);
            yield return Settle();
            Assert.IsFalse(Settings.IsOpen);
            Assert.AreEqual("Alpenrose", GameUi.Game.Resort.Name);
        }

        [UnityTest]
        public IEnumerator CancelAndEscape_KeepTheName([Values(false, true)] bool escape)
        {
            yield return OpenSettings();
            Type("Alpenrose");
            if (escape)
            {
                Send(KeyDownEvent.GetPooled('\0', KeyCode.Escape, EventModifiers.None), Settings.NameField);
            }
            else
            {
                Click(Settings.CancelButton);
            }

            yield return Settle();
            Assert.IsFalse(Settings.IsOpen);
            Assert.AreEqual(new ResortIdentity("New Resort", "new-resort"), GameUi.Game.Resort);
        }

        [UnityTest]
        public IEnumerator InvalidNames_DisableApply_WithTheReasonInText()
        {
            yield return OpenSettings();
            Type("   ");
            Assert.IsFalse(Settings.ApplyButton.enabledSelf, "empty: Apply disabled");
            Assert.AreEqual("Enter a name", Settings.Issue.text);
            Assert.IsTrue(IsShown(Settings.Issue) || !Settings.Issue.ClassListContains("hud--hidden"), "the reason shows");

            Type(new string('a', 41));
            Assert.IsFalse(Settings.ApplyButton.enabledSelf, "too long: Apply disabled");
            Assert.AreEqual("Use at most 40 characters", Settings.Issue.text);

            Type(string.Empty);
            Send(KeyDownEvent.GetPooled('\n', KeyCode.Return, EventModifiers.None), Settings.NameField);
            yield return Settle();
            Assert.IsTrue(Settings.IsOpen, "Enter on an invalid name keeps the panel open");
            Assert.AreEqual("New Resort", GameUi.Game.Resort.Name, "and renames nothing");

            Type(new string('a', 40));
            Assert.IsTrue(Settings.ApplyButton.enabledSelf, "40 characters are fine");
            Assert.IsTrue(Settings.Issue.ClassListContains("hud--hidden"), "no reason shows");
        }
    }
}
