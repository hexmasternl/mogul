using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Simulation.Accommodation.Hotels;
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

        /// <summary>Builds a parking lot on the first valid spot of the map; null when the map has none.</summary>
        public static BuiltParkingLot BuildLot(GameSession session)
        {
            var field = session.Field;
            for (var z = 60f; z < field.DepthMetres - 60f; z += 30f)
            {
                for (var x = 60f; x < field.WidthMetres - 60f; x += 30f)
                {
                    var at = new float2(x, z);
                    if (session.CheckParkingLot(at, 0f).IsValid)
                    {
                        var built = new BuildParkingLotCommand(at, 0f).Execute(session);
                        if (built.Built)
                        {
                            return built.Lot;
                        }
                    }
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
