using Mogul.Simulation.Economy;
using NUnit.Framework;

namespace Mogul.Tests.Demolition
{
    /// <summary>The resale share, lift condition and lift fee (game-play-demolish-move-structures task 2.1).</summary>
    public sealed class ResaleValueTests
    {
        private const long Month = 30L * 24 * 3600;
        private const long Year = ResaleValue.GameYearSeconds;

        [Test]
        public void NewHotel_RefundsHalf() => Assert.AreEqual(2_000_000, ResaleValue.Refund(4_000_000, 3 * Month));

        [Test]
        public void TwoYearsOld_RefundsThirtyPercent() => Assert.AreEqual(1_200_000, ResaleValue.Refund(4_000_000, 2 * Year + 3 * Month));

        [Test]
        public void Floor_IsTenPercent() => Assert.AreEqual(8_000, ResaleValue.Refund(80_000, 6 * Year));

        [Test]
        public void WornLift_RefundFollowsCondition() => Assert.AreEqual(25_000, ResaleValue.Refund(100_000, 6 * Month, 0.5));

        [Test]
        public void LiftAmounts_MatchTheConfirmationScenario()
        {
            Assert.AreEqual(240_000, ResaleValue.Refund(600_000, 8 * Month, 0.8));
            Assert.AreEqual(30_000, ResaleValue.LiftFee(600_000));
        }

        [Test]
        public void MinimumFee_IsFiveThousand() => Assert.AreEqual(5_000, ResaleValue.LiftFee(80_000));

        [Test]
        public void NoAge_CountsAsNew_AndANegativeAgeToo()
        {
            Assert.AreEqual(0.5, ResaleValue.Share(0));
            Assert.AreEqual(0.5, ResaleValue.Share(-5));
        }

        [Test]
        public void MovePrice_IsAQuarterOfTheBuildValue() => Assert.AreEqual(1_000_000, ResaleValue.MovePrice(4_000_000));
    }
}
