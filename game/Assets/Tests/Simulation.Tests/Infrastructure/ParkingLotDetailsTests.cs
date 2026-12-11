using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using Mogul.UI.Details;
using NUnit.Framework;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The lot details panel's type, fee income and fee drive-ons (parking-lots "Parking lot details"; game-play-parking-lot-upgrade 5.2).</summary>
    public sealed class ParkingLotDetailsTests
    {
        [TearDown]
        public void TearDown() => WorldSelectionHub.Reset();

        [Test]
        public void OpenByTap_ShowsTypeSpacesCarsAndRoad()
        {
            var (session, lot) = CarTests.ConnectedLot();
            for (var i = 0; i < 20; i++)
            {
                ParkingFeeTests.ChoosingGroup(session, 8.0 + i * 0.02);
            }

            ParkingFeeTests.Run(session, 6.0, 9.0);
            Assert.AreEqual(lot.Id, session.ParkingLotAt(lot.Centre), "a tap on the lot finds it");
            var panel = new ParkingLotDetailsContent(() => session, lot.Id);
            panel.Refresh();
            Assert.AreEqual("Parking lot", panel.Title);
            Assert.AreEqual("Parking lot", panel.TypeLabel.text);
            Assert.AreEqual("60", panel.SpacesLabel.text);
            Assert.AreEqual("20 / 60", panel.ParkedLabel.text);
            Assert.AreEqual(ParkingLotDetailsContent.ConnectedText, panel.ConnectedLabel.text);
            Assert.AreEqual(ParkingLotDetailsContent.ParkingFeeButtonText, panel.ParkingFeeButton.text);
        }

        [Test]
        public void FeeFigures_IncomeAndDriveOnsToday()
        {
            var (session, lot) = CarTests.ConnectedLot();
            session.SetParkingFee(3);
            for (var i = 0; i < 30; i++)
            {
                ParkingFeeTests.ChoosingGroup(session, 8.0 + i * 0.02);
            }

            ParkingFeeTests.Run(session, 6.0, 9.0);
            session.SetParkingFee(5); // above what visitors pay at 0 lifts
            for (var i = 0; i < 4; i++)
            {
                ParkingFeeTests.ChoosingGroup(session, 10.0 + i * 0.02);
            }

            ParkingFeeTests.Run(session, 9.0, 10.5);
            var panel = new ParkingLotDetailsContent(() => session, lot.Id);
            panel.Refresh();
            Assert.AreEqual(Mogul.UI.Hud.HudFormat.Taler(90), panel.FeeIncomeLabel.text, "30 cars at Tl 3");
            Assert.AreEqual("4", panel.DriveOnsLabel.text);
        }

        [Test]
        public void ALargeLot_ShowsItsType()
        {
            var session = RoadTests.Session();
            var lot = new BuildParkingLotCommand(new Unity.Mathematics.float2(200f, 200f), 0f, null, null, ParkingLotTypes.Large.Id).Execute(session).Lot;
            Assert.IsNotNull(lot);
            var panel = new ParkingLotDetailsContent(() => session, lot.Id);
            panel.Refresh();
            Assert.AreEqual("Large parking lot", panel.Title);
            Assert.AreEqual("Large parking lot", panel.TypeLabel.text);
        }
    }
}
