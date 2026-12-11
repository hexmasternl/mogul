using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Economy;
using Mogul.Tests.Economy;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Accommodation
{
    /// <summary>
    /// lodging-guests "Nightly value per type", accommodation-options "Stars set the nightly value" and
    /// accommodation-pricing "Nightly price per accommodation", with the nightly values from the balance file
    /// (game-economy-accommodation-income task 2.3).
    /// </summary>
    public sealed class LodgingNightlyValueTests
    {
        [TestCase(LodgingType.Chalet, LodgingSize.Small, 2, 40.0)]
        [TestCase(LodgingType.Chalet, LodgingSize.Small, 3, 50.0)]
        [TestCase(LodgingType.Chalet, LodgingSize.Small, 4, 65.0)]
        [TestCase(LodgingType.Chalet, LodgingSize.Small, 5, 80.0)]
        [TestCase(LodgingType.Chalet, LodgingSize.Medium, 2, 55.0)]
        [TestCase(LodgingType.Chalet, LodgingSize.Medium, 5, 130.0)]
        [TestCase(LodgingType.Chalet, LodgingSize.Large, 2, 75.0)]
        [TestCase(LodgingType.Chalet, LodgingSize.Large, 3, 110.0)]
        [TestCase(LodgingType.Chalet, LodgingSize.Large, 4, 150.0)]
        [TestCase(LodgingType.Chalet, LodgingSize.Large, 5, 200.0)]
        [TestCase(LodgingType.Guesthouse, LodgingSize.Small, 1, 35.0)]
        [TestCase(LodgingType.Guesthouse, LodgingSize.Small, 2, 45.0)]
        [TestCase(LodgingType.Guesthouse, LodgingSize.Medium, 3, 70.0)]
        [TestCase(LodgingType.Guesthouse, LodgingSize.Large, 4, 110.0)]
        [TestCase(LodgingType.Hostel, LodgingSize.Small, 1, 35.0)]
        [TestCase(LodgingType.Hostel, LodgingSize.Small, 2, 45.0)]
        [TestCase(LodgingType.Hostel, LodgingSize.Large, 3, 60.0)]
        public void TheSpecTable(LodgingType type, LodgingSize size, int stars, double value) =>
            Assert.AreEqual(value, NightlyValue.PerGuest(type, size, stars), 1e-9);

        [Test]
        public void HotelAndApartmentTables()
        {
            Assert.AreEqual(55.0, NightlyValue.PerGuest(false, 3), 1e-9);
            Assert.AreEqual(150.0, NightlyValue.PerGuest(false, 5), 1e-9);
            Assert.AreEqual(75.0, NightlyValue.PerGuest(true, 3), 1e-9);
            Assert.AreEqual(180.0, NightlyValue.PerGuest(true, 5), 1e-9);
        }

        [Test]
        public void StarsOutsideTheTable_ClampToTheNearestStar()
        {
            Assert.AreEqual(40.0, NightlyValue.PerGuest(LodgingType.Chalet, LodgingSize.Small, 0), 1e-9);
            Assert.AreEqual(60.0, NightlyValue.PerGuest(LodgingType.Hostel, LodgingSize.Small, 5), 1e-9);
            Assert.AreEqual(180.0, NightlyValue.PerGuest(true, 9), 1e-9);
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
        public void ThreeStarHostel_And_BuiltOutSmallChalet()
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
            Assert.AreEqual(80.0, session.NightlyValueOf(chalet), 1e-9, "a built-out Small chalet");
            Assert.AreEqual(80, session.NightlyPriceOf(chalet), "the default price follows the stars");
        }

        [Test]
        public void NewSmallChalet_StartsAt40()
        {
            var session = OptionTestWorld.Session();
            var chalet = OptionTestWorld.Lodging(session, LodgingType.Chalet, LodgingSize.Small);
            Assert.AreEqual(40.0, session.NightlyValueOf(chalet), 1e-9);
            Assert.AreEqual(40, session.NightlyPriceOf(chalet));
        }

        [Test]
        public void TwoStarGuesthouse_PriceIsItsValue()
        {
            var session = OptionTestWorld.Session();
            var guesthouse = OptionTestWorld.Lodging(session, LodgingType.Guesthouse, LodgingSize.Small);
            new EnableOptionCommand(guesthouse, AccommodationOption.Sauna).Execute(session);
            new EnableOptionCommand(guesthouse, AccommodationOption.SkiRoom).Execute(session);
            Assert.AreEqual(2, session.StarsOf(guesthouse).Stars);
            Assert.AreEqual(45.0, session.NightlyValueOf(guesthouse), 1e-9);
            Assert.AreEqual(45, session.NightlyPriceOf(guesthouse));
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

        [Test]
        public void AValueEditedInTheFile_ReachesANewGame()
        {
            var edited = BalanceFile.Parse(BalanceFile.Merge(BalanceValidatorTests.ShippedDocument(),
                JObject.Parse(@"{ ""accommodation"": { ""nightlyValuePerGuest"": { ""chalet.small"": { ""2"": 45 }, ""hotel"": { ""3"": 85 } } } }")));
            var session = OptionTestWorld.Session(edited);
            var chalet = OptionTestWorld.Lodging(session, LodgingType.Chalet, LodgingSize.Small);
            Assert.AreEqual(45.0, session.NightlyValueOf(chalet), 1e-9);
            Assert.AreEqual(45, session.NightlyPriceOf(chalet));

            var hotel = OptionTestWorld.Hotel(session, HotelSize.Small, HotelVariant.Regular);
            new EnableOptionCommand(hotel, AccommodationOption.Sauna).Execute(session);
            new EnableOptionCommand(hotel, AccommodationOption.Bar).Execute(session);
            new EnableOptionCommand(hotel, AccommodationOption.Restaurant).Execute(session);
            Assert.AreEqual(3, session.StarsOf(hotel).Stars);
            Assert.AreEqual(85.0, session.NightlyValueOf(hotel), 1e-9);
        }
    }
}
