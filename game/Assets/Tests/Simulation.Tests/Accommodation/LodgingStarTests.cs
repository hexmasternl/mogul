using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Accommodation.Options;
using NUnit.Framework;

namespace Mogul.Tests.Accommodation
{
    /// <summary>
    /// accommodation-options spec "Star rating from options" (modified) and lodging-guests "Star range by type"
    /// (game-play-chalets-guesthouses-hostels task 5.2).
    /// </summary>
    public sealed class LodgingStarTests
    {
        [TestCase(0, 1)]
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 2)]
        [TestCase(4, 3)]
        public void HostelStars(int enabled, int stars) =>
            Assert.AreEqual(stars, StarRating.For(LodgingType.Hostel, enabled, 4).Stars);

        [TestCase(0, 2)]
        [TestCase(2, 3)]
        [TestCase(4, 5)]
        public void ChaletStars(int enabled, int stars) =>
            Assert.AreEqual(stars, StarRating.For(LodgingType.Chalet, enabled, 4).Stars);

        [TestCase(0, 1)]
        [TestCase(2, 2)]
        [TestCase(4, 4)]
        public void GuesthouseStars(int enabled, int stars) =>
            Assert.AreEqual(stars, StarRating.For(LodgingType.Guesthouse, enabled, 4).Stars);

        [TestCase(LodgingType.Chalet, 2, 5)]
        [TestCase(LodgingType.Guesthouse, 1, 4)]
        [TestCase(LodgingType.Hostel, 1, 3)]
        public void RangeByType(LodgingType type, int lowest, int top)
        {
            Assert.AreEqual(lowest, StarRating.LowestStar(type));
            Assert.AreEqual(top, StarRating.TopStar(type));
            Assert.AreEqual(top, StarRating.For(type, 4, 4).MaxStars);
        }

        [Test]
        public void TheOldRule_IsTheRangeRule()
        {
            for (var enabled = 0; enabled <= 8; enabled++)
            {
                Assert.AreEqual(StarRating.For(2, 5, enabled, 8).Stars, StarRating.For(true, enabled, 8).Stars);
                Assert.AreEqual(StarRating.For(1, 4, enabled / 2, 4).Stars, StarRating.For(false, enabled / 2, 4).Stars);
            }
        }

        [Test]
        public void HostelNextStar_CountsOptions()
        {
            var one = StarRating.For(LodgingType.Hostel, 1, 4);
            Assert.AreEqual(1, one.OptionsForNextStar, "2 of 4 gives the second star");
            var three = StarRating.For(LodgingType.Hostel, 3, 4);
            Assert.AreEqual(1, three.OptionsForNextStar);
            Assert.AreEqual(0, StarRating.For(LodgingType.Hostel, 4, 4).OptionsForNextStar, "no next star at the top");
        }

        [Test]
        public void HostelWithAllOptions_HasThreeStars()
        {
            var session = OptionTestWorld.Session();
            var hostel = OptionTestWorld.Lodging(session, LodgingType.Hostel, LodgingSize.Small);
            Assert.AreEqual(1, session.StarsOf(hostel).Stars);
            foreach (var option in session.OptionsOf(hostel))
            {
                new EnableOptionCommand(hostel, option).Execute(session);
            }

            Assert.AreEqual(3, session.StarsOf(hostel).Stars);
            Assert.AreEqual(3, session.StarsOf(hostel).MaxStars);
        }

        [Test]
        public void BareChalet_HasTwoStars()
        {
            var session = OptionTestWorld.Session();
            var chalet = OptionTestWorld.Lodging(session, LodgingType.Chalet, LodgingSize.Small);
            Assert.AreEqual(2, session.StarsOf(chalet).Stars);
            new EnableOptionCommand(chalet, AccommodationOption.Sauna).Execute(session);
            new EnableOptionCommand(chalet, AccommodationOption.HotTub).Execute(session);
            Assert.AreEqual(3, session.StarsOf(chalet).Stars, "recalculated at once");
        }
    }
}
