using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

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

        [Test]
        public void Built_venues_give_seats_and_mountain_seats()
        {
            var session = ResortValueServiceTests.NewSession();
            var source = new SessionSeatSource(session.Venues);
            Assert.That(source.Seats().Seats, Is.Zero);

            session.AddVenue("venue.restaurant.regular");
            session.AddVenue("venue.restaurant.alpine-hut");

            var seats = source.Seats();
            var hut = VenueCatalogue.Get("venue.restaurant.alpine-hut");
            var regular = VenueCatalogue.Get("venue.restaurant.regular");
            Assert.That(seats.Seats, Is.EqualTo(regular.IndoorPlaces + regular.TerracePlaces + hut.IndoorPlaces + hut.TerracePlaces));
            Assert.That(seats.MountainSeats, Is.EqualTo(hut.IndoorPlaces + hut.TerracePlaces));
            Assert.That(seats.MountainSeats, Is.EqualTo(100));
        }

        [Test]
        public void Every_built_slope_is_one_open_piste_with_its_length_and_colour()
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            var source = new SessionPisteSource(session.SlopeNetwork);
            Assert.That(source.Pistes, Is.Empty);

            var built = session.BuildSlope(new SlopeRequest(new float2(600f, 1000f), 60f, new float2(600f, 400f), 60f));
            Assert.That(built.Built, Is.True);

            var pistes = source.Pistes;
            Assert.That(pistes.Count, Is.EqualTo(1));
            Assert.That(pistes[0].LengthM, Is.EqualTo(built.Slope.Length));
            Assert.That(pistes[0].Colour, Is.EqualTo(built.Slope.Colour));
            Assert.That(pistes[0].Open, Is.True);
            Assert.That(pistes[0].Groomed, Is.True);
            Assert.That(pistes[0].LengthM, Is.GreaterThan(500f));
        }
    }
}
