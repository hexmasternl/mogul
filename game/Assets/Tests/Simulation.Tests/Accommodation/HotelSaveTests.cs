using System.Linq;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>Hotel layouts and rotation in saves, format 47 (game-play-hotel-build-tool task 2.2, design D6).</summary>
    public sealed class HotelSaveTests
    {
        private static GameSession RoundTrip(SaveSnapshot snapshot)
        {
            var restored = HotelTestWorld.Session();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(snapshot)));
            return restored;
        }

        [Test]
        public void SaveLoadSave_IsIdentical_AndKeepsTheLayout()
        {
            var session = HotelTestWorld.Session();
            var layout = HotelTestWorld.Layout(HotelSize.Large, HotelVariant.Regular, HotelShape.Angled, 2, 5);
            var built = new BuildHotelCommand(layout, HotelTestWorld.At, 45f).Execute(session);
            Assert.IsTrue(built.Built, built.Placement.Issue.ToString());

            var first = SaveFormat.ToJson(session.Capture());
            var restored = RoundTrip(session.Capture());
            var hotel = restored.Hotels.All.Single();
            Assert.AreEqual(layout, hotel.Layout);
            Assert.AreEqual(45f, hotel.YawDegrees);
            Assert.AreEqual(HotelTestWorld.At, hotel.Position.Value);
            Assert.AreEqual(built.Hotel.Rooms, hotel.Rooms);
            Assert.AreEqual(built.Hotel.FloorAltitude, hotel.FloorAltitude);
            Assert.AreEqual(session.Hotels.Footprints.Count, restored.Hotels.Footprints.Count, "the footprint is restored for occupancy");
            Assert.AreEqual(first, SaveFormat.ToJson(restored.Capture()), "save, load and save again give identical content");
        }

        [Test]
        public void OldRecord_LoadsStraight_WithDerivedSections_AndKeepsItsRooms()
        {
            var snapshot = HotelTestWorld.Session().Capture();
            snapshot.Hotels.Add(new HotelSnapshot
            {
                Id = 1, DesignId = HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), Rooms = 42,
                Position = new Vec2 { X = 300f, Y = 300f },
            });

            var hotel = RoundTrip(snapshot).Hotels.All.Single();
            Assert.AreEqual(HotelShape.Straight, hotel.Shape);
            Assert.AreEqual(1, hotel.LeftSections);
            Assert.AreEqual(1, hotel.RightSections);
            Assert.AreEqual(0f, hotel.YawDegrees);
            Assert.AreEqual(42, hotel.Rooms);
        }

        [Test]
        public void OldRecord_WithAnOddRoomCount_KeepsItsRooms_AndDrawsTheNearestSmallerLayout()
        {
            var snapshot = HotelTestWorld.Session().Capture();
            snapshot.Hotels.Add(new HotelSnapshot { Id = 3, DesignId = HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), Rooms = 40 });

            var hotel = RoundTrip(snapshot).Hotels.All.Single();
            Assert.AreEqual(40, hotel.Rooms);
            Assert.AreEqual(1, hotel.LeftSections + hotel.RightSections, "30 rooms is the largest layout under 40");
            Assert.AreEqual(1, hotel.RightSections, "the extra section goes on the right");
        }
    }
}
