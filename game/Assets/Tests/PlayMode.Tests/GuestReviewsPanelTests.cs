using System.Collections;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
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
            yield return TapTheResortPill(touch);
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

            yield return TapTheResortPill(touch);
            yield return Settle();
            Assert.IsFalse(Panel.IsOpen, "a tap on the Resort pill is a tap outside the panel: it closes first");
            Assert.IsFalse(Menu.IsOpen, "the menu does not open over the panel");
            yield return TapTheResortPill(touch);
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

        // --- 4.2 ---------------------------------------------------------------------------------------------------

        private IEnumerator Pick(GuestReviewFilter filter, string option, bool touch)
        {
            var button = Panel.FilterButton(filter);
            Assert.GreaterOrEqual(button.worldBound.width + 0.5f, 44f, filter + " filter");
            Assert.GreaterOrEqual(button.worldBound.height + 0.5f, 44f, filter + " filter");
            Click(button, touch);
            yield return Frames(3);
            Assert.AreEqual(filter, Panel.OpenFilter);
            var choice = Panel.OptionButton(option);
            Assert.IsNotNull(choice, option);
            foreach (var b in Panel.Options.Query<Button>().ToList())
            {
                Assert.GreaterOrEqual(b.worldBound.width + 0.5f, 44f, b.text);
                Assert.GreaterOrEqual(b.worldBound.height + 0.5f, 44f, b.text);
            }

            Click(choice, touch);
            yield return Frames(3);
            Assert.IsNull(Panel.OpenFilter, "choosing closes the options");
        }

        [UnityTest]
        public IEnumerator TheOneStarFilter_Lists12Of80_WithAverage1([Values(false, true)] bool touch)
        {
            yield return NewGame();
            Session.Visitors.Reviews.Clear();
            for (var i = 0; i < 80; i++)
            {
                Session.Visitors.Reviews.Add(NewReview(i < 12 ? 1 : 2 + i % 4, "Review " + i));
            }

            yield return OpenFromTheMenu(touch);
            Assert.AreEqual("80 reviews", Panel.CountLabel.text);
            Assert.AreEqual("Stars: All", Panel.FilterButton(GuestReviewFilter.Stars).text);
            yield return Pick(GuestReviewFilter.Stars, "1 star", touch);
            Assert.AreEqual("Stars: 1 star", Panel.FilterButton(GuestReviewFilter.Stars).text);
            Assert.AreEqual(12, Panel.CardCount);
            Assert.AreEqual("12 reviews", Panel.CountLabel.text);
            Assert.AreEqual("1.0", Panel.AverageLabel.text);
            Assert.AreEqual("Review 11", Panel.CardText(0), "still newest first");
        }

        [UnityTest]
        public IEnumerator BeginnerAndLiftsAndQueues_Combine_AndTheAverageIsTheirs()
        {
            yield return NewGame();
            Session.Visitors.Reviews.Clear();
            var feed = Session.Visitors.Reviews;
            feed.Add(NewReview(1, "Beginner queues 1", VisitorSkill.Beginner, topic: ReviewTopic.LiftsAndQueues));
            feed.Add(NewReview(2, "Beginner queues 2", VisitorSkill.Beginner, topic: ReviewTopic.LiftsAndQueues));
            feed.Add(NewReview(5, "Beginner pistes", VisitorSkill.Beginner, topic: ReviewTopic.Pistes));
            feed.Add(NewReview(4, "Expert queues", VisitorSkill.Expert, topic: ReviewTopic.LiftsAndQueues));
            feed.Add(NewReview(3, "Beginner neutral", VisitorSkill.Beginner));
            yield return OpenFromTheMenu(true);
            yield return Pick(GuestReviewFilter.Topic, "Lifts & queues", true);
            Assert.AreEqual(3, Panel.CardCount);
            yield return Pick(GuestReviewFilter.Skill, "Beginner", true);
            Assert.AreEqual(2, Panel.CardCount);
            Assert.AreEqual("Beginner queues 2", Panel.CardText(0));
            Assert.AreEqual("Beginner queues 1", Panel.CardText(1));
            Assert.AreEqual("1.5", Panel.AverageLabel.text);
            Assert.AreEqual("2 reviews", Panel.CountLabel.text);
        }

        [UnityTest]
        public IEnumerator NoMatch_ShowsClearFilters_WhichRestoresAll()
        {
            yield return NewGame();
            Session.Visitors.Reviews.Clear();
            Session.Visitors.Reviews.Add(NewReview(4, "Good", budget: VisitorBudget.Standard));
            Session.Visitors.Reviews.Add(NewReview(3, "Fine", budget: VisitorBudget.Economy));
            yield return OpenFromTheMenu(false);
            Assert.IsFalse(IsShown(Panel.ClearFiltersButton));
            yield return Pick(GuestReviewFilter.Budget, "Luxury", false);
            Assert.AreEqual(0, Panel.CardCount);
            Assert.IsTrue(IsShown(Panel.NoMatchLabel));
            Assert.AreEqual(GuestReviewsPanel.NoMatchText, Panel.NoMatchLabel.text);
            Assert.IsFalse(IsShown(Panel.EmptyLabel), "not the no-reviews-yet text");
            Assert.IsTrue(IsShown(Panel.ClearFiltersButton));
            Assert.GreaterOrEqual(Panel.ClearFiltersButton.worldBound.width + 0.5f, 44f);
            Assert.GreaterOrEqual(Panel.ClearFiltersButton.worldBound.height + 0.5f, 44f);
            Click(Panel.ClearFiltersButton, true);
            yield return Frames(3);
            Assert.AreEqual(2, Panel.CardCount);
            Assert.AreEqual("3.5", Panel.AverageLabel.text);
            Assert.AreEqual("Budget: All", Panel.FilterButton(GuestReviewFilter.Budget).text);
            Assert.IsFalse(IsShown(Panel.NoMatchLabel));
            Assert.IsFalse(IsShown(Panel.ClearFiltersButton));
        }

        // --- 4.3 ---------------------------------------------------------------------------------------------------

        private sealed class RecordingCamera : ICameraControls
        {
            public Unity.Mathematics.float2? Focused;
            public CameraView View => default;
            public CameraView TargetView => default;
            public Unity.Mathematics.float3 FocusPosition => default;
            public Unity.Mathematics.float3 CameraPosition => default;
            public float ZoomLevel => 0f;
            public bool IgnoreLimits { get; set; }
            public void Zoom(float steps) { }
            public void Rotate(float degrees) { }
            public void Tilt(float degrees) { }
            public void ResetHeading() { }
            public void SetView(CameraView view) { }
            public void FocusOn(Unity.Mathematics.float2 point) => Focused = point;
        }

        [UnityTest]
        public IEnumerator ShowMe_OnALiftReview_MovesTheCameraToItsBaseStation_AndOpensItsDetails_AndAGoneLiftHasNone()
        {
            yield return NewGame();
            Assert.AreEqual(1, SaveFixture.BuildTowLifts(1));
            yield return Frames(3);
            var now = Session.Calendar.GameSeconds;
            Session.Visitors.Step(Session.VisitorWorld, now, now + 6); // reads the network the places resolve in
            var lift = System.Linq.Enumerable.First(Session.VisitorWorld.Network.Lifts.Values);
            Session.Visitors.Reviews.Clear();
            Session.Visitors.Reviews.Add(NewReview(1, "Waited ages at the Gipfelbahn, twice. Not coming back.", topic: ReviewTopic.LiftsAndQueues,
                placeKind: ThoughtSubjectKind.Lift, placeId: 4242, placeName: "Gipfelbahn"));
            Session.Visitors.Reviews.Add(NewReview(2, "Waited ages at the " + lift.Name + ", 3 times.", topic: ReviewTopic.LiftsAndQueues,
                placeKind: ThoughtSubjectKind.Lift, placeId: lift.Id, placeName: lift.Name));
            var recorder = new RecordingCamera();
            var real = CameraControls.Current;
            CameraControls.Current = recorder;
            try
            {
                yield return OpenFromTheMenu(true);
                Assert.AreEqual(2, Panel.CardCount);
                Assert.AreEqual("Waited ages at the Gipfelbahn, twice. Not coming back.", Panel.CardText(1), "a gone lift keeps its name in the text");
                Assert.IsNull(Panel.ShowMeButton(1), "no Show me for a lift that is gone");
                var show = Panel.ShowMeButton(0);
                Assert.IsNotNull(show);
                Assert.GreaterOrEqual(show.worldBound.width + 0.5f, 44f);
                Assert.GreaterOrEqual(show.worldBound.height + 0.5f, 44f);
                Click(show, true);
                yield return Frames(4);
                Assert.IsFalse(Panel.IsOpen, "the panel makes way for the details panel");
                Assert.AreEqual(lift.Entrance, recorder.Focused.Value, "the lift's base station");
                Assert.AreEqual(new SelectionTarget(SelectionKind.Lift, lift.Id), WorldSelectionHub.Current.Value);
                Assert.IsTrue(GameUi.Details.IsOpen, "the lift's details panel opens");
            }
            finally
            {
                CameraControls.Current = real;
            }
        }

        [UnityTest]
        public IEnumerator At1280x720And1440x1080_AtTheLargestScale_ThePanelStaysClearOfTheHud()
        {
            yield return NewGame();
            Session.Visitors.Reviews.Clear();
            for (var i = 0; i < 30; i++)
            {
                Session.Visitors.Reviews.Add(NewReview(1 + i % 5, "A decent few days, nothing special. Would maybe come back next winter " + i + "."));
            }

            var scales = Mogul.UI.Settings.GameSettings.AllowedUiScales;
            App.Settings.Set(App.Settings.Current.WithUiScale(scales[scales.Count - 1]));
            try
            {
                foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1440, 1080) })
                {
                    UseClearedScreenSize(size.x, size.y);
                    yield return Frames(4);
                    yield return OpenFromTheMenu(false);
                    yield return Frames(3);
                    var frame = Panel.Frame.worldBound;
                    Assert.Greater(frame.height, 0f);
                    AssertInside(HudRoot.worldBound, frame, "the panel stays on screen at " + size);
                    foreach (var name in new[] { "hud-top-area", "build", "camera-controls-strip", "debug-stack" })
                    {
                        var e = HudRoot.Q(name);
                        if (e != null && IsShown(e) && e.worldBound.width > 0f)
                        {
                            AssertNoOverlap(frame, e.worldBound, name + " at " + size);
                        }
                    }

                    var viewport = Panel.Body.contentViewport.worldBound;
                    Assert.Greater(viewport.height, 44f, "room for at least one card at " + size);
                    foreach (var f in new[] { GuestReviewFilter.Stars, GuestReviewFilter.Skill, GuestReviewFilter.Budget, GuestReviewFilter.Topic })
                    {
                        AssertInside(frame, Panel.FilterButton(f).worldBound, f + " inside the panel at " + size, 1f);
                    }

                    Debug.Log($"Guest reviews panel at {size} scale {scales[scales.Count - 1]}: frame {frame}, list viewport {viewport}");
                    Panel.Close();
                    yield return Frames(2);
                }
            }
            finally
            {
                App.Settings.Set(App.Settings.Current.WithUiScale(100));
            }
        }
    }
}
