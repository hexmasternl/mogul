using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>A flat field with helpers that put up a hotel or apartment for the option tests.</summary>
    public static class OptionTestWorld
    {
        public static GameSession Session(Mogul.Simulation.Economy.BalanceParameters balance = null) =>
            GameSession.FromMap(ApartmentPlacementTests.Field((x, z) => 1500f, 121), new MapCover(), balance);

        public static StructureRef Hotel(GameSession session, HotelSize size, HotelVariant variant, int rooms = 18) =>
            new StructureRef(StructureKind.Hotel, session.AddHotel(HotelCatalogue.IdOf(size, variant), rooms).Id);

        public static StructureRef Apartment(GameSession session, ApartmentVariant variant = ApartmentVariant.Regular,
            ApartmentSize size = ApartmentSize.Small)
        {
            session.DebugInvent("research.hospitality.luxury-apartments"); // the Luxurious apartments need research (game-research-tree)
            var result = new BuildApartmentCommand(ApartmentCatalogue.IdOf(size, variant), new float2(60f, 60f), 0f).Execute(session);
            Assert.IsTrue(result.Built, "the apartment is built: " + result.Placement.Issue + " " + result.Affordability);
            return new StructureRef(StructureKind.Apartment, result.Apartment.Id);
        }

        /// <summary>Builds a lodging building of <paramref name="type"/> and <paramref name="size"/> on the flat field.</summary>
        public static StructureRef Lodging(GameSession session, LodgingType type, LodgingSize size = LodgingSize.Medium, float x = 60f)
        {
            var result = new BuildLodgingCommand(LodgingCatalogue.IdOf(type, size), new float2(x, 60f), 0f).Execute(session);
            Assert.IsTrue(result.Built, "the lodging is built: " + result.Placement.Issue + " " + result.Affordability);
            return new StructureRef(StructureKind.Lodging, result.Lodging.Id);
        }
    }
}
