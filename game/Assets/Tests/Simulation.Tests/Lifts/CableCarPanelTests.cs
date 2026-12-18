using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.UI.Details;
using NUnit.Framework;
using UnityEngine.UIElements;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.CableCarTestTerrain;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// The cable car facts in the lift panel and the summit marks (cable car task 7.4, cable-car-operation "Cable car
    /// facts in the details panel", summit-stations "Summit station is shown" and "Summit view for a Panorama restaurant").
    /// </summary>
    public sealed class CableCarPanelTests
    {
        private const float Length = 2500f;

        /// <summary>A session whose 2,500 m run tops out on a ledge at 2,800 m (a summit).</summary>
        private static Mogul.Simulation.Session.GameSession SummitSession()
        {
            var session = CableCarBuildTests.Session(null, Length, 1300f);
            session.Maintenance.BreakdownScale = 0;
            return session;
        }

        [Test]
        public void CableCar150ToTheSummit_ShowsItsFactsAndSummitStation()
        {
            var session = SummitSession();
            var car = CableCarBuildTests.Build(session, CableCarCatalogue.CableCar150Id, Length).CableCar;
            Assert.GreaterOrEqual(car.Path.TopExitAltitude, 2700f);
            var panel = new LiftDetailsContent(() => session, car.Id);
            Assert.IsTrue(panel.IsValid);
            panel.Refresh();

            Assert.IsNotNull(panel.CableCar);
            Assert.AreEqual("Cable car 150", panel.CableCar.TypeLabel.text);
            Assert.AreEqual("150 people per cabin", panel.CableCar.CabinLabel.text);
            Assert.AreEqual("12.0 m/s", panel.SpeedLabel.text);
            Assert.IsNotNull(panel.FasterButton, "the line speed setting");
            Assert.AreEqual(CableCarDetailsBlock.Duration(car.Figures.TripTime), panel.CableCar.TripLabel.text);
            Assert.AreEqual(CableCarDetailsBlock.Duration(car.Figures.RideTime), panel.CableCar.RideLabel.text);
            StringAssert.Contains("min", panel.CableCar.TripLabel.text);
            Assert.AreEqual(car.Line.Towers.Count.ToString(), panel.CableCar.TowersLabel.text);
            Assert.AreEqual(System.Math.Round(car.Length) + " m", panel.LengthLabel.text);
            Assert.AreEqual(System.Math.Round(car.Capacity).ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " riders / h", panel.CapacityLabel.text);

            Assert.IsTrue(panel.ShowsSummitStation, "Summit station");
            Assert.AreEqual(LiftDetailsContent.SummitStationText, panel.SummitMark.Q<Label>("lift-summit").text);
            Assert.AreEqual(DetailsRows.SummitIcon, panel.SummitMark.Q<Label>("lift-summit-icon").text, "an icon as well as the text");

            // The speed follows the setting; trip and ride times follow the speed.
            new SetLiftSpeedCommand(car.Id, 6f).Execute(session);
            panel.Refresh();
            Assert.AreEqual("6.0 m/s", panel.SpeedLabel.text);
            Assert.AreEqual(CableCarDetailsBlock.Duration(car.Figures.TripTime), panel.CableCar.TripLabel.text);
        }

        [Test]
        public void LowCableCar_HasNoSummitStation_OtherLiftsNoCableCarRows()
        {
            var session = CableCarBuildTests.Session();
            session.Maintenance.BreakdownScale = 0;
            var car = CableCarBuildTests.Build(session).CableCar;
            var panel = new LiftDetailsContent(() => session, car.Id);
            panel.Refresh();
            Assert.IsNotNull(panel.CableCar);
            Assert.IsFalse(panel.ShowsSummitStation);

            Assert.AreEqual("30 s", CableCarDetailsBlock.Duration(30f));
            Assert.AreEqual("5 min 52 s", CableCarDetailsBlock.Duration(352.3f));
        }

        [Test]
        public void PanoramaRestaurantNearTheSummitStation_ShowsSummitView_AlpineHutNot()
        {
            var session = SummitSession();
            var car = CableCarBuildTests.Build(session, CableCarCatalogue.CableCar100Id, Length).CableCar;
            var exit = car.Line.Exit;
            var near = session.AddVenue(SummitStations.PanoramaRestaurantId, exit + new float2(-130f, 0f));
            var hut = session.AddVenue("venue.restaurant.alpine-hut", exit + new float2(50f, 0f));
            var far = session.AddVenue(SummitStations.PanoramaRestaurantId, exit + new float2(0f, 260f));

            var nearPanel = new FoodAndDrinkDetailsContent(() => session, near.Id);
            nearPanel.Refresh();
            Assert.IsTrue(nearPanel.ShowsSummitView, "120 m from the exit");
            Assert.AreEqual(FoodAndDrinkDetailsContent.SummitViewText,
                nearPanel.SummitViewMark.Q<Label>("venue-summit-view").text);
            Assert.AreEqual(DetailsRows.SummitIcon, nearPanel.SummitViewMark.Q<Label>("venue-summit-view-icon").text);

            var hutPanel = new FoodAndDrinkDetailsContent(() => session, hut.Id);
            hutPanel.Refresh();
            Assert.IsFalse(hutPanel.ShowsSummitView, "an Alpine hut gets no mark");
            var farPanel = new FoodAndDrinkDetailsContent(() => session, far.Id);
            farPanel.Refresh();
            Assert.IsFalse(farPanel.ShowsSummitView, "more than 200 m away");
        }

        [Test]
        public void RestaurantBuiltBeforeTheLift_ShowsSummitViewOnceItIsBuilt()
        {
            var session = SummitSession();
            var restaurant = session.AddVenue(SummitStations.PanoramaRestaurantId, TopAt(Length + 26f) + new float2(160f, 0f));
            var panel = new FoodAndDrinkDetailsContent(() => session, restaurant.Id);
            panel.Refresh();
            Assert.IsFalse(panel.ShowsSummitView);
            CableCarBuildTests.Build(session, CableCarCatalogue.CableCar100Id, Length);
            panel.Refresh();
            Assert.IsTrue(panel.ShowsSummitView);
        }
    }
}
