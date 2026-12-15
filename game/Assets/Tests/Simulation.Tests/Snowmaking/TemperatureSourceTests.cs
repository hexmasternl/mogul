using Mogul.Simulation.Snowmaking;
using Mogul.Simulation.Weather;
using NUnit.Framework;

namespace Mogul.Tests.Snowmaking
{
    /// <summary>The placeholder and weather temperature sources (game-play-snowmaking task 1.1, design §3).</summary>
    public sealed class TemperatureSourceTests
    {
        [Test]
        public void WetBulbFourHundredMetresAboveTheVillageIsMinusSevenPointSix()
        {
            var source = new PlaceholderTemperatureSource(1200f);

            Assert.That(source.VillageAirC(0), Is.EqualTo(-4f));
            Assert.That(source.WetBulbAt(1600f, 0), Is.EqualTo(-7.6f).Within(1e-4f));
        }

        [Test]
        public void SettingTheVillageTemperatureChangesTheWetBulb()
        {
            var source = new PlaceholderTemperatureSource(1200f);
            source.VillageC = -10f;

            Assert.That(source.WetBulbAt(1600f, 0), Is.EqualTo(-13.6f).Within(1e-4f));
            Assert.That(source.WetBulbAt(1200f, 0), Is.EqualTo(-11f).Within(1e-4f));
        }

        [Test]
        public void WeatherSourceFollowsTheWeatherAndTheDebugOverride()
        {
            var weather = new WeatherService(42);
            var source = new WeatherTemperatureSource(() => weather);
            var at = 10 * Mogul.Simulation.Time.GameCalendar.SecondsPerDay + 3 * 3600L;
            var air = weather.At(Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(at), 1800f).AirC;

            Assert.That(source.AirAt(1800f, at), Is.EqualTo(air));
            Assert.That(source.WetBulbAt(1800f, at), Is.EqualTo(air - 1f).Within(1e-4f));

            source.VillageOverrideC = -6f;
            Assert.That(source.VillageAirC(at), Is.EqualTo(-6f).Within(1e-4f));
            Assert.That(source.AirAt(1800f, at), Is.EqualTo(WeatherPhysics.Lapse(-6f, 1800f)).Within(1e-4f));
        }
    }
}
