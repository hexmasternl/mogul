using System.Linq;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>Gondola base, mid and end stations levelled instead of refused (game-play-lift-station-levelling task 2.3).</summary>
    public sealed class GondolaStationLevellingTests
    {
        private static readonly float2 Base = new float2(1000f, 200f);

        private static GondolaLiftType G8 => GondolaLiftCatalogue.Gondola8;

        private static readonly float[] Towers = { 70f, 380f, 700f, 1000f, 1300f };

        private static float2 At(float along) => Base + new float2(0f, along);

        /// <summary>A 10° slope along +Z with <paramref name="bankDegrees"/> for 40 m either side of each given distance along the line.</summary>
        private static SyntheticTowTerrain Banks(float bankDegrees, params float[] alongs) =>
            new SyntheticTowTerrain((x, z) =>
            {
                var h = 1000f + z * math.tan(math.radians(10f));
                foreach (var a in alongs)
                {
                    var c = Base.y + a;
                    var run = math.clamp(z, c - 40f, c + 40f) - (c - 40f);
                    h += run * (math.tan(math.radians(bankDegrees)) - math.tan(math.radians(10f)));
                }

                return h;
            }, 6000f, 4f);

        /// <summary>A 10° slope with a rounded 3 m hump across the line at <paramref name="along"/> (bumpy ground a station cannot absorb).</summary>
        private static SyntheticTowTerrain BumpAt(float along, float height) =>
            new SyntheticTowTerrain((x, z) =>
            {
                var u = (z - Base.y - along) / 10f;
                var bump = math.abs(u) < 1f ? height * 0.5f * (1f + math.cos(math.PI * u)) : 0f;
                return 1000f + z * math.tan(math.radians(10f)) + bump;
            }, 6000f, 4f);

        private static string Describe(GondolaLinePlan plan) => string.Join(", ", plan.Issues);

        [Test]
        public void ThroughoutTenDegrees_NoLevelling()
        {
            var plan = GondolaLineChecker.Check(G8, Base, At(1500f), float.NaN, Towers, Banks(10f));
            Assert.IsTrue(plan.IsValid, Describe(plan));
            CollectionAssert.IsEmpty(plan.Levellings);
        }

        [Test]
        public void BaseOnABank_IsLevelledBehindTheStation()
        {
            var plan = GondolaLineChecker.Check(G8, Base, At(1500f), float.NaN, Towers, Banks(17f, 0f));
            Assert.IsFalse(plan.Issues.Any(i => i.Kind is GondolaIssueKind.StationGround or GondolaIssueKind.StationTooSteepToLevel), Describe(plan));
            Assert.AreEqual(1, plan.Levellings.Count);
            Assert.Less(plan.Levellings[0].Area.Centre.y, plan.Levellings[0].Footprint.Centre.y, "apron behind the base");
            Assert.IsEmpty(GondolaLineChecker.CheckBase(G8, Base, 0f, Banks(17f, 0f)), "on its own too");
        }

        [Test]
        public void MidStationOnABank_IsLevelledAcrossTheLine()
        {
            var plan = GondolaLineChecker.Check(G8, Base, At(1500f), 700f, new[] { 70f, 380f, 1000f, 1300f }, BumpAt(700f, 3f));
            Assert.IsFalse(plan.Issues.Any(i => i.Kind is GondolaIssueKind.StationGround or GondolaIssueKind.StationTooSteepToLevel), Describe(plan));
            Assert.AreEqual(1, plan.Levellings.Count);
            var level = plan.Levellings[0];
            Assert.AreEqual(level.Footprint.HalfWidth + StationLevelling.ApronDepth, level.Area.HalfWidth, 1e-3f, "aprons on both sides across the line");
            Assert.AreEqual(level.FlatHeight + GondolaLiftCatalogue.StationCableHeight, plan.MidCable, 0.05f, "the mid-station stands on the levelled height");
            Assert.LessOrEqual(level.DeepestChange, 8f);
        }

        [Test]
        public void EndStationOnABank_IsLevelledBeyondTheStation()
        {
            var plan = GondolaLineChecker.Check(G8, Base, At(1500f), float.NaN, Towers, Banks(17f, 1500f));
            Assert.IsFalse(plan.Issues.Any(i => i.Kind is GondolaIssueKind.StationGround or GondolaIssueKind.StationTooSteepToLevel), Describe(plan));
            Assert.AreEqual(1, plan.Levellings.Count);
            Assert.Greater(plan.Levellings[0].Area.Centre.y, plan.Levellings[0].Footprint.Centre.y, "apron beyond the end station");
        }

        [Test]
        public void BaseOnACliff_IsTooSteepToLevel()
        {
            var issues = GondolaLineChecker.CheckBase(G8, Base, 0f, Banks(45f, 0f));
            var issue = issues.Single(i => i.Kind == GondolaIssueKind.StationTooSteepToLevel);
            Assert.AreEqual(0, issue.Station);
            Assert.Greater(issue.Actual, 8f);
        }
    }
}
