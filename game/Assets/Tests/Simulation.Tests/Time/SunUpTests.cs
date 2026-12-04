using Mogul.Simulation.Time;
using NUnit.Framework;

namespace Mogul.Tests.Time
{
    /// <summary><see cref="IGameClockView.IsSunUp"/> from the sun model (game-hud-time-of-day task 2.2).</summary>
    public sealed class SunUpTests
    {
        [TestCase(2026, 11, 1, 20, 0, false)]
        [TestCase(2026, 11, 1, 12, 0, true)]
        [TestCase(2026, 11, 1, 17, 0, true)]
        [TestCase(2026, 12, 21, 17, 0, false)]
        [TestCase(2026, 12, 21, 8, 0, false)]
        [TestCase(2027, 3, 28, 19, 45, true)]
        public void IsSunUp_FollowsTheSun(int year, int month, int day, int hour, int minute, bool up)
        {
            IGameClockView clock = GameCalendarTests.AtLocal(year, month, day, hour, minute);

            Assert.AreEqual(up, clock.IsSunUp);
        }
    }
}
