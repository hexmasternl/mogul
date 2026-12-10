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
            public readonly System.Collections.Generic.List<OrientedRect> Aerial = new System.Collections.Generic.List<OrientedRect>();
            public readonly System.Collections.Generic.List<OrientedRect> Tow = new System.Collections.Generic.List<OrientedRect>();
            public float2? Entrance;

            public float BuildingInTheWay(SlopeOutline outline) => Building.HasValue ? outline.FirstOverlap(Building.Value) : -1f;

            public System.Collections.Generic.IReadOnlyList<OrientedRect> AerialLiftParts() => Aerial;

            public System.Collections.Generic.IReadOnlyList<OrientedRect> TowLiftParts() => Tow;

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

        // The test slope runs 600 m from z 1000 to z 400 between 60 m zones: official start at z 970, official end at
        // z 430, end sections down to z 920 and up from z 480, middle section in between.

        [Test]
        public void TowTrackJustAfterTheOfficialStartIsFine()
        {
            var obstacles = WithLift();
            obstacles.Tow.Add(new OrientedRect(new float2(600f, 940f), new float2(1f, 0f), 200f, 3.5f));
            var plan = SlopePlanner.Plan(Hill(), Down(), obstacles, null);
            Assert.That(plan.Issues, Is.Empty, "A crossing 30 m after the official start lies in the end section.");
        }

        [Test]
        public void TowTrackCrossingTheMiddleIsRefused()
        {
            var obstacles = WithLift();
            obstacles.Tow.Add(new OrientedRect(new float2(600f, 700f), new float2(1f, 0f), 200f, 3.5f));
            var plan = SlopePlanner.Plan(Hill(), Down(), obstacles, null);
            Assert.That(plan.Has(SlopeIssueKind.TowTooClose), Is.True);
            Assert.That(SlopeTexts.Issue(SlopeIssueKind.TowTooClose), Is.EqualTo("The slope comes too close to a tow lift."));
        }

        [Test]
        public void TowTrackSixMetresBesideTheMiddleIsRefused()
        {
            var obstacles = WithLift();
            // Strip edge at x 615; the track's near edge at x 621.
            obstacles.Tow.Add(new OrientedRect(new float2(622.5f, 700f), new float2(0f, 1f), 100f, 1.5f));
            var plan = SlopePlanner.Plan(Hill(), Down(), obstacles, null);
            Assert.That(plan.Has(SlopeIssueKind.TowTooClose), Is.True);
            Assert.That(plan.Issues[0].Along, Is.InRange(195f, 400f), "The spot is marked where the track runs beside the strip.");

            var farther = WithLift();
            farther.Tow.Add(new OrientedRect(new float2(632.5f, 700f), new float2(0f, 1f), 100f, 1.5f));
            Assert.That(SlopePlanner.Plan(Hill(), Down(), farther, null).Issues, Is.Empty, "16 m away keeps the 10 m clearance.");
        }

        [Test]
        public void UnderAChairliftCableIsFine()
        {
            var obstacles = WithLift();
            // A chairlift crossing the slope at z 700 with towers 23 m beyond each strip edge; its cable spans the strip.
            obstacles.Aerial.Add(new OrientedRect(new float2(560f, 700f), new float2(1f, 0f), 2f, 2f));
            obstacles.Aerial.Add(new OrientedRect(new float2(640f, 700f), new float2(1f, 0f), 2f, 2f));
            Assert.That(SlopePlanner.Plan(Hill(), Down(), obstacles, null).Issues, Is.Empty);
        }

        [Test]
        public void ChairliftTowerThreeMetresFromTheMiddleIsRefused()
        {
            var obstacles = WithLift();
            obstacles.Aerial.Add(new OrientedRect(new float2(620f, 700f), new float2(0f, 1f), 2f, 2f));
            var plan = SlopePlanner.Plan(Hill(), Down(), obstacles, null);
            Assert.That(plan.Has(SlopeIssueKind.LiftTooClose), Is.True);
            Assert.That(SlopeTexts.Issue(SlopeIssueKind.LiftTooClose), Is.EqualTo("The slope comes too close to a lift station or tower."));
        }

        [Test]
        public void LiftStationInAnEndSectionIsFine()
        {
            var obstacles = WithLift();
            obstacles.Aerial.Add(new OrientedRect(new float2(600f, 950f), new float2(0f, 1f), 10f, 6f));
            obstacles.Tow.Add(new OrientedRect(new float2(600f, 445f), new float2(0f, 1f), 5f, 4f));
            Assert.That(SlopePlanner.Plan(Hill(), Down(), obstacles, null).Issues, Is.Empty);
        }

        [Test]
        public void ZoneOverABuildingBesideTheStripIsFine()
        {
            var obstacles = WithLift();
            // Beside the strip (edge at x 615) but inside the 60 m end zone around (600, 400): a pass office by the lift.
            obstacles.Building = new OrientedRect(new float2(625f, 400f), new float2(0f, 1f), 4f, 4f);
            var plan = SlopePlanner.Plan(Hill(), Down(), obstacles, null);
            Assert.That(plan.Has(SlopeIssueKind.BuildingInTheWay), Is.False, "Only the strip is checked against buildings.");

            // The same building on the strip is still in the way.
            obstacles.Building = new OrientedRect(new float2(605f, 420f), new float2(0f, 1f), 4f, 4f);
            Assert.That(SlopePlanner.Plan(Hill(), Down(), obstacles, null).Has(SlopeIssueKind.BuildingInTheWay), Is.True);
        }

        [Test]
        public void ZoneOverATBarTopStationIsFine()
        {
            var obstacles = WithLift();
            obstacles.Tow.Add(new OrientedRect(new float2(610f, 1005f), new float2(0f, 1f), 6f, 4f));
            obstacles.Tow.Add(new OrientedRect(new float2(610f, 900f), new float2(0f, 1f), 99f, 2f));
            var plan = SlopePlanner.Plan(Hill(), Down(), obstacles, null);
            Assert.That(plan.Has(SlopeIssueKind.TowTooClose), Is.True, "The track still runs down the middle of this slope.");

            var stationOnly = WithLift();
            stationOnly.Tow.Add(new OrientedRect(new float2(610f, 1005f), new float2(0f, 1f), 6f, 4f));
            Assert.That(SlopePlanner.Plan(Hill(), Down(), stationOnly, null).Issues, Is.Empty, "The top station in the start zone is fine.");
        }

        [Test]
        public void ZoneOverAnotherSlopeIsFine()
        {
            var session = Mogul.Simulation.Session.GameSession.FromMap(Hill(), new Mogul.Simulation.Terrain.Generation.MapCover());
            var network = session.SlopeNetwork;
            var a = network.AddZone(new float2(300f, 1000f), 60f);
            var b = network.AddZone(new float2(300f, 400f), 60f);
            network.AddSlope(new Slope(network.NextSlopeId, a.Id, b.Id, new[] { a.Centre, b.Centre }, 30f, session.Field));

            // The new slope's 100 m end zone around (360, 500) covers part of the first slope's strip.
            var plan = session.PlanSlope(new SlopeRequest(new float2(420f, 1000f), 60f, new float2(360f, 500f), 100f));
            Assert.That(plan.IsValid, Is.True, string.Join(", ", System.Linq.Enumerable.Select(plan.Issues, i => i.Text)));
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
