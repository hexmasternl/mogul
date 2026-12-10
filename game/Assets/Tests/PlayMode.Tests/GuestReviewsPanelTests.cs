using System.Collections;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Simulation.Visitors.Reviews;
using Mogul.UI.Hud;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>The Guest reviews entry and panel (guest-reviews spec; game-play-guest-reviews tasks 4.1 to 4.3).</summary>
    public sealed class GuestReviewsPanelTests : HudFixture
    {
        private static ResortMenuController Menu => GameUi.ResortMenu;

        private static GuestReviewsPanel Panel => GameUi.GuestReviews;

        private static GameSession Session => GameUi.Game;

        private static IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.3f); }

        private static Review NewReview(int stars, string text, VisitorSkill skill = VisitorSkill.Intermediate, VisitorBudget budget = VisitorBudget.Standard,
            ReviewTopic? topic = null, ThoughtSubjectKind placeKind = ThoughtSubjectKind.None, long placeId = 0, string placeName = "") =>
            new Review
            {
                WriterName = "Lena K.",
                Skill = skill,
                Budget = budget,
                Kind = VisitorKind.StayGuest,
                Days = 4,
                Stars = stars,
                Rating = stars * 20 - 10,
                Text = text,
                HasTopic = topic.HasValue,
                Topic = topic ?? default,
                PlaceKind = placeKind,
                PlaceId = placeId,
                PlaceName = placeName,
                Time = Session.Calendar.GameSeconds,
            };

        private IEnumerator OpenFromTheMenu(bool touch)
        {
            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen, "the menu opened");
            Assert.GreaterOrEqual(Menu.EntryButton(GuestReviewsPanel.EntryId).worldBound.height, 44f);
            Click(Menu.EntryButton(GuestReviewsPanel.EntryId), touch);
            yield return Settle();
        }

        // --- 4.1 ---------------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TheEntry_ClosesTheMenu_AndShowsTheAverageCount_AndTheNewestReviewFirst([Values(false, true)] bool touch)
        {
            yield return NewGame();
            Session.Visitors.Reviews.Clear();
            Session.Visitors.Reviews.Add(NewReview(2, "Waited ages at the Dorfbahn, 3 times. Not coming back."));
            Session.Visitors.Reviews.Add(NewReview(5, "Perfect runs on the Wiese, would book again."));
            yield return OpenFromTheMenu(touch);
            Assert.IsFalse(Menu.IsOpen, "the menu closed");
            Assert.AreEqual(HudPopup.None, GameUi.Popups.Current, "one top popup at a time: the panel is not a second popup");
            Assert.IsTrue(Panel.IsOpen);
            Assert.AreEqual("3.5", Panel.AverageLabel.text);
            Assert.AreEqual("2 reviews", Panel.CountLabel.text);
            Assert.AreEqual(2, Panel.CardCount);
            Assert.AreEqual("Perfect runs on the Wiese, would book again.", Panel.CardText(0), "newest first");
            Assert.AreEqual("Lena K. · Intermediate · Standard · Stay guest · 4 days", Panel.WriterText(0));
            Assert.IsFalse(IsShown(Panel.EmptyLabel));

            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.IsFalse(Panel.IsOpen, "a tap on the Resort pill is a tap outside the panel: it closes first");
            Assert.IsFalse(Menu.IsOpen, "the menu does not open over the panel");
            Click(Menu.Pill, touch);
            yield return Settle();
            Assert.IsTrue(Menu.IsOpen, "the next tap opens the menu");
            Assert.AreEqual(HudPopup.ResortMenu, GameUi.Popups.Current);
            Assert.IsFalse(Panel.IsOpen);
        }

        [UnityTest]
        public IEnumerator AReviewWrittenWhileOpen_AppearsOnTop_AndUpdatesTheAverage_WithinASecond()
        {
            yield return NewGame();
            Session.Visitors.Reviews.Clear();
            Session.Visitors.Reviews.Add(NewReview(4, "Lovely room at Hotel Alpenrose."));
            yield return OpenFromTheMenu(false);
            Assert.AreEqual("4.0", Panel.AverageLabel.text);
            var before = Panel.Refreshes;
            Session.Visitors.Reviews.Add(NewReview(1, "Couldn't find a table at Bergstube."));
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreEqual("Couldn't find a table at Bergstube.", Panel.CardText(0));
            Assert.AreEqual("2.5", Panel.AverageLabel.text);
            Assert.AreEqual("2 reviews", Panel.CountLabel.text);
            Assert.LessOrEqual(Panel.Refreshes - before, 3, "at most twice a second");
        }

        [UnityTest]
        public IEnumerator NoReviews_SaysNoGuestHasWritten_AndTheControlsAre44_AndCloseTapOutsideEscapeClose()
        {
            yield return NewGame();
            Session.Visitors.Reviews.Clear();
            yield return OpenFromTheMenu(true);
            Assert.IsTrue(Panel.IsOpen);
            Assert.AreEqual(GuestReviewsPanel.EmptyText, Panel.EmptyLabel.text);
            Assert.IsTrue(IsShown(Panel.EmptyLabel));
            Assert.AreEqual(0, Panel.CardCount);
            Assert.AreEqual("0 reviews", Panel.CountLabel.text);
            foreach (var button in Panel.Panel.Query<Button>().Where(IsShown).ToList())
            {
                Assert.GreaterOrEqual(button.worldBound.width + 0.5f, 44f, button.name);
                Assert.GreaterOrEqual(button.worldBound.height + 0.5f, 44f, button.name);
            }

            Click(Panel.CloseButton, true);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "Close button");

            yield return OpenFromTheMenu(false);
            Click(Panel.Container, true);
            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "tap outside");

            yield return OpenFromTheMenu(false);
            using (var evt = NavigationCancelEvent.GetPooled())
            {
                Panel.Panel.SendEvent(evt);
            }

            yield return Frames(2);
            Assert.IsFalse(Panel.IsOpen, "Escape");
        }
    }
}
