using System;
using System.Collections;
using Mogul.Simulation.Achievements;
using Mogul.UI.MainMenu;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The Achievements button and panel on the main menu, in play mode (game-play-achievements tasks 4.1, 4.3, 5.2;
    /// achievements-panel spec).
    /// </summary>
    public sealed class AchievementsMenuTests : MogulUiFixture
    {
        private static AchievementsPanel Panel => Menu.Achievements;

        private static void Send(EventBase evt, VisualElement target)
        {
            using (evt)
            {
                target.SendEvent(evt);
            }
        }

        private IEnumerator OpenFromTheMenu(bool touch = false)
        {
            yield return LoadMainMenu();
            yield return Frames(2);
            Click(Q("achievements"), touch);
            yield return Frames(2);
            Assert.IsTrue(Panel.IsOpen, "the Achievements button opens the panel");
        }

        // ---- 4.1 ----

        [UnityTest]
        public IEnumerator TheButton_OpensThePanel_AndBackReturnsToTheMenu()
        {
            Boot();
            var texture = UseScreenSize(1920, 1080);
            yield return OpenFromTheMenu();

            Assert.IsTrue(IsShown(Panel.Panel), "the panel is shown");
            Assert.IsFalse(IsShown(Menu.Root.Q("main-menu")), "the menu steps aside");
            Click(Panel.BackButton);
            yield return Frames(2);

            Assert.IsFalse(Panel.IsOpen);
            Assert.IsTrue(IsShown(Menu.Root.Q("main-menu")), "Back returns to the menu");
            Assert.AreEqual(Q("achievements"), Menu.Root.focusController.focusedElement, "focus goes back to the button");
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator Escape_ClosesThePanel()
        {
            Boot();
            var texture = UseScreenSize(1920, 1080);
            yield return OpenFromTheMenu();

            Send(NavigationCancelEvent.GetPooled(), Panel.Panel);
            yield return Frames(2);

            Assert.IsFalse(Panel.IsOpen, "Escape");
            Assert.IsTrue(IsShown(Menu.Root.Q("main-menu")));
            Object.Destroy(texture);
        }

        [UnityTest]
        public IEnumerator TheCount_MatchesTheProfile_OnTheButtonAndInThePanel()
        {
            var app = Boot();
            var texture = UseScreenSize(1920, 1080);
            app.Achievements.Unlock(AchievementCatalogue.FirstLiftId, DateTime.UtcNow);
            app.Achievements.Unlock(AchievementCatalogue.SummitId, DateTime.UtcNow);
            yield return OpenFromTheMenu();

            var expected = AchievementsPanel.CountText(2, AchievementCatalogue.All.Count);
            Assert.AreEqual("2 / 24 unlocked", expected);
            Assert.AreEqual(expected, Panel.CountLabel.text);
            Assert.AreEqual(expected, Menu.Root.Q<Label>("achievements-caption").text);
            Object.Destroy(texture);
        }
    }
}
