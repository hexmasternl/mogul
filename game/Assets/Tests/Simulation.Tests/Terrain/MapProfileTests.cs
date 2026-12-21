using Mogul.Presentation.Terrain;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Weather;
using NUnit.Framework;

namespace Mogul.Tests.Terrain
{
    /// <summary>Spec map-catalogue "Base map profile" and "Neutral base preset" (game-play-map-selection 1.1).</summary>
    public sealed class MapProfileTests
    {
        [Test]
        public void BaseProfileHoldsTheBaseMapNumbers()
        {
            var p = MapProfile.Base;
            Assert.AreEqual(1200f, p.ValleyFloor);
            Assert.AreEqual(2200f, p.Treeline);
            Assert.AreEqual(2600f, p.SummitBand);
            Assert.AreEqual(2800f, p.Summit);
            Assert.AreEqual(1150f, p.StoredMin);
            Assert.AreEqual(2850f, p.StoredMax);
            Assert.AreEqual(1700f, p.StoredRange);
            Assert.AreEqual(1600f, p.Rise, "the mountain rises 1,600 m");
        }

        [Test]
        public void BaseProfileMatchesTheWeatherReference()
        {
            var p = MapProfile.Base;
            var heights = WeatherHeights.BaseMap;
            Assert.AreEqual(heights.Village, p.WeatherHeights.Village);
            Assert.AreEqual(heights.Mid, p.WeatherHeights.Mid);
            Assert.AreEqual(heights.Top, p.WeatherHeights.Top);
            Assert.AreEqual(heights.Summit, p.WeatherHeights.Summit);
            Assert.AreEqual(WeatherPhysics.VillageAltitude, p.ValleyFloor);
        }

        [Test]
        public void BaseProfileHasTheBaseMapWeatherHeights()
        {
            var h = MapProfile.Base.WeatherHeights;
            Assert.AreEqual(1200f, h.Village);
            Assert.AreEqual(1800f, h.Mid);
            Assert.AreEqual(2400f, h.Top);
            Assert.AreEqual(2800f, h.Summit);
        }

        [Test]
        public void BaseClimateIsNeutral()
        {
            var climate = MapProfile.Base.Climate;
            Assert.AreEqual(0f, climate.TemperatureOffset);
            Assert.AreEqual(1f, climate.PrecipitationFactor);
            Assert.IsTrue(climate.IsNeutral);
            Assert.AreEqual(ClimatePreset.Neutral, climate);
        }

        [Test]
        public void WorldYIsMetresAboveTheValleyFloor()
        {
            var p = MapProfile.Base;
            Assert.AreEqual(1200f, p.FromWorldY(0f));
            Assert.AreEqual(-50f, p.ToWorldY(1150f));

            var low = new MapProfile(800f, 1800f, 1700f, 1900f, 750f, 1950f, new WeatherHeights(800f, 1200f, 1600f, 1900f), ClimatePreset.Neutral);
            Assert.AreEqual(0f, low.ToWorldY(800f), "the valley floor is world Y 0 on every map");
            Assert.AreEqual(800f, low.FromWorldY(0f));
        }

        [Test]
        public void BaseReturnsAnIndependentCopyEachTime()
        {
            var a = MapProfile.Base;
            a.ValleyFloor = 1f;
            Assert.AreEqual(1200f, MapProfile.Base.ValleyFloor);
            Assert.IsTrue(MapProfile.Base.SameAs(MapProfile.Base));
            Assert.IsFalse(a.SameAs(MapProfile.Base));
            Assert.IsTrue(MapProfile.Base.Clone().SameAs(MapProfile.Base));
        }

        [Test]
        public void SettingsCarryTheBaseProfileAndCloneIt()
        {
            var settings = new BaseMapSettings();
            Assert.IsTrue(settings.Profile.SameAs(MapProfile.Base), "new settings default to the base profile");

            var copy = settings.Clone();
            copy.Profile.Treeline = 1900f;
            Assert.AreEqual(2200f, settings.Profile.Treeline, "Clone copies the profile");
        }

        [Test]
        public void TheBaseProfileLeavesTheSettingsHashAsItWas()
        {
            var settings = new BaseMapSettings();
            var baseHash = BaseMapSettingsAsset.Hash(settings);
            settings.Profile = null;
            Assert.AreEqual(baseHash, BaseMapSettingsAsset.Hash(settings), "the base profile is not hashed");

            settings.Profile = MapProfile.Base;
            settings.Profile.Treeline = 1900f;
            Assert.AreNotEqual(baseHash, BaseMapSettingsAsset.Hash(settings), "any other profile is part of the hash");
        }

        [Test]
        public void TheSteepnessMixRuleHoldsForTheBaseProfileOnly()
        {
            var settings = new BaseMapSettings();
            Assert.IsTrue(new MapRegions(settings).Profile.SameAs(MapProfile.Base));

            settings.Profile = MapProfile.Base;
            settings.Profile.Summit = 2400f;
            Assert.IsFalse(settings.Profile.SameAs(MapProfile.Base), "another profile skips the base steepness mix");
        }
    }
}
