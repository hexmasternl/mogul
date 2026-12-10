using System.IO;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Research;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Tests.Saving;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>Research in the save (game-play-research-panel task 5.1, research-projects "Research state is saved").</summary>
    public sealed class ResearchSaveTests
    {
        private static string ResearchJson(GameSession session) =>
            JObject.Parse(SaveFormat.ToJson(session.Capture()))["Research"].ToString(Newtonsoft.Json.Formatting.None);

        [Test]
        public void RoundTrip_KeepsBudgetProjectPointsAndPause_AndTheNextSaveIsIdentical()
        {
            var baseField = SaveTestWorld.BaseField();
            var cover = SaveTestWorld.Cover();
            var session = GameSession.FromMap(baseField.Clone(), cover);
            session.SetResearchBudget(ResearchBudget.Low);
            session.StartResearch(ResearchCatalogue.TripleChairLiftId);
            session.Research.Distribute(33.3);
            session.Research.OnDayEnded(new System.DateTime(2026, 11, 1), new Ledger(0)); // short of money
            Assert.IsTrue(session.Research.PausedForMoney);

            var json = ResearchJson(session);
            var loaded = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);
            Assert.AreEqual(ResearchBudget.Low, loaded.Research.Budget);
            Assert.AreEqual(ResearchCatalogue.TripleChairLiftId, loaded.Research.ActiveId);
            Assert.AreEqual(33.3, loaded.Research.PointsOf(ResearchCatalogue.TripleChairLiftId), 1e-12);
            Assert.IsTrue(loaded.Research.PausedForMoney);
            Assert.AreEqual(json, ResearchJson(loaded), "the next save has identical research content");
        }

        [Test]
        public void RoundTrip_KeepsQueueInventionsTotalsAndUnassignedPoints()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover); // the Triple chairlift is invented there
            session.SetResearchBudget(ResearchBudget.High);
            session.Research.OnDayEnded(new System.DateTime(2026, 11, 3), session.Ledger);
            var loaded = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);
            Assert.IsTrue(loaded.Research.IsInvented(ResearchCatalogue.TripleChairLiftId));
            Assert.IsTrue(loaded.IsUnlocked(TowLiftCatalogue.TBarId));
            Assert.AreEqual(4, loaded.Research.UnassignedPoints, 1e-12, "Tl 4,000 a day in November");
            Assert.AreEqual(4000, loaded.Research.SpentThisMonthTaler(new System.DateTime(2026, 11, 20)));
            Assert.AreEqual(4000, loaded.Research.SpentThisSeasonTaler(new System.DateTime(2027, 2, 1)));
            Assert.AreEqual(session.Research.NextNotificationId, loaded.Research.NextNotificationId);
        }

        [Test]
        public void APreviousFormatSave_WithABuiltTBar_KeepsItRunning_AndTheTBarNeedsNoResearch()
        {
            var path = Path.Combine(SaveMigrationTests.FixturesFolder, "v14.mgl"); // the last format before research
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(path));
            Assert.AreEqual(14, header.FormatVersion);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            var tbar = System.Linq.Enumerable.FirstOrDefault(session.Lifts.TowLifts, l => l.Type.Id == TowLiftCatalogue.TBarId);
            Assert.IsNotNull(tbar, "the T-bar is still there");
            Assert.IsTrue(tbar.State.Running, "and running");
            Assert.IsTrue(session.IsUnlocked(TowLiftCatalogue.TBarId), "the T-bar is a start lift (game-play-tbar-start-lift)");
            Assert.IsNull(session.Research.Find("research.lifts.tbar"));
            // game-research-tree design §8: a node whose items the older save already built counts as invented
            Assert.IsFalse(session.Research.IsInvented(ResearchCatalogue.TripleChairLiftId), "no Triple chairlift was built");
            Assert.IsTrue(session.Research.IsInvented("research.hospitality.hotels"), "the fixture has a Regular hotel");
            Assert.IsFalse(session.Research.IsInvented("research.hospitality.luxury-hotels"));
            Assert.AreEqual(ResearchBudget.None, session.Research.Budget);
            Assert.IsNull(session.Research.ActiveId);
            Assert.AreEqual(0, session.Research.Queue.Count);
            Assert.AreEqual(0, session.Research.UnassignedPoints);
        }

        [Test]
        public void InventedTBarNodeInASave_IsIgnored_AndTheNextSaveDoesNotListIt()
        {
            // research-projects "Invented T-bar node in a save" (game-play-tbar-start-lift design §4).
            var r = new ResearchSystem();
            r.Restore(new ResearchSnapshot
            {
                Budget = "Low",
                Invented = new System.Collections.Generic.List<string> { "research.lifts.tbar", "research.hospitality.hotels" },
                Queue = new System.Collections.Generic.List<string> { "research.lifts.tbar", ResearchCatalogue.TripleChairLiftId },
                Points = new System.Collections.Generic.List<ResearchPointsSnapshot>
                {
                    new ResearchPointsSnapshot { Id = "research.lifts.tbar", Points = 12 },
                    new ResearchPointsSnapshot { Id = ResearchCatalogue.TripleChairLiftId, Points = 5 },
                },
            });
            CollectionAssert.AreEqual(new[] { "research.hospitality.hotels" }, r.Invented);
            CollectionAssert.AreEqual(new[] { ResearchCatalogue.TripleChairLiftId }, r.Queue);
            Assert.AreEqual(0, r.PointsOf("research.lifts.tbar"));
            Assert.AreEqual(5, r.PointsOf(ResearchCatalogue.TripleChairLiftId), 1e-12);
            Assert.AreEqual(ResearchBudget.Low, r.Budget, "everything else is kept");

            var next = r.Capture();
            CollectionAssert.DoesNotContain(next.Invented, "research.lifts.tbar");
            CollectionAssert.DoesNotContain(next.Queue, "research.lifts.tbar");
            Assert.IsFalse(next.Points.Exists(p => p.Id == "research.lifts.tbar"));
        }

        [Test]
        public void ActiveTBarNodeInASave_LoadsWithNoActiveProject()
        {
            // research-projects "Active T-bar node in a save": its points are not carried over.
            var r = new ResearchSystem();
            r.Restore(new ResearchSnapshot
            {
                Active = "research.lifts.tbar",
                Points = new System.Collections.Generic.List<ResearchPointsSnapshot> { new ResearchPointsSnapshot { Id = "research.lifts.tbar", Points = 40 } },
                Unassigned = 2,
            });
            Assert.IsNull(r.ActiveId);
            Assert.AreEqual(2, r.UnassignedPoints, 1e-12, "the T-bar's points are dropped, not carried over");
            Assert.IsTrue(r.IsUnlocked(TowLiftCatalogue.TBarId));
        }
    }
}
