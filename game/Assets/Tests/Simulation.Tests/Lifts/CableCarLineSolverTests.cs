using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Tow;
using Mogul.UI.Build.CableCar;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.CableCarTestTerrain;

namespace Mogul.Tests.Lifts
{
    /// <summary>The cable car line checks (cable car task 2.2, specs/cable-car-line), on synthetic terrain.</summary>
    public sealed class CableCarLineSolverTests
    {
        private static CableCarLinePlan Check(SyntheticTowTerrain terrain, float length, params CableCarTower[] towers) =>
            CableCarLineSolver.Check(Car100, Base, TopAt(length), towers, terrain);

        private static List<string> Reasons(CableCarLinePlan plan) => plan.Issues.Select(i => CableCarLineIssueText.Format(i)).ToList();

        [Test]
        public void FreeSpanOverAValley_IsValid_AndTheStationsFaceAlongTheLine()
        {
            var plan = Check(Profile(ValleyProfile(1800f, 800f)), 1800f);
            Assert.IsTrue(plan.IsValid, string.Join(", ", Reasons(plan)));
            Assert.AreEqual(0f, plan.Frame.Forward.x, 1e-5f);
            Assert.AreEqual(1f, plan.Frame.Forward.y, 1e-5f, "the line runs straight north from base to top");
            Assert.AreEqual(2, plan.Path.Supports.Count);
        }

        [Test]
        public void TwoTowers_GiveThreeSpans()
        {
            var plan = Check(Profile(ValleyProfile(2400f, 900f)), 2400f, new CableCarTower(800f, 30), new CableCarTower(1600f, 30));
            Assert.AreEqual(4, plan.Path.Supports.Count, "base, tower 1, tower 2, top");
            Assert.AreEqual(2, plan.TowerFootprints.Length);
        }

        [Test]
        public void TooShort_ReadsTheLength()
        {
            var plan = Check(Profile(RampProfile(1f)), 800f);
            Assert.AreEqual(CableCarIssueKind.TooShort, plan.Issues[0].Kind);
            Assert.AreEqual("Too short: 800 m, min 1,000 m for a cable car.", Reasons(plan)[0]);
        }

        [Test]
        public void TooLongAndSpanTooLong_BothReasons_TooLongFirst()
        {
            var plan = Check(Profile(ValleyProfile(3600f, 600f)), 3600f);
            var kinds = plan.Issues.Select(i => i.Kind).ToList();
            Assert.Contains(CableCarIssueKind.TooLong, kinds);
            Assert.Contains(CableCarIssueKind.SpanTooLong, kinds);
            Assert.Less(kinds.IndexOf(CableCarIssueKind.TooLong), kinds.IndexOf(CableCarIssueKind.SpanTooLong));
            StringAssert.StartsWith("Too long: 3,6", Reasons(plan)[0]);
        }

        [Test]
        public void SpanTooLong_ReadsTheSpan()
        {
            var plan = Check(Profile(ValleyProfile(3200f, 700f)), 3200f);
            Assert.Contains("Span 3,200 m, max 2,500 m. Add a tower.", Reasons(plan));
        }

        [Test]
        public void OutsideTheMap_AndDownhill()
        {
            var off = Check(Profile(ValleyProfile(1800f, 800f), 1500f), 1800f);
            Assert.AreEqual(new[] { "Outside the map." }, Reasons(off).ToArray());

            var down = Check(Profile(a => Valley - math.max(0f, a - 40f) * 0.1f), 1500f);
            Assert.AreEqual(CableCarLineIssueText.NotUphill, Reasons(down)[0]);
        }

        [Test]
        public void BaseOnABank_IsLevelled_AlsoOnItsOwn()
        {
            var bank = Profile(a => Valley + a * math.tan(math.radians(15f)));
            var plan = Check(bank, 1800f);
            Assert.IsFalse(plan.Issues.Any(i => i.Kind is CableCarIssueKind.BaseGround or CableCarIssueKind.BaseTooSteepToLevel), string.Join(", ", Reasons(plan)));
            Assert.AreEqual(1, plan.Levellings.Count, "the base station is levelled (lift-station-levelling)");
            Assert.Less(plan.Levellings[0].Area.Centre.y, Base.y, "its apron lies behind it, away from the line");
            var alone = CableCarLineSolver.CheckBase(Base, bank);
            Assert.IsFalse(alone.Any(i => i.Kind is CableCarIssueKind.BaseGround or CableCarIssueKind.BaseTooSteepToLevel), string.Join(", ", alone));
            Assert.IsEmpty(CableCarLineSolver.CheckBase(Base, Profile(ValleyProfile(1800f, 800f))), "flat valley ground is usable");
            Assert.IsEmpty(Check(Profile(ValleyProfile(1800f, 800f)), 1800f).Levellings, "ground that passes is not levelled");
        }

        [Test]
        public void BaseOnACliff_IsTooSteepToLevel()
        {
            var cliff = Profile(a => Valley + math.max(a, -60f) * math.tan(math.radians(35f)));
            Assert.Contains(CableCarIssueKind.BaseTooSteepToLevel, CableCarLineSolver.CheckBase(Base, cliff).Select(i => i.Kind).ToList());
        }

        [Test]
        public void TopStationOnSummitRock_At38Degrees_IsAccepted_At50Not()
        {
            // The summit run, then the last 30 m before the top and the whole top footprint on an even rock slope.
            System.Func<float, float> Rock(float deg) => a =>
            {
                var valley = ValleyProfile(1500f, 600f);
                return a < 1470f ? valley(a) : valley(1470f) + (a - 1470f) * math.tan(math.radians(deg));
            };

            var ok = Check(Profile(Rock(38f)), 1500f);
            Assert.IsFalse(ok.Issues.Any(i => i.Kind == CableCarIssueKind.TopGround), string.Join(", ", Reasons(ok)));
            Assert.IsFalse(ok.Levellings.Any(l => l.Footprint.Centre.y > Base.y + 100f), "the top station keeps its plinth and is not levelled");
            var range = Rock(38f)(1518f) - Rock(38f)(1494f);
            Assert.Greater(range, 18f, "about 18 m across the footprint");
            var steep = Check(Profile(Rock(50f)), 1500f);
            Assert.Contains(CableCarLineIssueText.TopGround, Reasons(steep));
        }

        [Test]
        public void HumpUnderAFreeSpan_FailsTheClearance_AndIsMarked()
        {
            const float length = 1800f;
            var valley = ValleyProfile(length, 800f);
            var clear = Check(Profile(valley), length);
            var floor = clear.Path.FloorAt(900f);
            var hump = floor - 8f - valley(900f);
            var plan = Check(Profile(a => valley(a) + hump * math.exp(-(a - 900f) * (a - 900f) / (2f * 20f * 20f))), length);
            Assert.Contains(CableCarLineIssueText.Clearance, Reasons(plan));
            var issue = plan.Issues.First(i => i.Kind == CableCarIssueKind.Clearance);
            Assert.AreEqual(900f, issue.Along, 10f, "the hump is marked");
        }

        [Test]
        public void HighOverAForest_IsValid_AndNoTreeUnderTheLineIsCleared()
        {
            var terrain = Profile(ValleyProfile(1800f, 800f));
            for (var a = 400f; a < 1400f; a += 20f)
            {
                terrain.WithTree(TopAt(a) + new float2(3f, 0f));
            }

            terrain.WithTree(TopAt(30f)); // in the base approach: cleared
            var plan = Check(terrain, 1800f);
            Assert.IsTrue(plan.IsValid, string.Join(", ", Reasons(plan)));
            Assert.AreEqual(new[] { 50 }, plan.ClearedTrees, "only the tree in the approach");
        }

        [Test]
        public void SteepFace_IsTooSteep_AndMarkedNearTheTop()
        {
            var plan = Check(Profile(a => a <= 40f ? Valley : Valley + (a - 40f) * 2.05f), 900f);
            var issue = plan.Issues.First(i => i.Kind == CableCarIssueKind.TooSteep);
            Assert.Greater(issue.Actual, 60f);
            Assert.Greater(issue.Along, 450f);
            Assert.AreEqual($"Too steep: {CableCarLineIssueText.Number(issue.Actual)}°, max 60° for a cable car.", CableCarLineIssueText.Format(issue));
        }

        [Test]
        public void SteepTowerGround_NamesTheTower()
        {
            var valley = ValleyProfile(2000f, 800f);
            var terrain = Profile(a => valley(a) + math.clamp(a - 1195f, 0f, 10f) * math.tan(math.radians(60f)));
            var plan = Check(terrain, 2000f, new CableCarTower(600f, 20), new CableCarTower(1200f, 20));
            Assert.Contains("Ground too steep for tower 2.", Reasons(plan));
        }

        [Test]
        public void SharpBendOverATower_NamesTheTower()
        {
            // A pinnacle in the middle of a gentle ramp: the rope climbs to it steeply and drops away.
            var terrain = Profile(a => Valley + math.max(0f, a - 40f) * 0.17f + 400f * math.exp(-(a - 600f) * (a - 600f) / (2f * 15f * 15f)));
            var plan = Check(terrain, 1200f, new CableCarTower(600f, 15));
            Assert.Contains("The track rope bends too much at tower 1. Move it or add a tower.", Reasons(plan));
        }

        [Test]
        public void SlopeAndPathUnderTheLine_AreAllowed()
        {
            var site = new CableCarSite { OnSlope = r => r.Centre.y > 600f && r.Centre.y < 1500f };
            var plan = CableCarLineSolver.Check(Car100, Base, TopAt(1800f), null, Profile(ValleyProfile(1800f, 800f)), site);
            Assert.IsTrue(plan.IsValid, string.Join(", ", Reasons(plan)));
        }

        [Test]
        public void ShackInTheTopApproach_IsInTheWay_AndMarked()
        {
            var terrain = Profile(ValleyProfile(1800f, 800f)).WithShack(TopAt(1770f));
            var plan = Check(terrain, 1800f);
            Assert.AreEqual(new[] { CableCarLineIssueText.Shack }, Reasons(plan).ToArray());
            Assert.AreEqual(TopAt(1770f), plan.Issues[0].Position);
        }

        [Test]
        public void ShackAndRoadUnderTheOpenLine_DoNotMatter()
        {
            var terrain = Profile(ValleyProfile(1800f, 800f)).WithShack(TopAt(900f));
            terrain.Road.Add(new float2(0f, 1300f));
            terrain.Road.Add(new float2(3000f, 1300f));
            Assert.IsTrue(Check(terrain, 1800f).IsValid);
            var roadAtBase = Profile(ValleyProfile(1800f, 800f));
            roadAtBase.Road.Add(new float2(0f, 190f));
            roadAtBase.Road.Add(new float2(3000f, 190f));
            Assert.Contains(CableCarLineIssueText.Road, Reasons(Check(roadAtBase, 1800f)));
        }

        [Test]
        public void AnotherLiftsFootprintInAnApproach_IsInTheWay()
        {
            var other = new Occupancy(OrientedRect.FromFrame(new LineFrame(new float2(900f, 230f), new float2(1100f, 230f)), 0f, 200f, -3f, 3f));
            var plan = CableCarLineSolver.Check(Car100, Base, TopAt(1800f), null, Profile(ValleyProfile(1800f, 800f)), new CableCarSite { Lifts = other });
            Assert.Contains(CableCarLineIssueText.OtherLift, Reasons(plan));
        }

        [Test]
        public void Crossing_HighOverAChairlift_IsAllowed_TooLowOverATBar_IsNot()
        {
            var terrain = Profile(ValleyProfile(1800f, 800f));
            var clear = Check(terrain, 1800f);
            var high = Cable(900f, clear.Path.FloorAt(900f) - 60f);
            var low = Cable(120f, clear.Path.FloorAt(120f) - 10f);
            var ok = CableCarLineSolver.Check(Car100, Base, TopAt(1800f), null, terrain, new CableCarSite { Cables = new[] { high } });
            Assert.IsTrue(ok.IsValid, string.Join(", ", Reasons(ok)));
            var bad = CableCarLineSolver.Check(Car100, Base, TopAt(1800f), null, terrain, new CableCarSite { Cables = new[] { low } });
            Assert.AreEqual(new[] { CableCarLineIssueText.OtherLift }, Reasons(bad).ToArray());
            Assert.AreEqual(120f, bad.Issues[0].Along, 5f, "the crossing is marked");
        }

        [Test]
        public void BouldersInTheTopFootprint_AreMarkedForClearing_NotInvalid()
        {
            var terrain = Profile(ValleyProfile(1800f, 800f)).WithRock(TopAt(1805f), 2f).WithRock(TopAt(1810f) + new float2(3f, 0f));
            var plan = Check(terrain, 1800f);
            Assert.IsTrue(plan.IsValid, string.Join(", ", Reasons(plan)));
            Assert.AreEqual(new[] { 0, 1 }, plan.ClearedRocks);
        }

        /// <summary>A cable crossing the line at right angles <paramref name="along"/> m from the base at altitude <paramref name="altitude"/>.</summary>
        private static IReadOnlyList<float3> Cable(float along, float altitude)
        {
            var points = new List<float3>();
            for (var x = 800f; x <= 1200f; x += 5f)
            {
                points.Add(new float3(x, altitude, Base.y + along));
            }

            return points;
        }

        private sealed class Occupancy : ILiftOccupancy
        {
            public Occupancy(params OrientedRect[] rects) => Occupied = rects;

            public IReadOnlyList<OrientedRect> Occupied { get; }
        }

        [Test]
        public void TowerOnASlopesMiddleSection_IsASlopeInTheWay_ButTheCableOverItIsNot()
        {
            var tower = Base + new float2(0f, 800f);
            var site = new CableCarSite { OnSlope = r => r.Contains(tower) };
            var plan = CableCarLineSolver.Check(Car100, Base, TopAt(2400f), new[] { new CableCarTower(800f, 30), new CableCarTower(1600f, 30) },
                Profile(ValleyProfile(2400f, 900f)), site);
            Assert.Contains(CableCarLineIssueText.OnSlope, Reasons(plan));
            Assert.AreEqual("A slope is in the way.", CableCarLineIssueText.OnSlope);

            var under = new CableCarSite { OnSlope = r => r.Contains(Base + new float2(0f, 1200f)) };
            var free = CableCarLineSolver.Check(Car100, Base, TopAt(2400f), new[] { new CableCarTower(800f, 30), new CableCarTower(1600f, 30) },
                Profile(ValleyProfile(2400f, 900f)), under);
            Assert.IsFalse(free.Issues.Any(i => i.Kind == CableCarIssueKind.Slope), "a slope under the open span does not count");
        }
    }
}
