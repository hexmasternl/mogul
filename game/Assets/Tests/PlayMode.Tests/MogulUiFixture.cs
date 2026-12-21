using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.UI.Game;
using Mogul.UI.MainMenu;
using Mogul.UI.Settings;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>A catalog with a saved game, until the save system exists.</summary>
    public sealed class OneSaveCatalog : ISaveCatalog
    {
        public bool HasAnySave => true;

        public System.Collections.Generic.IReadOnlyCollection<string> Slugs { get; set; } = new[] { "saved-resort" };
    }

    public sealed class FakePlatform : IPlatformInfo
    {
        public FakePlatform(bool mobile) => Mobile = mobile;
        public bool Mobile { get; }
        public bool SupportsQuit => !Mobile;
        public bool SupportsDisplayMode => !Mobile;
        public int QuitCalls { get; private set; }
        public void Quit() => QuitCalls++;
    }

    public sealed class RecordingDisplayMode : IDisplayModeApplier
    {
        public List<DisplayMode> Applied { get; } = new();
        public void Apply(DisplayMode mode) => Applied.Add(mode);
    }

    /// <summary>
    /// Boots a fresh <see cref="AppRoot"/> with a temp settings directory and fake platform services,
    /// so tests never touch the real player settings or quit the editor.
    /// </summary>
    public abstract class MogulUiFixture
    {
        protected string SettingsDirectory { get; private set; }

        /// <summary>Where this test's saves go (inside the temp settings folder).</summary>
        protected string SavesDirectory => Path.Combine(SettingsDirectory, "SaveGames");
        protected AppRoot App { get; private set; }
        protected FakePlatform Platform { get; private set; }
        protected RecordingDisplayMode DisplayModes { get; private set; }

        [SetUp]
        public void CreateSettingsDirectory()
        {
            SettingsDirectory = Path.Combine(Path.GetTempPath(), "mogul-playmode-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(SettingsDirectory);
            // Saves made by any UI test (Main menu saves, autosaves) go to the temp folder, never the player's.
            Mogul.Simulation.Saving.SavePaths.Override = SavesDirectory;
        }

        [TearDown]
        public void DeleteSettingsDirectory()
        {
            Mogul.Simulation.Saving.SavePaths.Override = null;
            if (App != null && App.Ui.Panel != null)
            {
                App.Ui.Panel.targetTexture = null;
            }

            if (Directory.Exists(SettingsDirectory))
            {
                Directory.Delete(SettingsDirectory, true);
            }
        }

        protected void WriteSettings(GameSettings settings) =>
            new SettingsStore(SettingsDirectory).Save(settings);

        protected AppRoot Boot(bool mobile = false, bool hasSave = false, ISaveCatalog catalog = null)
        {
            Platform = new FakePlatform(mobile);
            DisplayModes = new RecordingDisplayMode();
            App = AppRoot.Boot(new AppRootOptions
            {
                SettingsDirectory = SettingsDirectory,
                Platform = Platform,
                SaveCatalog = catalog ?? (hasSave ? new OneSaveCatalog() : (ISaveCatalog)new EmptySaveCatalog()),
                DisplayModeApplier = DisplayModes,
            });
            return App;
        }

        /// <summary>Renders the shared panel into a texture of this size, standing in for a screen resolution.</summary>
        protected RenderTexture UseScreenSize(int width, int height)
        {
            var texture = new RenderTexture(width, height, 0);
            App.Ui.Panel.targetTexture = texture;
            return texture;
        }

        protected IEnumerator LoadMainMenu()
        {
            yield return LoadScene(SceneNavigator.MainMenuScene);
            yield return WaitFor(() => Menu != null && Menu.SettingsPanel != null, "main menu to start");
            yield return null; // first layout pass
        }

        protected IEnumerator LoadScene(string scene)
        {
            var op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return new WaitUntil(() => op.isDone);
        }

        protected static IEnumerator WaitFor(Func<bool> condition, string what, int maxFrames = 300)
        {
            for (var i = 0; i < maxFrames; i++)
            {
                if (condition())
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail("Timed out waiting for " + what);
        }

        protected static IEnumerator Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        /// <summary>
        /// Taps the Resort pill once the HUD has settled. A notification raised just before (an invention, a day's end, a
        /// finished build) brings the notification pill in from above its place (game-ui-notification-pill design §4,
        /// 0.4 s); in a window too narrow for the centre slot its place is the second row, so while it slides down it
        /// lies over the Resort pill and a tap there lands on the notification instead. A player sees it pass; the test
        /// waits for the entry to end.
        /// </summary>
        protected static IEnumerator TapTheResortPill(bool touch)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            Click(GameUi.ResortMenu.Pill, touch);
        }

        protected static MainMenuController Menu => Object.FindAnyObjectByType<MainMenuController>();
        protected static GameSceneController GameUi => Object.FindAnyObjectByType<GameSceneController>();

        protected static Button Q(string name) => Menu.Root.Q<Button>(name);

        /// <summary>The buttons that are shown: neither they nor any parent is display: none.</summary>
        protected static List<Button> Buttons(VisualElement root) =>
            root.Query<Button>().Where(IsShown).ToList();

        protected static bool IsShown(VisualElement element)
        {
            for (var e = element; e != null; e = e.parent)
            {
                if (e.resolvedStyle.display == DisplayStyle.None)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Leaves whatever scene a test loaded for a new empty one, so its lighting, fog and objects do not reach the next test.</summary>
        protected static IEnumerator LeaveToEmptyScene()
        {
            var empty = SceneManager.CreateScene("Empty " + Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(empty);
            for (var i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene != empty)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
        }

        /// <summary>Clicks (or taps) an element through real pointer events at its centre.</summary>
        protected static void Click(VisualElement element, bool touch = false)
        {
            var position = element.worldBound.center;
            if (touch)
            {
                var t = new Touch { fingerId = 0, position = position, phase = TouchPhase.Began };
                using (var down = PointerDownEvent.GetPooled(t))
                {
                    element.SendEvent(down);
                }

                t.phase = TouchPhase.Ended;
                using (var up = PointerUpEvent.GetPooled(t))
                {
                    element.SendEvent(up);
                }

                return;
            }

            var mouseDown = new Event { type = EventType.MouseDown, mousePosition = position, button = 0, clickCount = 1 };
            using (var down = PointerDownEvent.GetPooled(mouseDown))
            {
                element.SendEvent(down);
            }

            var mouseUp = new Event { type = EventType.MouseUp, mousePosition = position, button = 0, clickCount = 1 };
            using (var up = PointerUpEvent.GetPooled(mouseUp))
            {
                element.SendEvent(up);
            }
        }

        /// <summary>
        /// Starts a new Career game on Normal the way the player does (game-play-map-selection, game-play-new-game-setup):
        /// New game on the main menu opens the New game screen on the mode step (Career selected), Next shows the setup
        /// step, then Start, on the base map unless <paramref name="mapId"/> picks another catalogue map, with the suggested
        /// resort name. The steps go through the screen's API, because the just-opened screen has no layout yet for a
        /// pointer click.
        /// </summary>
        protected static void ClickNewGame(bool touch = false, string mapId = null)
        {
            Click(Q("new-game"), touch);
            Assert.IsTrue(Menu.NewGame.IsOpen, "New game opens the New game screen");
            Menu.NewGame.SelectMode(Mogul.Simulation.Setup.GameMode.Career);
            Menu.NewGame.Next();
            Assert.AreEqual(NewGameStep.Setup, Menu.NewGame.Step, "Next shows the setup step");
            if (mapId != null)
            {
                Assert.IsTrue(Menu.NewGame.Maps.Select(mapId), "a card for " + mapId);
            }

            Assert.IsTrue(Menu.NewGame.CanStart, "Start is enabled: " + Menu.NewGame.NameIssueText);
            Menu.NewGame.StartGame();
        }

        /// <summary>
        /// Leaves the game the way the player does (game-ui-hud-updates): the Home button, then Main menu in its
        /// "Return to the main menu?" dialog, which saves and then leaves.
        /// </summary>
        protected static IEnumerator ClickMainMenu(bool touch = false)
        {
            Click(GameUi.HomeButton, touch);
            yield return null; // the dialog's first layout pass
            Assert.IsTrue(GameUi.Message.IsOpen, "Home asks before leaving");
            Click(GameUi.Message.PrimaryButton, touch);
        }

        protected static void AssertInside(Rect outer, Rect inner, string what, float tolerance = 0.5f)
        {
            Assert.That(inner.xMin >= outer.xMin - tolerance && inner.yMin >= outer.yMin - tolerance &&
                        inner.xMax <= outer.xMax + tolerance && inner.yMax <= outer.yMax + tolerance,
                $"{what} {inner} is not inside {outer}");
        }
    }
}
