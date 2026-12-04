using System.Collections.Generic;
using System.Diagnostics;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The tree grid index on the committed base map (game-play-build-appartments task 1.2).</summary>
    public sealed class TreeGridIndexTests
    {
        [Test]
        public void IndexFindsTheSameTreesAsABruteForceScan()
        {
            var map = MapTowTerrainTests.Map;
            Assert.IsNotNull(map, MapTowTerrainTests.MapPath);
            var cover = map.BuildCover();
            var index = TreeGridIndex.FromCover(cover);
            Assert.AreEqual(cover.Trees.Count, index.Count);
            Assert.Greater(index.Count, 1000, "the base map has forests");

            var large = ApartmentCatalogue.Get(ApartmentSize.Large, ApartmentVariant.Regular);
            for (var k = 0; k < 40; k++)
            {
                var centre = cover.Trees[k * cover.Trees.Count / 40].Position;
                var footprint = new BuildingFootprint(centre, k * 15f, large.FootprintM);
                var expected = new List<int>();
                for (var i = 0; i < cover.Trees.Count; i++)
                {
                    if (footprint.Contains(cover.Trees[i].Position))
                    {
                        expected.Add(i);
                    }
                }

                CollectionAssert.AreEqual(expected, ApartmentPlacement.TreesInside(footprint, index), "spot " + k);
            }
        }

        [Test]
        public void LargeCheckWithTheIndex_StaysUnderAMillisecond()
        {
            var map = MapTowTerrainTests.Map;
            var field = map.LoadHeightField();
            var cover = map.BuildCover();
            var index = TreeGridIndex.FromCover(cover);
            var large = ApartmentCatalogue.Get(ApartmentSize.Large, ApartmentVariant.Luxurious);
            var built = new List<BuildingFootprint>();
            for (var i = 0; i < 20; i++)
            {
                built.Add(new BuildingFootprint(new float2(100f + i * 20f, 100f), 0f, large.FootprintM));
            }

            const int runs = 200;
            var spots = new float2[runs];
            for (var i = 0; i < runs; i++)
            {
                spots[i] = cover.Trees[i * cover.Trees.Count / runs].Position;
            }

            for (var i = 0; i < 10; i++)
            {
                ApartmentPlacement.Evaluate(field, large, spots[i], 0f, built, index);
            }

            var watch = Stopwatch.StartNew();
            for (var i = 0; i < runs; i++)
            {
                ApartmentPlacement.Evaluate(field, large, spots[i], i * 15f, built, index);
            }

            watch.Stop();
            var average = watch.Elapsed.TotalMilliseconds / runs;
            TestContext.WriteLine($"Large check with trees and 20 built: {average:0.000} ms on average");
            Assert.Less(average, 1.0);
        }
    }
}
