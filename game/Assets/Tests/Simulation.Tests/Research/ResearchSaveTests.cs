using System.Collections.Generic;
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
    /// <summary>
    /// Research in the save (game-play-research-panel task 5.1; game-play-research-parallel-projects task 3.1, research-projects
    /// "Research state is saved", "Saves with an active project and queue").
    /// </summary>
    public sealed class ResearchSaveTests
    {
        private const string Maintenance = "research.operations.lift-maintenance";
        private const string Hotels = "research.hospitality.hotels";
        private const string Quad = "research.lifts.quad-chair";
        private const string Gondola = "research.lifts.gondola";

        private static string ResearchJson(GameSession session) =>
            JObject.Parse(SaveFormat.ToJson(session.Capture()))["Research"].ToString(Newtonsoft.Json.Formatting.None);

        [Test]
        public void RoundTrip_KeepsBudgetSwitchedOnPointsAndPause_AndTheNextSaveIsIdentical()
        {
            // research-projects "Round trip": Triple chairlift and Lift maintenance on at 33.3 and 4.2 points.
            var baseField = SaveTestWorld.BaseField();
            var cover = SaveTestWorld.Cover();
            var session = GameSession.FromMap(baseField.Clone(), cover);
            session.SetResearchBudget(ResearchBudget.Low);
            session.Research.SetOn(ResearchCatalogue.TripleChairLiftId, true);
            session.Research.Distribute(29.1);
            session.Research.SetOn(Maintenance, true);
            session.Research.Distribute(8.4); // 33.3 and 4.2
            session.Research.OnDayEnded(new System.DateTime(2026, 11, 1), new Ledger(0)); // short of money
            Assert.IsTrue(session.Research.PausedForMoney);

            var json = ResearchJson(session);
            var loaded = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);
            Assert.AreEqual(ResearchBudget.Low, loaded.Research.Budget);
            CollectionAssert.AreEqual(new[] { ResearchCatalogue.TripleChairLiftId, Maintenance }, loaded.Research.SwitchedOn);
            Assert.AreEqual(33.3, loaded.Research.PointsOf(ResearchCatalogue.TripleChairLiftId), 1e-9);
            Assert.AreEqual(4.2, loaded.Research.PointsOf(Maintenance), 1e-9);
            Assert.IsTrue(loaded.Research.PausedForMoney);
            Assert.AreEqual(json, ResearchJson(loaded), "the next save has identical research content");
            var saved = session.Research.Capture();
            Assert.AreEqual(string.Empty, saved.Active, "the legacy fields are written empty");
            Assert.AreEqual(0, saved.Queue.Count);
        }

        [Test]
        public void RoundTrip_KeepsInventionsTotalsAndUnassignedPoints()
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
        public void ActiveAndQueuedProject_InAnOlderSave()
        {
            // research-projects "Active and queued project": Hotels active at 20 points, Lift maintenance and Quad queued.
            var r = new ResearchSystem();
            r.Restore(new ResearchSnapshot
            {
                Budget = "Medium",
                Active = Hotels,
                Queue = new List<string> { Maintenance, Quad },
                Points = new List<ResearchPointsSnapshot> { new ResearchPointsSnapshot { Id = Hotels, Points = 20 } },
                Unassigned = 1.5,
            });
            CollectionAssert.AreEqual(new[] { Hotels, Maintenance }, r.SwitchedOn);
            Assert.AreEqual(20, r.PointsOf(Hotels), 1e-12);
            Assert.IsFalse(r.IsOn(Quad), "still locked, so it comes back off");
            Assert.AreEqual(1.5, r.UnassignedPoints, 1e-12);
            CollectionAssert.AreEqual(new[] { Hotels, Maintenance }, r.Capture().On);
        }

        [Test]
        public void APreviousFormatSave_WithABuiltTBar_KeepsItRunning_AndNothingIsSwitchedOn()
        {
            // research-projects "Old save with a T-bar".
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
            Assert.IsTrue(session.Research.IsInvented(Hotels), "the fixture has a Regular hotel");
            Assert.IsFalse(session.Research.IsInvented("research.hospitality.luxury-hotels"));
            Assert.AreEqual(ResearchBudget.None, session.Research.Budget);
            Assert.AreEqual(0, session.Research.SwitchedOn.Count);
            Assert.AreEqual(0, session.Research.UnassignedPoints);
        }

        [Test]
        public void SwitchedOnNode_InventedByABuiltItem_IsNoLongerOn()
        {
            // research-tree "Switched-on node invented by a built item".
            var r = new ResearchSystem();
            foreach (var id in new[] { ResearchCatalogue.TripleChairLiftId, Quad, "research.lifts.detachable-quad", "research.lifts.detachable-six" })
            {
                r.Invent(id);
            }

            r.SetOn(Gondola, true);
            r.Restore(r.Capture());
            Assert.IsTrue(r.IsOn(Gondola));
            r.GrantBuilt(new[] { "lift.gondola.8" });
            Assert.IsTrue(r.IsInvented(Gondola));
            Assert.IsFalse(r.IsOn(Gondola));
        }

        [Test]
        public void InventedTBarNodeInASave_IsIgnored_AndTheNextSaveDoesNotListIt()
        {
            // research-tree "Invented T-bar node in a save" (game-play-tbar-start-lift design §4).
            var r = new ResearchSystem();
            r.Restore(new ResearchSnapshot
            {
                Budget = "Low",
                Invented = new List<string> { "research.lifts.tbar", Hotels },
                On = new List<string> { "research.lifts.tbar", ResearchCatalogue.TripleChairLiftId },
                Points = new List<ResearchPointsSnapshot>
                {
                    new ResearchPointsSnapshot { Id = "research.lifts.tbar", Points = 12 },
                    new ResearchPointsSnapshot { Id = ResearchCatalogue.TripleChairLiftId, Points = 5 },
                },
            });
            CollectionAssert.AreEqual(new[] { Hotels }, r.Invented);
            CollectionAssert.AreEqual(new[] { ResearchCatalogue.TripleChairLiftId }, r.SwitchedOn);
            Assert.AreEqual(0, r.PointsOf("research.lifts.tbar"));
            Assert.AreEqual(5, r.PointsOf(ResearchCatalogue.TripleChairLiftId), 1e-12);
            Assert.AreEqual(ResearchBudget.Low, r.Budget, "everything else is kept");
            Assert.IsTrue(r.IsUnlocked(TowLiftCatalogue.TBarId));

            var next = r.Capture();
            CollectionAssert.DoesNotContain(next.Invented, "research.lifts.tbar");
            CollectionAssert.DoesNotContain(next.On, "research.lifts.tbar");
            Assert.IsFalse(next.Points.Exists(p => p.Id == "research.lifts.tbar"));
        }

        /// <summary>Loads a fresh session's save with <paramref name="research"/> as its research state.</summary>
        private static GameSession LoadWith(ResearchSnapshot research)
        {
            var baseField = SaveTestWorld.BaseField();
            var cover = SaveTestWorld.Cover();
            var snapshot = GameSession.FromMap(baseField.Clone(), cover).Capture();
            snapshot.Research = research;
            return GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(snapshot)), baseField, cover);
        }

        [Test]
        public void HotelsPastTheNewCost_IsInventedAtLoad_WithoutNotifications()
        {
            // research-projects "Hotels past the new cost" (game-research-cost-tiers D4).
            var loaded = LoadWith(new ResearchSnapshot
            {
                Budget = "Medium",
                On = new List<string> { Hotels },
                Points = new List<ResearchPointsSnapshot> { new ResearchPointsSnapshot { Id = Hotels, Points = 60 } },
                Unassigned = 1,
                NextNotificationId = ResearchSystem.FirstNotificationId + 7,
            });
            Assert.IsTrue(loaded.Research.IsInvented(Hotels));
            Assert.IsFalse(loaded.Research.IsOn(Hotels));
            Assert.IsTrue(loaded.IsUnlocked("hotel.small.regular"), "the Regular hotels can be built");
            Assert.IsTrue(loaded.IsUnlocked("hotel.large.regular"));
            Assert.AreEqual(11, loaded.Research.UnassignedPoints, 1e-9, "the 10 extra points join the unassigned points");
            Assert.AreEqual(ResearchSystem.FirstNotificationId + 7, loaded.Research.NextNotificationId, "no notification is raised");
        }

        [Test]
        public void SwitchedOffProjectPastItsCost_IsInventedAtLoad()
        {
            // research-projects "Switched-off project past its cost".
            var loaded = LoadWith(new ResearchSnapshot
            {
                Budget = "Medium",
                Points = new List<ResearchPointsSnapshot> { new ResearchPointsSnapshot { Id = "research.lifts.extra-carriers", Points = 40 } },
            });
            Assert.IsTrue(loaded.Research.IsInvented("research.lifts.extra-carriers"));
            Assert.AreEqual(15, loaded.Research.UnassignedPoints, 1e-9);
        }

        [Test]
        public void ProjectBelowItsCost_KeepsItsPointsAndStaysOn()
        {
            // research-projects "Project below its cost": Luxury hotels (Large, 100 points) at 80.
            const string luxury = "research.hospitality.luxury-hotels";
            var loaded = LoadWith(new ResearchSnapshot
            {
                Budget = "Medium",
                Invented = new List<string> { Hotels, "research.hospitality.luxury-apartments" },
                On = new List<string> { luxury },
                Points = new List<ResearchPointsSnapshot> { new ResearchPointsSnapshot { Id = luxury, Points = 80 } },
            });
            Assert.IsFalse(loaded.Research.IsInvented(luxury));
            Assert.IsTrue(loaded.Research.IsOn(luxury));
            Assert.AreEqual(80, loaded.Research.PointsOf(luxury), 1e-9);
            Assert.AreEqual(0, loaded.Research.UnassignedPoints, 1e-9);
        }

        [Test]
        public void InventReached_ChecksAProjectMadeAvailableInTheSamePass()
        {
            // game-research-cost-tiers D4: catalogue order, and a node made available by an earlier one is checked too.
            var r = new ResearchSystem();
            r.Restore(new ResearchSnapshot
            {
                Points = new List<ResearchPointsSnapshot>
                {
                    new ResearchPointsSnapshot { Id = "research.hospitality.village-dining", Points = 30 },
                    new ResearchPointsSnapshot { Id = "research.hospitality.regional-cuisine", Points = 50 },
                },
            });
            var notifications = 0;
            r.Raised += _ => notifications++;
            CollectionAssert.AreEqual(new[] { "research.hospitality.village-dining", "research.hospitality.regional-cuisine" }, r.InventReached());
            Assert.AreEqual(5, r.UnassignedPoints, 1e-9);
            Assert.AreEqual(0, notifications);
        }

        [Test]
        public void ActiveTBarNodeInASave_IsNotSwitchedOn_AndTheQueuedHotelsAre()
        {
            // research-tree "Active T-bar node in a save": its points are not carried over.
            var r = new ResearchSystem();
            r.Restore(new ResearchSnapshot
            {
                Active = "research.lifts.tbar",
                Queue = new List<string> { Hotels },
                Points = new List<ResearchPointsSnapshot> { new ResearchPointsSnapshot { Id = "research.lifts.tbar", Points = 30 } },
                Unassigned = 2,
            });
            CollectionAssert.AreEqual(new[] { Hotels }, r.SwitchedOn);
            Assert.AreEqual(2, r.UnassignedPoints, 1e-12, "the T-bar's points are dropped, not carried over");
            Assert.IsTrue(r.IsUnlocked(TowLiftCatalogue.TBarId));
            CollectionAssert.DoesNotContain(r.Capture().On, "research.lifts.tbar");
        }
    }
}
