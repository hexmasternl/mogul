using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The development spawn command (game-play-visitor-spawning 5.3).</summary>
    public sealed class VisitorSpawnTests : HudFixture
    {
        private static GameSession Session => SimulationRunner.Current.Session;

        /// <summary>
        /// Builds a parking lot connected to the road network (only those take day visitors, game-play-parking-roads-shuttle
        /// design D4): the spots nearest the valley road first, the entrance turned towards the road and joined to it by a
        /// free straight road. Null when the map has no such spot.
        /// </summary>
        public static BuiltParkingLot BuildLot(GameSession session)
        {
            var field = session.Field;
            var valley = session.Roads.Roads.First(r => r.Fixed).Points;
            var near = valley[valley.Count - 1];
            var spots = new System.Collections.Generic.List<float2>();
            for (var z = 60f; z < field.DepthMetres - 60f; z += 30f)
            {
                for (var x = 60f; x < field.WidthMetres - 60f; x += 30f)
                {
                    var at = new float2(x, z);
                    if (math.distance(at, near) < 600f)
                    {
                        spots.Add(at);
                    }
                }
            }

            var tries = 0;
            foreach (var at in spots.OrderBy(p => math.distance(p, near)))
            {
                if (!session.Roads.Nearest(at, out var road, out _, out _, true))
                {
                    continue;
                }

                // The entrance is the lot's local +y edge: face it towards the nearest road.
                var yaw = new[] { 0f, 90f, 180f, 270f }.OrderByDescending(y =>
                    math.dot(ServiceBuildingPlacement.ToWorld(at, y, new float2(0f, 1f)) - at, road - at)).First();
                if (!session.CheckParkingLot(at, yaw).IsValid)
                {
                    continue;
                }

                var built = new BuildParkingLotCommand(at, yaw).Execute(session);
                if (built.Built && session.TryConnectLotForFree(built.Lot))
                {
                    return built.Lot;
                }

                if (++tries >= 40)
                {
                    break;
                }
            }

            return null;
        }

        [UnityTest]
        public IEnumerator SpawnCommand_AddsAStayGroupInAHotel_AndADayGroupAtALot_On2November()
        {
            yield return NewGame();
            var session = Session;
            session.Calendar.Set(VisitorSystem.At(VisitorSystem.DayOf(session.Calendar.GameSeconds) + 1, 10.0));
            var date = GameCalendar.LocalDateTimeAt(session.Calendar.GameSeconds);
            Assert.AreEqual((11, 2), (date.Month, date.Day), "2 November");
            var lot = BuildLot(session);
            if (lot == null)
            {
                Assert.Inconclusive("no parking lot spot on this map");
            }

            var hotel = session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, lot.Entrance + new float2(0f, 60f));
            Assert.AreEqual(0, session.Visitors.Registry.Count, "no visitors before the season");

            Click(GameUi.HudDebug.Toggle);
            yield return null;
            Assert.IsNotNull(GameUi.HudDebug.SpawnVisitors, "the debug panel has the spawn command");
            Click(GameUi.HudDebug.SpawnVisitors);
            yield return null;

            var groups = session.Visitors.Registry.Groups.ToList();
            var stay = groups.Single(g => g.Kind == VisitorKind.StayGuest);
            Assert.AreEqual(VisitorHomeKind.Hotel, stay.HomeKind);
            Assert.AreEqual(hotel.Id, stay.HomeId);
            Assert.IsTrue(stay.HasArrived, "they arrive at once");
            var day = groups.Single(g => g.Kind == VisitorKind.DayVisitor);
            Assert.AreEqual(VisitorHomeKind.ParkingLot, day.HomeKind);
            Assert.AreEqual(lot.Id, day.HomeId);
            // game-play-guest-amenities (breaking): passes are bought at a pass office or lift window, not on arrival.
            Assert.AreEqual(0, session.Visitors.Income.LiftPassToday, "no passes paid on arrival");
        }
    }
}
