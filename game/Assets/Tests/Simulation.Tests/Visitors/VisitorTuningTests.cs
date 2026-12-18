using System;
using Mogul.Presentation.Session;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Visitors
{
    /// <summary>The visitor tuning and its designer asset, and the season phase demand (game-play-visitor-spawning 1.2).</summary>
    public sealed class VisitorTuningTests
    {
        [Test]
        public void TheDefaultAsset_EqualsTheCodeDefaults()
        {
            var asset = AssetDatabase.LoadAssetAtPath<VisitorSettingsAsset>(VisitorSettingsAsset.AssetPath);
            Assert.IsNotNull(asset, VisitorSettingsAsset.AssetPath);
            Assert.AreEqual(JsonUtility.ToJson(VisitorTuning.CreateDefault()), JsonUtility.ToJson(asset.ToTuning()));
        }

        [Test]
        public void ToTuning_IsACopy()
        {
            var asset = ScriptableObject.CreateInstance<VisitorSettingsAsset>();
            var tuning = asset.ToTuning();
            tuning.SkiSpeeds[0] = 99f;
            tuning.ArrivalShare = 1f;
            Assert.AreEqual(4f, asset.Tuning.SkiSpeeds[0]);
            Assert.AreEqual(0.24f, asset.Tuning.ArrivalShare);
            UnityEngine.Object.DestroyImmediate(asset);
        }

        [Test]
        public void Defaults_FollowTheDesign()
        {
            var t = VisitorTuning.CreateDefault();
            Assert.AreEqual(1f, t.WeekdayFactor(DayOfWeek.Wednesday));
            Assert.AreEqual(2f, t.WeekdayFactor(DayOfWeek.Saturday));
            Assert.AreEqual(1.8f, t.WeekdayFactor(DayOfWeek.Sunday));
            Assert.AreEqual(150, t.ParkingVisitors);
            Assert.AreEqual(0.24f, t.ArrivalShare, "the arrival share the starter resort season was measured with (game-economy-early-game-balance)");
            Assert.AreEqual(600f, t.Catchment, "the catchment the starter resort season was measured with");
            Assert.AreEqual(4f, t.SkiSpeed(VisitorSkill.Beginner));
            Assert.AreEqual(12f, t.SkiSpeed(VisitorSkill.Expert));
        }

        [TestCase(2026, 11, 1, 0.3f)] // no preparation phase: the early season starts on 1 November (game-play-first-season-demand)
        [TestCase(2026, 11, 15, 0.3f)]
        [TestCase(2026, 12, 4, 0.3f)]
        [TestCase(2026, 12, 5, 0.3f)]
        [TestCase(2026, 12, 19, 0.3f)]
        [TestCase(2027, 11, 10, 0.3f)] // every season
        [TestCase(2027, 5, 15, 0f)]
        [TestCase(2026, 12, 24, 1f)]
        [TestCase(2027, 1, 20, 0.5f)]
        [TestCase(2027, 2, 15, 0.9f)]
        [TestCase(2027, 3, 15, 0.6f)]
        [TestCase(2027, 3, 28, 0.8f)] // Easter Sunday 2027
        [TestCase(2027, 4, 25, 0.25f)]
        [TestCase(2027, 5, 10, 0f)]
        public void SeasonDemand_FollowsThePhases(int year, int month, int day, float expected)
        {
            Assert.AreEqual(expected, SeasonDemand.On(new DateTime(year, month, day)), 1e-6f);
        }

        [Test]
        public void Easter_MatchesTheKnownDates()
        {
            Assert.AreEqual(new DateTime(2027, 3, 28), SeasonDemand.EasterSunday(2027));
            Assert.AreEqual(new DateTime(2028, 4, 16), SeasonDemand.EasterSunday(2028));
            Assert.AreEqual(new DateTime(2029, 4, 1), SeasonDemand.EasterSunday(2029));
        }
    }
}
