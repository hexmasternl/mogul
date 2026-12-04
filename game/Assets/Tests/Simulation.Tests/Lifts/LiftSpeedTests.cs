using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Structures;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>lift-speed-control spec (tasks 3.1 and 3.2).</summary>
    public sealed class LiftSpeedTests
    {
        private static Mogul.Simulation.Session.GameSession Session()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0;
            return session;
        }

        [Test]
        public void MinusOnAQuadAtFive_SetsFourAndAHalf()
        {
            var session = Session();
            var quad = MaintenanceTestWorld.Detachable(session, new float2(800f, 400f));
            quad.SetTargetSpeed(5.0f);

            var result = new SetLiftSpeedCommand(quad.Id, quad.State.TargetSpeed - SetLiftSpeedCommand.Step).Execute(session);

            Assert.AreEqual(LiftSpeedChangeKind.Set, result.Kind);
            Assert.AreEqual(4.5f, quad.State.TargetSpeed);
            Assert.AreEqual(4.5f, result.Speed);
        }

        [Test]
        public void SevenOnAnEight_IsClampedToItsMaximum()
        {
            var session = Session();
            var eight = session.Lifts.AddDetachableLift(DetachableCablePath.Build(
                new DetachableLiftLine(DetachableLiftCatalogue.EightId, new float2(800f, 400f), new float2(800f, 1200f),
                    new[] { new ChairTower(270f, 12), new ChairTower(540f, 12) }), session.Field));
            eight.SetTargetSpeed(3.0f);

            Assert.AreEqual(5.0f, new SetLiftSpeedCommand(eight.Id, 7.0f).Execute(session).Speed);
            Assert.AreEqual(5.0f, eight.State.TargetSpeed);
            Assert.AreEqual(1.0f, new SetLiftSpeedCommand(eight.Id, 0.2f).Execute(session).Speed, "and to 1.0 at the bottom");
            Assert.AreEqual(3.5f, new SetLiftSpeedCommand(eight.Id, 3.4f).Execute(session).Speed, "snapped to 0.5 m/s");
        }

        [Test]
        public void TBar_IsRefused()
        {
            var session = Session();
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            var speed = tbar.State.TargetSpeed;

            Assert.AreEqual(LiftSpeedChangeKind.NotDetachable, new SetLiftSpeedCommand(tbar.Id, 1.5f).Execute(session).Kind);
            Assert.AreEqual(speed, tbar.State.TargetSpeed);
            Assert.AreEqual(LiftSpeedChangeKind.NotFound, new SetLiftSpeedCommand(999, 1.5f).Execute(session).Kind);
        }

        [Test]
        public void QuadAtHalfSpeed_CostsEightyPercent()
        {
            Assert.AreEqual(80.0, 100 * LiftSpeedFactors.RunningCost(2.5f, 5.0f), 1e-9, "Tl 100/h at 2.5 of 5.0 m/s is Tl 80/h");
            Assert.AreEqual(1.0, LiftSpeedFactors.RunningCost(5.0f, 5.0f), 1e-9);

            var session = Session();
            var quad = MaintenanceTestWorld.Detachable(session, new float2(800f, 400f));
            Assert.IsTrue(session.Prices.TryGetLift(quad.Type.Id, out var price));
            quad.SetTargetSpeed(5.0f);
            var full = session.RunningCostPerHourTaler();
            Assert.AreEqual(price.RunningPerHourTaler, session.RunningCostPerHourTaler(new StructureRef(StructureKind.Lift, quad.Id)), 1e-9,
                "at the maximum the type's running cost");

            new SetLiftSpeedCommand(quad.Id, 2.5f).Execute(session);

            Assert.AreEqual(price.RunningPerHourTaler * 0.8, session.RunningCostPerHourTaler(new StructureRef(StructureKind.Lift, quad.Id)), 1e-9);
            Assert.AreEqual(full - price.RunningPerHourTaler * 0.2, session.RunningCostPerHourTaler(), 1e-9);
        }

        [Test]
        public void QuadAtHalfSpeed_WearsNinetyTwoAndAHalfPercent()
        {
            var session = Session();
            var slow = MaintenanceTestWorld.Detachable(session, new float2(800f, 400f));
            var fast = MaintenanceTestWorld.Detachable(session, new float2(1200f, 400f));
            fast.SetTargetSpeed(5.0f);
            new SetLiftSpeedCommand(slow.Id, 2.5f).Execute(session);
            for (var i = 0; i < 60; i++)
            {
                session.Maintenance.Tick();
            }

            var slowLoss = 100.0 - session.Maintenance.ConditionOf(slow.Id).Percent;
            var fastLoss = 100.0 - session.Maintenance.ConditionOf(fast.Id).Percent;
            Assert.AreEqual(1.2, fastLoss, 1e-9, "the type's wear at the maximum");
            Assert.AreEqual(0.925, slowLoss / fastLoss, 1e-9);
        }
    }
}
