using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>The session sources for beds, seats and pistes (game-visitor-park-evaluation tasks 3.1–3.2).</summary>
    public sealed class SessionSourceTests
    {
        [Test]
        public void A_built_regular_hotel_adds_two_regular_beds_per_room()
        {
            var session = ResortValueServiceTests.NewSession();
            var source = new SessionBedSource(session.Apartments, session.Lodging, session.Hotels);
            var before = source.Beds();

            session.AddHotel("hotel.small.regular", 20);

            var after = source.Beds();
            Assert.That(after.Regular, Is.EqualTo(before.Regular + 40));
            Assert.That(after.Luxurious, Is.EqualTo(before.Luxurious));
        }

        [Test]
        public void A_built_luxurious_hotel_adds_two_luxurious_beds_per_room()
        {
            var session = ResortValueServiceTests.NewSession();
            var source = new SessionBedSource(session.Apartments, session.Lodging, session.Hotels);

            session.AddHotel("hotel.medium.luxurious", 15);

            Assert.That(source.Beds().Luxurious, Is.EqualTo(30));
            Assert.That(source.Beds().Regular, Is.Zero);
        }
    }
}
