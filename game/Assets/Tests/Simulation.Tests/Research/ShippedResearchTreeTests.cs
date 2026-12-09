using System.IO;
using System.Linq;
using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>The shipped research tree file (game-research-tree task 1.3, research-tree spec "First content").</summary>
    public sealed class ShippedResearchTreeTests
    {
        private const string FilePath = "Assets/Mogul/Content/Resources/Research/research-tree.json";

        /// <summary>The spec's node table: id (without the <c>research.</c> prefix), unlocks (or effect key), needs, planned.</summary>
        private static readonly (string Id, string[] Unlocks, string[] Needs, bool Planned)[] SpecTable =
        {
            ("lifts.tbar", new[] { "lift.tow.tbar" }, new string[0], false),
            ("lifts.triple-chair", new[] { "lift.chair.triple" }, new[] { "lifts.tbar" }, false),
            ("lifts.quad-chair", new[] { "lift.chair.quad" }, new[] { "lifts.triple-chair" }, false),
            ("lifts.detachable-quad", new[] { "lift.detachable.quad" }, new[] { "lifts.quad-chair" }, false),
            ("lifts.detachable-six", new[] { "lift.detachable.six" }, new[] { "lifts.detachable-quad" }, false),
            ("lifts.detachable-eight", new[] { "lift.detachable.eight" }, new[] { "lifts.detachable-six" }, false),
            ("lifts.gondola", new string[0], new[] { "lifts.detachable-six" }, true),
            ("lifts.cable-car", new string[0], new[] { "lifts.gondola" }, true),
            ("snow.grooming-basics", new string[0], new string[0], true),
            ("snow.winch-groomer", new string[0], new[] { "snow.grooming-basics" }, true),
            ("snow.snowmaking", new string[0], new[] { "snow.grooming-basics" }, true),
            ("snow.terrain-park", new string[0], new[] { "snow.snowmaking" }, true),
            ("snow.night-lighting", new string[0], new[] { "snow.terrain-park" }, true),
            ("hospitality.luxury-apartments", new[] { "apartment.small.luxurious", "apartment.medium.luxurious", "apartment.double.luxurious", "apartment.large.luxurious" }, new string[0], false),
            ("hospitality.village-dining", new[] { "venue.restaurant.schnitzel-paradise", "venue.bar.village-pub", "venue.bar.lounge" }, new string[0], false),
            ("hospitality.mountain-huts", new[] { "venue.restaurant.alpine-hut" }, new string[0], false),
            ("hospitality.mountain-restaurants", new[] { "venue.restaurant.mountain-lodge", "venue.restaurant.panorama" }, new[] { "hospitality.mountain-huts" }, false),
            ("hospitality.hotels", new[] { "hotel.small.regular", "hotel.medium.regular", "hotel.large.regular" }, new string[0], false),
            ("hospitality.luxury-hotels", new[] { "hotel.small.luxurious", "hotel.medium.luxurious", "hotel.large.luxurious" }, new[] { "hospitality.hotels", "hospitality.luxury-apartments" }, false),
            ("hospitality.spa", new string[0], new[] { "hospitality.luxury-hotels" }, true),
            ("hospitality.apres-ski", new[] { "venue.bar.apres-ski", "venue.dancing.disco" }, new[] { "hospitality.village-dining" }, false),
            ("hospitality.apres-ski-dancing", new[] { "venue.dancing.apres-ski", "venue.dancing.nightclub" }, new[] { "hospitality.apres-ski" }, false),
            ("infrastructure.shuttle-bus", new string[0], new string[0], true),
            ("infrastructure.roads", new string[0], new[] { "infrastructure.shuttle-bus" }, true),
            ("infrastructure.village-connection", new string[0], new[] { "infrastructure.roads", "lifts.gondola" }, true),
            ("operations.lift-maintenance", new[] { ResearchEffectKeys.LiftWearRate }, new string[0], false),
            ("operations.staff-training", new[] { ResearchEffectKeys.MechanicWorkTime }, new[] { "operations.lift-maintenance" }, false),
            ("operations.ticket-gates", new string[0], new string[0], true),

            // game-play-lift-upgrades research-tree delta "Lift upgrade nodes"
            ("lifts.extra-carriers", new[] { "upgrade.lift.extra-carriers" }, new string[0], false),
            ("lifts.weather-covers", new[] { "upgrade.lift.weather-covers" }, new[] { "lifts.detachable-quad" }, false),
            ("lifts.heated-seats", new[] { "upgrade.lift.heated-seats" }, new[] { "lifts.weather-covers" }, false),
            ("operations.stronger-drive", new[] { "upgrade.lift.stronger-drive" }, new[] { "operations.lift-maintenance" }, false),
            ("operations.heavy-duty-sheaves", new[] { "upgrade.lift.heavy-duty-sheaves" }, new[] { "operations.lift-maintenance" }, false),
        };

        private static ResearchTree FromDisk() => ResearchTree.Parse(File.ReadAllText(FilePath));

        [Test]
        public void ShippedFile_PassesTheCheck()
        {
            CollectionAssert.IsEmpty(ResearchTreeValidator.Check(FromDisk()));
        }

        [Test]
        public void LoadedAtStart_IsTheFileOnDisk()
        {
            var disk = FromDisk();
            CollectionAssert.AreEqual(disk.Nodes.Select(n => n.Id).ToArray(), ResearchCatalogue.Tree.Nodes.Select(n => n.Id).ToArray());
            var research = new ResearchSystem();
            foreach (var n in disk.Nodes)
            {
                Assert.IsNotNull(research.Find(n.Id), $"{n.Id} is known to a new game's research");
            }
        }

        [Test]
        public void TBar_IsTheCheapestNodeThatIsNotPlanned()
        {
            var tree = FromDisk();
            var tbar = tree.Find(ResearchCatalogue.TBarLiftId);
            Assert.AreEqual(60.0, tbar.Points, 1e-9, "the research panel's T-bar cost is kept");
            foreach (var n in tree.Nodes.Where(n => !n.Planned && n != tbar))
            {
                Assert.Greater(n.Points, tbar.Points, n.Id);
            }
        }

        [Test]
        public void StartSet_MatchesTheSpec()
        {
            CollectionAssert.AreEquivalent(new[]
            {
                "lift.tow.button", "lift.chair.double", "apartment.small.regular", "apartment.medium.regular", "apartment.double.regular",
                "apartment.large.regular", "venue.restaurant.regular", "service.maintenance-garage", "service.rescue-station",
                "service.medical-centre", "service.ski-garden", "service.ski-school", "parking-lot",
            }, FromDisk().StartSet);
        }

        [Test]
        public void Nodes_MatchTheSpecTable()
        {
            var tree = FromDisk();
            Assert.AreEqual(SpecTable.Length, tree.Nodes.Count);
            foreach (var row in SpecTable)
            {
                var node = tree.Find("research." + row.Id);
                Assert.IsNotNull(node, row.Id);
                Assert.AreEqual(row.Planned, node.Planned, row.Id + " planned");
                CollectionAssert.AreEquivalent(row.Needs.Select(n => "research." + n), node.Prerequisites, row.Id + " needs");
                var gains = node.Unlocks.Concat(node.Effects.Select(e => e.Key)).ToArray();
                CollectionAssert.AreEquivalent(row.Unlocks, gains, row.Id + " unlocks");
                Assert.AreEqual(row.Id.Split('.')[0], node.BranchId, row.Id + " branch");
            }

            Assert.AreEqual(0.9, tree.Find("research.operations.lift-maintenance").Effects[0].Multiplier, 1e-12);
            Assert.AreEqual(0.8, tree.Find("research.operations.staff-training").Effects[0].Multiplier, 1e-12);
        }
    }
}
