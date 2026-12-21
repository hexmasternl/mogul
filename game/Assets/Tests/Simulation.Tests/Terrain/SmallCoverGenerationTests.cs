using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>
    /// The small-cover pass of game-art-detail-nature (tasks 5.3, 6.2, 6.3, design D5) on the coarse fixture map:
    /// trees and rocks are identical with and without it, it never lands on excluded ground, it is the same in two
    /// new games, the committed list round-trips, and the hiding rule follows removed hosts and removed cover.
    /// </summary>
    public sealed class SmallCoverGenerationTests
    {
        private static GeneratedMap Map => GeneratorFixture.Coarse;

        [Test]
        public void Pass_PlacesCover_AndLeavesTreesAndRocksUntouched()
        {
            var trees = Map.Trees.ToArray();
            var rocks = Map.Rocks.ToArray();
            Assert.That(Map.SmallCover.Count, Is.GreaterThan(100), "the coarse map gets small cover");

            ObjectPasses.SmallCover(Map); // again: reads trees and rocks only, on its own RNG channel
            CollectionAssert.AreEqual(trees, Map.Trees.ToArray(), "trees identical with and without the pass");
            CollectionAssert.AreEqual(rocks, Map.Rocks.ToArray(), "rocks identical with and without the pass");

            var without = BaseMapGenerator.GenerateLandform(GeneratorFixture.CoarseSettings());
            Assert.That(without.SmallCover, Is.Empty, "the landform alone has no small cover");
        }

        [Test]
        public void Cover_IsNeverOnExcludedGround()
        {
            var shacks = Map.Shacks.Select(s => s.Position).ToList();
            var tracks = Map.Tracks.SelectMany(t => t.Points.Select(p => (p, t.Width))).ToList();
            foreach (var item in Map.SmallCover)
            {
                var p = item.Position;
                Assert.AreEqual(MapRegion.Mountain, Map.Regions.Classify(p.x, p.y), $"{item.Kind} at {p} is off the valley floor and the apron");
                Assert.That(shacks.All(s => math.distance(s, p) >= ObjectPasses.SmallCoverShackClearance), $"{item.Kind} at {p} keeps 6 m from shacks");
                Assert.That(tracks.All(t => math.distance(t.p, p) > t.Width * 0.5f), $"{item.Kind} at {p} is not on a road or path");
                var reach = item.HostIsRock ? 4f * math.max(1f, Map.Rocks.Max(r => r.Scale)) : 5f;
                Assert.That(math.distance(item.Host, p), Is.InRange(1.5f, reach + 0.01f), "bound to a host nearby");
                if (!item.IsShrub)
                {
                    Assert.That(Map.Heights.AltitudeAt(p.x, p.y), Is.LessThan(ObjectPasses.LogMaxAltitude(Map.Settings.Profile) + 60f), "logs only below 2,000 m");
                }
            }

            Assert.That(Map.SmallCover.Any(c => !c.IsShrub), "some fallen logs");
            Assert.That(Map.SmallCover.Any(c => c.IsShrub), "some shrubs");
        }

        [Test]
        public void SameCover_InTwoNewGames()
        {
            var again = BaseMapGenerator.Generate(GeneratorFixture.CoarseSettings());
            CollectionAssert.AreEqual(Map.SmallCover, again.SmallCover);
        }

        [Test]
        public void Codec_RoundTrips()
        {
            var items = Map.SmallCover.Take(50).ToList();
            CollectionAssert.AreEqual(items, SmallCoverCodec.Read(SmallCoverCodec.Write(items)));
            Assert.That(SmallCoverCodec.Read(null), Is.Empty);
        }

        [Test]
        public void Visibility_FollowsRemovedHostsAndRemovedCover()
        {
            var items = new List<SmallCoverPlacement>
            {
                new SmallCoverPlacement { Position = new float2(100f, 100f), Host = new float2(103f, 100f) },
                new SmallCoverPlacement { Position = new float2(200f, 200f), Host = new float2(204f, 200f) },
                new SmallCoverPlacement { Position = new float2(300f, 300f), Host = new float2(302f, 300f) },
            };
            Assert.That(SmallCoverVisibility.Hidden(items, new float2[0]), Has.All.False, "nothing removed: all stand");

            var hidden = SmallCoverVisibility.Hidden(items, new[] { new float2(103.1f, 100f), new float2(197f, 200f) });
            Assert.IsTrue(hidden[0], "its host was removed");
            Assert.IsTrue(hidden[1], "removed cover 3 m away: built ground");
            Assert.IsFalse(hidden[2], "untouched cover stands");
        }
    }
}
