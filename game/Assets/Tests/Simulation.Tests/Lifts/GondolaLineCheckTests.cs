using System.Linq;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.UI.Build.Gondola;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The gondola line checker and Fill in towers (gondola task 4.2) on a fake terrain.</summary>
    public sealed class GondolaLineCheckTests
    {
        private static readonly float2 Base = new float2(1000f, 200f);

        private static SyntheticTowTerrain Slope(float degrees) =>
            new SyntheticTowTerrain((x, z) => 1000f + z * math.tan(math.radians(degrees)), 6000f, 4f);

        private static float2 At(float along) => Base + new float2(0f, along);

        private static GondolaLiftType G8 => GondolaLiftCatalogue.Gondola8;

        [Test]
        public void GoodLine_IsValid_WithTowersBetween8And40m()
        {
            var plan = GondolaLineChecker.Check(G8, Base, At(1500f), float.NaN, new[] { 70f, 380f, 700f, 1000f, 1300f }, Slope(10f));
            Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
            Assert.AreEqual(5, plan.Towers.Count);
            foreach (var t in plan.Towers)
            {
                Assert.That(t.Height, Is.InRange(8, 40));
            }

            Assert.AreEqual(1, plan.Sections.Length);
            Assert.Greater(plan.Length, 1500f);
            Assert.DoesNotThrow(() => GondolaCablePath.Build(plan.Line(), GondolaTestLines.Slope(10f)));
        }

        [Test]
        public void Span460m_IsInvalid_WithTheGapMessage()
        {
            var plan = GondolaLineChecker.Check(G8, Base, At(1500f), float.NaN, new[] { 460f, 800f, 1150f }, Slope(10f));
            var issue = plan.Issues.First(i => i.Kind == GondolaIssueKind.SpanTooLong);
            Assert.AreEqual("Gap 460 m, max 400 m.", GondolaLineIssueText.Format(issue, G8));
            Assert.IsFalse(plan.IsValid);
        }

        [Test]
        public void MidStation200mFromTheBase_IsInvalid_TooClose()
        {
            var frame = new Mogul.Simulation.Lifts.LineFrame(Base, At(100f));
            var flat = new SyntheticTowTerrain((x, z) => 1500f, 6000f, 4f);
            var issues = GondolaLineChecker.CheckMidStation(G8, Base, frame, 200f, flat);
            var issue = issues.First(i => i.Kind == GondolaIssueKind.SectionTooShort);
            Assert.AreEqual("Too close to the base station: 200 m, min 300 m.", GondolaLineIssueText.Format(issue, G8));
            Assert.IsEmpty(GondolaLineChecker.CheckMidStation(G8, Base, frame, 1800f, flat), "1,800 m on suitable ground is fine");
        }

        [Test]
        public void SingleSection4200m_IsInvalid_ButValidWithAMidStation()
        {
            var flat = new SyntheticTowTerrain((x, z) => 1500f + z * 0.05f, 6000f, 4f);
            var towers = Enumerable.Range(1, 13).Select(i => i * 300f).ToArray();
            var plan = GondolaLineChecker.Check(G8, Base, At(4200f), float.NaN, towers, flat);
            Assert.IsTrue(plan.Issues.Any(i => i.Kind == GondolaIssueKind.SectionTooLong), string.Join(", ", plan.Issues));
            Assert.IsFalse(plan.Issues.Any(i => i.Kind == GondolaIssueKind.TooLong), "the total is within 5,000 m");

            var withMid = GondolaLineChecker.Check(G8, Base, At(4200f), 2100f, towers.Where(t => math.abs(t - 2100f) > 40f).ToArray(), flat);
            Assert.IsFalse(withMid.Issues.Any(i => i.Kind == GondolaIssueKind.SectionTooLong), string.Join(", ", withMid.Issues));
            Assert.AreEqual(2, withMid.Sections.Length);
        }

        [Test]
        public void FillInTowers_Fixes620mLastSpan_WithOneTower()
        {
            var terrain = Slope(10f);
            var towers = new[] { 70f, 400f, 700f, 880f };
            var before = GondolaLineChecker.Check(G8, Base, At(1500f), float.NaN, towers, terrain);
            Assert.IsTrue(before.Issues.Any(i => i.Kind == GondolaIssueKind.SpanTooLong && math.abs(i.Actual - 620f) < 1f), string.Join(", ", before.Issues));

            var filled = GondolaLineChecker.FillInTowers(G8, Base, At(1500f), float.NaN, towers, terrain);
            Assert.IsNotNull(filled);
            Assert.AreEqual(5, filled.Count, "one tower added: the fewest that fix a 620 m span");
            var after = GondolaLineChecker.Check(G8, Base, At(1500f), float.NaN, filled, terrain);
            Assert.IsFalse(after.Issues.Any(i => i.Kind == GondolaIssueKind.SpanTooLong || i.Kind == GondolaIssueKind.Clearance), string.Join(", ", after.Issues));
        }

        [Test]
        public void Shack_UnderAStation_IsABuildingInTheWay_AndTreesInTheCorridorAreCleared()
        {
            var terrain = Slope(10f).WithShack(At(1500f)).WithTree(At(700f)).WithTree(At(700f) + new float2(30f, 0f));
            var plan = GondolaLineChecker.Check(G8, Base, At(1500f), float.NaN, new[] { 70f, 380f, 700f, 1000f, 1300f }, terrain);
            var issue = plan.Issues.First(i => i.Kind == GondolaIssueKind.Building);
            Assert.AreEqual("A building is in the way.", GondolaLineIssueText.Format(issue, G8));
            Assert.AreEqual(1, plan.ClearedTrees.Length, "only the tree in the corridor");
        }

        [Test]
        public void TowerOnASlopesMiddleSection_IsASlopeInTheWay()
        {
            // The site's slope query answers for the middle section of a built slope around the tower at 700 m.
            var site = new GondolaSite { OnSlope = r => r.Contains(At(700f)) };
            var plan = GondolaLineChecker.Check(G8, Base, At(1500f), float.NaN, new[] { 70f, 380f, 700f, 1000f, 1300f }, Slope(10f), site);
            var issue = plan.Issues.First(i => i.Kind == GondolaIssueKind.Slope);
            Assert.AreEqual(700f, issue.Along, 0.01f, "the tower is marked");
            Assert.AreEqual("A slope is in the way.", GondolaLineIssueText.OnSlope);
        }
    }
}
