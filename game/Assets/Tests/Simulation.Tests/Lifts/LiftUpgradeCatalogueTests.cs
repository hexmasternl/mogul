using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>The upgrade catalogue (game-play-lift-upgrades task 1.1, specs/lift-upgrades "Upgrade catalogue").</summary>
    public sealed class LiftUpgradeCatalogueTests
    {
        private static string[] Ids(string typeId) => LiftUpgradeCatalogue.ForType(typeId).Select(u => u.Id).ToArray();

        [Test]
        public void UpgradesForATBar()
        {
            CollectionAssert.AreEqual(new[]
            {
                LiftUpgradeCatalogue.ExtraCarriersId, LiftUpgradeCatalogue.StrongerDriveId, LiftUpgradeCatalogue.HeavyDutySheavesId,
            }, Ids(TowLiftCatalogue.TBarId));
        }

        [Test]
        public void UpgradesForACableCar()
        {
            CollectionAssert.AreEqual(new[] { LiftUpgradeCatalogue.StrongerDriveId, LiftUpgradeCatalogue.HeavyDutySheavesId },
                Ids(CableCarCatalogue.CableCar100Id));
        }

        [Test]
        public void UpgradesForADetachable()
        {
            CollectionAssert.AreEquivalent(LiftUpgradeCatalogue.All.Select(u => u.Id).ToArray(), Ids(DetachableLiftCatalogue.SixId));
            Assert.AreEqual(5, LiftUpgradeCatalogue.All.Count);
        }

        [Test]
        public void TableValues_MatchTheSpec()
        {
            var extra = LiftUpgradeCatalogue.ExtraCarriers;
            Assert.AreEqual(0.15, extra.PriceShare, 1e-9);
            Assert.AreEqual(2, extra.WorkDays);
            Assert.AreEqual(0.8f, extra.SpacingFactor, 1e-6f);
            Assert.AreEqual(1.1, extra.RunningCostFactor, 1e-9);
            Assert.AreEqual("research.lifts.extra-carriers", extra.ResearchNodeId);

            var drive = LiftUpgradeCatalogue.StrongerDrive;
            Assert.AreEqual(0.20, drive.PriceShare, 1e-9);
            Assert.AreEqual(3, drive.WorkDays);
            Assert.AreEqual(1.15f, drive.MaxSpeedFactor, 1e-6f);
            Assert.AreEqual("research.operations.stronger-drive", drive.ResearchNodeId);

            var sheaves = LiftUpgradeCatalogue.HeavyDutySheaves;
            Assert.AreEqual(0.10, sheaves.PriceShare, 1e-9);
            Assert.AreEqual(1, sheaves.WorkDays);
            Assert.AreEqual(0.75, sheaves.WearFactor, 1e-9);
            Assert.AreEqual("research.operations.heavy-duty-sheaves", sheaves.ResearchNodeId);

            var covers = LiftUpgradeCatalogue.WeatherCovers;
            Assert.AreEqual(0.12, covers.PriceShare, 1e-9);
            Assert.AreEqual(2, covers.WorkDays);
            Assert.IsTrue(covers.FitsCovers);
            Assert.AreEqual("research.lifts.weather-covers", covers.ResearchNodeId);

            var seats = LiftUpgradeCatalogue.HeatedSeats;
            Assert.AreEqual(0.08, seats.PriceShare, 1e-9);
            Assert.AreEqual(2, seats.WorkDays);
            Assert.AreEqual(10f, seats.ComfortBonus);
            Assert.AreEqual(LiftUpgradeCatalogue.WeatherCoversId, seats.NeedsId);
            Assert.AreEqual("research.lifts.heated-seats", seats.ResearchNodeId);
        }

        [Test]
        public void FamilyOfEveryLiftType_IsKnown()
        {
            Assert.AreEqual(LiftFamily.Tow, LiftFamilyOf.Get(TowLiftCatalogue.ButtonId));
            Assert.AreEqual(LiftFamily.Detachable, LiftFamilyOf.Get(DetachableLiftCatalogue.QuadId));
            Assert.AreEqual(LiftFamily.Gondola, LiftFamilyOf.Get(Mogul.Simulation.Lifts.Gondola.GondolaLiftCatalogue.Gondola8Id));
            Assert.AreEqual(LiftFamily.CableCar, LiftFamilyOf.Get(CableCarCatalogue.CableCar80Id));
            Assert.AreEqual(LiftFamily.FixedGrip, LiftFamilyOf.Get(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.DoubleId));
        }
    }
}
