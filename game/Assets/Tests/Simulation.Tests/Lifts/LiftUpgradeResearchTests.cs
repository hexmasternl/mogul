using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Research;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>research-tree spec delta "Lift upgrade nodes" (game-play-lift-upgrades task 3.1, design §6).</summary>
    public sealed class LiftUpgradeResearchTests
    {
        [Test]
        public void ShippedTree_HoldsTheFiveUpgradeNodes_AndPassesTheCheck()
        {
            CollectionAssert.IsEmpty(ResearchTreeValidator.Check(ResearchCatalogue.Tree));
            foreach (var upgrade in LiftUpgradeCatalogue.All)
            {
                var node = ResearchCatalogue.Tree.Find(upgrade.ResearchNodeId);
                Assert.IsNotNull(node, upgrade.ResearchNodeId);
                CollectionAssert.Contains(node.Unlocks, upgrade.Id);
            }

            CollectionAssert.AreEqual(new[] { "research.lifts.detachable-quad" }, ResearchCatalogue.Tree.Find(LiftUpgradeCatalogue.WeatherCoversNode).Prerequisites);
            CollectionAssert.AreEqual(new[] { LiftUpgradeCatalogue.WeatherCoversNode }, ResearchCatalogue.Tree.Find(LiftUpgradeCatalogue.HeatedSeatsNode).Prerequisites);
            CollectionAssert.AreEqual(new[] { "research.operations.lift-maintenance" }, ResearchCatalogue.Tree.Find(LiftUpgradeCatalogue.StrongerDriveNode).Prerequisites);
            CollectionAssert.AreEqual(new[] { "research.operations.lift-maintenance" }, ResearchCatalogue.Tree.Find(LiftUpgradeCatalogue.HeavyDutySheavesNode).Prerequisites);
            CollectionAssert.IsEmpty(ResearchCatalogue.Tree.Find(LiftUpgradeCatalogue.ExtraCarriersNode).Prerequisites);
        }

        [Test]
        public void UpgradeUnlockedByInvention()
        {
            var session = MaintenanceTestWorld.Session();
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            Assert.IsFalse(session.IsUnlocked(LiftUpgradeCatalogue.ExtraCarriersId), "Extra carriers starts locked");

            session.DebugInvent(LiftUpgradeCatalogue.ExtraCarriersNode);

            Assert.IsTrue(session.IsUnlocked(LiftUpgradeCatalogue.ExtraCarriersId));
            Assert.IsTrue(LiftUpgradeCatalogue.ForType(tbar.Type.Id).Any(u => u.Id == LiftUpgradeCatalogue.ExtraCarriersId), "and it fits a T-bar");
        }

        [Test]
        public void UnreachableUpgrade_IsReported()
        {
            var shipped = ResearchCatalogue.Tree;
            var withoutSeats = new ResearchTree(shipped.Version, shipped.StartSet,
                shipped.Nodes.Where(n => n.Id != LiftUpgradeCatalogue.HeatedSeatsNode).ToList());

            var problems = ResearchTreeValidator.Check(withoutSeats);

            Assert.IsTrue(problems.Any(p => p.Contains(LiftUpgradeCatalogue.HeatedSeatsId) && p.Contains("not reachable")), string.Join(" | ", problems));
        }

        [Test]
        public void OlderSave_WithACoveredDetachable_LoadsWithWeatherCoversInvented()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = GameSession.FromMap(field.Clone(), new MapCover());
            session.InPlayArea = _ => true;
            var quad = MaintenanceTestWorld.Detachable(session, new float2(800f, 400f));
            quad.SetCovers(true);
            Assert.IsFalse(session.Research.IsInvented(LiftUpgradeCatalogue.WeatherCoversNode));

            var body = Newtonsoft.Json.Linq.JObject.Parse(SaveFormat.ToJson(session.Capture()));
            body.Remove("Research"); // a save from before research: no research data for these nodes
            body = Migrations.Run(body, 14);
            var older = body.ToObject<SaveSnapshot>(Newtonsoft.Json.JsonSerializer.Create(SaveFormat.Settings));
            Assert.IsNull(older.Research);

            var loaded = GameSession.Restore(older, field, new MapCover());

            Assert.IsTrue(loaded.Research.IsInvented(LiftUpgradeCatalogue.WeatherCoversNode));
            Assert.IsFalse(loaded.Research.IsInvented(LiftUpgradeCatalogue.HeatedSeatsNode));
        }
    }
}
