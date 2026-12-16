using System.Collections;
using System.Linq;
using Mogul.Presentation.Selection;
using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using Mogul.UI.Details;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// object-details-panel "Lift hours status" (game-play-lift-opening-hours task 5.1): Closing while a lift empties,
    /// "Closed – opens 08:30" with Wait now Closed when the hours stop it, and fault statuses first; the panel is opened by
    /// tapping the lift and updates while open.
    /// </summary>
    public sealed class LiftHoursPanelTests : HudFixture
    {
        private static GameSession Session => SimulationRunner.Current.Session;

        private static WorldSelection Picker => Object.FindAnyObjectByType<WorldSelection>();

        private static long TodayAt(double hour) => VisitorSystem.At(VisitorSystem.DayOf(Session.Calendar.GameSeconds), hour);

        /// <summary>Opens the lift's panel by tapping its first tower, as a player would.</summary>
        private static LiftDetailsContent TapOpen(int liftId)
        {
            var tower = WorldSelectionTests.ScreenOf(liftId, "Tower 1");
            Picker.PointerDown(tower);
            Assert.IsTrue(Picker.PointerUp(tower), "the tap selects the lift");
            Assert.IsTrue(GameUi.Details.IsOpen, "the panel opens");
            return (LiftDetailsContent)GameUi.Details.Content;
        }

        private static void StepUntil(long gameSeconds)
        {
            while (Session.Calendar.GameSeconds < gameSeconds)
            {
                Session.Step();
            }
        }

        [UnityTest]
        public IEnumerator ClosingTime_ReadsClosingWhileEmptying_ThenClosedOpens0830_WithoutReopening()
        {
            yield return NewGame();
            Session.Maintenance.BreakdownScale = 0;
            var lift = WorldSelectionTests.ChairInView();
            yield return null;
            Session.Calendar.Set(TodayAt(17.4));
            Session.Maintenance.ConditionOf(lift).Lift.Start();
            var content = TapOpen(lift);
            yield return null;
            Assert.AreEqual("Running", content.StatusLabel.text, "open before 17:30");

            Session.Visitors.Queues[lift] = Enumerable.Range(900_000, 20).ToList(); // 20 people in its queue
            StepUntil(TodayAt(17.5) + 3);
            yield return null;
            Assert.AreEqual(LiftOperatingState.Emptying, Session.OperatingStateOf(lift));
            Assert.AreEqual(LiftDetailsContent.ClosingText, content.StatusLabel.text, "Closing while the queue empties");

            Session.Visitors.Queues[lift].Clear(); // the queue has boarded and the line is empty
            Session.Step();
            Session.Step();
            yield return null;
            Assert.AreSame(content, GameUi.Details.Content, "not reopened");
            Assert.AreEqual("Closed – opens 08:30", content.StatusLabel.text);
            Assert.AreEqual("Closed", content.WaitLabel.text, "Wait now reads Closed");
        }

        [UnityTest]
        public IEnumerator BrokenDownAfterClosing_ReadsBrokenDown_NotClosed()
        {
            yield return NewGame();
            Session.Maintenance.BreakdownScale = 0;
            var lift = WorldSelectionTests.ChairInView();
            yield return null;
            Session.Calendar.Set(TodayAt(19.0));
            Assert.IsTrue(Session.Maintenance.BreakDown(lift));
            var content = TapOpen(lift);
            yield return null;
            Assert.AreEqual("Broken down", content.StatusLabel.text, "the fault status takes precedence");
        }

        [UnityTest]
        public IEnumerator BeforeOpening_ReadsClosedOpens0830_AndWaitClosed()
        {
            yield return NewGame();
            var lift = WorldSelectionTests.ChairInView();
            yield return null;
            Session.Calendar.Set(TodayAt(8.0 + 10.0 / 60.0));
            var content = TapOpen(lift);
            yield return null;
            Assert.AreEqual("Closed – opens 08:30", content.StatusLabel.text);
            Assert.AreEqual("Closed", content.WaitLabel.text);
        }
    }
}
