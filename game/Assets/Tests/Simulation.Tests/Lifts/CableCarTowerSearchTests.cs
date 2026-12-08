using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.UI.Build.CableCar;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.CableCarTestTerrain;

namespace Mogul.Tests.Lifts
{
    /// <summary>The tower suggestion and the height choice (cable car task 2.3, specs/cable-car-line).</summary>
    public sealed class CableCarTowerSearchTests
    {
        private static string Reasons(CableCarLinePlan plan) => string.Join(", ", plan.Issues.Select(i => CableCarLineIssueText.Format(i)));

        /// <summary>A 3,000 m run to a summit crest with a broad bulge in the middle that a free span would cut through.</summary>
        private static SyntheticTowTerrain Convex()
        {
            const float length = 3000f;
            var valley = ValleyProfile(length, 1300f);
            return Profile(a =>
            {
                var u = math.saturate((a - 40f) / (length - 190f));
                return valley(a) + 300f * math.sin(math.PI * u);
            });
        }

        [Test]
        public void FreeSpanOverAValley_SuggestsNoTowers()
        {
            var plan = CableCarLineSolver.Plan(Car100, Base, TopAt(1800f), null, Profile(ValleyProfile(1800f, 800f)));
            Assert.AreEqual(0, plan.Towers.Count);
            Assert.IsTrue(plan.IsValid, Reasons(plan));
        }

        [Test]
        public void ConvexSlope_GetsTowersOnTheBulge_AndIsValid()
        {
            var terrain = Convex();
            var free = CableCarLineSolver.Check(Car100, Base, TopAt(3000f), null, terrain);
            Assert.IsTrue(free.Issues.Any(i => i.Kind == CableCarIssueKind.Clearance), "a free span cuts through the bulge");
            var plan = CableCarLineSolver.Plan(Car100, Base, TopAt(3000f), null, terrain);
            Assert.GreaterOrEqual(plan.Towers.Count, 1);
            Assert.IsTrue(plan.IsValid, Reasons(plan) + " / " + string.Join(", ", plan.Towers));
        }

        [Test]
        public void SameStationsTwice_SameSuggestion()
        {
            var a = CableCarLineSolver.SuggestTowers(Car100, Base, TopAt(3000f), Convex());
            var b = CableCarLineSolver.SuggestTowers(Car100, Base, TopAt(3000f), Convex());
            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void MovingATower_ChoosesItsHeightAgain_AndChecksAgain()
        {
            var terrain = Convex();
            var suggested = CableCarLineSolver.SuggestTowers(Car100, Base, TopAt(3000f), terrain);
            var along = suggested.Select(t => t.Along).ToList();
            along[0] += 200f;
            var plan = CableCarLineSolver.Plan(Car100, Base, TopAt(3000f), along, terrain);
            Assert.AreEqual(along[0], plan.Towers[0].Along, 1e-3f, "the tower stands at its new place");
            var chosen = CableCarLineSolver.ChooseHeights(Car100, Base, TopAt(3000f), along, terrain);
            CollectionAssert.AreEqual(chosen, plan.Towers);
            foreach (var t in plan.Towers)
            {
                Assert.That(t.Height, Is.InRange(15, 60));
                Assert.AreEqual(0, t.Height % 5);
            }

            // Lower than chosen would not clear the ground (unless already the lowest).
            var t0 = plan.Towers[0];
            if (t0.Height > 15 && plan.IsValid)
            {
                var lower = plan.Towers.ToList();
                lower[0] = new CableCarTower(t0.Along, t0.Height - 5);
                var check = CableCarLineSolver.Check(Car100, Base, TopAt(3000f), lower, terrain);
                Assert.IsFalse(check.IsValid);
            }
        }

        [Test]
        public void NoFourthTower()
        {
            var towers = new[] { new CableCarTower(500f, 30), new CableCarTower(900f, 30), new CableCarTower(1300f, 30), new CableCarTower(1600f, 30) };
            var plan = CableCarLineSolver.Check(Car100, Base, TopAt(1800f), towers, Profile(ValleyProfile(1800f, 800f)));
            Assert.AreEqual(3, plan.Towers.Count);
            Assert.AreEqual(3, CableCarCatalogue.MaxTowers);
        }

        [Test]
        public void WorstCaseSuggestion_On3500m_FinishesWithin200msInTheJob()
        {
            // An even ramp: no layout of up to three towers keeps the cabins clear, so the search runs to the end.
            var terrain = Profile(RampProfile(16f));
            var top = TopAt(3300f);
            var input = CableCarSearchInput.Build(Car100, Base, top, terrain);
            CableCarTowerSearch.Run(input); // warm up
            var watch = Stopwatch.StartNew();
            var result = Task.Run(() => CableCarTowerSearch.Run(input)).Result;
            watch.Stop();
            UnityEngine.Debug.Log($"3,500 m worst-case search: {watch.Elapsed.TotalMilliseconds:0.0} ms, {result.Along.Length} towers, {result.Problems} problems");
            Assert.Less(watch.Elapsed.TotalMilliseconds, 200.0);
            Assert.LessOrEqual(result.Along.Length, 3);
        }

        [Test]
        public void Suggester_CachesPerStationPair()
        {
            var terrain = Profile(ValleyProfile(1800f, 800f));
            var suggester = new CableCarTowerSuggester();
            System.Collections.Generic.List<CableCarTower> towers = null;
            var watch = Stopwatch.StartNew();
            while (!suggester.TryGet(Car100, Base, TopAt(1800f), terrain, null, out towers) && watch.ElapsedMilliseconds < 5000)
            {
                System.Threading.Thread.Sleep(1);
            }

            Assert.IsNotNull(towers);
            Assert.IsTrue(suggester.TryGet(Car100, Base, TopAt(1800f), terrain, null, out var again), "cached");
            CollectionAssert.AreEqual(towers, again);
        }
    }
}
