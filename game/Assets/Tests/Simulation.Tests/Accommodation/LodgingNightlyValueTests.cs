using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Accommodation.Options;
using NUnit.Framework;

namespace Mogul.Tests.Accommodation
{
    /// <summary>
    /// lodging-guests "Nightly value per type", accommodation-options "Stars set the nightly value" (modified) and
    /// accommodation-pricing "Nightly price per accommodation" (game-play-chalets-guesthouses-hostels task 5.3).
    /// </summary>
    public sealed class LodgingNightlyValueTests
    {
        [TestCase(LodgingType.Chalet, 2, 50.0)]
        [TestCase(LodgingType.Chalet, 3, 68.75)]
        [TestCase(LodgingType.Chalet, 4, 106.25)]
        [TestCase(LodgingType.Chalet, 5, 200.0)]
        [TestCase(LodgingType.Guesthouse, 1, 35.0)]
        [TestCase(LodgingType.Guesthouse, 2, 47.5)]
        [TestCase(LodgingType.Guesthouse, 3, 75.0)]
        [TestCase(LodgingType.Guesthouse, 4, 130.0)]
        [TestCase(LodgingType.Hostel, 1, 35.0)]
        [TestCase(LodgingType.Hostel, 2, 45.0)]
        [TestCase(LodgingType.Hostel, 3, 60.0)]
        public void TheSpecTable(LodgingType type, int stars, double value) =>
            Assert.AreEqual(value, NightlyValue.PerGuest(NightlyValue.TableOf(type), stars), 1e-9);

        [Test]
        public void TheOldTables_AreUnchanged()
        {
            Assert.AreEqual(170 / 4.0, NightlyValue.PerGuest(false, 3), 1e-9);
            Assert.AreEqual(450 / 2.0, NightlyValue.PerGuest(true, 5), 1e-9);
            Assert.AreEqual(NightlyValue.PerGuest(true, 2), NightlyValue.PerGuest(NightlyValueTable.HotelDoubleRoom, 2), 1e-9);
        }

        [Test]
        public void HostelFromOneToTwoStars_GoesFrom35To45()
        {
            var session = OptionTestWorld.Session();
            var hostel = OptionTestWorld.Lodging(session, LodgingType.Hostel, LodgingSize.Small);
            Assert.AreEqual(35.0, session.NightlyValueOf(hostel), 1e-9);
            new EnableOptionCommand(hostel, AccommodationOption.Bar).Execute(session);
            new EnableOptionCommand(hostel, AccommodationOption.Laundry).Execute(session);
            Assert.AreEqual(2, session.StarsOf(hostel).Stars);
            Assert.AreEqual(45.0, session.NightlyValueOf(hostel), 1e-9);
        }

        [Test]
        public void ThreeStarHostel_And_FiveStarChalet()
        {
            var session = OptionTestWorld.Session();
            var hostel = OptionTestWorld.Lodging(session, LodgingType.Hostel, LodgingSize.Small, 30f);
            var chalet = OptionTestWorld.Lodging(session, LodgingType.Chalet, LodgingSize.Small, 90f);
            foreach (var option in session.OptionsOf(hostel))
            {
                new EnableOptionCommand(hostel, option).Execute(session);
            }

            foreach (var option in session.OptionsOf(chalet))
            {
                new EnableOptionCommand(chalet, option).Execute(session);
            }

            Assert.AreEqual(60.0, session.NightlyValueOf(hostel), 1e-9);
            Assert.AreEqual(5, session.StarsOf(chalet).Stars);
            Assert.AreEqual(200.0, session.NightlyValueOf(chalet), 1e-9);
        }

        [Test]
        public void NewChalet_StartsAtItsNightlyValue()
        {
            var session = OptionTestWorld.Session();
            var chalet = OptionTestWorld.Lodging(session, LodgingType.Chalet, LodgingSize.Small);
            Assert.AreEqual(50.0, session.NightlyValueOf(chalet), 1e-9);
            Assert.AreEqual(50, session.NightlyPriceOf(chalet));
        }

        [Test]
        public void NewGuesthouse_PriceIsTheRoundedValue()
        {
            var session = OptionTestWorld.Session();
            var guesthouse = OptionTestWorld.Lodging(session, LodgingType.Guesthouse, LodgingSize.Small);
            new EnableOptionCommand(guesthouse, AccommodationOption.Sauna).Execute(session);
            new EnableOptionCommand(guesthouse, AccommodationOption.SkiRoom).Execute(session);
            Assert.AreEqual(47.5, session.NightlyValueOf(guesthouse), 1e-9);
            Assert.AreEqual(48, session.NightlyPriceOf(guesthouse));
        }

        [Test]
        public void NewHotel_StartsAtItsNightlyValue()
        {
            var session = OptionTestWorld.Session();
            var hotel = OptionTestWorld.Hotel(session, HotelSize.Small, HotelVariant.Regular);
            new EnableOptionCommand(hotel, AccommodationOption.Sauna).Execute(session);
            new EnableOptionCommand(hotel, AccommodationOption.Bar).Execute(session);
            new EnableOptionCommand(hotel, AccommodationOption.Restaurant).Execute(session);
            Assert.AreEqual(3, session.StarsOf(hotel).Stars);
            Assert.AreEqual(75.0, session.NightlyValueOf(hotel), 1e-9);
            Assert.AreEqual(75, session.NightlyPriceOf(hotel));
        }
    }
}
