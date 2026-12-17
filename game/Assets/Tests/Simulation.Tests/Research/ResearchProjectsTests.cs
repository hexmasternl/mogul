using System.Collections.Generic;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>
    /// The switched-on set, the even split and invention (game-play-research-parallel-projects tasks 1.1 and 1.2, spec
    /// research-projects).
    /// </summary>
    public sealed partial class ResearchProjectsTests
    {
        private const double Tol = 1e-9;
        private const string Hotels = "research.hospitality.hotels";
        private const string Maintenance = "research.operations.lift-maintenance";
        private const string Quad = "research.lifts.quad-chair";

        /// <summary>A, B, C, D, E (60 points each, no prerequisites) and N needing A.</summary>
        internal static ResearchSystem Abcde()
        {
            var list = new List<ResearchProject>();
            foreach (var id in new[] { "A", "B", "C", "D", "E" })
            {
                list.Add(new ResearchProject(id, "Project " + id, "Lifts", 60, null, new[] { "item." + id }));
            }

            list.Add(new ResearchProject("N", "Project N", "Lifts", 60, new[] { "A" }, new[] { "item.N" }));
            return new ResearchSystem(list);
        }

        [Test]
        public void NewGame_TripleLocked_ButtonLiftAndTBarFree()
        {
            var r = new ResearchSystem();
            Assert.AreEqual(ResearchBudget.None, r.Budget);
            Assert.IsTrue(r.IsUnlocked(TowLiftCatalogue.ButtonId));
            Assert.IsFalse(r.IsUnlocked(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.TripleId));
            Assert.AreSame(ResearchCatalogue.Tree.Find(ResearchCatalogue.TripleChairLiftId), r.LockingProject(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.TripleId));
            Assert.IsTrue(r.IsAvailable(ResearchCatalogue.TripleChairLiftId));
            Assert.IsFalse(r.IsOn(ResearchCatalogue.TripleChairLiftId), "nothing is switched on in a new game");
            Assert.AreEqual(0, r.SwitchedOn.Count);
        }

        [Test]
        public void ThreeProjectsOn()
        {
            // research-projects "Three projects on".
            var r = new ResearchSystem();
            Assert.IsTrue(r.SetOn(ResearchCatalogue.TripleChairLiftId, true));
            Assert.IsTrue(r.SetOn(Maintenance, true));
            Assert.IsTrue(r.SetOn(Hotels, true));
            Assert.IsTrue(r.IsOn(ResearchCatalogue.TripleChairLiftId));
            Assert.IsTrue(r.IsOn(Maintenance));
            Assert.IsTrue(r.IsOn(Hotels));
            CollectionAssert.AreEqual(new[] { ResearchCatalogue.TripleChairLiftId, Hotels, Maintenance }, r.SwitchedOn, "catalogue order");
        }

        [Test]
        public void NewProjectStartsOff()
        {
            // research-projects "New project starts off".
            var r = new ResearchSystem();
            r.SetOn(ResearchCatalogue.TripleChairLiftId, true);
            r.Invent(ResearchCatalogue.TripleChairLiftId);
            Assert.IsTrue(r.IsAvailable(Quad));
            Assert.IsFalse(r.IsOn(Quad));
            Assert.IsFalse(r.IsOn(ResearchCatalogue.TripleChairLiftId), "an invented project leaves the set");
        }

        [Test]
        public void LockedProjectRefused()
        {
            // research-projects "Locked project refused", "Missing prerequisite".
            var r = new ResearchSystem();
            var changes = 0;
            r.Changed += () => changes++;
            Assert.IsFalse(r.SetOn(Quad, true));
            Assert.IsFalse(r.IsOn(Quad));
            Assert.AreEqual(0, changes, "nothing changes");
        }

        [Test]
        public void SwitchingOnTwiceOrOffWhenOff_ChangesNothing()
        {
            var r = Abcde();
            Assert.IsTrue(r.SetOn("A", true));
            Assert.IsFalse(r.SetOn("A", true));
            Assert.IsFalse(r.SetOn("B", false));
            Assert.IsTrue(r.SetOn("A", false));
            Assert.IsFalse(r.SetOn("A", false));
            r.Invent("B");
            Assert.IsFalse(r.SetOn("B", true), "an invented project can't be switched on");
            Assert.IsFalse(r.SetOn("unknown", true));
        }

        [Test]
        public void MissingPrerequisite_IsLocked()
        {
            var r = Abcde();
            Assert.IsTrue(r.IsLocked("N"));
            Assert.IsFalse(r.SetOn("N", true));
            Assert.AreEqual("A", r.MissingPrerequisites("N")[0].Id);
            r.Invent("A");
            Assert.IsTrue(r.IsAvailable("N"));
            Assert.IsTrue(r.SetOn("N", true));
        }

        [Test]
        public void Status_IdleWhenNothingIsOn()
        {
            var r = Abcde();
            r.SetBudget(ResearchBudget.Medium);
            Assert.AreEqual(ResearchStatus.Idle, r.Status);
            r.SetOn("A", true);
            Assert.AreEqual(ResearchStatus.Researching, r.Status);
            r.SetOn("A", false);
            Assert.AreEqual(ResearchStatus.Idle, r.Status);
        }

        [Test]
        public void Invent_ForTests_LeavesTheSet()
        {
            var r = Abcde();
            r.SetOn("A", true);
            r.SetOn("B", true);
            Assert.IsTrue(r.Invent("A"));
            CollectionAssert.AreEqual(new[] { "B" }, r.SwitchedOn);
            Assert.IsFalse(r.Invent("A"));
        }

        [Test]
        public void Changed_IsRaisedByCommands()
        {
            var r = Abcde();
            var count = 0;
            r.Changed += () => count++;
            r.SetBudget(ResearchBudget.Low);
            r.SetOn("A", true);
            r.SetOn("B", true);
            r.SetOn("B", false);
            Assert.AreEqual(4, count);
            Assert.IsFalse(r.SetBudget(ResearchBudget.Low));
            Assert.AreEqual(4, count);
        }

        [Test]
        public void EvenSplit()
        {
            // research-projects "Even split".
            var r = Abcde();
            r.SetOn("A", true);
            r.SetOn("B", true);
            r.SetOn("C", true);
            r.Distribute(1.666);
            foreach (var id in new[] { "A", "B", "C" })
            {
                Assert.AreEqual(1.666 / 3, r.PointsOf(id), Tol, id);
            }

            Assert.AreEqual(0, r.UnassignedPoints, Tol);
        }

        [Test]
        public void NothingSwitchedOn_PointsAreHeld()
        {
            // research-projects "Nothing switched on".
            var r = Abcde();
            r.Distribute(1.666);
            Assert.AreEqual(1.666, r.UnassignedPoints, Tol);
            Assert.AreEqual(0, r.PointsOf("A"), Tol);
        }

        [Test]
        public void UnassignedPoints_SpreadAtTheNextDayChange()
        {
            // research-projects "Unassigned points spread at the next day change": 5 held points, budget None.
            var r = new ResearchSystem();
            var ledger = new Mogul.Simulation.Economy.Ledger(0);
            r.Distribute(5);
            Assert.AreEqual(ResearchBudget.None, r.Budget);
            Assert.AreEqual(5, r.UnassignedPoints, Tol);
            r.SetOn(ResearchCatalogue.TripleChairLiftId, true);
            r.SetOn(Maintenance, true);
            Assert.AreEqual(0, r.PointsOf(ResearchCatalogue.TripleChairLiftId), Tol, "not handed over at once");
            Assert.AreEqual(5, r.UnassignedPoints, Tol);
            r.OnDayEnded(new System.DateTime(2026, 11, 2), ledger);
            Assert.AreEqual(2.5, r.PointsOf(ResearchCatalogue.TripleChairLiftId), Tol);
            Assert.AreEqual(2.5, r.PointsOf(Maintenance), Tol);
            Assert.AreEqual(0, r.UnassignedPoints, Tol);
        }

        [Test]
        public void SmallProject_FinishesInWeeks()
        {
            // research-tree "Small project finishes in weeks" (game-research-cost-tiers): Extra carriers (Small, 25 points)
            // at Medium is invented at the end of 16 November, after 16 instalments of Tl 1,666.
            var r = new ResearchSystem();
            r.SetBudget(ResearchBudget.Medium);
            Assert.IsTrue(r.SetOn("research.lifts.extra-carriers", true));
            var ledger = new Mogul.Simulation.Economy.Ledger(1_000_000);
            System.DateTime? inventedOn = null;
            var day = new System.DateTime(2026, 11, 1);
            r.InventedProject += p =>
            {
                if (p.Id == "research.lifts.extra-carriers")
                {
                    inventedOn = day;
                }
            };
            for (; day.Month == 11 && inventedOn == null; day = day.AddDays(1))
            {
                r.OnDayEnded(day, ledger);
            }

            Assert.AreEqual(new System.DateTime(2026, 11, 16), inventedOn);
            Assert.AreEqual(1_000_000 - 16 * 1666, ledger.BalanceTaler);
        }

        [Test]
        public void InventTheTriple_RestIsHeld()
        {
            // research-projects "Invent the Triple chairlift".
            var r = new ResearchSystem();
            var invented = new List<string>();
            r.InventedProject += p => invented.Add(p.Id);
            r.SetOn(ResearchCatalogue.TripleChairLiftId, true);
            r.Distribute(59.5);
            Assert.IsFalse(r.IsUnlocked(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.TripleId));
            r.Distribute(1.666);
            Assert.IsTrue(r.IsInvented(ResearchCatalogue.TripleChairLiftId));
            Assert.IsTrue(r.IsUnlocked(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.TripleId));
            Assert.IsFalse(r.IsOn(ResearchCatalogue.TripleChairLiftId));
            Assert.AreEqual(1.166, r.UnassignedPoints, 1e-9);
            Assert.AreEqual(60, r.PointsOf(ResearchCatalogue.TripleChairLiftId), Tol);
            CollectionAssert.AreEqual(new[] { ResearchCatalogue.TripleChairLiftId }, invented);
        }

        [Test]
        public void ExtraPointsGoToTheOthers()
        {
            // research-projects "Extra points go to the others".
            var r = Abcde();
            r.SetOn("A", true);
            r.SetOn("B", true);
            r.Distribute(59.5 * 2 - 10 * 2); // A 49.5, B 49.5
            r.SetOn("B", false);
            r.Distribute(10); // A 59.5
            r.SetOn("B", true);
            Assert.AreEqual(59.5, r.PointsOf("A"), Tol);
            Assert.AreEqual(49.5, r.PointsOf("B"), Tol);
            r.Distribute(2);
            Assert.IsTrue(r.IsInvented("A"));
            Assert.AreEqual(49.5 + 1.5, r.PointsOf("B"), Tol, "its 1 point share plus A's 0.5 extra");
            CollectionAssert.AreEqual(new[] { "B" }, r.SwitchedOn);
        }

        [Test]
        public void ExtraPoints_CascadeInCatalogueOrder()
        {
            var r = Abcde();
            r.SetOn("A", true);
            r.SetOn("B", true);
            r.SetOn("C", true);
            r.Distribute(150); // 50 each
            r.Distribute(60); // 20 each: all three reach 70, are invented in catalogue order, and 30 extra is held
            CollectionAssert.AreEqual(new[] { "A", "B", "C" }, r.Invented);
            Assert.AreEqual(0, r.SwitchedOn.Count);
            Assert.AreEqual(30, r.UnassignedPoints, Tol);
        }

        [Test]
        public void ReturnToAProject_ContinuesFromItsPoints()
        {
            // research-projects "Return to a project".
            var r = Abcde();
            r.SetOn("A", true);
            r.Distribute(20);
            r.SetOn("A", false);
            r.SetOn("B", true);
            r.Distribute(5);
            r.SetOn("B", false);
            r.SetOn("A", true);
            Assert.AreEqual(20, r.PointsOf("A"), Tol);
            r.Distribute(1);
            Assert.AreEqual(21, r.PointsOf("A"), Tol);
            Assert.AreEqual(5, r.PointsOf("B"), Tol);
        }

        [Test]
        public void ZeroPoints_WithNothingHeld_ChangesNothing()
        {
            var r = Abcde();
            r.SetOn("A", true);
            var count = 0;
            r.Changed += () => count++;
            r.Distribute(0);
            Assert.AreEqual(0, count);
        }
    }
}
