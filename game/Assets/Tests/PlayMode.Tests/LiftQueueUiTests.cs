using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using Mogul.UI.Details;
using Mogul.UI.Game;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The lift panel's queue rows and the wait badges (game-play-lift-queues 5.1, 5.2). A chairlift is built in view at
    /// 10:00; its queue is set to placeholder ids (only the count matters: nobody is outside, so nobody boards).
    /// </summary>
    public sealed class LiftQueueUiTests : HudFixture
    {
        [TearDown]
        public void Cleanup() => UnityEngine.Time.captureDeltaTime = 0f;

        private static GameSession Session => SimulationRunner.Current.Session;

        private static DetailsPanel Details => GameUi.Details;

        private static LiftWaitBadges Badges => GameUi.WaitBadges;

        private static int LiftInViewAtTen()
        {
            var lift = WorldSelectionTests.ChairInView();
            Session.Calendar.Set(VisitorSystem.At(VisitorSystem.DayOf(Session.Calendar.GameSeconds), 10.0));
            Session.Speed.Select(GameSpeed.Play); // the statistics update as the simulation steps
            UnityEngine.Time.captureDeltaTime = 1f / 60f; // a player's frame, so the simulation steps in batch mode too
            return lift;
        }

        private static float Capacity(int lift) => Session.Lifts.FindChairLift(lift).Capacity;

        /// <summary>A queue that waits <paramref name="minutes"/> at the lift's capacity (people = capacity × minutes ÷ 60, rounded down).</summary>
        private static int PeopleFor(int lift, int minutes) => (int)System.Math.Floor(Capacity(lift) * minutes / 60f);

        /// <summary>
        /// Refreshes the badges now: they refresh every 0.25 s of real time, and batch-mode frames are far shorter than
        /// a player's, so the frame-limited waits would otherwise run out first.
        /// </summary>
        private static bool Refreshed()
        {
            Badges.Refresh();
            return true;
        }

        private static void Queue(int lift, int people) => Session.Visitors.Queues[lift] = Enumerable.Range(900_000, people).ToList();

        [UnityTest]
        public IEnumerator TheOpenPanel_FollowsTheQueue_WithoutReopening_AndAStoppedLiftReadsStopped()
        {
            yield return NewGame();
            var lift = LiftInViewAtTen();
            Session.Maintenance.BreakdownScale = 0;
            Queue(lift, PeopleFor(lift, 6));
            Assert.IsTrue(WorldSelectionHub.Select(new SelectionTarget(SelectionKind.Lift, lift)));
            var content = (LiftDetailsContent)Details.Content;
            yield return WaitFor(() => content.WaitLabel.text == "6 min", "Wait now 6 min", 600);
            Assert.AreEqual(PeopleFor(lift, 6).ToString(), content.QueueLabel.text);

            Queue(lift, PeopleFor(lift, 12));
            yield return WaitFor(() => content.WaitLabel.text == "12 min", "Wait now 12 min", 600);
            Assert.AreSame(content, Details.Content, "not reopened");
            Assert.AreEqual(PeopleFor(lift, 12).ToString(), content.QueueLabel.text);
            Assert.AreEqual("12 min", content.PeakWaitLabel.text, "the peak today is at least 12 min");

            Session.Maintenance.BreakDown(lift);
            yield return WaitFor(() => content.WaitLabel.text == "Stopped", "Wait now Stopped", 600);
            Assert.AreEqual("12 min", content.PeakWaitLabel.text, "the peak stays");
        }

        [UnityTest]
        public IEnumerator ABadge_ShowsTheBand_HidesBelowFiveMinutes_AndOpensTheLift()
        {
            yield return NewGame();
            var lift = LiftInViewAtTen();
            Session.Maintenance.BreakdownScale = 0;
            Queue(lift, PeopleFor(lift, 12));
            yield return WaitFor(() => Refreshed() && Badges.Shown.ContainsKey(lift), "a badge for the lift", 600);
            yield return Frames(3); // laid out and placed
            var badge = Badges.Shown[lift];
            Assert.AreEqual("12 min", badge.Text.text);
            Assert.IsTrue(badge.Icon.ClassListContains("hud-icon--warning"), "the 10–19 min band icon");
            Assert.IsTrue(badge.Button.ClassListContains("lift-wait-badge--long"));
            Assert.IsTrue(IsShown(badge.Button), "in front of the camera");
            Assert.GreaterOrEqual(badge.Button.layout.width + 0.5f, 44f, "badge width");
            Assert.GreaterOrEqual(badge.Button.layout.height + 0.5f, 44f, "badge height");

            Click(badge.Button);
            yield return null;
            Assert.IsTrue(Details.IsOpen, "the panel opens");
            Assert.IsInstanceOf<LiftDetailsContent>(Details.Content);
            Assert.AreEqual(lift, ((LiftDetailsContent)Details.Content).LiftId);
            Assert.IsTrue(WorldSelectionHub.Current.HasValue, "the lift is selected");

            Queue(lift, PeopleFor(lift, 25));
            yield return WaitFor(() => Refreshed() && Badges.Shown.TryGetValue(lift, out var b) && b.Band == 3, "the 20+ band", 600);
            Assert.IsTrue(Badges.Shown[lift].Icon.ClassListContains("hud-icon--urgent"));

            Queue(lift, PeopleFor(lift, 3));
            yield return WaitFor(() => Refreshed() && !Badges.Shown.ContainsKey(lift), "the badge hides at 3 min", 600);
            Assert.IsNull(Badges.Layer.Q<Button>(LiftWaitBadges.ClassName + "-" + lift), "removed from the layer");

            Queue(lift, PeopleFor(lift, 12));
            yield return WaitFor(() => Refreshed() && Badges.Shown.ContainsKey(lift), "back at 12 min", 600);
            Session.Maintenance.BreakDown(lift);
            yield return WaitFor(() => Refreshed() && !Badges.Shown.ContainsKey(lift), "no badge for a stopped lift", 600);
        }

        /// <summary>The badge keeps its width as the wait gains a digit (game-ui-hud-stable-widths 3.3, lift-queues spec).</summary>
        [UnityTest]
        public IEnumerator ABadge_KeepsItsWidth_From9To12Min()
        {
            yield return NewGame();
            var lift = LiftInViewAtTen();
            Session.Maintenance.BreakdownScale = 0;
            Queue(lift, PeopleFor(lift, 9));
            yield return WaitFor(() => Refreshed() && Badges.Shown.TryGetValue(lift, out var b) && b.Text.text == "9 min", "a 9 min badge", 600);
            yield return Frames(3);
            var badge = Badges.Shown[lift];
            Assert.IsNotNull(badge.Reserved, "the badge reserves 00 min");
            var text = badge.Text.resolvedStyle.width;
            var width = badge.Button.resolvedStyle.width;

            Queue(lift, PeopleFor(lift, 12));
            yield return WaitFor(() => Refreshed() && badge.Text.text == "12 min", "a 12 min badge", 600);
            yield return Frames(3);
            Assert.AreSame(badge, Badges.Shown[lift], "the same badge");
            Assert.AreEqual(text, badge.Text.resolvedStyle.width, 0.01f, "the text slot keeps its width");
            Assert.AreEqual(width, badge.Button.resolvedStyle.width, 0.01f, "the badge keeps its width");
        }
    }
}
