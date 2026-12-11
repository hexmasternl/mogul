using System.Linq;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Grooming;
using Mogul.Tests.Services;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Demolition
{
    /// <summary>Sessions and structures for the game-play-demolish-move-structures tests.</summary>
    public static class DemolitionTestWorld
    {
        public static readonly float2 LotSpot = new float2(420f, 200f);
        public static readonly float2 GarageSpot = new float2(450f, 450f);
        public static readonly float2 SecondGarageSpot = new float2(200f, 450f);
        public static readonly float2 BarSpot = new float2(150f, 300f);

        /// <summary>A flat 600 m map without trees, in play, with Tl 50,000,000 and the clock on 15 December 2026 at 10:00.</summary>
        public static GameSession Create()
        {
            var session = GameSession.FromMap(ServiceBuildingPlacementTests.Field((x, z) => 1200f), new MapCover());
            session.InPlayArea = _ => true;
            session.Calendar.Set(GroomingTestWorld.At(12, 15, 10));
            session.BalanceTaler = 50_000_000;
            return session;
        }

        /// <summary>A 1,200 m map rising 10° along +Z, with Tl 50,000,000, for lifts and slopes.</summary>
        public static GameSession Hill()
        {
            var session = GroomingTestWorld.Session(GroomingTestWorld.At(12, 15, 10), 10f);
            session.BalanceTaler = 50_000_000;
            return session;
        }

        /// <summary>A T-bar up the hill at map x <paramref name="x"/>, from z 200 to z 500.</summary>
        public static TowLift BuildTBar(GameSession session, float x = 300f)
        {
            var tow = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, new float2(x, 200f), new float2(x, 500f)).Execute(session);
            Assert.IsTrue(tow.Built, "the T-bar is built: " + string.Join(", ", tow.Plan.Issues));
            return tow.Lift;
        }

        /// <summary>A slope from lift <paramref name="liftId"/>'s top back to its base, 25 m beside the line, its zones holding both lift ends.</summary>
        public static Slope BuildSlopeBeside(GameSession session, int liftId)
        {
            var ends = session.LiftEnds().First(e => e.LiftId == liftId);
            var side = new float2(25f, 0f);
            var result = session.BuildSlope(new SlopeRequest(ends.Exit + side, 80f, ends.Entrance + side, 80f, null, 20f));
            Assert.That(result.Built, Is.True, string.Join(", ", result.Estimate.Plan.Issues.Select(i => i.Text)) + " " + result.Paid.Kind);
            return result.Slope;
        }

        public static BuiltParkingLot BuildParkingLot(GameSession session) => BuildParkingLot(session, out _);

        public static BuiltParkingLot BuildParkingLot(GameSession session, out Quote quote, float2? at = null)
        {
            var result = new BuildParkingLotCommand(at ?? LotSpot, 0f).Execute(session);
            Assert.IsTrue(result.Built, "the lot is built: " + result.Placement.Issue + " " + result.Affordability.Kind);
            quote = result.Quote;
            return result.Lot;
        }

        public static BuiltHotel AddHotel(GameSession session, int rooms = 10, float2? at = null) =>
            session.AddHotel(HotelCatalogue.All.First().Id, rooms, at ?? new float2(150f, 150f));

        public static BuiltVenue AddBar(GameSession session, float2? at = null) =>
            session.AddVenue(VenueCatalogue.All.First().Id, at ?? BarSpot);

        /// <summary>Steps the session until <paramref name="seconds"/> of game time have passed.</summary>
        public static void RunGameSeconds(GameSession session, long seconds)
        {
            var until = session.Calendar.GameSeconds + seconds;
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
            }
        }

        public static BuiltServiceBuilding BuildGarage(GameSession session, float2? at = null)
        {
            var result = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, at ?? GarageSpot, 0f).Execute(session);
            Assert.IsTrue(result.Built, "the garage is built: " + result.Placement.Issue);
            return result.Building;
        }
    }
}
