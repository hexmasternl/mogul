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
    }
}
