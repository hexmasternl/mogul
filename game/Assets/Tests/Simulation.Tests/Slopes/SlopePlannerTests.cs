using Mogul.Simulation.Lifts;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>Slope validity checks and warnings (game-play-slope-creator task 1.3).</summary>
    public sealed class SlopePlannerTests
    {
        /// <summary>Obstacles as plain rectangles; an entrance point for the dead-end check.</summary>
        internal sealed class FakeObstacles : ISlopeObstacles
        {
            public OrientedRect? Building;
            public OrientedRect? Station;
            public OrientedRect? Track;
            public float2? Entrance;

            public float BuildingInTheWay(SlopeOutline outline) => Building.HasValue ? outline.FirstOverlap(Building.Value) : -1f;

            public float LiftInTheWay(SlopeOutline outline) => Station.HasValue ? outline.FirstOverlap(Station.Value) : -1f;

            public float TowTrackInTheWay(SlopeOutline outline) => Track.HasValue ? outline.FirstOverlap(Track.Value) : -1f;

            public bool HasLiftEntrance(float2 centre, float diameter) =>
                Entrance.HasValue && math.distance(Entrance.Value, centre) <= diameter * 0.5f;
        }

        /// <summary>A 1,200 m field rising 15° towards north (+Z).</summary>
        private static HeightField Hill() => FlattenCheckTests.Slope(15f);

        private static readonly float2 Top = new float2(600f, 1000f);
        private static readonly float2 Bottom = new float2(600f, 400f);

        private static SlopeRequest Down(params float2[] bends) => new SlopeRequest(Top, 60f, Bottom, 60f, bends);

        private static FakeObstacles WithLift() => new FakeObstacles { Entrance = Bottom + new float2(10f, 0f) };

        [Test]
        public void StraightSlopeDownTheHillIsValid()
        {
            var plan = SlopePlanner.Plan(Hill(), Down(), WithLift(), null);
            Assert.That(plan.Issues, Is.Empty);
            Assert.That(plan.Warnings, Is.Empty);
            Assert.That(plan.Length, Is.EqualTo(600f).Within(0.1f));
        }

        [Test]
        public void EndAboveStartIsRefused()
        {
            var plan = SlopePlanner.Plan(Hill(), new SlopeRequest(Bottom, 60f, Top, 60f), WithLift(), null);
            Assert.That(plan.Has(SlopeIssueKind.EndNotLower), Is.True);
            Assert.That(SlopeTexts.Issue(SlopeIssueKind.EndNotLower), Is.EqualTo("The end must be lower than the start."));
        }

        [Test]
        public void UphillStretchIsRefused()
        {
            // Bending the line far back up the hill makes part of it climb.
            var plan = SlopePlanner.Plan(Hill(), Down(new float2(300f, 600f), new float2(300f, 900f)), WithLift(), null);
            Assert.That(plan.Has(SlopeIssueKind.Uphill), Is.True);
            Assert.That(SlopeTexts.Issue(SlopeIssueKind.Uphill), Is.EqualTo("The slope cannot go uphill."));
        }

        [Test]
        public void StretchOver38DegreesIsRefused()
        {
            var plan = SlopePlanner.Plan(FlattenCheckTests.Slope(40f), Down(), WithLift(), null);
            Assert.That(plan.Has(SlopeIssueKind.TooSteep), Is.True);
            Assert.That(SlopeTexts.Issue(SlopeIssueKind.TooSteep), Does.Contain("38°"));
        }

        [Test]
        public void BuildingInTheWayIsRefused()
        {
            var obstacles = WithLift();
            obstacles.Building = new OrientedRect(new float2(610f, 700f), new float2(0f, 1f), 10f, 8f);
            var plan = SlopePlanner.Plan(Hill(), Down(), obstacles, null);
            Assert.That(plan.Has(SlopeIssueKind.BuildingInTheWay), Is.True);
            Assert.That(plan.Issues[0].Along, Is.InRange(270f, 300f));
            Assert.That(SlopeTexts.Issue(SlopeIssueKind.BuildingInTheWay), Is.EqualTo("The slope crosses a building."));
        }

        [Test]
        public void BuildingBesideTheStripIsFine()
        {
            var obstacles = WithLift();
            obstacles.Building = new OrientedRect(new float2(640f, 700f), new float2(0f, 1f), 10f, 8f);
            Assert.That(SlopePlanner.Plan(Hill(), Down(), obstacles, null).Issues, Is.Empty);
        }

        [Test]
        public void LiftStationOrTowerIsRefused()
        {
            var obstacles = WithLift();
            obstacles.Station = new OrientedRect(new float2(600f, 800f), new float2(0f, 1f), 5f, 4f);
            var plan = SlopePlanner.Plan(Hill(), Down(), obstacles, null);
            Assert.That(plan.Has(SlopeIssueKind.LiftInTheWay), Is.True);
            Assert.That(SlopeTexts.Issue(SlopeIssueKind.LiftInTheWay), Is.EqualTo("The slope crosses a lift station or tower."));
        }

        [Test]
        public void TowTrackIsRefused()
        {
            var obstacles = WithLift();
            obstacles.Track = new OrientedRect(new float2(600f, 700f), new float2(1f, 0f), 200f, 3.5f);
            var plan = SlopePlanner.Plan(Hill(), Down(), obstacles, null);
            Assert.That(plan.Has(SlopeIssueKind.TowTrackInTheWay), Is.True);
            Assert.That(SlopeTexts.Issue(SlopeIssueKind.TowTrackInTheWay), Is.EqualTo("The slope crosses a tow lift's track."));
        }

        [Test]
        public void LeavingThePlayAreaIsRefused()
        {
            var plan = SlopePlanner.Plan(Hill(), Down(), WithLift(), p => p.x < 610f);
            Assert.That(plan.Has(SlopeIssueKind.OutsidePlayArea), Is.True);
            Assert.That(SlopeTexts.Issue(SlopeIssueKind.OutsidePlayArea), Is.EqualTo("The slope leaves the play area."));
            var edge = SlopePlanner.Plan(Hill(), new SlopeRequest(new float2(10f, 1000f), 60f, new float2(10f, 400f), 60f), WithLift(), null);
            Assert.That(edge.Has(SlopeIssueKind.OutsidePlayArea), Is.True, "Past the map edge counts too.");
        }

        [Test]
        public void DeadEndIsOnlyAWarning()
        {
            var plan = SlopePlanner.Plan(Hill(), Down(), new FakeObstacles(), null);
            Assert.That(plan.IsValid, Is.True);
            Assert.That(plan.Has(SlopeWarningKind.DeadEnd), Is.True);
            Assert.That(SlopeTexts.Warning(SlopeWarningKind.DeadEnd), Is.EqualTo("Dead end: no lift at the bottom"));
        }

        [Test]
        public void LongFlatStretchIsOnlyAWarning()
        {
            var field = TerrainFlattenTests.Field((x, z) => z < 700f ? 1000f + z * 0.02f : 1014f + (z - 700f) * 0.3f, 601);
            var plan = SlopePlanner.Plan(field, Down(), WithLift(), null);
            Assert.That(plan.IsValid, Is.True);
            Assert.That(plan.Has(SlopeWarningKind.LongFlat), Is.True);
            Assert.That(SlopeTexts.Warning(SlopeWarningKind.LongFlat), Is.EqualTo("Long flat stretch"));
        }
    }
}
