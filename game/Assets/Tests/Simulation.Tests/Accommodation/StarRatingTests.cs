using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Options;
using NUnit.Framework;

namespace Mogul.Tests.Accommodation
{
    /// <summary>accommodation-options spec "Star rating from options", "Stars update at once", "Stars set the nightly value" (task 2.3).</summary>
    public sealed class StarRatingTests
    {
        [TestCase(0, 1)]
        [TestCase(2, 2)]
        [TestCase(4, 4)]
        public void RegularHotel_StarsFromEnabledOptions(int enabled, int stars) =>
            Assert.AreEqual(stars, StarRating.For(false, enabled, 4).Stars);

        [TestCase(7, 4)]
        [TestCase(8, 5)]
        [TestCase(0, 2)]
        public void LuxuriousHotel_StarsFromEnabledOptions(int enabled, int stars) =>
            Assert.AreEqual(stars, StarRating.For(true, enabled, 8).Stars);

        [Test]
        public void RegularHotelWithOneOption_NeedsOneMoreForTwoStars()
        {
            var rating = StarRating.For(false, 1, 4);
            Assert.AreEqual(1, rating.Stars);
            Assert.AreEqual(1, rating.OptionsForNextStar);
            Assert.AreEqual(0, StarRating.For(false, 4, 4).OptionsForNextStar, "no next star at the top");
        }

        [Test]
        public void SessionStars_FollowTheOptionCommands()
        {
            var session = OptionTestWorld.Session();
            var hotel = OptionTestWorld.Hotel(session, HotelSize.Small, HotelVariant.Regular);
            new EnableOptionCommand(hotel, AccommodationOption.Sauna).Execute(session);
            Assert.AreEqual(1, session.StarsOf(hotel).Stars);
            new EnableOptionCommand(hotel, AccommodationOption.Bar).Execute(session);
            Assert.AreEqual(2, session.StarsOf(hotel).Stars, "recalculated at once");
        }

        [Test]
        public void ApartmentFromTwoToThreeStars_HasAHigherNightlyValue()
        {
            var session = OptionTestWorld.Session();
            var apartment = OptionTestWorld.Apartment(session, ApartmentVariant.Luxurious);
            Assert.AreEqual(2, session.StarsOf(apartment).Stars);
            var before = session.NightlyValueOf(apartment);
            new EnableOptionCommand(apartment, AccommodationOption.SkiRoom).Execute(session);
            new EnableOptionCommand(apartment, AccommodationOption.Laundry).Execute(session);
            Assert.AreEqual(3, session.StarsOf(apartment).Stars);
            Assert.Greater(session.NightlyValueOf(apartment), before);
            Assert.AreEqual(170 / 4.0, NightlyValue.PerGuest(false, 3), 1e-9);
            Assert.AreEqual(450 / 2.0, NightlyValue.PerGuest(true, 5), 1e-9);
        }
    }
}
