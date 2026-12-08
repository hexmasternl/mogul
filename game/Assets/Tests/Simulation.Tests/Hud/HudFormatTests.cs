using Mogul.UI.Hud;
using NUnit.Framework;

namespace Mogul.Tests
{
    /// <summary>The HUD's number formats (spec game-hud, game-player-hud task 1.2).</summary>
    public sealed class HudFormatTests
    {
        private const string M = HudFormat.Minus;

        // Money pill shows the balance.
        [TestCase(1_000_000L, "Tl 1,000,000")]
        [TestCase(2_000_000L, "Tl 2,000,000")] // the starting balance of a new game
        [TestCase(123_456_789L, "Tl 123.5 M")]
        [TestCase(99_999_999L, "Tl 99,999,999")]
        [TestCase(100_000_000L, "Tl 100.0 M")]
        [TestCase(0L, "Tl 0")]
        [TestCase(999L, "Tl 999")]
        [TestCase(12_480L, "Tl 12,480")]
        [TestCase(100_050_000L, "Tl 100.1 M")] // midpoint away from zero
        public void Taler(long balance, string expected) => Assert.AreEqual(expected, HudFormat.Taler(balance));

        // Negative balance is marked.
        [Test]
        public void Overdraft() => Assert.AreEqual(M + "Tl 3,200", HudFormat.Taler(-3_200));

        [Test]
        public void LargeOverdraftIsShortenedToo() => Assert.AreEqual(M + "Tl 123.5 M", HudFormat.Taler(-123_456_789));

        [Test]
        public void ExtremeBalancesDoNotOverflow()
        {
            Assert.AreEqual(M + "Tl 9,223,372,036,854.8 M", HudFormat.Taler(long.MinValue));
            Assert.AreEqual("Tl 9,223,372,036,854.8 M", HudFormat.Taler(long.MaxValue));
        }

        // Weather pill: winter day, bare valley.
        [Test]
        public void WinterDay()
        {
            Assert.AreEqual(M + "4 °C", HudFormat.Temperature(-4.3f));
            Assert.AreEqual("114 cm", HudFormat.SnowDepth(114.4f));
            Assert.AreEqual("64 cm", HudFormat.SnowDepth(63.6f));
        }

        [Test]
        public void BareValley() => Assert.AreEqual("0 cm", HudFormat.SnowDepth(0f));

        [Test]
        public void SnowDepthIsNeverNegative() => Assert.AreEqual("0 cm", HudFormat.SnowDepth(-3f));

        [TestCase(-4.5f, M + "5 °C")]
        [TestCase(4.5f, "5 °C")]
        [TestCase(-0.4f, "0 °C")] // no "−0"
        [TestCase(0f, "0 °C")]
        [TestCase(12.49f, "12 °C")]
        public void Temperature(float celsius, string expected) => Assert.AreEqual(expected, HudFormat.Temperature(celsius));

        [Test]
        public void NegativeZeroShowsNoMinus() => Assert.AreEqual("0 °C", HudFormat.Temperature(-0f));

        // Visitors pill: busy morning, night.
        [TestCase(1_240, "1,240")]
        [TestCase(380, "380")]
        [TestCase(0, "0")]
        [TestCase(1_234_567, "1,234,567")]
        public void Count(int count, string expected) => Assert.AreEqual(expected, HudFormat.Count(count));

        [Test]
        public void UsesTheRealMinusSign() => Assert.AreEqual('\u2212', HudFormat.Minus[0]);

        [TestCase(0d, "Day 1, 00:00")]
        [TestCase(8 * 3600d + 5 * 60 + 59, "Day 1, 08:05")]
        [TestCase(2 * 86400d + 14 * 3600, "Day 3, 14:00")]
        public void GameTime(double seconds, string expected) => Assert.AreEqual(expected, HudFormat.GameTime(seconds));

        // Time pill (game-hud-time-of-day task 4.3).
        [TestCase(System.DayOfWeek.Sunday, 1, 11, 8, 0, "Sun 1 Nov · 08:00")]
        [TestCase(System.DayOfWeek.Wednesday, 9, 12, 14, 37, "Wed 9 Dec · 14:37")]
        [TestCase(System.DayOfWeek.Wednesday, 30, 9, 23, 59, "Wed 30 Sep · 23:59")]
        [TestCase(System.DayOfWeek.Saturday, 1, 1, 0, 5, "Sat 1 Jan · 00:05")]
        public void DateTime(System.DayOfWeek weekday, int day, int month, int hour, int minute, string expected) =>
            Assert.AreEqual(expected, HudFormat.DateTime(weekday, day, month, hour, minute));

        [Test]
        public void DateTime_OfANewGame_IsSunday1November0800()
        {
            var clock = new Mogul.Simulation.Time.GameCalendar();
            Assert.AreEqual("Sun 1 Nov · 08:00", HudFormat.DateTime(clock.Weekday, clock.Day, clock.Month, clock.Hour, clock.Minute));
        }
    }
}
