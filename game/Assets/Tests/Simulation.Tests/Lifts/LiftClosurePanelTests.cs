using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Tests.Hud;
using Mogul.Tests.Maintenance;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// object-details-panel "Close lift button" and "Player closure status" (game-play-close-lift task 2.2).
    /// </summary>
    public sealed class LiftClosurePanelTests
    {
        private static LiftDetailsContent Panel(GameSession session, int liftId)
        {
            var panel = new LiftDetailsContent(() => session, liftId);
            panel.Refresh();
            return panel;
        }

        private static GameSession TBarAt(double hour, out TowLift lift)
        {
            var session = LiftHoursOperationTests.SessionAt(hour);
            lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            session.Step();
            return session;
        }

        [Test]
        public void CloseAndReopen_ByTapOnly_WithoutReopeningThePanel()
        {
            var session = TBarAt(10.0, out var lift);
            var panel = Panel(session, lift.Id);
            var button = panel.CloseOpenButton;
            Assert.AreEqual(LiftDetailsContent.CloseLiftText, button.text);
            Assert.IsTrue(button.ClassListContains("details-panel__control"), "at least the 44 px hit target");
            Assert.IsTrue(button.enabledSelf);
            Assert.AreEqual("structure-actions-row", button.parent.name, "in the action row");
            Assert.AreEqual(0, button.parent.IndexOf(button), "on the left, before Demolish");

            StaffPanelTests.Tap(button);
            Assert.IsTrue(session.IsClosedByPlayer(lift.Id), "closed at once, without a confirmation");
            Assert.AreEqual(LiftDetailsContent.OpenLiftText, button.text);
            Assert.AreEqual(LiftDetailsContent.ClosedByPlayerText, panel.StatusLabel.text, "empty: it stopped at once");
            Assert.AreEqual("Closed", panel.WaitLabel.text);

            StaffPanelTests.Tap(button);
            Assert.IsFalse(session.IsClosedByPlayer(lift.Id), "open again");
            Assert.AreEqual(LiftDetailsContent.CloseLiftText, button.text);
        }

        [Test]
        public void UnderWorks_CloseLiftIsDisabled_WithItsReason()
        {
            var session = TBarAt(10.0, out var lift);
            Assert.IsTrue(session.StartUpgradeWorks(lift.Id, LiftUpgradeCatalogue.HeavyDutySheavesId));
            var panel = Panel(session, lift.Id);
            Assert.AreEqual(LiftDetailsContent.CloseLiftText, panel.CloseOpenButton.text);
            Assert.IsFalse(panel.CloseOpenButton.enabledSelf, "Close lift is disabled");
            Assert.AreEqual(LiftDetailsContent.NotDuringWorksText, panel.CloseNote.text);
            Assert.AreEqual(UnityEngine.UIElements.DisplayStyle.Flex, panel.CloseNote.style.display.value);

            StaffPanelTests.Tap(panel.CloseOpenButton);
            Assert.IsFalse(session.IsClosedByPlayer(lift.Id));
        }

        [Test]
        public void WindingDown_ReadsClosing_ThenClosed()
        {
            var session = LiftClosureTests.BusyTBar(out var tow);
            var panel = Panel(session, tow.Id);
            StaffPanelTests.Tap(panel.CloseOpenButton);
            Assert.AreEqual(LiftDetailsContent.ClosingText, panel.StatusLabel.text, "Closing while riders are on it");
            Assert.AreEqual("Closed", panel.WaitLabel.text, "the wait reads Closed at once");

            var steps = 0;
            while ((session.RidersOn(tow.Id) > 0 || tow.State.Running) && steps++ < 20000)
            {
                session.Step();
            }

            panel.Refresh();
            Assert.AreEqual(LiftDetailsContent.ClosedByPlayerText, panel.StatusLabel.text, "Closed once stopped");
        }

        [Test]
        public void AtNight_ReadsClosed_NotTheOpeningTime()
        {
            var session = TBarAt(20.0, out var lift);
            Assert.IsTrue(session.CloseLift(lift.Id));
            LiftHoursOperationTests.RunUntil(session, VisitorSim21(session));
            var panel = Panel(session, lift.Id);
            Assert.AreEqual(LiftDetailsContent.ClosedByPlayerText, panel.StatusLabel.text);
            Assert.AreEqual("Closed", panel.WaitLabel.text);
        }

        [Test]
        public void BrokenDownAndClosed_ReadsBrokenDown()
        {
            var session = TBarAt(10.0, out var lift);
            Assert.IsTrue(session.Maintenance.BreakDown(lift.Id));
            Assert.IsTrue(session.CloseLift(lift.Id));
            var panel = Panel(session, lift.Id);
            Assert.AreEqual("Broken down", panel.StatusLabel.text);
            Assert.AreEqual(LiftDetailsContent.OpenLiftText, panel.CloseOpenButton.text);
        }

        private static long VisitorSim21(GameSession session) =>
            Mogul.Simulation.Visitors.VisitorSystem.At(Mogul.Simulation.Visitors.VisitorSystem.DayOf(session.Calendar.GameSeconds), 21.0);
    }
}
