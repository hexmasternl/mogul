using System.Collections;
using System.IO;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Views;
using Mogul.UI.Game;
using Mogul.UI.Hud;
using Mogul.UI.Saving;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>Resort ▸ Save (game-save-game task 4.3): the manual save scenario.</summary>
    public sealed class ResortMenuSaveTests : SaveFixture
    {
        [UnityTest]
        public IEnumerator TheResortMenu_ListsSave_AfterSettings_WithItsIcon()
        {
            yield return NewGame();
            var entries = GameUi.ResortMenu.Entries;
            Assert.AreEqual(ResortMenuController.SettingsId, entries[0].Id);
            // Land sits right below Settings (game-play-area-unlocks design §8), Staff directly below Land
            // (game-play-mechanic-pool staff-panel); Save follows them.
            Assert.AreEqual(Mogul.UI.Hud.ExpansionPanel.EntryId, entries[1].Id, "Land comes right after Settings");
            Assert.AreEqual(Mogul.UI.Hud.StaffPanel.EntryId, entries[2].Id, "Staff comes directly below Land");
            Assert.AreEqual(GameSceneController.SaveEntryId, entries[3].Id, "Save comes after Settings, Land and Staff");
            Assert.AreEqual(SavedTexts.SaveEntry, entries[3].Label);
            Assert.AreEqual("hud-icon--save", entries[3].IconClass);
        }

        [UnityTest]
        public IEnumerator ChoosingSave_SavesStraightAway_AndShowsGameSaved([Values(false, true)] bool touch)
        {
            yield return NewGame();
            Assert.IsFalse(File.Exists(MainFile));
            Click(GameUi.ResortMenu.Pill, touch);
            yield return Frames(2);
            Assert.IsTrue(GameUi.ResortMenu.IsOpen);
            var save = GameUi.ResortMenu.EntryButton(GameSceneController.SaveEntryId);
            Assert.GreaterOrEqual(save.layout.height + 0.5f, 44f, "a 44 px hit target");
            Click(save, touch);
            yield return null;
            Assert.IsFalse(GameUi.ResortMenu.IsOpen, "the menu closes");
            yield return WaitForSaves();
            yield return null;

            Assert.IsTrue(File.Exists(MainFile), "saved straight away");
            Assert.AreEqual(Game.Resort.Name, SaveFormat.ReadHeader(File.ReadAllBytes(MainFile)).Name);
            Assert.AreEqual(SavedTexts.SavedTitle, GameUi.Hud.Notifications.Latest?.Title);
            Assert.AreEqual(NotificationSeverity.Info, GameUi.Hud.Notifications.Latest.Severity);
        }
    }
}
