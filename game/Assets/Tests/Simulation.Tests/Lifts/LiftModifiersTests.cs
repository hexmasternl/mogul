using Mogul.Simulation.Lifts;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>The factors of every upgrade combination (game-play-lift-upgrades task 1.2, design §1).</summary>
    public sealed class LiftModifiersTests
    {
        private static LiftModifiers Of(params string[] ids) => LiftModifiers.Of(ids);

        [Test]
        public void NoUpgrades_ChangeNothing()
        {
            foreach (var m in new[] { LiftModifiers.None, default, Of() })
            {
                Assert.AreEqual(1f, m.SpacingFactor);
                Assert.AreEqual(1f, m.MaxSpeedFactor);
                Assert.AreEqual(1.0, m.WearFactor);
                Assert.AreEqual(0f, m.ComfortBonus);
                Assert.AreEqual(1.0, m.RunningCostFactor);
                Assert.IsFalse(m.Covers);
                Assert.AreEqual(3.0f, m.MaxSpeed(3.0f));
                Assert.AreEqual(20f, m.Spacing(20f));
            }
        }

        [Test]
        public void ExtraCarriers_SpacingAndRunningCost()
        {
            var m = Of(LiftUpgradeCatalogue.ExtraCarriersId);
            Assert.AreEqual(16f, m.Spacing(20f), 1e-4f);
            Assert.AreEqual(1.1, m.RunningCostFactor, 1e-9);
            Assert.AreEqual(1f, m.MaxSpeedFactor);
        }

        [Test]
        public void StrongerDrive_RoundsUpToATenth()
        {
            var m = Of(LiftUpgradeCatalogue.StrongerDriveId);
            Assert.AreEqual(3.5f, m.MaxSpeed(3.0f), 1e-5f, "T-bar 3.0 × 1.15 = 3.45 → 3.5");
            Assert.AreEqual(2.9f, m.MaxSpeed(2.5f), 1e-5f, "Button lift 2.5 × 1.15 = 2.875 → 2.9");
            Assert.AreEqual(6.9f, m.MaxSpeed(6.0f), 1e-5f, "gondola 6.0 × 1.15 = 6.9 exactly");
            Assert.AreEqual(13.8f, m.MaxSpeed(12.0f), 1e-5f, "cable car 12 × 1.15 = 13.8");
            Assert.AreEqual(5.8f, m.MaxSpeed(5.0f), 1e-5f, "detachable 5.0 × 1.15 = 5.75 → 5.8");
        }

        [Test]
        public void ExtraCarriersAndStrongerDrive_RunningCostsMultiply()
        {
            var m = Of(LiftUpgradeCatalogue.ExtraCarriersId, LiftUpgradeCatalogue.StrongerDriveId);
            Assert.AreEqual(1.21, m.RunningCostFactor, 1e-9);
            Assert.AreEqual(0.8f, m.SpacingFactor, 1e-6f);
            Assert.AreEqual(1.15f, m.MaxSpeedFactor, 1e-6f);
        }

        [Test]
        public void Sheaves_OnlyWear()
        {
            var m = Of(LiftUpgradeCatalogue.HeavyDutySheavesId);
            Assert.AreEqual(0.75, m.WearFactor, 1e-9);
            Assert.AreEqual(1.0, m.RunningCostFactor);
            Assert.AreEqual(1f, m.SpacingFactor);
        }

        [Test]
        public void CoversAndHeatedSeats_ComfortCappedAt100()
        {
            var m = Of(LiftUpgradeCatalogue.WeatherCoversId, LiftUpgradeCatalogue.HeatedSeatsId);
            Assert.IsTrue(m.Covers);
            Assert.AreEqual(10f, m.ComfortBonus);
            Assert.AreEqual(90f, m.Comfort(80f));
            Assert.AreEqual(100f, m.Comfort(95f));
        }

        [Test]
        public void AllFive_Combine()
        {
            var m = Of(LiftUpgradeCatalogue.ExtraCarriersId, LiftUpgradeCatalogue.StrongerDriveId, LiftUpgradeCatalogue.HeavyDutySheavesId,
                LiftUpgradeCatalogue.WeatherCoversId, LiftUpgradeCatalogue.HeatedSeatsId);
            Assert.AreEqual(0.8f, m.SpacingFactor, 1e-6f);
            Assert.AreEqual(1.15f, m.MaxSpeedFactor, 1e-6f);
            Assert.AreEqual(0.75, m.WearFactor, 1e-9);
            Assert.AreEqual(10f, m.ComfortBonus);
            Assert.AreEqual(1.21, m.RunningCostFactor, 1e-9);
            Assert.IsTrue(m.Covers);
        }

        [Test]
        public void KeepShare_FullSpeedFollowsTheMaximum()
        {
            Assert.AreEqual(3.5f, LiftModifiers.KeepShare(3.0f, 0.5f, 3.0f, 3.5f), 1e-5f);
            Assert.AreEqual(2.0f, LiftModifiers.KeepShare(1.75f, 0.5f, 3.0f, 3.5f), 1e-5f, "half the range stays half the range");
        }

        [Test]
        public void LiftUpgrades_PerLift()
        {
            var session = Mogul.Tests.Maintenance.MaintenanceTestWorld.Session();
            Assert.AreEqual(LiftModifiers.None, session.LiftUpgrades.ModifiersOf(7));
            Assert.IsEmpty(session.LiftUpgrades.FittedOn(7));
        }
    }
}
