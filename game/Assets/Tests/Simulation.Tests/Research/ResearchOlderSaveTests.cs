using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Maintenance;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Research
{
    /// <summary>Saves from before research get research data (game-research-tree task 3.1, design §8).</summary>
    public sealed class ResearchOlderSaveTests
    {
        /// <summary>Writes <paramref name="session"/> as a format-14 body (no research) and reads it back through the migrations.</summary>
        private static SaveSnapshot AsFormat14(GameSession session)
        {
            var body = JObject.Parse(SaveFormat.ToJson(session.Capture()));
            body.Remove("Research");
            body = Migrations.Run(body, 14);
            return body.ToObject<SaveSnapshot>(JsonSerializer.Create(SaveFormat.Settings));
        }

        [Test]
        public void OldSave_WithADetachableSixAndAButtonLift_RunsBoth_AndTheSixCountsAsInvented()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = GameSession.FromMap(field.Clone(), new MapCover());
            session.InPlayArea = _ => true;
            var button = new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, new float2(400f, 400f), new float2(400f, 700f)).Execute(session);
            Assert.IsTrue(button.Built, string.Join(", ", button.Plan.Issues));
            var six = session.Lifts.AddDetachableLift(DetachableCablePath.Build(new DetachableLiftLine(DetachableLiftCatalogue.SixId,
                new float2(900f, 400f), new float2(900f, 1200f), new[] { new Mogul.Simulation.Lifts.Chair.ChairTower(400f, 12) }), session.Field));

            var snapshot = AsFormat14(session);
            Assert.IsNull(snapshot.Research, "the migration marks research as missing");
            var loaded = GameSession.Restore(snapshot, field, new MapCover());

            Assert.AreEqual(1, loaded.Lifts.TowLifts.Count);
            Assert.AreEqual(1, loaded.Lifts.DetachableLifts.Count);
            Assert.AreEqual(LiftStatus.Running, loaded.Maintenance.ConditionOf(button.Lift.Id).Status);
            Assert.AreEqual(LiftStatus.Running, loaded.Maintenance.ConditionOf(six.Id).Status);
            Assert.IsTrue(loaded.Research.IsInvented("research.lifts.detachable-six"));
            Assert.IsTrue(loaded.IsUnlocked(DetachableLiftCatalogue.SixId), "the Detachable Six can be built again");
            Assert.IsNull(loaded.Research.ActiveId);
            Assert.AreEqual(0, loaded.Research.Queue.Count);
            Assert.AreEqual(Mogul.Simulation.Research.ResearchBudget.None, loaded.Research.Budget);
        }

        [Test]
        public void OldSave_WithOnlyButtonLiftsAndRegularApartments_KeepsTheTripleAndHotelsLocked()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = GameSession.FromMap(field.Clone(), new MapCover());
            session.InPlayArea = _ => true;
            Assert.IsTrue(new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, new float2(400f, 400f), new float2(400f, 700f)).Execute(session).Built);
            Assert.IsTrue(new BuildApartmentCommand(ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular), new float2(600f, 150f), 0f).Execute(session).Built);

            var loaded = GameSession.Restore(AsFormat14(session), field, new MapCover());
            Assert.AreEqual(0, loaded.Research.Invented.Count);
            Assert.IsTrue(loaded.IsUnlocked(TowLiftCatalogue.TBarId), "a start lift");
            Assert.IsFalse(loaded.IsUnlocked(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.TripleId));
            Assert.IsFalse(loaded.IsUnlocked(Mogul.Simulation.Lifts.Gondola.GondolaLiftCatalogue.Gondola8Id));
            Assert.IsTrue(HotelCatalogue.All.All(h => !loaded.IsUnlocked(h.Id)));
        }

        [Test]
        public void CurrentSave_IsNotGivenBuiltItems()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = GameSession.FromMap(field.Clone(), new MapCover());
            session.InPlayArea = _ => true;
            session.Lifts.AddDetachableLift(DetachableCablePath.Build(new DetachableLiftLine(DetachableLiftCatalogue.SixId,
                new float2(900f, 400f), new float2(900f, 1200f), new[] { new Mogul.Simulation.Lifts.Chair.ChairTower(400f, 12) }), session.Field));
            var loaded = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), field, new MapCover());
            Assert.IsFalse(loaded.Research.IsInvented("research.lifts.detachable-six"), "a format-15 save keeps its own research");
        }
    }
}
