using System.Collections.Generic;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>The active project, queue, accrual and invention (game-play-research-panel task 1.3, spec research-projects).</summary>
    public sealed class ResearchProjectsTests
    {
        private const double Tol = 1e-9;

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
        }

        [Test]
        public void MissingPrerequisite_IsLocked_AndCannotStartOrQueue()
        {
            var r = Abcde();
            Assert.IsTrue(r.IsLocked("N"));
            Assert.IsFalse(r.Start("N"));
            Assert.IsFalse(r.Enqueue("N"));
            Assert.IsNull(r.ActiveId);
            Assert.AreEqual("A", r.MissingPrerequisites("N")[0].Id);
            r.Invent("A");
            Assert.IsTrue(r.IsAvailable("N"));
        }

        [Test]
        public void QueueFull_RefusesAFourth()
        {
            var r = Abcde();
            Assert.IsTrue(r.Start("A"));
            Assert.IsTrue(r.Enqueue("B"));
            Assert.IsTrue(r.Enqueue("C"));
            Assert.IsTrue(r.Enqueue("D"));
            Assert.IsTrue(r.QueueFull);
            Assert.IsFalse(r.Enqueue("E"));
            Assert.IsFalse(r.Enqueue("B"), "never queued twice");
            Assert.IsFalse(r.Enqueue("A"), "never active and queued");
            CollectionAssert.AreEqual(new[] { "B", "C", "D" }, r.Queue);
        }

        [Test]
        public void Start_ReplacesActive_OldGoesToTheFront()
        {
            var r = Abcde();
            r.Start("A");
            r.AddPoints(20);
            r.Enqueue("C");
            Assert.IsTrue(r.Start("B"));
            Assert.AreEqual("B", r.ActiveId);
            CollectionAssert.AreEqual(new[] { "A", "C" }, r.Queue);
            Assert.AreEqual(20, r.PointsOf("A"), Tol);
        }

        [Test]
        public void Start_WithFullQueue_DropsTheOldActive_KeepingItsPoints()
        {
            var r = Abcde();
            r.Start("A");
            r.AddPoints(20);
            r.Enqueue("B");
            r.Enqueue("C");
            r.Enqueue("D");
            Assert.IsTrue(r.Start("E"));
            Assert.AreEqual("E", r.ActiveId);
            CollectionAssert.AreEqual(new[] { "B", "C", "D" }, r.Queue);
            Assert.AreEqual(20, r.PointsOf("A"), Tol);
        }

        [Test]
        public void Start_AQueuedProject_TakesItOutOfTheQueue()
        {
            var r = Abcde();
            r.Start("A");
            r.Enqueue("B");
            r.Enqueue("C");
            r.Start("C");
            Assert.AreEqual("C", r.ActiveId);
            CollectionAssert.AreEqual(new[] { "A", "B" }, r.Queue);
        }

        [Test]
        public void ProgressIsKept_WhenReturningToAProject()
        {
            var r = Abcde();
            r.Start("A");
            r.AddPoints(20);
            Assert.IsTrue(r.Stop());
            Assert.IsNull(r.ActiveId);
            Assert.AreEqual(ResearchStatus.PausedNoBudget, r.Status);
            r.Start("B");
            r.AddPoints(5);
            r.Start("A");
            Assert.AreEqual(20, r.PointsOf("A"), Tol);
            r.AddPoints(1);
            Assert.AreEqual(21, r.PointsOf("A"), Tol);
            Assert.AreEqual(5, r.PointsOf("B"), Tol);
        }

        [Test]
        public void Stop_MakesTheFirstQueuedActive()
        {
            var r = Abcde();
            r.Start("A");
            r.Enqueue("B");
            r.Stop();
            Assert.AreEqual("B", r.ActiveId);
            Assert.AreEqual(0, r.Queue.Count);
        }

        [Test]
        public void Remove_AndMove_ReorderTheQueue()
        {
            var r = Abcde();
            r.Start("A");
            r.Enqueue("B");
            r.Enqueue("C");
            Assert.IsTrue(r.MoveQueued("C", -1));
            CollectionAssert.AreEqual(new[] { "C", "B" }, r.Queue);
            Assert.IsFalse(r.MoveQueued("C", -1), "already first");
            Assert.IsTrue(r.MoveQueued("C", +1));
            CollectionAssert.AreEqual(new[] { "B", "C" }, r.Queue);
            Assert.IsTrue(r.RemoveQueued("B"));
            CollectionAssert.AreEqual(new[] { "C" }, r.Queue);
            Assert.IsFalse(r.RemoveQueued("B"));
        }

        [Test]
        public void Accrual_GoesToTheActiveProject()
        {
            var r = new ResearchSystem();
            r.Start(ResearchCatalogue.TripleChairLiftId);
            r.AddPoints(10);
            r.AddPoints(1.666);
            Assert.AreEqual(11.666, r.PointsOf(ResearchCatalogue.TripleChairLiftId), Tol);
        }

        [Test]
        public void PointsWithoutActiveProject_AreHeld_AndGoToTheNextStarted()
        {
            var r = new ResearchSystem();
            r.AddPoints(5);
            Assert.AreEqual(5, r.UnassignedPoints, Tol);
            r.Start(ResearchCatalogue.TripleChairLiftId);
            Assert.AreEqual(5, r.PointsOf(ResearchCatalogue.TripleChairLiftId), Tol);
            Assert.AreEqual(0, r.UnassignedPoints, Tol);
        }

        [Test]
        public void Finishing_InventsTheTriple_AndCarriesTheRestOver()
        {
            var r = new ResearchSystem();
            var invented = new List<string>();
            r.InventedProject += p => invented.Add(p.Id);
            r.Start(ResearchCatalogue.TripleChairLiftId);
            r.AddPoints(59.5);
            Assert.IsFalse(r.IsUnlocked(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.TripleId));
            r.AddPoints(1.666);
            Assert.IsTrue(r.IsInvented(ResearchCatalogue.TripleChairLiftId));
            Assert.IsTrue(r.IsUnlocked(Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.TripleId));
            Assert.IsNull(r.ActiveId);
            Assert.AreEqual(1.166, r.UnassignedPoints, 1e-9);
            CollectionAssert.AreEqual(new[] { ResearchCatalogue.TripleChairLiftId }, invented);
            Assert.IsFalse(r.IsAvailable(ResearchCatalogue.TripleChairLiftId), "an invented project is no longer available");
        }

        [Test]
        public void Finishing_AdvancesTheQueue_WithTheCarryOver()
        {
            var r = Abcde();
            r.Start("A");
            r.Enqueue("B");
            r.Enqueue("C");
            r.AddPoints(130);
            CollectionAssert.AreEqual(new[] { "A", "B" }, r.Invented);
            Assert.AreEqual("C", r.ActiveId);
            Assert.AreEqual(10, r.PointsOf("C"), Tol);
            Assert.AreEqual(0, r.Queue.Count);
            Assert.IsTrue(r.IsUnlocked("item.A"));
            Assert.IsFalse(r.IsUnlocked("item.C"));
            Assert.IsTrue(r.IsUnlocked("item.unknown"), "an item no project names is always free");
        }

        [Test]
        public void Invent_ForTests_AdvancesTheQueue()
        {
            var r = Abcde();
            r.Start("A");
            r.Enqueue("B");
            Assert.IsTrue(r.Invent("A"));
            Assert.AreEqual("B", r.ActiveId);
            Assert.IsFalse(r.Invent("A"));
        }

        [Test]
        public void Changed_IsRaisedByCommandsAndPoints()
        {
            var r = Abcde();
            var count = 0;
            r.Changed += () => count++;
            r.SetBudget(ResearchBudget.Low);
            r.Start("A");
            r.Enqueue("B");
            r.AddPoints(1);
            Assert.AreEqual(4, count);
            Assert.IsFalse(r.SetBudget(ResearchBudget.Low));
            Assert.AreEqual(4, count);
        }
    }
}
