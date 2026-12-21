using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Setup;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Maintenance;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Setup
{
    /// <summary>
    /// Visitor demand and breakdown rate (game-play-new-game-setup 2.3): game-difficulty "Fewer visitors on Hard",
    /// visitor-arrivals "Easy demand", game-difficulty "Easy lifts" and lift-condition "Hard breakdown rate".
    /// </summary>
    public sealed class DifficultyDemandBreakdownTests
    {
        private static GameSetup Career(DifficultyPreset preset) => new GameSetup(GameMode.Career, DifficultyValues.FromPreset(preset));

        /// <summary>One January day's stay guests into an empty 2,000-bed hotel at reputation 50, with the demand factor.</summary>
        private static int Arrivals(float demand)
        {
            var (system, world) = VisitorSim.HotelWorld(capacity: 2000);
            world.Reputation = 50f;
            world.ParkingLotList.Clear();
            system.DemandFactor = demand;
            var day = VisitorSim.DayOf(2027, 1, 11);
            system.Step(world, VisitorSystem.At(day, 5.5), VisitorSystem.At(day, 6.5));
            return system.Registry.Count;
        }

        [Test]
        public void FewerVisitorsOnHard()
        {
            var normal = Arrivals(1f);
            var hard = Arrivals((float)DifficultyValues.FromPreset(DifficultyPreset.Hard).VisitorDemand);
            TestContext.WriteLine($"Normal {normal}, Hard {hard}");
            Assert.Greater(normal, 100, "enough arrivals to compare");
            Assert.AreEqual(0.85, hard / (double)normal, 0.06, "about 15 % fewer on Hard");
        }

        [Test]
        public void EasyDemand()
        {
            var normal = Arrivals(1f);
            var easy = Arrivals(1.2f);
            TestContext.WriteLine($"× 1 {normal}, × 1.2 {easy}");
            Assert.AreEqual(1.2, easy / (double)normal, 0.08, "about 20 % more with × 1.2");
        }

        [Test]
        public void TheSessionHandsItsDemandToTheVisitors()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            Assert.AreEqual(0.85f, GameSession.FromMap(field.Clone(), new MapCover(), setup: Career(DifficultyPreset.Hard)).Visitors.DemandFactor);
            Assert.AreEqual(1.2f, GameSession.FromMap(field.Clone(), new MapCover(), setup: Career(DifficultyPreset.Easy)).Visitors.DemandFactor);
            Assert.AreEqual(1f, GameSession.FromMap(field.Clone(), new MapCover()).Visitors.DemandFactor);
        }

        /// <summary>The share of 100,000 running hours with a breakdown, rolled every minute at the given rate.</summary>
        private static double HourlyRate(ConditionBand band, double rate)
        {
            const int hours = 100_000;
            var stream = new Random(MaintenanceState.BreakdownSeed);
            var broken = 0;
            for (var h = 0; h < hours; h++)
            {
                var broke = false;
                for (var m = 0; m < 60; m++)
                {
                    broke |= MaintenanceSystem.RollBreakdown(ref stream, band, rate);
                }

                broken += broke ? 1 : 0;
            }

            return broken / (double)hours;
        }

        [Test]
        public void EasyLifts()
        {
            var rate = DifficultyValues.FromPreset(DifficultyPreset.Easy).BreakdownRate;
            Assert.AreEqual(0.015, HourlyRate(ConditionBand.Worn, rate), 0.0015, "a Worn lift on Easy: about 1.5 % an hour");
        }

        [Test]
        public void HardBreakdownRate()
        {
            var rate = DifficultyValues.FromPreset(DifficultyPreset.Hard).BreakdownRate;
            Assert.AreEqual(1.5, rate);
            Assert.AreEqual(0.15, HourlyRate(ConditionBand.Poor, rate), 0.015, "a Poor lift at × 1.5: about 15 % an hour");
        }

        [Test]
        public void TheMaintenanceRollUsesTheGamesBreakdownRate()
        {
            // A rate that makes a Poor lift's per-minute chance 1: it breaks down on the first tick; on Normal it does not.
            var certain = new GameSetup(GameMode.Career, new DifficultyValues(DifficultyPreset.Custom,
                new[] { DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Hard },
                1.0, 1.0, 1.0, Mogul.Simulation.Weather.WeatherHarshness.Normal, 600.0));
            Assert.IsTrue(BreaksOnFirstTick(certain));
            Assert.IsFalse(BreaksOnFirstTick(null));
        }

        private static bool BreaksOnFirstTick(GameSetup setup)
        {
            var session = GameSession.FromMap(MaintenanceTestWorld.ValleyAndSlope(), new MapCover(), setup: setup);
            session.InPlayArea = _ => true;
            session.BalanceTaler = 50_000_000;
            session.Maintenance.WearScale = 0.0;
            var lift = MaintenanceTestWorld.Chair(session, new float2(300f, 400f));
            session.Maintenance.SetCondition(lift.Id, 40.0);
            var broke = false;
            session.Maintenance.LiftBrokeDown += _ => broke = true;
            session.Maintenance.Tick();
            return broke;
        }
    }
}
