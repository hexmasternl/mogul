using System.Linq;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Tests.Saving;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Demolition.DemolitionTestWorld;

namespace Mogul.Tests.Demolition
{
    /// <summary>Saving build values, removal states, freed ids and moved buildings in format 39 (game-play-demolish-move-structures 8.1).</summary>
    public sealed class DemolitionSaveTests
    {
        private static GameSession RoundTripFlat(GameSession session)
        {
            var restored = Create();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())));
            return restored;
        }

        private static GameSession RoundTripRich(SaveSnapshot snapshot) =>
            GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(snapshot)), SaveTestWorld.BaseField(), SaveTestWorld.Cover());

        [Test]
        public void BuildValues_AreSaved_AndSaveLoadSaveIsIdentical()
        {
            var session = Create();
            var lot = BuildParkingLot(session);
            var garage = BuildGarage(session);
            var lotRef = new StructureRef(StructureKind.ParkingLot, lot.Id);
            var garageRef = new StructureRef(StructureKind.ServiceBuilding, garage.Id);
            Assume.That(session.BuildValues.Of(lotRef), Is.Not.Null, "the lot recorded its build value");

            var first = SaveFormat.ToJson(session.Capture());
            var restored = RoundTripFlat(session);

            Assert.AreEqual(session.BuildValues.Of(lotRef), restored.BuildValues.Of(lotRef));
            Assert.AreEqual(session.BuildValues.Of(garageRef), restored.BuildValues.Of(garageRef));
            Assert.AreEqual(session.BuildValues.Count, restored.BuildValues.Count);
            Assert.AreEqual(first, SaveFormat.ToJson(restored.Capture()), "save, load and save again give identical content");
        }

        // structure-demolition "Older save": no build values, the price-list fallback.
        [Test]
        public void OlderSave_WithoutBuildValues_UsesThePriceListFallback()
        {
            var session = Create();
            // A sports shop, not a garage: the maintenance garage has no price-list line, so its fallback is Tl 0.
            var shop = new Mogul.Simulation.Services.Retail.BuildRetailCommand(Mogul.Simulation.Services.Retail.RetailCatalogue.All.First().Id, new float2(100f, 500f), 0f)
                .Execute(session);
            Assert.IsTrue(shop.Built, shop.Placement.Issue.ToString());
            var shopRef = new StructureRef(StructureKind.Retail, shop.Building.Id);
            var snapshot = session.Capture();
            snapshot.Demolition = null;

            var restored = Create();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(snapshot)));

            Assert.AreEqual(0, restored.BuildValues.Count);
            Assert.IsFalse(restored.BuildValues.Of(shopRef).HasValue);
            Assert.Greater(restored.BuildValueOf(shopRef), 0L, "the price list gives a value");
            Assert.AreEqual(restored.BuildValueOf(shopRef), restored.QuoteDemolition(shopRef).BuildValueTaler);
            Assert.AreEqual(0, restored.ClosingSlopes.Count);
        }

        // structure-demolition "Demolition is saved": freed ids are not reused after a load.
        [Test]
        public void FreedIds_AreNotReused_AfterALoad()
        {
            var session = Create();
            BuildGarage(session);
            var second = BuildGarage(session, SecondGarageSpot);
            var bar = AddBar(session);
            var lot = BuildParkingLot(session);
            Assert.AreEqual(DemolitionOutcome.Removed, session.Demolish(new StructureRef(StructureKind.ServiceBuilding, second.Id)));
            Assert.AreEqual(DemolitionOutcome.Removed, session.Demolish(new StructureRef(StructureKind.Venue, bar.Id)));
            Assert.AreEqual(DemolitionOutcome.Removed, session.Demolish(new StructureRef(StructureKind.ParkingLot, lot.Id)));

            var restored = RoundTripFlat(session);

            Assert.Greater(BuildGarage(restored, SecondGarageSpot).Id, second.Id, "the garage id stays used");
            Assert.Greater(AddBar(restored).Id, bar.Id, "the bar id stays used");
            Assert.Greater(BuildParkingLot(restored).Id, lot.Id, "the lot id stays used");
        }

        // building-relocation "Round trip": a moved bar stands at its new spot after a load.
        [Test]
        public void RoundTrip_MovedBar_StandsAtItsNewSpot()
        {
            var session = Create();
            var bar = AddBar(session);
            var barRef = new StructureRef(StructureKind.Venue, bar.Id);
            var to = new float2(200f, 120f);
            Assert.IsTrue(session.Move(barRef, to, 90f).IsOk);
            Assert.IsTrue(session.TryGetSpot(barRef, out var centre, out var yaw, out _));

            // The first load grants the research behind a bar that already stands (village dining), so compare from there on.
            var restored = RoundTripFlat(session);

            Assert.IsTrue(restored.TryGetSpot(barRef, out var loadedCentre, out var loadedYaw, out _));
            Assert.AreEqual(centre.x, loadedCentre.x, 0.01f);
            Assert.AreEqual(centre.y, loadedCentre.y, 0.01f);
            Assert.AreEqual(yaw, loadedYaw, 0.01f);
            Assert.AreEqual(to.x, loadedCentre.x, 0.01f);
            var first = SaveFormat.ToJson(restored.Capture());
            Assert.AreEqual(first, SaveFormat.ToJson(RoundTripFlat(restored).Capture()), "save, load and save again give identical content");
        }

        // structure-demolition "Save while emptying": a chairlift with riders, saved and loaded, finishes emptying and goes.
        [Test]
        public void SaveWhileEmptying_ChairliftRidersFinish_ThenItIsGone()
        {
            var probe = SaveTestWorld.Rich(out _, out _, steps: 1);
            var liftId = probe.Lifts.DetachableLifts[0].Id;
            var session = LiftDemolitionTests.Busy(liftId);
            Assume.That(session.RidersOn(liftId), Is.GreaterThanOrEqualTo(1), "riders on the line");
            Assert.AreEqual(DemolitionOutcome.Emptying, session.Demolish(new StructureRef(StructureKind.Lift, liftId)));

            var snapshot = session.Capture();
            var restored = RoundTripRich(snapshot);

            Assert.IsTrue(restored.IsLiftDemolishing(liftId), "still emptying after the load");
            Assert.AreEqual(0, LiftDemolitionTests.Queued(restored, liftId), "its queue stays closed");
            Assert.Greater(restored.RidersOn(liftId), 0, "the riders are still on it");
            var steps = 0;
            while (restored.Lifts.TypeIdOf(liftId) != null && steps++ < 20000)
            {
                Assert.AreEqual(0, LiftDemolitionTests.Queued(restored, liftId), "nobody queues");
                restored.Step();
            }

            Assert.IsNull(restored.Lifts.TypeIdOf(liftId), "the lift is gone once its riders are off");
            Assert.AreEqual(0, restored.RidersOn(liftId));
            Assert.IsFalse(restored.LiftWorks.HasWorks(liftId));
        }

        // A slope emptying for demolition is saved, stays closed after the load and goes once nobody skis it.
        [Test]
        public void SlopeEmptying_IsSaved_AndGoesAfterTheLoad()
        {
            var session = Hill();
            var lift = BuildTBar(session);
            var slope = BuildSlopeBeside(session, lift.Id);
            var snapshot = session.Capture();
            Assert.IsNotNull(snapshot.Demolition);
            snapshot.Demolition.ClosingSlopes.Add(slope.Id);
            Assert.AreEqual(snapshot.Demolition.ClosingSlopes.Single(), slope.Id);

            var restored = Hill();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(snapshot)));

            Assert.IsTrue(restored.IsSlopeClosing(slope.Id), "still closing after the load");
            for (var i = 0; i < 10 && restored.SlopeNetwork.FindSlope(slope.Id) != null; i++)
            {
                restored.Step();
            }

            Assert.IsNull(restored.SlopeNetwork.FindSlope(slope.Id), "nobody skis it, so it goes");
            Assert.IsFalse(restored.IsSlopeClosing(slope.Id));
        }
    }
}
