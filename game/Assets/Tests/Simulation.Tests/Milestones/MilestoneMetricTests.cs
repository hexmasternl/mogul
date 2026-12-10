using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Milestones;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Milestones
{
    /// <summary>The five milestone metrics (game-play-milestones task 1.2).</summary>
    public sealed class MilestoneMetricTests
    {
        private static MilestoneContext Context(int lifts = 0, int slopes = 0, int stars = 1, int visitors = 0, params MilestoneLiftTop[] tops) =>
            new MilestoneContext(() => lifts, () => slopes, () => tops, () => stars, () => visitors);

        [Test]
        public void DailyVisitors_Lifts_Slopes_Stars_ReadTheirValues()
        {
            var context = Context(lifts: 3, slopes: 2, stars: 4, visitors: 412);
            Assert.AreEqual(412, new MilestoneMetrics.DailyVisitors().Measure(context));
            Assert.AreEqual(3, new MilestoneMetrics.Lifts().Measure(context));
            Assert.AreEqual(2, new MilestoneMetrics.Slopes().Measure(context));
            Assert.AreEqual(4, new MilestoneMetrics.ResortValueStars().Measure(context));
        }

        [Test]
        public void HighestTopStation_Chairlift_IgnoresAHigherTowLift()
        {
            var context = Context(tops: new[]
            {
                new MilestoneLiftTop(MilestoneLiftKind.Chairlift, 2150.7f),
                new MilestoneLiftTop(MilestoneLiftKind.TowLift, 2300f),
            });
            var chairlift = MilestoneMetrics.For(MilestoneCatalogue.Find(MilestoneCatalogue.Chairlift2200Id));
            Assert.AreEqual(2150, chairlift.Measure(context), "rounded down, tow lift left out");
            Assert.AreEqual(2300, new MilestoneMetrics.HighestTopStation(MilestoneLiftKind.Any).Measure(context));
            Assert.AreEqual(2300, new MilestoneMetrics.HighestTopStation(MilestoneLiftKind.TowLift).Measure(context));
            Assert.AreEqual(2150f / 2200f, MilestoneMetrics.Progress(2150, 2200), 1e-6f);
        }

        [Test]
        public void HighestTopStation_IsZero_WithoutLifts()
        {
            Assert.AreEqual(0, new MilestoneMetrics.HighestTopStation(MilestoneLiftKind.Chairlift).Measure(Context()));
        }

        [Test]
        public void Session_FixedGripAndDetachableChairlifts_BothCountAsChairlift_AndEveryLiftCounts()
        {
            var session = MaintenanceTestWorld.Session();
            var chair = MaintenanceTestWorld.Chair(session, new float2(600f, 400f), 300f);
            var detachable = MaintenanceTestWorld.Detachable(session, new float2(1200f, 400f), 900f);
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(1800f, 400f), 400f);
            var context = MilestoneContext.Of(session);

            Assert.AreEqual(3, new MilestoneMetrics.Lifts().Measure(context));
            var chairTops = context.TopStations.Where(t => t.Kind == MilestoneLiftKind.Chairlift).Select(t => t.Altitude).ToList();
            Assert.AreEqual(2, chairTops.Count, "fixed-grip and detachable both count");
            CollectionAssert.Contains(chairTops, chair.Path.TopGroundAltitude);
            CollectionAssert.Contains(chairTops, detachable.Path.TopGroundAltitude);
            Assert.AreEqual((long)math.floor(detachable.Path.TopGroundAltitude),
                new MilestoneMetrics.HighestTopStation(MilestoneLiftKind.Chairlift).Measure(context), "the longer detachable ends higher");
        }
    }
}
