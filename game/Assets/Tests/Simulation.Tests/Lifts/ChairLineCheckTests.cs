using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.UI.Build.Chair;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The chairlift line checker for both families (game-play-chairlift-build-and-lift-picker 3.2) on a fake terrain.</summary>
    public sealed class ChairLineCheckTests
    {
        private static readonly float2 Base = new float2(1000f, 200f);

        internal static SyntheticTowTerrain Flat() => new SyntheticTowTerrain((x, z) => 1500f, 6000f, 4f);

        internal static SyntheticTowTerrain Slope(float degrees) =>
            new SyntheticTowTerrain((x, z) => 1000f + z * math.tan(math.radians(degrees)), 6000f, 4f);

        private static float2 At(float along) => Base + new float2(0f, along);

        /// <summary>A tower 40 m from each station and towers every <paramref name="step"/> m in between.</summary>
        internal static List<float> Every(float step, float length)
        {
            var list = new List<float> { 40f };
            for (var a = step; a < length - 60f; a += step)
            {
                list.Add(a);
            }

            list.Add(length - 40f);
            return list;
        }

        private static ChairLineSpec Double => ChairLineSpec.From(ChairLiftCatalogue.Double);

        private static ChairLineSpec Triple => ChairLineSpec.From(ChairLiftCatalogue.Triple);

        private static ChairLineSpec Quad => ChairLineSpec.From(ChairLiftCatalogue.Quad);

        private static ChairLineSpec DQuad => ChairLineSpec.From(DetachableLiftCatalogue.Quad);

        private static ChairLineSpec DSix => ChairLineSpec.From(DetachableLiftCatalogue.Six);

        private static string Text(ChairLinePlan plan, GondolaIssueKind kind) =>
            ChairLineIssueText.Format(plan.Issues.First(i => i.Kind == kind), plan.Spec);

        [Test]
        public void GoodLines_AreValid_ForBothFamilies()
        {
            foreach (var spec in new[] { Double, DQuad })
            {
                var plan = ChairLineChecker.Check(spec, Base, At(1000f), Every(200f, 1000f), Slope(15f));
                Assert.IsTrue(plan.IsValid, spec + ": " + string.Join(", ", plan.Issues));
                Assert.Greater(plan.Length, 1000f);
                Assert.AreEqual(6, plan.Towers.Count);
                Assert.Greater(plan.Chairs, 0);
            }
        }

        [Test]
        public void FixedGrip2100m_IsTooLong_ButADetachableIsFine()
        {
            var quad = ChairLineChecker.Check(Quad, Base, At(2100f), Every(200f, 2100f), Flat());
            Assert.AreEqual("Too long: 2,100 m, max 2,000 m.", Text(quad, GondolaIssueKind.TooLong));
            var detachable = ChairLineChecker.Check(DQuad, Base, At(2100f), Every(200f, 2100f), Flat());
            Assert.IsTrue(detachable.IsValid, string.Join(", ", detachable.Issues));
        }

        [Test]
        public void Detachable600m_IsTooShort()
        {
            var plan = ChairLineChecker.Check(DSix, Base, At(600f), Every(200f, 600f), Flat());
            Assert.AreEqual("Too short: 600 m, min 800 m.", Text(plan, GondolaIssueKind.TooShort));
            var chair = ChairLineChecker.Check(Double, Base, At(250f), new[] { 125f }, Flat());
            Assert.AreEqual("Too short: 250 m, min 300 m.", Text(chair, GondolaIssueKind.TooShort));
        }

        [Test]
        public void Span280m_IsTooLongForAFixedGrip_ButNotForADetachable()
        {
            var triple = ChairLineChecker.Check(Triple, Base, At(900f), new[] { 280f, 500f, 700f }, Flat());
            Assert.AreEqual("Gap 280 m, max 250 m.", Text(triple, GondolaIssueKind.SpanTooLong));
            var detachable = ChairLineChecker.Check(DQuad, Base, At(900f), new[] { 40f, 320f, 600f, 860f }, Flat());
            Assert.IsFalse(detachable.Issues.Any(i => i.Kind == GondolaIssueKind.SpanTooLong), string.Join(", ", detachable.Issues));
        }

        [Test]
        public void ACliffBetweenTwoTowers_IsTooSteep()
        {
            foreach (var spec in new[] { Double, DQuad })
            {
                var cliff = SyntheticTowTerrain.SlopeWithStep(10f, 1200f, 1400f, 60f);
                var plan = ChairLineChecker.Check(spec, new float2(1000f, 1000f), new float2(1000f, 1900f), new[] { 150f, 350f, 500f, 700f }, cliff);
                var issue = plan.Issues.First(i => i.Kind == GondolaIssueKind.TooSteep);
                Assert.Greater(issue.Actual, 45f);
                StringAssert.EndsWith("max 45°.", ChairLineIssueText.Format(issue, spec));
                Assert.Greater(plan.SteepestGradientDeg, 45f);
            }
        }

        [Test]
        public void ABumpUnderALongSpan_LeavesSeatsTooLow()
        {
            foreach (var spec in new[] { Double, DQuad })
            {
                var bump = new SyntheticTowTerrain((x, z) => 1500f + (math.abs(z - 600f) < 40f ? 40f : 0f), 6000f, 4f);
                var plan = ChairLineChecker.Check(spec, Base, At(1000f), new[] { 200f, 800f }, bump);
                Assert.AreEqual(ChairLineIssueText.Clearance, Text(plan, GondolaIssueKind.Clearance), spec.TypeId);
            }
        }

        [Test]
        public void SteepGround_UnderAStation_IsLevelled_OrTooSteepToLevel()
        {
            var levellings = new System.Collections.Generic.List<Mogul.Simulation.Terrain.Editing.StationLevellingPlan>();
            Assert.IsEmpty(ChairLineChecker.CheckBase(Double, Base, 0f, Slope(20f), null, levellings), "20 degree ground is levelled (lift-station-levelling)");
            Assert.AreEqual(1, levellings.Count);
            var steep = ChairLineChecker.CheckBase(Double, Base, 0f, Slope(55f));
            Assert.IsTrue(steep.Any(i => i.Kind == GondolaIssueKind.StationTooSteepToLevel));
            Assert.AreEqual("Ground too steep to level for the base station.", ChairLineIssueText.Format(steep[0], Double));
            Assert.IsEmpty(ChairLineChecker.CheckBase(DQuad, Base, 0f, Flat()));
            var plan = ChairLineChecker.Check(Double, Base, At(500f), new[] { 200f, 400f }, new SyntheticTowTerrain((x, z) => z > 680f ? 1500f + (z - 680f) * 1.5f : 1500f, 6000f, 4f));
            Assert.AreEqual("Ground too steep to level for the end station.", Text(plan, GondolaIssueKind.StationTooSteepToLevel));
        }

        [Test]
        public void ALevelledChairlift_IsPricedWithTerrainWork_AndChecksTheLineOnTheLevelledGround()
        {
            var c = Base.y + 20f;
            var bank = new SyntheticTowTerrain((x, z) => 1500f + math.min(z, c) * math.tan(math.radians(20f)) + math.max(z - c, 0f) * math.tan(math.radians(12f)), 6000f, 4f);
            var plan = ChairLineChecker.Check(Double, Base, At(500f), new[] { 200f, 400f }, bank);
            Assert.AreEqual(1, plan.Levellings.Count, string.Join(", ", plan.Issues));
            Assert.AreEqual(plan.Levellings[0].FlatHeight + Double.StationCableHeight, plan.BaseCable, 0.05f, "the station stands on the levelled ground");
            var quote = new Mogul.Simulation.Economy.CostCalculator(Mogul.Simulation.Economy.DefaultPrices.List)
                .QuoteLine(Double.TypeId, plan.Length, plan.ClearedTrees.Length, 2, plan.Levellings);
            Assert.Greater(quote.PartTaler(Mogul.Simulation.Economy.QuotePartKind.TerrainWork), 0);
        }


        [Test]
        public void AShackUnderTheCable_IsABuildingInTheWay_AndCorridorTreesAreCleared()
        {
            foreach (var spec in new[] { Double, DQuad })
            {
                var terrain = Flat().WithShack(At(950f)).WithTree(At(500f)).WithTree(At(500f) + new float2(30f, 0f));
                var plan = ChairLineChecker.Check(spec, Base, At(1000f), Every(200f, 1000f), terrain);
                Assert.AreEqual("A building is in the way.", Text(plan, GondolaIssueKind.Building), spec.TypeId);
                Assert.AreEqual(1, plan.ClearedTrees.Length, "only the tree in the corridor");
            }
        }

        [Test]
        public void AnotherLiftsCorridor_AndThePlayArea_AreChecked()
        {
            foreach (var spec in new[] { Double, DQuad })
            {
                var other = new OrientedRect(At(500f), new float2(1f, 0f), 100f, 3f);
                var site = new GondolaSite { Lifts = new FixedOccupancy(other), InPlayArea = p => p.y < 900f };
                var plan = ChairLineChecker.Check(spec, Base, At(1000f), Every(200f, 1000f), Flat(), site);
                Assert.AreEqual("Another lift is in the way.", Text(plan, GondolaIssueKind.OtherLift), spec.TypeId);
                Assert.IsTrue(plan.Issues.Any(i => i.Kind == GondolaIssueKind.OutsidePlayArea), spec.TypeId);
            }
        }

        [Test]
        public void ATowerInAStation_IsRefused()
        {
            var plan = ChairLineChecker.Check(DQuad, Base, At(1000f), new[] { 10f, 500f, 800f }, Flat());
            Assert.AreEqual(ChairLineIssueText.InStation, Text(plan, GondolaIssueKind.InStation));
        }

        private sealed class FixedOccupancy : ILiftOccupancy
        {
            public FixedOccupancy(params OrientedRect[] rects) => Occupied = rects;

            public IReadOnlyList<OrientedRect> Occupied { get; }
        }
    }
}
