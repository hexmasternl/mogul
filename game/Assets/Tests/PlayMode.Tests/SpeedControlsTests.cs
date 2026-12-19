using System.Collections;
using System.IO;
using Mogul.Presentation.Session;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.UI.Game;
using Mogul.UI.Hud;
using Mogul.UI.Settings;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The time controls in the Game scene (time-controls spec; game-hud-time-controls tasks 2.2, 3.1, 4.1): a new game
    /// starts paused, building and saving work while paused, and the HUD group and the shortcuts pick the speed.
    /// </summary>
    public sealed class SpeedControlsTests : SaveFixture
    {
        private InputTestFixture _input;
        private Keyboard _keyboard;

        private static SpeedControlsController Group => GameUi.SpeedControls;

        private static GameSpeedControl Speed => SimulationRunner.Current.Session.Speed;

        [TearDown]
        public void ResetInput()
        {
            _input?.TearDown();
            _input = null;
        }

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private void AddKeyboard()
        {
            _input = new InputTestFixture();
            _input.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        private IEnumerator Press(KeyControl key)
        {
            _input.Press(key);
            yield return null;
            _input.Release(key);
            yield return null;
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        // ---------- 2.2 a paused start, building and saving while paused ----------

        [UnityTest]
        public IEnumerator ANewGame_WaitsPaused_BuildsAndSaves_ThenPlayRunsTheClock()
        {
            yield return NewGame();
            var session = SimulationRunner.Current.Session;
            var clock = session.ClockView;
            Assert.AreEqual(GameSpeed.Paused, session.Speed.Current);
            yield return new WaitForSecondsRealtime(2f);
            Assert.AreEqual(new System.DateTime(2026, 11, 1, 8, 0, 0), clock.LocalDateTime, "the clock waits at 08:00");
            Assert.AreEqual(0, session.Clock.Steps, "no step ran");

            var balance = session.BalanceTaler;
            session.InPlayArea = _ => true;
            var built = TowLift(session);
            Assert.IsNotNull(built, "a tow lift is built while paused");
            Assert.Less(session.BalanceTaler, balance, "its cost is deducted at once");
            yield return Frames(5);
            Assert.AreEqual(new System.DateTime(2026, 11, 1, 8, 0, 0), clock.LocalDateTime, "the clock still reads 08:00");

            yield return TapTheResortPill(false);
            yield return Frames(2);
            Click(GameUi.ResortMenu.EntryButton(GameSceneController.SaveEntryId));
            yield return WaitForSaves();
            yield return null;
            Assert.IsTrue(File.Exists(MainFile), "the save completes");
            Assert.IsTrue(session.Speed.IsPaused, "and the game stays paused");

            Click(Group.ButtonOf(GameSpeed.Play));
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.Greater(clock.LocalDateTime, new System.DateTime(2026, 11, 1, 8, 0, 0), "Play runs the clock");
        }

        /// <summary>A short T-bar somewhere on the base map, built through the session's build command.</summary>
        private static TowLift TowLift(GameSession session)
        {
            var field = session.Field;
            session.InPlayArea = _ => true; // the opening area may not hold a 400 m slope
            for (var z = 200f; z < field.DepthMetres - 400f; z += 140f)
            {
                for (var x = 200f; x < field.WidthMetres - 200f; x += 140f)
                {
                    var uphill = new float2(field.AltitudeAt(x + 4f, z) - field.AltitudeAt(x - 4f, z), field.AltitudeAt(x, z + 4f) - field.AltitudeAt(x, z - 4f));
                    if (math.lengthsq(uphill) < 1e-4f)
                    {
                        continue;
                    }

                    var p = new float2(x, z);
                    var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, p, p + math.normalize(uphill) * 400f).Execute(session);
                    if (result.Built)
                    {
                        return result.Lift;
                    }
                }
            }

            return null;
        }

        // ---------- 3.1 the HUD group ----------

        [UnityTest]
        public IEnumerator TheGroup_SitsBelowTheMoneyPill_InOrder_With44PxButtons()
        {
            yield return NewGame();
            App.Ui.Panel.targetTexture = new RenderTexture(1920, 1080, 24);
            yield return Frames(3);
            var money = GameUi.Hud.MoneyPill.worldBound;
            var previous = float.MinValue;
            foreach (var speed in SpeedControlsController.Order)
            {
                var button = Group.ButtonOf(speed).worldBound;
                Assert.That(button.width, Is.GreaterThanOrEqualTo(44f - 0.01f), speed + " width");
                Assert.That(button.height, Is.GreaterThanOrEqualTo(44f - 0.01f), speed + " height");
                Assert.That(button.yMin, Is.GreaterThanOrEqualTo(money.yMax - 0.5f), speed + " below the money pill");
                Assert.That(button.yMin - money.yMax, Is.LessThan(16f), speed + " directly below (space-2)");
                Assert.Greater(button.xMin, previous, speed + " left to right");
                previous = button.xMin;
                Assert.IsFalse(Group.ButtonOf(speed).focusable, speed + " is not focusable");
                Assert.IsFalse(string.IsNullOrEmpty(Group.ButtonOf(speed).tooltip), speed + " has an accessible label");
            }

            Assert.AreEqual(money.xMin, Group.ButtonOf(GameSpeed.Paused).worldBound.xMin, 0.5f, "left-aligned with the money pill");
            Assert.IsTrue(Group.IsSelected(GameSpeed.Paused), "Pause is selected in a new game");
        }

        [UnityTest]
        public IEnumerator EverySpeed_ShowsOnlyItsIcon_AtThePauseIconSize()
        {
            yield return NewGame();
            foreach (var selected in SpeedControlsController.Order)
            {
                Speed.Select(selected);
                yield return Frames(2);
                var pauseElement = Group.ButtonOf(GameSpeed.Paused).Q(className: "speed-button__icon");
                var pauseIcon = pauseElement.resolvedStyle;
                foreach (var speed in SpeedControlsController.Order)
                {
                    var button = Group.ButtonOf(speed);
                    Assert.IsTrue(string.IsNullOrEmpty(button.text), $"{speed} has no button text ({selected} selected)");
                    button.Query<TextElement>().ForEach(text =>
                        Assert.IsTrue(string.IsNullOrEmpty(text.text), $"{speed} shows no text ({selected} selected): '{text.text}'"));
                    // Same styled size as Pause; the laid-out size may differ by one physical pixel, because UI Toolkit snaps
                    // layout to the pixels of the small test render target (about 2.6 layout units per pixel here).
                    var iconElement = button.Q(className: "speed-button__icon");
                    Assert.AreEqual(pauseElement.resolvedStyle.minWidth.value, iconElement.resolvedStyle.minWidth.value, 0.01f, $"{speed} styled icon size matches Pause");
                    var icon = iconElement.resolvedStyle;
                    Assert.AreEqual(pauseIcon.width, icon.width, 3f, $"{speed} icon width matches Pause");
                    Assert.AreEqual(pauseIcon.height, icon.height, 3f, $"{speed} icon height matches Pause");
                }
            }

            StringAssert.StartsWith("Fast, 60 times", Group.ButtonOf(GameSpeed.Fast).tooltip, "the accessible label names the factor");
            StringAssert.StartsWith("Pause", Group.ButtonOf(GameSpeed.Paused).tooltip);
        }

        [UnityTest]
        public IEnumerator TapAndClick_SelectTheSpeed_AndOnlyItIsMarked([Values(false, true)] bool touch)
        {
            yield return NewGame();
            foreach (var speed in new[] { GameSpeed.Play, GameSpeed.Fastest, GameSpeed.Faster, GameSpeed.Fast, GameSpeed.Paused })
            {
                Click(Group.ButtonOf(speed), touch);
                yield return null;
                Assert.AreEqual(speed, Speed.Current, "selected by " + (touch ? "tap" : "click"));
                foreach (var other in SpeedControlsController.Order)
                {
                    Assert.AreEqual(other == speed, Group.IsSelected(other), other + " marked after picking " + speed);
                }

                StringAssert.Contains("selected", Group.ButtonOf(speed).tooltip, "reports itself as selected");
            }
        }

        [UnityTest]
        public IEnumerator TheGroup_SwitchesToNight_InTheSameFrameAsThePills()
        {
            yield return NewGame();
            yield return Frames(2);
            var selected = Group.ButtonOf(GameSpeed.Paused);
            var other = Group.ButtonOf(GameSpeed.Play);
            Assert.AreEqual(Hex("#1f5fa8"), selected.resolvedStyle.backgroundColor, "Day brand on the selected button");
            Assert.AreEqual(Hex("#eaf3fc"), other.resolvedStyle.backgroundColor, "Day surface-200");

            App.Settings.Set(App.Settings.Current.WithTheme(Theme.Night));
            yield return null;

            Assert.AreEqual(Hex("#5aa2e6"), selected.resolvedStyle.backgroundColor, "Night brand");
            Assert.AreEqual(Hex("#12263f"), other.resolvedStyle.backgroundColor, "Night surface-200");
            Assert.AreEqual(Hex("#12263f"), GameUi.Hud.MoneyPill.Q(className: "hud-pill__body").resolvedStyle.backgroundColor, "the pill in the same frame");
        }

        // ---------- 3.3 continuing a save ----------

        [UnityTest]
        public IEnumerator AfterContinuingASave_TheGroupShowsPause_AndControlsTheNewSession()
        {
            Boot(catalog: new Mogul.UI.Shell.FileSaveCatalog()); // Continue reads the save folder
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();
            Click(Group.ButtonOf(GameSpeed.Fast));
            yield return Frames(2);
            yield return SaveAndWait();
            var first = SimulationRunner.Current.Session;

            yield return ClickMainMenu();
            yield return WaitFor(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == Mogul.UI.Shell.SceneNavigator.MainMenuScene
                                       && Menu != null && Menu.Message != null, "the main menu", 1200);
            yield return null;
            Click(Q("continue"));
            yield return WaitForGameScene();

            var session = SimulationRunner.Current.Session;
            Assert.AreNotSame(first, session, "a new session from the save");
            Assert.IsTrue(session.Speed.IsPaused, "a continued game starts paused");
            Assert.IsTrue(Group.IsSelected(GameSpeed.Paused), "the group shows Pause");
            Click(Group.ButtonOf(GameSpeed.Fastest));
            yield return Frames(2);
            Assert.AreEqual(GameSpeed.Fastest, session.Speed.Current, "the group controls the new session");
            Assert.IsTrue(Group.IsSelected(GameSpeed.Fastest));
        }

        // ---------- 4.1 shortcuts ----------

        [UnityTest]
        public IEnumerator Space_TogglesPauseAndTheLastSpeed_And1234_PickSpeeds()
        {
            yield return NewGame();
            AddKeyboard();
            yield return Press(_keyboard.spaceKey);
            Assert.AreEqual(GameSpeed.Play, Speed.Current, "Space on a new game picks Play");
            yield return Press(_keyboard.digit2Key);
            Assert.AreEqual(GameSpeed.Fast, Speed.Current, "2");
            yield return Press(_keyboard.spaceKey);
            Assert.AreEqual(GameSpeed.Paused, Speed.Current, "Space pauses");
            yield return Press(_keyboard.spaceKey);
            Assert.AreEqual(GameSpeed.Fast, Speed.Current, "Space resumes Fast");
            yield return Press(_keyboard.digit3Key);
            Assert.AreEqual(GameSpeed.Faster, Speed.Current, "3");
            yield return Press(_keyboard.spaceKey);
            yield return Press(_keyboard.spaceKey);
            Assert.AreEqual(GameSpeed.Faster, Speed.Current, "Space twice returns to Faster");
            yield return Press(_keyboard.digit4Key);
            Assert.AreEqual(GameSpeed.Fastest, Speed.Current, "4");
            Assert.IsTrue(Group.IsSelected(GameSpeed.Fastest), "the group follows key 4");
            yield return Press(_keyboard.numpad1Key);
            Assert.AreEqual(GameSpeed.Play, Speed.Current, "numpad 1");
            Assert.IsTrue(Group.IsSelected(GameSpeed.Play), "the group follows the shortcut");
        }

        [UnityTest]
        public IEnumerator Typing12InTheResortName_LeavesTheSpeed()
        {
            yield return NewGame();
            AddKeyboard();
            Click(GameUi.ResortMenu.Pill);
            yield return Frames(2);
            Click(GameUi.ResortMenu.EntryButton(ResortMenuController.SettingsId));
            yield return new WaitForSecondsRealtime(0.3f);
            var field = GameUi.ResortSettings.NameField;
            field.Focus();
            yield return Frames(2);
            Assert.IsTrue(Mogul.Simulation.Viewing.TextInputFocus.Active, "the field has focus");
            field.value = "1 2"; // the typed text; the keys below are what the shortcuts would see
            yield return Press(_keyboard.digit1Key);
            yield return Press(_keyboard.spaceKey);
            yield return Press(_keyboard.digit2Key);
            Assert.AreEqual("1 2", field.value);
            Assert.AreEqual(GameSpeed.Paused, Speed.Current, "the speed has not changed");
        }
    }
}
