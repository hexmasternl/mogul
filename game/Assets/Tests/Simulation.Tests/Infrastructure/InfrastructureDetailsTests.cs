using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The parking lot, bus stop and shuttle line details panels (game-play-parking-roads-shuttle 6.4).</summary>
    public sealed class InfrastructureDetailsTests
    {
        [TearDown]
        public void TearDown() => WorldSelectionHub.Reset();

        [Test]
        public void TheLotPanel_ShowsSizeSpacesAndRoad()
        {
            var session = RoadTests.Session();
            var lot = new BuildParkingLotCommand(new float2(330f, 100f), 90f, null, new float2(40f, 30f)).Execute(session).Lot;
            Assert.IsNotNull(lot);
            Assert.AreEqual(lot.Id, session.ParkingLotAt(lot.Centre), "a tap on the lot finds it");
            Assert.AreEqual(0, session.ParkingLotAt(new float2(500f, 500f)));
            var panel = new ParkingLotDetailsContent(() => session, lot.Id);
            panel.Refresh();
            Assert.IsTrue(panel.IsValid);
            Assert.AreEqual("40 × 30 m", panel.SizeLabel.text);
            Assert.AreEqual(lot.Spaces.ToString(), panel.SpacesLabel.text);
            Assert.AreEqual("0 / " + lot.Spaces, panel.ParkedLabel.text);
            var expected = session.IsLotConnected(lot) ? ParkingLotDetailsContent.ConnectedText : ParkingLotDetailsContent.NotConnectedText;
            Assert.AreEqual(expected, panel.ConnectedLabel.text);
        }

        [Test]
        public void TheStopPanel_ListsItsLines_AndOpensOne()
        {
            var (session, a, b) = ShuttleTests.TwoStops();
            Assert.AreEqual(a.Id, session.BusStopAt(a.Centre));
            var stopPanel = new BusStopDetailsContent(() => session, a.Id);
            stopPanel.Refresh();
            Assert.AreEqual(0, stopPanel.LineButtons.Count());
            var line = new CreateShuttleLineCommand(new[] { a.Id, b.Id }).Execute(session).Line;
            Assert.IsNotNull(line);
            stopPanel.Refresh();
            Assert.AreEqual("0", stopPanel.WaitingLabel.text);
            var button = stopPanel.LineButtons.Single();
            Assert.AreEqual(line.Name, button.text);

            Assert.AreEqual("bus-stop-line-" + line.Id, button.name, "a click or tap opens the line (WorldSelectionHub.Select ShuttleLine)");
        }

        [Test]
        public void TheLinePanel_AddsAndRemovesBuses_AndDeletesTheLine()
        {
            var (session, a, b) = ShuttleTests.TwoStops();
            var line = new CreateShuttleLineCommand(new[] { a.Id, b.Id }).Execute(session).Line;
            var panel = new ShuttleLineDetailsContent(() => session, line.Id, null);
            panel.Refresh();
            Assert.AreEqual("1 / 4", panel.BusesLabel.text);
            Assert.IsFalse(panel.RemoveBusButton.enabledSelf, "the only bus stays");
            StringAssert.Contains(a.Name, panel.StopsLabel.text);

            var balance = session.BalanceTaler;
            panel.AddBus();
            Assert.AreEqual(2, line.Buses.Count);
            Assert.AreEqual(balance - session.QuoteBus().TotalTaler, session.BalanceTaler, "a bus is bought");
            Assert.IsTrue(panel.RemoveBusButton.enabledSelf);
            panel.RemoveBus();
            Assert.AreEqual(1, line.Buses.Count);

            panel.AskDelete();
            Assert.IsFalse(panel.IsValid, "the line is gone");
            Assert.AreEqual(2, session.Shuttle.Stops.Count, "the stops stay");
        }
    }
}
