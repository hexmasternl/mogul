using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using Mogul.UI.Hud;
using NUnit.Framework;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The "Parking too expensive" warning (parking-fees spec; game-play-parking-lot-upgrade 4.3).</summary>
    public sealed class ParkingTooExpensiveTests
    {
        private static (GameSession Session, BuiltParkingLot Lot, List<Notification> Raised) Resort()
        {
            var (session, lot) = CarTests.ConnectedLot();
            session.SetParkingFee(5); // 0 lifts: visitors pay up to Tl 3 × tolerance
            var raised = new List<Notification>();
            session.Visitors.Raised += raised.Add;
            return (session, lot, raised);
        }

        private static void DriveOn(GameSession session, int cars, double fromHour)
        {
            for (var i = 0; i < cars; i++)
            {
                ParkingFeeTests.ChoosingGroup(session, fromHour + i * 0.01, 1f);
            }

            ParkingFeeTests.Run(session, fromHour - 2.5, fromHour + cars * 0.01 + 0.5);
        }

        private static List<Notification> Warnings(List<Notification> raised) =>
            raised.Where(n => n.Title == ParkingWarnings.TooExpensiveTitle).ToList();

        [Test]
        public void EleventhCar_RaisesOneWarning_WithShowMeAndSetParkingFee()
        {
            var (session, lot, raised) = Resort();
            DriveOn(session, 10, 9.0);
            Assert.AreEqual(10, session.ResortFeeDriveOnsToday);
            Assert.IsEmpty(Warnings(raised), "not after 10 cars");
            DriveOn(session, 1, 11.0);
            Assert.AreEqual(11, session.ResortFeeDriveOnsToday);
            var warnings = Warnings(raised);
            Assert.AreEqual(1, warnings.Count);
            var warning = warnings[0];
            Assert.AreEqual(NotificationSeverity.Warning, warning.Severity);
            StringAssert.Contains("Tl 5", warning.Message, "the message names the fee");
            StringAssert.Contains("more than they will pay", warning.Message);
            Assert.AreEqual(lot.Centre, warning.WorldFocus, "Show me at the lot");
            Assert.AreEqual(ParkingWarnings.SetParkingFeeLabel, warning.ActionLabel);
            Assert.AreEqual(NotificationActions.OpenParkingFee, warning.ActionId);
        }

        [Test]
        public void NotYet_TenCarsRaiseNothing()
        {
            var (session, _, raised) = Resort();
            DriveOn(session, 10, 9.0);
            Assert.IsEmpty(Warnings(raised));
        }

        [Test]
        public void OnceADay()
        {
            var (session, _, raised) = Resort();
            DriveOn(session, 11, 9.0);
            DriveOn(session, 20, 12.0);
            Assert.AreEqual(1, Warnings(raised).Count, "no further warning that day");
        }

        [Test]
        public void ShowMe_PointsAtTheLotWithTheMostDriveOns_LowestIdOnATie()
        {
            var fees = new ParkingFees(Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Parking);
            fees.CountDriveOn(4, 3);
            fees.CountDriveOn(2, 3);
            Assert.AreEqual(2, fees.TopLot(3), "a tie goes to the lowest id");
            fees.CountDriveOn(4, 3);
            Assert.AreEqual(4, fees.TopLot(3));
            fees.CountDriveOn(2, 4);
            Assert.AreEqual(1, fees.ResortDriveOns(4), "the counts restart each day");
        }

        [Test]
        public void SetParkingFee_RunsTheParkingFeeLink()
        {
            var opened = false;
            var before = ResearchLinks.OpenParkingFee;
            ResearchLinks.OpenParkingFee = () => opened = true;
            try
            {
                var action = NotificationDrawerController.DefaultAction(NotificationActions.OpenParkingFee);
                Assert.IsNotNull(action);
                action();
                Assert.IsTrue(opened, "Set parking fee opens the Lift passes panel at its Parking section");
            }
            finally
            {
                ResearchLinks.OpenParkingFee = before;
            }
        }
    }
}
