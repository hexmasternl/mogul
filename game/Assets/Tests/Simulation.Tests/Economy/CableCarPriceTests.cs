using System;
using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Structures;
using Mogul.Tests.Lifts;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>Cable car prices, running cost and wear (cable car task 3.3, design §8).</summary>
    public sealed class CableCarPriceTests
    {
        /// <summary>Game steps in one calendar hour (as RunningCostTests).</summary>
        private const int StepsPerDayHour = 2_400;

        [Test]
        public void Prices_AreTheDesignsStartingValues_AboveTheGondolas()
        {
            var list = DefaultPrices.List;
            Assert.AreEqual(new LiftPrice(4_500_000, 4_000, 600), list.Lift(CableCarCatalogue.CableCar80Id));
            Assert.AreEqual(new LiftPrice(5_200_000, 4_400, 700), list.Lift(CableCarCatalogue.CableCar100Id));
            Assert.AreEqual(new LiftPrice(6_500_000, 5_000, 900), list.Lift(CableCarCatalogue.CableCar150Id));
            Assert.Greater(list.Lift(CableCarCatalogue.CableCar80Id).StationTaler, list.Lift(GondolaLiftCatalogue.Gondola10Id).StationTaler);
        }

        [Test]
        public void A2500mCableCar100_CostsTwoStationsPlusTheLinePlusTrees()
        {
            var quote = new CostCalculator(DefaultPrices.List).QuoteLine(CableCarCatalogue.CableCar100Id, 2500f, 12, 2);
            Assert.AreEqual(2 * 5_200_000 + 2500L * 4_400 + 12L * DefaultPrices.List.PerTreeTaler, quote.RawTotalTaler);
            Assert.AreEqual(21_402_000L, quote.TotalTaler, "Tl 21,401,800 before rounding");
            Assert.Greater(quote.TotalTaler, new CostCalculator(DefaultPrices.List).QuoteLine(DetachableLiftCatalogue.EightId, 3000f, 0, 2).TotalTaler,
                "more than the longest detachable Eight");
        }

        [Test]
        public void RunningCost_IsBookedEachGameHourWhileRunning()
        {
            var session = CableCarBuildTests.Session();
            var car = CableCarBuildTests.Build(session).CableCar;
            LiftHoursOperationTests.InsideLiftHours(session);
            Assert.AreEqual(700, session.RunningCostPerHourTaler(new StructureRef(StructureKind.Lift, car.Id)), 1e-9);
            var afterBuild = session.Ledger.BalanceTaler;
            for (var i = 0; i < StepsPerDayHour; i++)
            {
                session.Step();
            }

            Assert.AreEqual(afterBuild - 700, session.Ledger.BalanceTaler, "one game hour at full speed");
            car.SetRunning(false);
            var stopped = session.Ledger.BalanceTaler;
            for (var i = 0; i < StepsPerDayHour; i++)
            {
                session.Step();
            }

            Assert.AreEqual(stopped, session.Ledger.BalanceTaler, "a stopped cable car costs nothing");
        }

        [Test]
        public void Wear_IsOnePercentPerRunningHour_AndMaintenanceKnowsTheCableCar()
        {
            Assert.AreEqual(1.0, LiftWearTable.WearPerHour(LiftKind.CableCar));
            Assert.Less(LiftWearTable.WearPerHour(LiftKind.CableCar), LiftWearTable.WearPerHour(LiftKind.Detachable));
            Assert.Greater(LiftWearTable.WearPerHour(LiftKind.CableCar), LiftWearTable.WearPerHour(LiftKind.FixedGripChair));
            var session = CableCarBuildTests.Session();
            var car = CableCarBuildTests.Build(session).CableCar;
            var lift = new MaintainedLift(car);
            Assert.AreEqual(LiftKind.CableCar, lift.Kind);
            Assert.IsTrue(lift.IsDriveOn);
            lift.Stop();
            Assert.IsFalse(car.State.Running);
            lift.Start();
            Assert.IsTrue(car.State.Running);
        }
    }
}
