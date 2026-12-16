using Mogul.Simulation.Services.FoodAndDrink;
using NUnit.Framework;

namespace Mogul.Tests.Services.FoodAndDrink
{
    /// <summary>The opening hours table and the venue status on a fixed clock (game-play-food-drink-catalogue-expansion task 4.1).</summary>
    public sealed class VenueHoursTests
    {
        private static VenueDesign D(string id) => VenueCatalogue.Get(id);

        private static double H(int hours, int minutes) => hours + minutes / 60.0;

        [Test]
        public void VillagePub_IsClosedAt1545_AndOpenAt1710()
        {
            var pub = D(VenueCatalogue.VillagePubId);
            Assert.IsFalse(VenueHours.IsOpen(pub, H(15, 45)));
            Assert.AreEqual(VenueStatus.Closed, VenueHours.Status(pub, H(15, 45), 0).Status);
            Assert.IsTrue(VenueHours.IsOpen(pub, H(17, 10)));
            Assert.AreEqual(VenueStatus.Open, VenueHours.Status(pub, H(17, 10), 0).Status);
            Assert.IsFalse(VenueHours.IsOpen(pub, H(21, 0)), "closed at 21:00");
        }

        [Test]
        public void Pizzeria_RefusesAt2040()
        {
            var pizzeria = D(VenueCatalogue.PizzeriaId);
            Assert.IsTrue(VenueHours.IsOpen(pizzeria, H(20, 40)), "still open");
            Assert.IsFalse(VenueHours.Admits(pizzeria, H(20, 40)), "no admission after 20:30");
            Assert.IsTrue(VenueHours.Admits(pizzeria, H(20, 20)));
            Assert.AreEqual(H(20, 45), VenueHours.VisitsEnd(pizzeria), 1e-9);
        }

        [Test]
        public void AlpineHut_RefusesAt1620()
        {
            var hut = D("venue.restaurant.alpine-hut");
            Assert.IsTrue(VenueHours.Admits(hut, H(12, 0)));
            Assert.IsFalse(VenueHours.Admits(hut, H(16, 20)));
            Assert.IsFalse(VenueHours.IsOpen(hut, H(16, 20)));
            Assert.IsFalse(VenueHours.IsOpen(hut, H(8, 0), liftOpening: 8.5), "opens with the lifts");
        }

        [Test]
        public void LoungeBar_At1100_IsClosed_OpeningAt1630()
        {
            var state = VenueHours.Status(D("venue.bar.lounge"), H(11, 0), 0);
            Assert.AreEqual(VenueStatus.Closed, state.Status);
            Assert.AreEqual(16.5, state.NextOpeningHour, 1e-9);
            Assert.AreEqual(16.5 + 24.0, VenueHours.Status(D("venue.bar.lounge"), H(22, 0), 0).NextOpeningHour, 1e-9, "tomorrow");
        }

        [Test]
        public void FullSchnappsHuette_IsFull()
        {
            var huette = D("venue.bar.schnapps-huette");
            Assert.AreEqual(VenueStatus.Full, VenueHours.Status(huette, H(18, 0), huette.Capacity).Status);
            Assert.AreEqual(VenueStatus.Open, VenueHours.Status(huette, H(18, 0), huette.Capacity - 1).Status);
        }

        [Test]
        public void UnconnectedSnowLounge_At1700_ReadsPartyClosed()
        {
            var lounge = D(VenueCatalogue.SnowLoungeId);
            Assert.AreEqual(VenueStatus.PartyClosed, VenueHours.Status(lounge, H(17, 0), 0, connected: false).Status);
            Assert.IsFalse(VenueHours.Admits(lounge, H(17, 0), connected: false));
            Assert.AreEqual(VenueStatus.Party, VenueHours.Status(lounge, H(17, 0), 0, connected: true).Status);
            Assert.IsFalse(VenueHours.Admits(lounge, H(18, 40)), "no party stop after 18:30");
            Assert.AreEqual(VenueStatus.Open, VenueHours.Status(lounge, H(12, 0), 0, connected: false).Status, "the day restaurant needs no connection");
            Assert.AreEqual(VenueStatus.Closed, VenueHours.Status(lounge, H(19, 30), 0).Status);
        }

        [Test]
        public void IglooBar_IsOpenOnlyWhileTheSeasonRuns()
        {
            var igloo = D(VenueCatalogue.IglooBarId);
            Assert.IsTrue(VenueHours.IsOpen(igloo, H(18, 0), seasonOpen: true));
            Assert.IsFalse(VenueHours.IsOpen(igloo, H(18, 0), seasonOpen: false));
            Assert.AreEqual(VenueStatus.Closed, VenueHours.Status(igloo, H(18, 0), 0, seasonOpen: false).Status);
        }

        [Test]
        public void LegacyApresSkiDancing_RunsFromLiftOpeningTo1900()
        {
            var legacy = D(VenueCatalogue.LegacyApresSkiDancingId);
            Assert.IsTrue(VenueHours.IsOpen(legacy, H(10, 0)));
            Assert.IsTrue(VenueHours.IsOpen(legacy, H(18, 30)));
            Assert.IsFalse(VenueHours.IsOpen(legacy, H(19, 0)));
        }
    }
}
