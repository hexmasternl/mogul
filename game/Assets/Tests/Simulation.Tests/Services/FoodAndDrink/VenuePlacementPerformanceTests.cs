using System.Diagnostics;
using Mogul.Simulation.Services.FoodAndDrink;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Services.FoodAndDrink.VenuePlacementTests;

namespace Mogul.Tests.Services.FoodAndDrink
{
    /// <summary>A preview runs the venue check every frame (assets-restaurants-and-bars design §2, task 2.3).</summary>
    public sealed class VenuePlacementPerformanceTests
    {
        [Test]
        public void MountainLodge_Under02MillisecondsPerCall()
        {
            var design = VenueCatalogue.Get("venue.restaurant.mountain-lodge");
            var field = Slope(20f);
            Assert.IsTrue(VenuePlacement.Evaluate(field, AllMountain, design, At, 0f).IsValid, "valid on 20°");
            const int runs = 1000;
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < runs; i++)
            {
                VenuePlacement.Evaluate(field, AllMountain, design, At + new float2(i % 7, i % 5) * 0.1f, i % 10);
            }

            var meanMs = watch.Elapsed.TotalMilliseconds / runs;
            TestContext.WriteLine($"Mountain lodge placement: {meanMs:F4} ms per call");
            Assert.Less(meanMs, 0.2);
        }
    }
}
