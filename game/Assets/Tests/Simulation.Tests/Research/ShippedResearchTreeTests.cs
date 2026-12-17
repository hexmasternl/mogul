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
            ("lifts.triple-chair", new[] { "lift.chair.triple" }, new string[0], false),
            ("lifts.quad-chair", new[] { "lift.chair.quad" }, new[] { "lifts.triple-chair" }, false),
            ("lifts.detachable-quad", new[] { "lift.detachable.quad" }, new[] { "lifts.quad-chair" }, false),
            ("lifts.detachable-six", new[] { "lift.detachable.six" }, new[] { "lifts.detachable-quad" }, false),
            ("lifts.detachable-eight", new[] { "lift.detachable.eight" }, new[] { "lifts.detachable-six" }, false),
            ("lifts.gondola", new[] { "lift.gondola.8", "lift.gondola.10" }, new[] { "lifts.detachable-six" }, false),
            ("lifts.cable-car", new[] { "lift.cablecar.80", "lift.cablecar.100", "lift.cablecar.150" }, new[] { "lifts.gondola" }, false),
            ("snow.grooming-basics", new[] { "groomer.speed" }, new string[0], false),
            ("snow.winch-groomer", new[] { "upgrade.groomer.winch" }, new[] { "snow.grooming-basics" }, false),
            ("snow.snowmaking", new string[0], new[] { "snow.grooming-basics" }, true),
            ("snow.terrain-park", new string[0], new[] { "snow.snowmaking" }, true),
            ("snow.night-lighting", new string[0], new[] { "snow.terrain-park" }, true),
            ("hospitality.luxury-apartments", new[] { "apartment.small.luxurious", "apartment.medium.luxurious", "apartment.double.luxurious", "apartment.large.luxurious" }, new string[0], false),
            ("hospitality.village-dining", new[] { "venue.restaurant.schnitzel-paradise", "venue.bar.lounge", "venue.restaurant.pizzeria", "venue.restaurant.creperie" }, new string[0], false),
            ("hospitality.regional-cuisine", new[] { "venue.restaurant.bierstube", "venue.restaurant.kaesestube", "venue.restaurant.noodle-bar", "venue.bar.irish-pub" }, new[] { "hospitality.village-dining" }, false),
            ("hospitality.fine-dining", new[] { "venue.restaurant.steakhouse", "venue.restaurant.gourmet-edelweiss", "venue.bar.vinothek" }, new[] { "hospitality.regional-cuisine" }, false),
            ("hospitality.mountain-huts", new[] { "venue.restaurant.alpine-hut" }, new string[0], false),
            ("hospitality.mountain-restaurants", new[] { "venue.restaurant.mountain-lodge", "venue.restaurant.panorama" }, new[] { "hospitality.mountain-huts" }, false),
            ("hospitality.hotels", new[] { "hotel.small.regular", "hotel.medium.regular", "hotel.large.regular" }, new string[0], false),
            ("hospitality.luxury-hotels", new[] { "hotel.small.luxurious", "hotel.medium.luxurious", "hotel.large.luxurious" }, new[] { "hospitality.hotels", "hospitality.luxury-apartments" }, false),
            ("hospitality.spa", new string[0], new[] { "hospitality.luxury-hotels" }, true),
            ("hospitality.apres-ski", new[] { "venue.bar.apres-ski", "venue.dancing.disco", "venue.bar.karaoke", "venue.bar.igloo" }, new[] { "hospitality.village-dining" }, false),
            ("hospitality.apres-ski-dancing", new[] { "venue.dancing.apres-ski", "venue.dancing.nightclub", "venue.dancing.party-alm", "venue.dancing.snow-lounge" }, new[] { "hospitality.apres-ski" }, false),
            ("infrastructure.shuttle-bus", new[] { "infrastructure.bus-stop", "infrastructure.shuttle-line" }, new string[0], false), // game-play-parking-roads-shuttle 4.6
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
        public void GondolasAndCableCars_AreChecked()
        {
            // research-tree "Gondolas and cable cars are checked" (game-play-tbar-start-lift design §3).
            var ids = ResearchItems.CatalogueIds();
            foreach (var id in new[] { "lift.gondola.8", "lift.gondola.10", "lift.cablecar.80", "lift.cablecar.100", "lift.cablecar.150" })
            {
                CollectionAssert.Contains(ids, id);
            }

            var text = File.ReadAllText(FilePath).Replace("\"lift.gondola.8\", \"lift.gondola.10\"", "\"lift.gondola.8\"");
            var problems = ResearchTreeValidator.Check(ResearchTree.Parse(text));
            Assert.IsTrue(problems.Any(p => p.Contains("lift.gondola.10") && p.Contains("not reachable")), string.Join("\n", problems));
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
        public void TripleChair_IsTheFirstResearch()
        {
            // research-tree "Triple chairlift is the first research" (game-play-tbar-start-lift design §2; game-research-cost-tiers D2:
            // the cheapest Major node, while Small, Medium and Large nodes may cost less).
            var tree = FromDisk();
            var triple = tree.Find(ResearchCatalogue.TripleChairLiftId);
            Assert.IsNotNull(triple);
            Assert.AreEqual(ResearchNodeSize.Major, triple.Size);
            CollectionAssert.IsEmpty(triple.Prerequisites, "the Triple chairlift is the Lifts root");
            Assert.AreEqual(60.0, triple.Points, 1e-9, "the Triple chairlift takes over the T-bar's 60 RP");
            Assert.AreEqual(ResearchNodeState.Off, new ResearchSystem().StateOf(triple.Id), "Available in a new game");
            foreach (var n in tree.Nodes.Where(n => !n.Planned && n != triple && n.Size == ResearchNodeSize.Major))
            {
                Assert.Greater(n.Points, triple.Points, n.Id);
            }
        }

        /// <summary>The sizes of game-research-cost-tiers D3 (planned nodes too), without the <c>research.</c> prefix.</summary>
        private static readonly (string Size, string[] Ids)[] SpecSizes =
        {
            ("small", new[] { "lifts.extra-carriers", "operations.stronger-drive", "operations.heavy-duty-sheaves", "snow.grooming-basics", "operations.lift-maintenance",
                "hospitality.luxury-apartments", "hospitality.village-dining", "hospitality.mountain-huts", "operations.ticket-gates" }),
            ("medium", new[] { "lifts.weather-covers", "lifts.heated-seats", "operations.staff-training", "snow.winch-groomer", "hospitality.regional-cuisine",
                "hospitality.mountain-restaurants", "hospitality.hotels", "hospitality.apres-ski", "infrastructure.shuttle-bus", "snow.terrain-park",
                "snow.night-lighting", "infrastructure.roads" }),
            ("large", new[] { "hospitality.fine-dining", "hospitality.apres-ski-dancing", "hospitality.luxury-hotels", "snow.snowmaking", "hospitality.spa" }),
            ("major", new[] { "lifts.triple-chair", "lifts.quad-chair", "lifts.detachable-quad", "lifts.detachable-six", "lifts.detachable-eight", "lifts.gondola",
                "lifts.cable-car", "infrastructure.village-connection" }),
        };

        [Test]
        public void Nodes_HaveTheSpecSizes()
        {
            var tree = FromDisk();
            Assert.AreEqual(tree.Nodes.Count, SpecSizes.Sum(s => s.Ids.Length), "every node has a size in the table");
            foreach (var (size, ids) in SpecSizes)
            {
                foreach (var id in ids)
                {
                    Assert.AreEqual(size, ResearchNodeSizes.IdOf(tree.Find("research." + id).Size), id);
                }
            }

            Assert.AreEqual(0.5, tree.SizeMonths[ResearchNodeSize.Small], 1e-12);
            Assert.AreEqual(1.0, tree.SizeMonths[ResearchNodeSize.Medium], 1e-12);
            Assert.AreEqual(2.0, tree.SizeMonths[ResearchNodeSize.Large], 1e-12);
        }

        [Test]
        public void SmallNodeCost_Is25Points()
        {
            // research-tree "Research cost follows the node size" — Small node cost.
            Assert.AreEqual(25.0, FromDisk().Find("research.lifts.extra-carriers").Points, 1e-9);
            Assert.AreEqual(50.0, FromDisk().Find("research.hospitality.hotels").Points, 1e-9);
            Assert.AreEqual(100.0, FromDisk().Find("research.hospitality.luxury-hotels").Points, 1e-9);
        }

        [Test]
        public void LiftTypes_KeepTheirCost()
        {
            var tree = FromDisk();
            var triple = tree.Find("research.lifts.triple-chair");
            var gondola = tree.Find("research.lifts.gondola");
            Assert.AreEqual(60.0, triple.Points, 1e-9);
            Assert.AreEqual(400.0, gondola.Points, 1e-9, "8 months at Medium");
            Assert.AreEqual(ResearchNodeSize.Major, triple.Size);
            Assert.AreEqual(ResearchNodeSize.Major, gondola.Size);
            Assert.AreEqual(150.0, tree.Find("research.lifts.quad-chair").Points, 1e-9);
            Assert.AreEqual(600.0, tree.Find("research.lifts.cable-car").Points, 1e-9);
        }

        [Test]
        public void SmallProjects_CostLessThanTheFirstLift()
        {
            var tree = FromDisk();
            Assert.AreEqual(25.0, tree.Find("research.hospitality.village-dining").Points, 1e-9);
            Assert.AreEqual(60.0, tree.Find(ResearchCatalogue.TripleChairLiftId).Points, 1e-9);
        }

        [Test]
        public void ShippedFileVariants_BreakingTheSizeRules_AreReported()
        {
            var text = File.ReadAllText(FilePath);
            const string carriers = "\"size\": \"small\", \"prerequisites\": [], \"unlocks\": [\"upgrade.lift.extra-carriers\"]";
            StringAssert.Contains(carriers, text);
            var ownCost = ResearchTreeValidator.Check(ResearchTree.Parse(text.Replace(carriers, carriers.Replace("\"size\": \"small\", ", "\"size\": \"small\", \"costMonths\": 2, "))));
            Assert.IsTrue(ownCost.Any(p => p.Contains("research.lifts.extra-carriers") && p.Contains("does not follow its size")), string.Join("\n", ownCost));

            var noSize = ResearchTreeValidator.Check(ResearchTree.Parse(text.Replace(carriers, carriers.Replace("\"size\": \"small\", ", string.Empty))));
            Assert.IsTrue(noSize.Any(p => p.Contains("research.lifts.extra-carriers") && p.Contains("no size")), string.Join("\n", noSize));

            const string quad = "\"size\": \"major\", \"costMonths\": 3, \"prerequisites\": [\"research.lifts.triple-chair\"]";
            StringAssert.Contains(quad, text);
            var medium = ResearchTreeValidator.Check(ResearchTree.Parse(text.Replace(quad, "\"size\": \"medium\", \"prerequisites\": [\"research.lifts.triple-chair\"]")));
            Assert.IsTrue(medium.Any(p => p.Contains("research.lifts.quad-chair") && p.Contains("must be Major")), string.Join("\n", medium));
        }

        [Test]
        public void NoTBarNode()
        {
            // research-tree "No T-bar node": the T-bar is in the start set and no node unlocks it.
            var tree = FromDisk();
            Assert.IsNull(tree.Find("research.lifts.tbar"));
            CollectionAssert.Contains(tree.StartSet, "lift.tow.tbar");
            Assert.IsFalse(tree.Nodes.Any(n => n.Unlocks.Contains("lift.tow.tbar")));
        }

        [Test]
        public void GondolaAndCableCar_AreRealNodes()
        {
            var tree = FromDisk();
            Assert.IsFalse(tree.Find("research.lifts.gondola").Planned);
            Assert.IsFalse(tree.Find("research.lifts.cable-car").Planned);
            Assert.AreEqual("Gondola 8 and Gondola 10", tree.Find("research.lifts.gondola").UnlocksText);
            Assert.AreEqual("Cable car 80, 100 and 150", tree.Find("research.lifts.cable-car").UnlocksText);
        }

        [Test]
        public void StartSet_MatchesTheSpec()
        {
            CollectionAssert.AreEquivalent(new[]
            {
                "lift.tow.button", "lift.tow.tbar", "lift.chair.double", "apartment.small.regular", "apartment.medium.regular", "apartment.double.regular",
                "apartment.large.regular", "venue.restaurant.regular",
                "venue.restaurant.burger-shack", "venue.bar.village-pub", "venue.bar.schnapps-huette", "service.maintenance-garage", "service.rescue-station",
                "service.medical-centre", "service.ski-garden", "service.ski-school", "parking-lot", "infrastructure.road",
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
