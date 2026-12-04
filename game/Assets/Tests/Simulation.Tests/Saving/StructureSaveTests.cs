using System.IO;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>Format 8: build dates, hotels, venues, options and the set lift speed survive a save (task 4.1).</summary>
    public sealed class StructureSaveTests
    {
        private static GameSession SaveAndLoad(GameSession session)
        {
            var snapshot = session.Capture();
            SaveTestWorld.AddPresentation(snapshot);
            var file = SaveFormat.Encode(SaveTestWorld.Header(session), snapshot, SaveFormat.Deflate);
            var (_, decoded) = SaveFormat.Decode(file);
            return GameSession.Restore(decoded, MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
        }

        [Test]
        public void HotelWithSaunaAndBar_KeepsItsStarsAndRunningCost()
        {
            var session = MaintenanceTestWorld.Session();
            var hotel = new StructureRef(StructureKind.Hotel, session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18).Id);
            new EnableOptionCommand(hotel, AccommodationOption.Sauna).Execute(session);
            new EnableOptionCommand(hotel, AccommodationOption.Bar).Execute(session);
            var stars = session.StarsOf(hotel).Stars;
            var cost = session.RunningCostPerHourTaler(hotel);

            var restored = SaveAndLoad(session);

            var options = restored.AccommodationOptions.Of(hotel);
            Assert.AreEqual(HotelAddOn.Sauna | HotelAddOn.Bar, options.HotelAddOns);
            Assert.AreEqual(60_000, options.PaidTaler(AccommodationOption.Sauna), "the paid price, for the refund");
            Assert.AreEqual(stars, restored.StarsOf(hotel).Stars);
            Assert.AreEqual(cost, restored.RunningCostPerHourTaler(hotel), 1e-9);
            Assert.AreEqual(18, restored.Hotels.Find(hotel.Id).Rooms);
            Assert.AreEqual(session.BuildDates.Of(hotel), restored.BuildDates.Of(hotel));
        }

        [Test]
        public void EightAtThreeAndAHalf_KeepsItsSpeed_AndBuildDatesSurvive()
        {
            var session = MaintenanceTestWorld.Session();
            session.Calendar.Set(Mogul.Tests.Structures.StructureFactsTests.At(2026, 12, 3));
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            var eight = session.Lifts.AddDetachableLift(DetachableCablePath.Build(
                new DetachableLiftLine(DetachableLiftCatalogue.EightId, new float2(800f, 400f), new float2(800f, 1200f),
                    new[] { new ChairTower(270f, 12), new ChairTower(540f, 12) }), session.Field));
            new SetLiftSpeedCommand(eight.Id, 3.5f).Execute(session);
            var venue = session.AddVenue("venue.bar.village-pub");

            var restored = SaveAndLoad(session);

            Assert.AreEqual(3.5f, restored.Lifts.FindDetachableLift(eight.Id).State.TargetSpeed);
            var tbarRef = new StructureRef(StructureKind.Lift, tbar.Id);
            Assert.AreEqual(session.BuildDates.Of(tbarRef), restored.BuildDates.Of(tbarRef));
            Assert.AreEqual("Village pub", restored.Facts.For(new StructureRef(StructureKind.Venue, venue.Id)).Name);
        }

        [Test]
        public void TheVersion7Fixture_LoadsWithoutBuildDatesOrOptions()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v7.mgl")));
            Assert.AreEqual(7, header.FormatVersion);

            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());

            var lift = new StructureRef(StructureKind.Lift, session.Lifts.TowLifts[0].Id);
            Assert.IsNull(session.BuildDates.Of(lift), "shown as \"Before records\"");
            Assert.AreEqual(0, session.BuildDates.Count);
            Assert.AreEqual(0, session.Hotels.Count);
            Assert.AreEqual(0, session.AccommodationOptions.Sorted().Count);
            var detachable = session.Lifts.DetachableLifts[0];
            Assert.AreEqual(detachable.Type.MaxSpeed, detachable.State.TargetSpeed, "an older save runs at the maximum speed");
            Assert.IsNull(session.Maintenance.ConditionOf(lift.Id).LastServicedAt);
        }
    }
}
