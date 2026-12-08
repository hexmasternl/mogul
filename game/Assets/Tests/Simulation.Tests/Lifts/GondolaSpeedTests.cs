using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Structures;
using Mogul.Tests.Maintenance;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>Gondola speed control through the shared speed interface (gondola task 5.3, specs/lift-speed-control).</summary>
    public sealed class GondolaSpeedTests
    {
        private static Mogul.Simulation.Session.GameSession Session()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0;
            return session;
        }

        [Test]
        public void BothFamilies_AreSpeedControlled()
        {
            var session = Session();
            var quad = MaintenanceTestWorld.Detachable(session, new float2(800f, 400f));
            var gondola = GondolaMaintenanceTests.Gondola(session, new float2(1600f, 400f));
            var tbar = MaintenanceTestWorld.Tow(session, Mogul.Simulation.Lifts.Tow.TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);

            Assert.AreSame(quad, session.Lifts.FindSpeedControlled(quad.Id));
            Assert.AreSame(gondola, session.Lifts.FindSpeedControlled(gondola.Id));
            Assert.IsNull(session.Lifts.FindSpeedControlled(tbar.Id));
            Assert.AreEqual(6.0f, gondola.TargetSpeed, "a new gondola starts at its maximum");
        }

        [Test]
        public void PlusOnAGondola8AtFiveAndAHalf_SetsSixAndDisablesPlus()
        {
            var session = Session();
            var gondola = GondolaMaintenanceTests.Gondola(session, new float2(800f, 400f));
            gondola.SetTargetSpeed(5.5f);
            var panel = new LiftDetailsContent(() => session, gondola.Id);
            panel.Refresh();
            Assert.IsNotNull(panel.FasterButton, "a gondola has − / +");
            Assert.IsTrue(panel.FasterButton.enabledSelf);

            var result = new SetLiftSpeedCommand(gondola.Id, gondola.TargetSpeed + SetLiftSpeedCommand.Step).Execute(session);
            panel.Refresh();

            Assert.AreEqual(LiftSpeedChangeKind.Set, result.Kind);
            Assert.AreEqual(6.0f, gondola.State.TargetSpeed);
            Assert.IsFalse(panel.FasterButton.enabledSelf, "+ is disabled at 6.0 m/s");
            Assert.IsTrue(panel.SlowerButton.enabledSelf);
            Assert.AreEqual(6.0f, new SetLiftSpeedCommand(gondola.Id, 7.0f).Execute(session).Speed, "clamped to the maximum");
            Assert.AreEqual(1.0f, new SetLiftSpeedCommand(gondola.Id, 0.2f).Execute(session).Speed, "and to 1.0");
        }

        [Test]
        public void Gondola10AtThree_CostsEightyPercentAndCarriesFifteenHundred()
        {
            Assert.AreEqual(240.0, 300 * LiftSpeedFactors.RunningCost(3.0f, 6.0f), 1e-9, "Tl 300/h at 3.0 of 6.0 m/s is Tl 240/h");
            var type = GondolaLiftCatalogue.Get(GondolaLiftCatalogue.Gondola10Id);
            Assert.AreEqual(1500f, GondolaLiftFigures.Capacity(type, 3.0f, type.NominalSpacing), 1e-3f);

            var session = Session();
            var gondola = GondolaMaintenanceTests.Gondola(session, new float2(800f, 400f), 1200f, GondolaLiftCatalogue.Gondola10Id);
            Assert.IsTrue(session.Prices.TryGetLift(gondola.Type.Id, out var price));
            var lift = new StructureRef(StructureKind.Lift, gondola.Id);
            Assert.AreEqual(price.RunningPerHourTaler, session.RunningCostPerHourTaler(lift), 1e-9);

            new SetLiftSpeedCommand(gondola.Id, 3.0f).Execute(session);

            Assert.AreEqual(price.RunningPerHourTaler * 0.8, session.RunningCostPerHourTaler(lift), 1e-9);
            Assert.AreEqual(1500f, gondola.Capacity, 1500f * 0.02f, "1,500 p/h at 3.0 m/s, within the even cabin spacing");
            Assert.AreEqual(0.85 + 0.15 * 0.5, LiftSpeedFactors.Wear(gondola), 1e-9);
        }
    }
}
