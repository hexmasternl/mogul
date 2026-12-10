using System.Collections;
using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The Open to public switch in the Resort settings panel, its not-ready hint, the pill's status colour and the
    /// Resort menu status line (game-play-open-to-public tasks 3.1, 3.2, 4.1, 4.2).
    /// </summary>
    public sealed class ResortOpenSwitchTests : HudFixture
    {
        private static ResortMenuController Menu => GameUi.ResortMenu;

        private static ResortSettingsPanel Settings => GameUi.ResortSettings;

        private static GameSession Session => SimulationRunner.Current.Session;

        private static IEnumerator Settle()
        {
            yield return new WaitForSecondsRealtime(0.3f);
        }

        private IEnumerator NewGameAt1080()
        {
            yield return NewGame();
            UseClearedScreenSize(1920, 1080);
            yield return Frames(3);
        }

        private static IEnumerator OpenSettingsPanel(bool touch = false)
        {
            Click(Menu.Pill, touch);
            yield return Settle();
            Click(Menu.EntryButton(ResortMenuController.SettingsId), touch);
            yield return Settle();
            Assert.IsTrue(Settings.IsOpen, "the settings panel is open");
        }

        private static bool HintShown => !Settings.NotReadyHint.ClassListContains("hud--hidden");

        private static bool PillIs(string status) => Menu.PillIcon.ClassListContains("resort-pill__icon--" + status);

        // ---------- 3.1 the switch ----------

        [UnityTest]
        public IEnumerator TheSwitch_ShowsTheState_OpensAtOnce_AndCancelKeepsIt([Values(false, true)] bool touch)
        {
            yield return NewGameAt1080();
            Assert.IsTrue(Session.Speed.IsPaused, "a new game is paused: the switch works while time stands still");
            yield return OpenSettingsPanel(touch);
            Assert.IsFalse(Settings.OpenSwitch.value, "a new game starts closed");
            Assert.AreEqual(ResortSettingsPanel.ClosedText, Settings.OpenState.text);

            Click(Settings.OpenSwitch, touch);
            yield return Frames(2);
            Assert.IsTrue(Session.OpenToPublic, "the tap opens the resort without Apply");
            Assert.IsTrue(Settings.IsOpen, "the panel stays open");
            Assert.AreEqual(ResortSettingsPanel.OpenText, Settings.OpenState.text);

            Click(Settings.CancelButton, touch);
            yield return Settle();
            Assert.IsFalse(Settings.IsOpen);
            Assert.IsTrue(Session.OpenToPublic, "Cancel leaves it open");

            yield return OpenSettingsPanel(touch);
            Assert.IsTrue(Settings.OpenSwitch.value, "the switch shows the current state when the panel opens");
        }

        [UnityTest]
        public IEnumerator Submit_OnTheFocusedSwitch_TogglesIt_AndLeavesTheName()
        {
            yield return NewGameAt1080();
            yield return OpenSettingsPanel();
            Settings.NameField.value = "Alpenrose";
            Settings.OpenSwitch.Focus();
            yield return Frames(2);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                Settings.OpenSwitch.SendEvent(submit);
            }

            yield return Frames(2);
            Assert.IsTrue(Session.OpenToPublic, "Space / Enter on the switch toggles it");
            Assert.IsTrue(Settings.IsOpen, "and does not apply the panel");
            Assert.AreEqual("New Resort", Session.Resort.Name, "the name is unchanged");
        }

        [UnityTest]
        public IEnumerator TheRow_IsAtLeast44Px_AndATapBesideTheSwitchFlipsIt()
        {
            yield return NewGameAt1080();
            yield return OpenSettingsPanel();
            var row = Settings.OpenRow.worldBound;
            Assert.That(row.height, Is.GreaterThanOrEqualTo(44f - 0.01f), "row height");
            Assert.That(row.width, Is.GreaterThanOrEqualTo(44f), "row width");
            var toggle = Settings.OpenSwitch.worldBound;
            Assert.That(toggle.width, Is.GreaterThanOrEqualTo(44f - 0.01f), "switch width");
            Assert.That(toggle.height, Is.GreaterThanOrEqualTo(44f - 0.01f), "switch height");

            Click(Settings.OpenRow.Q<Label>(className: "resort-open-row__label"));
            yield return Frames(2);
            Assert.IsTrue(Session.OpenToPublic, "a tap on the label flips the switch");
        }

        // ---------- 3.2 the not-ready hint ----------

        [UnityTest]
        public IEnumerator TheHint_ShowsOnlyWhileOpenButNotReady()
        {
            yield return NewGameAt1080();
            yield return OpenSettingsPanel();
            Assert.IsFalse(HintShown, "a closed resort shows no hint");
            Click(Settings.OpenSwitch);
            yield return Frames(2);
            Assert.IsTrue(Session.OpenToPublic, "the hint never stops the resort from opening");
            Assert.IsTrue(HintShown, "open without a ski loop: the hint shows");
            StringAssert.Contains("ski loop", Settings.NotReadyHint.text);
            Click(Settings.CancelButton);
            yield return Settle();

            Session.BalanceTaler = 10_000_000;
            var apartment = ResortOpeningPlayTests.BuildLoopAndApartment(Session, Mogul.Simulation.Viewing.CameraControls.Current.TargetView.Focus);
            if (apartment == null)
            {
                Assert.Inconclusive("no spot for a T-bar loop and an apartment near the start view");
            }

            Assert.IsTrue(Session.IsReadyForGuests, "a ski loop and an apartment");
            yield return OpenSettingsPanel();
            Assert.IsFalse(HintShown, "ready: no hint");

            Click(Settings.OpenSwitch);
            yield return Frames(2);
            Assert.IsFalse(Session.OpenToPublic);
            Assert.IsFalse(HintShown, "closed: no hint");
        }

        // ---------- 4.1 the pill status ----------

        [UnityTest]
        public IEnumerator ThePill_IsRedClosed_GreenOpen_AndOrangeWhilePaused()
        {
            yield return NewGameAt1080();
            Assert.AreEqual(ResortOpenStatus.Paused, Menu.Status, "a new game starts paused");
            Assert.IsTrue(PillIs("paused"));

            Session.Speed.Select(GameSpeed.Play);
            yield return Frames(1);
            Assert.AreEqual(ResortOpenStatus.Closed, Menu.Status, "a new game at normal speed is closed");
            Assert.IsTrue(PillIs("closed") && !PillIs("paused") && !PillIs("open"), "only the closed tint");

            yield return OpenSettingsPanel();
            Click(Settings.OpenSwitch);
            yield return Frames(1);
            Assert.IsTrue(Settings.IsOpen, "the panel is still open");
            Assert.AreEqual(ResortOpenStatus.Open, Menu.Status, "the icon turns green before the panel closes");
            Assert.IsTrue(PillIs("open"));

            Session.Speed.Select(GameSpeed.Paused);
            yield return Frames(1);
            Assert.IsTrue(PillIs("paused"), "paused wins over open");
            Session.SetOpenToPublic(false);
            yield return Frames(1);
            Assert.IsTrue(PillIs("paused"), "and over closed");
        }

        // ---------- 4.2 the menu status line ----------

        [UnityTest]
        public IEnumerator TheMenu_StartsWithTheStatusLine_ThenSettings()
        {
            yield return NewGameAt1080();
            Session.SetOpenToPublic(true);
            Click(Menu.Pill);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen);
            Assert.AreEqual("Open to public · Paused", Menu.StatusLine.text);
            Assert.AreSame(Menu.StatusLine, Menu.Menu[0], "the status line is at the top");
            Assert.IsFalse(Menu.StatusLine.focusable, "not focusable");
            Assert.IsFalse(Menu.StatusLine.ClassListContains(ResortMenuController.EntryClass), "not an entry");
            Assert.AreEqual(ResortMenuController.SettingsId, Menu.Entries[0].Id, "Settings is still the first entry");
            // The level line (game-play-area-unlocks resort-level) sits between the status line and the entries.
            Assert.AreSame(Menu.LevelLine, Menu.Menu[1], "the level line under the status line");
            Assert.AreSame(Menu.EntryButton(ResortMenuController.SettingsId), Menu.Menu[2], "right under the status and level lines");

            Session.Speed.Select(GameSpeed.Play);
            Session.SetOpenToPublic(false);
            yield return Frames(1);
            Assert.AreEqual("Closed to public", Menu.StatusLine.text);
        }
    }
}
