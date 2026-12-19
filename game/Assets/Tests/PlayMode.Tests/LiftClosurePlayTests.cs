using System.Collections;
using System.Linq;
using Mogul.Presentation.Selection;
using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.UI.Details;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// game-play-close-lift task 4.1: in the game scene, a busy lift is closed from its panel by tap only, its queue
    /// disperses, its riders finish and it stops, it stays closed the next morning, and it is opened again by tap.
    /// </summary>
    public sealed class LiftClosurePlayTests : HudFixture
    {
        private static GameSession Session => SimulationRunner.Current.Session;

        private static WorldSelection Picker => Object.FindAnyObjectByType<WorldSelection>();

        private static long TodayAt(double hour) => VisitorSystem.At(VisitorSystem.DayOf(Session.Calendar.GameSeconds), hour);

        private static void StepUntil(long gameSeconds)
        {
            while (Session.Calendar.GameSeconds < gameSeconds)
            {
                Session.Step();
            }
        }

        [UnityTest]
        public IEnumerator CloseABusyLift_ByTap_ItWindsDown_StaysClosedOvernight_AndReopensByTap()
        {
            yield return NewGame();
            Session.Maintenance.BreakdownScale = 0;
            var lift = WorldSelectionTests.ChairInView();
            yield return null;
            Session.Calendar.Set(TodayAt(11.0));
            var drive = Session.Maintenance.ConditionOf(lift).Lift;
            drive.Start();

            // Busy: 20 people in its queue and a rider on its line.
            Session.Visitors.Queues[lift] = Enumerable.Range(900_000, 20).ToList();
            var group = Session.Visitors.Registry.AddGroup(new VisitorGroup { Kind = VisitorKind.DayVisitor });
            var rider = Session.Visitors.Registry.AddMember(group, new Visitor());
            rider.State = VisitorState.Riding;
            rider.LiftId = lift;

            var tower = WorldSelectionTests.ScreenOf(lift, "Tower 1");
            Picker.PointerDown(tower);
            Assert.IsTrue(Picker.PointerUp(tower), "the tap selects the lift");
            var content = (LiftDetailsContent)GameUi.Details.Content;
            yield return null;
            Assert.AreEqual(LiftDetailsContent.CloseLiftText, content.CloseOpenButton.text);

            GameUi.Details.Body.ScrollTo(content.CloseOpenButton); // the action row sits at the foot, as the player scrolls to it
            yield return Frames(2);
            Click(content.CloseOpenButton, touch: true);
            yield return null;
            Assert.IsTrue(Session.IsClosedByPlayer(lift), "closed by a tap, without a confirmation");
            Assert.AreEqual(0, Session.Visitors.Queues[lift].Count, "the queue disperses at once");
            Assert.IsTrue(drive.IsDriveOn, "it runs on for its rider");
            Assert.AreEqual(LiftDetailsContent.ClosingText, content.StatusLabel.text);
            Assert.AreEqual(LiftDetailsContent.OpenLiftText, content.CloseOpenButton.text);
            Assert.AreEqual("Closed", content.WaitLabel.text);

            Session.Visitors.Registry.RemoveGroup(group.Id); // the rider got off at the top
            Session.Step();
            yield return null;
            Assert.IsFalse(drive.IsDriveOn, "then it stops");
            Assert.AreSame(content, GameUi.Details.Content, "not reopened");
            Assert.AreEqual(LiftDetailsContent.ClosedByPlayerText, content.StatusLabel.text);

            StepUntil(VisitorSystem.At(VisitorSystem.DayOf(Session.Calendar.GameSeconds) + 1, 9.0));
            yield return null;
            Assert.IsFalse(drive.IsDriveOn, "still stopped the next morning");
            Assert.AreEqual(LiftDetailsContent.ClosedByPlayerText, content.StatusLabel.text);

            GameUi.Details.Body.ScrollTo(content.CloseOpenButton); // the action row sits at the foot, as the player scrolls to it
            yield return Frames(2);
            Click(content.CloseOpenButton, touch: true);
            Session.Step();
            yield return null;
            Assert.IsFalse(Session.IsClosedByPlayer(lift), "opened by a tap");
            Assert.IsTrue(drive.IsDriveOn, "it starts");
            Assert.AreEqual("Running", content.StatusLabel.text);
            Assert.AreEqual(LiftDetailsContent.CloseLiftText, content.CloseOpenButton.text);
        }
    }
}
