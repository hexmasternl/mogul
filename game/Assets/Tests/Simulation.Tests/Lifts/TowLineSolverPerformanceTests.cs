using System.Diagnostics;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The solver is fast enough to re-run while the top station preview moves (tow lift task 2.5).</summary>
    public sealed class TowLineSolverPerformanceTests
    {
        public const int Runs = 200;
        public const double BudgetMs = 2.0;

        /// <summary>
        /// When one or both stations need levelling (even a refused one) the solver also plans the levellings (lift-station-levelling, about 1.5 ms
        /// each); the preview re-solves only after the top station moved 0.5 m, so this still keeps up.
        /// </summary>
        public const double LevelledBudgetMs = 8.0;

        [Test]
        public void A1500mLineOnTheCommittedMap_SolvesInUnder2msOnAverage()
        {
            var map = MapTowTerrainTests.Map;
            Assert.IsNotNull(map, MapTowTerrainTests.MapPath);
            var terrain = new MapTowTerrain(map.LoadHeightField(), map.BuildCover());

            // The steepest-rising 1,500 m line from the middle of the map, so the line crosses real slopes.
            var basePosition = terrain.Size * 0.5f;
            var top = basePosition;
            var bestRise = float.MinValue;
            for (var i = 0; i < 32; i++)
            {
                var angle = math.PI * 2f * i / 32f;
                var candidate = basePosition + new float2(math.sin(angle), math.cos(angle)) * 1450f;
                if (math.any(candidate < 20f) || math.any(candidate > terrain.Size - 20f))
                {
                    continue;
                }

                var rise = terrain.AltitudeAt(candidate.x, candidate.y);
                if (rise > bestRise)
                {
                    bestRise = rise;
                    top = candidate;
                }
            }

            Assert.AreNotEqual(basePosition, top, "a 1,450 m horizontal line fits on the map");

            // Shorten the run in that direction until the line between the bullwheels is 1,500 m long.
            var direction = math.normalize(top - basePosition);
            var run = 1450f;
            for (var i = 0; i < 20; i++)
            {
                top = basePosition + direction * run;
                var rise = terrain.AltitudeAt(top.x, top.y) - terrain.AltitudeAt(basePosition.x, basePosition.y);
                run *= 1500f / math.sqrt(run * run + rise * rise);
            }
            var request = new TowLineRequest(TowLiftCatalogue.TBar, basePosition, top);
            var plan = TowLineSolver.Solve(request, terrain); // warm-up (JIT)
            for (var i = 0; i < 5; i++)
            {
                TowLineSolver.Solve(request, terrain);
            }

            var watch = Stopwatch.StartNew();
            for (var i = 0; i < Runs; i++)
            {
                TowLineSolver.Solve(request, terrain);
            }

            watch.Stop();
            var mean = watch.Elapsed.TotalMilliseconds / Runs;
            TestContext.WriteLine($"{plan.Length:0} m, {plan.Poles.Length} poles, {plan.Issues.Count} issues, {plan.Levellings.Count} levellings: {mean:0.000} ms per solve");
            Assert.AreEqual(1500f, plan.Length, 5f);
            Assert.Greater(plan.Poles.Length, 40);
            Assert.Less(mean, plan.Levellings.Count + plan.RefusedLevellings.Count > 0 ? LevelledBudgetMs : BudgetMs, $"mean {mean:0.000} ms, {plan.Levellings.Count} levellings, {plan.RefusedLevellings.Count} refused, {plan.Issues.Count} issues");
        }
    }
}
