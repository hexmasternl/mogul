using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>lift-upgrades spec "Upgrades change the lift's figures" (game-play-lift-upgrades design §2).</summary>
    public sealed class LiftUpgradeEffectTests
    {
        [Test]
        public void ExtraCarriers_OnATBar_SpacingSixteen_CapacityUpAQuarter()
        {
            var session = MaintenanceTestWorld.Session();
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 800f);
            Assert.AreEqual(20f, lift.Type.NominalSpacing);
            Assert.AreEqual(3.0f, lift.MaxSpeed, 1e-5f);
            var carriersBefore = lift.Ring.Count;
            var capacityBefore = lift.Capacity;
            var rebuilt = -1;
            session.LiftRebuilt += id => rebuilt = id;

            Assert.IsTrue(session.DebugFitUpgrade(lift.Id, LiftUpgradeCatalogue.ExtraCarriersId));

            Assert.AreEqual(16.0, lift.CarrierSpacing, 0.2, "spacing 16 m (spread evenly over the loop)");
            Assert.Greater(lift.Ring.Count, carriersBefore, "the extra hangers are on the cable");
            Assert.AreEqual(1.25, lift.Capacity / capacityBefore, 0.02, "capacity is a quarter higher");
            Assert.AreEqual(lift.Id, rebuilt, "views are told to draw the new carriers");
        }

        [Test]
        public void StrongerDrive_OnATBar_MaxSpeedThreeAndAHalf_ShorterRide()
        {
            var session = MaintenanceTestWorld.Session();
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            lift.SetTargetSpeed(lift.MaxSpeed);
            var rideBefore = lift.RideTimeSeconds;

            Assert.IsTrue(session.DebugFitUpgrade(lift.Id, LiftUpgradeCatalogue.StrongerDriveId));
            lift.SetTargetSpeed(100f);

            Assert.AreEqual(3.5f, lift.MaxSpeed, 1e-5f);
            Assert.AreEqual(3.5f, lift.State.TargetSpeed, 1e-5f, "the speed is clamped to the new maximum");
            Assert.Less(lift.RideTimeSeconds, rideBefore);
        }

        [Test]
        public void HeavyDutySheaves_AndResearch_Multiply()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0.0;
            session.DebugInvent("research.operations.lift-maintenance");
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            Assert.IsTrue(session.DebugFitUpgrade(lift.Id, LiftUpgradeCatalogue.HeavyDutySheavesId));

            for (var i = 0; i < 600; i++)
            {
                session.Maintenance.Tick(); // one game minute each: 10 game hours
            }

            Assert.AreEqual(96.625, session.Maintenance.ConditionOf(lift.Id).Percent, 1e-6);
        }

        [Test]
        public void HeatedSeats_OnACoveredDetachableEight_ComfortNinety()
        {
            var session = MaintenanceTestWorld.Session();
            var lift = MaintenanceTestWorld.Detachable(session, new float2(800f, 400f), 800f, DetachableLiftCatalogue.EightId);
            Assert.IsTrue(session.DebugFitUpgrade(lift.Id, LiftUpgradeCatalogue.WeatherCoversId));
            Assert.IsTrue(lift.HasCovers);
            Assert.AreEqual(80f, lift.Comfort, 1e-5f);

            Assert.IsTrue(session.DebugFitUpgrade(lift.Id, LiftUpgradeCatalogue.HeatedSeatsId));

            Assert.AreEqual(90f, lift.Comfort, 1e-5f);
        }

        [Test]
        public void RunningCost_GrowsWithExtraCarriers()
        {
            var session = MaintenanceTestWorld.Session();
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            lift.Stop();
            var others = session.RunningCostPerHourTaler();
            lift.Start();
            var liftCost = session.RunningCostPerHourTaler() - others;
            Assert.Greater(liftCost, 0.0);

            Assert.IsTrue(session.DebugFitUpgrade(lift.Id, LiftUpgradeCatalogue.ExtraCarriersId));

            Assert.AreEqual(others + liftCost * 1.1, session.RunningCostPerHourTaler(), 1e-6);
        }
    }
}
