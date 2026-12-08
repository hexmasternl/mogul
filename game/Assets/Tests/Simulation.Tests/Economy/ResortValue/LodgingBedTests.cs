using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Tests.Accommodation;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>lodging-guests "Beds count in their budget class" (game-play-chalets-guesthouses-hostels 6.3).</summary>
    public sealed class LodgingBedTests
    {
        [Test]
        public void BuildingALargeChalet_AddsTwelveLuxuriousBeds()
        {
            var session = OptionTestWorld.Session();
            var source = new ApartmentBedSource(session.Apartments, session.Lodging);
            var before = source.Beds();
            OptionTestWorld.Lodging(session, LodgingType.Chalet, LodgingSize.Large);
            var after = source.Beds();
            Assert.AreEqual(before.Luxurious + 12, after.Luxurious);
            Assert.AreEqual(before.Regular, after.Regular);
        }

        [Test]
        public void BuildingAMediumHostel_AddsFortyEightRegularBeds()
        {
            var session = OptionTestWorld.Session();
            var source = new ApartmentBedSource(session.Apartments, session.Lodging);
            var before = source.Beds();
            OptionTestWorld.Lodging(session, LodgingType.Hostel, LodgingSize.Medium);
            var after = source.Beds();
            Assert.AreEqual(before.Regular + 48, after.Regular);
            Assert.AreEqual(before.Luxurious, after.Luxurious);
        }

        [Test]
        public void GuesthouseBeds_AreRegular()
        {
            var session = OptionTestWorld.Session();
            OptionTestWorld.Lodging(session, LodgingType.Guesthouse, LodgingSize.Small);
            var beds = new ApartmentBedSource(session.Apartments, session.Lodging).Beds();
            Assert.AreEqual(12, beds.Regular);
            Assert.AreEqual(0, beds.Luxurious);
        }

        [Test]
        public void TheResortValue_CountsLodgingBeds()
        {
            var session = OptionTestWorld.Session();
            var before = session.ResortValue.Recompute();
            OptionTestWorld.Lodging(session, LodgingType.Hostel, LodgingSize.Medium);
            session.ResortValue.Recompute();
            var describe = session.ResortValue.Describe(ResortFactor.Accommodation);
            StringAssert.Contains("48 beds (48 regular, 0 luxurious)", describe);
            Assert.IsNotNull(before);
        }
    }
}
