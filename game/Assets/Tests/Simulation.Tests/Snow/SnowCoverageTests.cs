using Mogul.Simulation.Snow;
using NUnit.Framework;

namespace Mogul.Tests.Snow
{
    /// <summary>Every number in the snow-cover spec, checked against the C# formula.</summary>
    public sealed class SnowCoverageTests
    {
        private const int Samples = 10000;

        /// <summary>Share of evenly spread noise values for which the ground shows snow.</summary>
        private static float GroundShare(float groundBase, float newSnowCm, float steepness = 0f)
        {
            var shown = 0;
            for (var i = 0; i < Samples; i++)
            {
                if (SnowCoverage.Shown(SnowCoverage.Ground(groundBase, (i + 0.5f) / Samples, steepness, newSnowCm)))
                {
                    shown++;
                }
            }

            return (float)shown / Samples;
        }

        private static float ValleyShare(float newSnowCm) => GroundShare(SnowCoverage.GroundBase(1f), newSnowCm);

        /// <summary>Mean roof coverage over evenly spread noise values.</summary>
        private static float MeanObject(float normalY, float newSnowCm)
        {
            var sum = 0f;
            for (var i = 0; i < Samples; i++)
            {
                sum += SnowCoverage.Object(normalY, SnowCoverage.ShackBaseSnow, (i + 0.5f) / Samples, newSnowCm);
            }

            return sum / Samples;
        }

        [Test]
        public void Valley_StandingShareIsThirtyToSixtyPercent()
        {
            Assert.That(ValleyShare(0f), Is.InRange(0.3f, 0.6f));
        }

        [Test]
        public void Mountain_StandingCoverIsAtLeastEightyFivePercentApartFromRock()
        {
            Assert.GreaterOrEqual(GroundShare(SnowCoverage.GroundBase(0f), 0f, 30f), 0.85f);
        }

        [Test]
        public void Valley_ThreeCentimetresIsPartial()
        {
            var share = ValleyShare(3f);
            Assert.Greater(share, ValleyShare(0f));
            Assert.Less(share, 0.95f);
        }

        [Test]
        public void Valley_TenCentimetresIsAtLeastNinetyFivePercent()
        {
            Assert.GreaterOrEqual(ValleyShare(10f), 0.95f);
            Assert.GreaterOrEqual(ValleyShare(12f), 0.95f);
        }

        [Test]
        public void Valley_GrowsSmoothlyInHalfCentimetreSteps()
        {
            var previous = ValleyShare(0f);
            for (var cm = 0.5f; cm <= 10f; cm += 0.5f)
            {
                var share = ValleyShare(cm);
                Assert.GreaterOrEqual(share, previous, $"at {cm} cm");
                Assert.LessOrEqual(share - previous, 0.15f, $"at {cm} cm");
                previous = share;
            }
        }

        [Test]
        public void Roofs_PartialAtTwoCentimetres_FullAtFive()
        {
            var start = MeanObject(1f, 0f);
            var two = MeanObject(1f, 2f);
            Assert.Greater(two, start);
            Assert.Less(two, 0.95f);
            Assert.GreaterOrEqual(MeanObject(1f, 5f), 0.999f);
            Assert.GreaterOrEqual(MeanObject(0.8f, 5f), 0.999f, "a 37° roof");
        }

        [Test]
        public void Walls_AndUndersides_NeverCovered()
        {
            foreach (var cm in new[] { 0f, 5f, 50f })
            {
                Assert.AreEqual(0f, MeanObject(0f, cm), $"wall at {cm} cm");
                Assert.AreEqual(0f, MeanObject(-1f, cm), $"underside at {cm} cm");
            }
        }

        [Test]
        public void Rock_SteeperThanFortyDegrees_NeverCovered()
        {
            foreach (var cm in new[] { 0f, 10f, 50f })
            {
                Assert.AreEqual(0f, GroundShare(SnowCoverage.GroundBase(0f), cm, 40.5f), $"mountain rock at {cm} cm");
                Assert.AreEqual(0f, GroundShare(SnowCoverage.GroundBase(1f), cm, 60f), $"valley rock at {cm} cm");
            }
        }

        [Test]
        public void NewSnowBuildsUpEverywhereElse_RoadsAndPathsIncluded()
        {
            // Roads and paths sit on mountain ground; their packed splat is covered by the same level.
            Assert.GreaterOrEqual(GroundShare(SnowCoverage.GroundBase(0f), 10f, 5f), 0.999f);
        }
    }
}
