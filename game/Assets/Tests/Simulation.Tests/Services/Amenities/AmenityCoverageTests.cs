using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services.Amenities
{
    /// <summary>The 300 m coverage rule and the Services checklist items (game-play-guest-amenities tasks 7.1, 9.1, 9.2).</summary>
    public sealed class AmenityCoverageTests
    {
        private static VisitorAmenity Toilets(int id, float2 at) => new VisitorAmenity(id, AmenityKind.Toilets, at, new float2(0f, 1f), 6, "T");

        [Test]
        public void TwoHundredFiftyMetresCovers_ThreeHundredFiftyDoesNot()
        {
            var sources = AmenityCoverage.Sources(AmenityKind.Toilets, new[] { Toilets(1, float2.zero) }, null);
            Assert.IsTrue(AmenityCoverage.Covered(new float2(250f, 0f), sources));
            Assert.IsFalse(AmenityCoverage.Covered(new float2(350f, 0f), sources));
            Assert.IsTrue(AmenityCoverage.Covered(new float2(300f, 0f), sources), "the edge counts");
        }

        [Test]
        public void ARestaurant_CoversForToilets_ButNotForLockers()
        {
            var venues = new[] { new VisitorVenue(1, float2.zero, "Restaurant") };
            Assert.IsTrue(AmenityCoverage.Covered(new float2(100f, 0f), AmenityCoverage.Sources(AmenityKind.Toilets, null, venues)));
            Assert.IsFalse(AmenityCoverage.Covered(new float2(100f, 0f), AmenityCoverage.Sources(AmenityKind.Lockers, null, venues)));
        }

        [Test]
        public void ThePointsOfInterest_AreTheLiftBaseAndTheSlopeEndZone()
        {
            var points = AmenityCoverage.PointsOfInterest(VisitorTestWorld.Loop());
            Assert.AreEqual(2, points.Count);
            Assert.IsTrue(points[0].IsLiftBase);
            Assert.AreEqual(new float2(1000f, 290f), points[0].Position);
            Assert.IsFalse(points[1].IsLiftBase, "the bottom zone, where the slope ends");
        }

        [Test]
        public void TwoOfFourPointsCovered_Scores50()
        {
            var network = ResortNetworkBuilder.Build(
                new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f), VisitorTestWorld.Lift(2, 3000f, 300f, 900f) },
                new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 290f).Zone(3, 3000f, 908f).Zone(4, 3000f, 290f)
                    .Slope(1, Mogul.Simulation.Economy.ResortValue.PisteColour.Blue, 1, 2).Slope(2, Mogul.Simulation.Economy.ResortValue.PisteColour.Blue, 3, 4),
                new NetworkPlace[0], VisitorTestWorld.InValley);
            var world = new FixedVisitorWorld { Network = network };
            Assert.AreEqual(4, AmenityCoverage.PointsOfInterest(network).Count);
            Assert.AreEqual(0f, AmenityCoverage.SharePercent(AmenityKind.Toilets, world));
            world.AmenityList.Add(Toilets(1, new float2(1000f, 280f)));
            Assert.AreEqual(50f, AmenityCoverage.SharePercent(AmenityKind.Toilets, world));
        }

        private sealed class Amenities : IAmenityChecklistSource
        {
            public float ToiletCoveragePercent { get; set; }
            public int Lockers { get; set; }
            public float DayVisitorPeak { get; set; }
        }

        private sealed class List : IServiceSource
        {
            public ServiceChecklist Value;
            public ServiceChecklist Checklist() => Value;
        }

        private static ServicesProvider Provider(float toilets, int lockers, float peak, bool firstAid = true)
        {
            var source = new List
            {
                Value = new ServiceChecklist(1, 2, firstAid, toiletsExist: true, toiletsScore: toilets, lockersExist: true, lockers: lockers, dayVisitorPeak: peak),
            };
            var provider = new ServicesProvider(source);
            provider.Prepare(new FactorContext(ResortValueTuning.CreateDefault(), 100f));
            return provider;
        }

        private static System.Collections.Generic.IReadOnlyList<VisitorSegment> Segments =>
            new SegmentTable(ResortValueTuning.CreateDefault()).Segments;

        private static VisitorSegment Expert => Segments.First(s => s.Skill == SkillProfile.Expert);

        [Test]
        public void ToiletsItem_CountsForEverySkill_AndAToiletBlockRaisesServices()
        {
            var without = Provider(0f, 0, 0f);
            var with = Provider(100f, 0, 0f);
            foreach (var segment in Segments)
            {
                Assert.Greater(with.Score(segment), without.Score(segment), segment.ToString());
            }
        }

        [Test]
        public void EightyLockers_ForAPeakOf200_Scores100_AndAPeakOf0_LeavesTheItemOut()
        {
            Assert.AreEqual(100f, Provider(100f, 80, 200f).LockersScore, 1e-3f);
            Assert.AreEqual(100f, Provider(100f, 80, 200f).Score(Expert), 1e-3f);
            Assert.IsFalse(Provider(100f, 0, 0f).Checklist.LockersCount);
            Assert.Less(Provider(100f, 0, 200f).Score(Expert), 100f);
        }

        [Test]
        public void TheToiletsReason_WhenItIsTheLowestItem()
        {
            var provider = Provider(25f, 80, 200f);
            Assert.AreEqual("No toilets near the slopes", provider.AmenityReason(SkillProfile.Expert));
            Assert.AreEqual("Not enough lockers", Provider(100f, 5, 200f).AmenityReason(SkillProfile.Expert));
            Assert.IsNull(Provider(100f, 80, 200f).AmenityReason(SkillProfile.Expert));
            Assert.IsNull(Provider(50f, 80, 200f, firstAid: false).AmenityReason(SkillProfile.Expert), "first aid at 0 is lower");
        }

        [Test]
        public void TheAmenities_AreStartFeatures()
        {
            var availability = new FeatureAvailability(FeatureResearch.StartingSet(new Mogul.Simulation.Research.ResearchSystem()));
            Assert.IsTrue(availability.IsAvailable(Features.PassOffice));
            Assert.IsTrue(availability.IsAvailable(Features.Lockers));
            Assert.IsTrue(availability.IsAvailable(Features.Toilets));
            Assert.IsTrue(FeatureCatalogue.Find(Features.Toilets).Covers(AmenityCatalogue.ToiletsId));
        }
    }
}
