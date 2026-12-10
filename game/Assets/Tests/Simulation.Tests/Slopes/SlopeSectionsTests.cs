using Mogul.Simulation.Slopes;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>Official points, end sections and middle section (game-play-piste-lift-connections task 1.1).</summary>
    public sealed class SlopeSectionsTests
    {
        /// <summary>A straight line from (0, 0) south over <paramref name="length"/> m, sampled every metre.</summary>
        private static float2[] Straight(int length)
        {
            var points = new float2[length + 1];
            for (var i = 0; i <= length; i++)
            {
                points[i] = new float2(0f, -i);
            }

            return points;
        }

        [Test]
        public void OfficialPointsLieAtTheZoneEdges()
        {
            var line = Straight(400);
            var sections = SlopeSections.Of(line, line[0], 30f, line[400], 40f);

            Assert.That(sections.OfficialStart, Is.EqualTo(30f).Within(0.01f));
            Assert.That(sections.OfficialEnd, Is.EqualTo(360f).Within(0.01f));
            Assert.That(sections.Run, Is.EqualTo(330f).Within(0.01f));
        }

        [Test]
        public void LongRunHas50MetreEndSections()
        {
            var line = Straight(660);
            var sections = SlopeSections.Of(line, line[0], 30f, line[660], 30f);

            Assert.That(sections.Run, Is.EqualTo(600f).Within(0.01f));
            Assert.That(sections.EndLength, Is.EqualTo(50f).Within(0.01f));
            Assert.That(sections.MiddleLength, Is.EqualTo(500f).Within(0.01f));
            Assert.That(sections.SectionAt(10f), Is.EqualTo(SlopeSection.Zone));
            Assert.That(sections.SectionAt(30f + 30f), Is.EqualTo(SlopeSection.End), "30 m after the official start");
            Assert.That(sections.SectionAt(30f + 49f), Is.EqualTo(SlopeSection.End));
            Assert.That(sections.SectionAt(30f + 200f), Is.EqualTo(SlopeSection.Middle));
            Assert.That(sections.SectionAt(630f - 30f), Is.EqualTo(SlopeSection.End), "30 m before the official end");
            Assert.That(sections.SectionAt(650f), Is.EqualTo(SlopeSection.Zone));
        }

        [Test]
        public void ShortRunHasQuarterEndSections()
        {
            var line = Straight(180);
            var sections = SlopeSections.Of(line, line[0], 30f, line[180], 30f);

            Assert.That(sections.Run, Is.EqualTo(120f).Within(0.01f));
            Assert.That(sections.EndLength, Is.EqualTo(30f).Within(0.01f));
            Assert.That(sections.MiddleLength, Is.EqualTo(60f).Within(0.01f));
        }

        [Test]
        public void LineThatLeavesTheStartZoneTwiceCountsTheLastExit()
        {
            // Out of a 60 m zone at (0, 0) southwards, round a bend back through the zone's edge, then away east.
            var controls = new[] { new float2(0f, 0f), new float2(0f, -50f), new float2(25f, -20f), new float2(25f, 20f), new float2(300f, 20f) };
            var line = SlopeCentreLine.Sample(controls, 1f);
            var sections = SlopeSections.Of(line, controls[0], 30f, controls[controls.Length - 1], 30f);

            var exitPoint = PointAt(line, sections.OfficialStart);
            Assert.That(math.distance(exitPoint, controls[0]), Is.EqualTo(30f).Within(0.5f), "The official start is on the zone edge.");
            Assert.That(exitPoint.y, Is.GreaterThan(0f), "The last exit (northern side), not the first one southwards.");
        }

        [Test]
        public void SectionsAreZoneWhenZonesSwallowTheLine()
        {
            var line = Straight(60);
            var sections = SlopeSections.Of(line, line[0], 40f, line[60], 40f);

            Assert.That(sections.Run, Is.EqualTo(0f).Within(0.01f));
            Assert.That(sections.SectionAt(30f), Is.Not.EqualTo(SlopeSection.Middle));
        }

        private static float2 PointAt(float2[] line, float along)
        {
            var walked = 0f;
            for (var i = 1; i < line.Length; i++)
            {
                var d = math.distance(line[i - 1], line[i]);
                if (walked + d >= along)
                {
                    return math.lerp(line[i - 1], line[i], (along - walked) / d);
                }

                walked += d;
            }

            return line[line.Length - 1];
        }
    }
}
