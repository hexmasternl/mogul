using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Viewing;
using Mogul.Tests.Saving;
using NUnit.Framework;

namespace Mogul.Tests.Demolition
{
    /// <summary>Slopes and parking lots as structure kinds (game-play-demolish-move-structures task 1.1).</summary>
    public sealed class StructureIdentityTests
    {
        [Test]
        public void SlopeAndParkingLot_AreStructureAndSelectionKinds_AppendedAfterTheOlderKinds()
        {
            Assert.Greater((int)StructureKind.Slope, (int)StructureKind.ParkingLot);
            Assert.Greater((int)StructureKind.ParkingLot, (int)StructureKind.Amenity);
            Assert.IsTrue(System.Enum.IsDefined(typeof(SelectionKind), SelectionKind.Slope));
            Assert.IsTrue(System.Enum.IsDefined(typeof(SelectionKind), SelectionKind.ParkingLot));
        }

        [Test]
        public void StructureRefs_OrderByKindThenId_IncludingSlopesAndParkingLots()
        {
            var refs = new[]
            {
                new StructureRef(StructureKind.Slope, 2), new StructureRef(StructureKind.ParkingLot, 3), new StructureRef(StructureKind.Lift, 9),
                new StructureRef(StructureKind.Slope, 1), new StructureRef(StructureKind.ParkingLot, 1),
            }.ToList();
            refs.Sort();
            CollectionAssert.AreEqual(new[]
            {
                new StructureRef(StructureKind.Lift, 9), new StructureRef(StructureKind.ParkingLot, 1), new StructureRef(StructureKind.ParkingLot, 3),
                new StructureRef(StructureKind.Slope, 1), new StructureRef(StructureKind.Slope, 2),
            }, refs);
            Assert.AreEqual(new StructureRef(StructureKind.Slope, 4), new StructureRef(StructureKind.Slope, 4));
            Assert.AreNotEqual(new StructureRef(StructureKind.Slope, 4), new StructureRef(StructureKind.ParkingLot, 4));
        }

        [Test]
        public void BuildDateBook_KeepsSlopeAndParkingLotDates_ThroughASaveRoundTrip()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover, steps: 5);
            session.BuildDates.Record(new StructureRef(StructureKind.Slope, 7), 1234);
            session.BuildDates.Record(new StructureRef(StructureKind.ParkingLot, 3), 5678);

            var restored = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);

            Assert.AreEqual(1234, restored.BuildDates.Of(new StructureRef(StructureKind.Slope, 7)));
            Assert.AreEqual(5678, restored.BuildDates.Of(new StructureRef(StructureKind.ParkingLot, 3)));
        }

        [Test]
        public void BuildingAParkingLot_RecordsItsBuildDate()
        {
            var session = DemolitionTestWorld.Create();
            var lot = DemolitionTestWorld.BuildParkingLot(session);

            Assert.AreEqual(session.Calendar.GameSeconds, session.BuildDates.Of(new StructureRef(StructureKind.ParkingLot, lot.Id)));
        }
    }
}
