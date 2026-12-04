using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>The service on the session: recalculation after a change, and determinism (task 4.3).</summary>
    public sealed class ResortValueServiceTests
    {
        internal static GameSession NewSession()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            return new GameSession(terrain, terrain.RemovedTrees);
        }

        [Test]
        public void ANewResort_HasLiftServiceZero_AndOnlyTheExistingSystemsAvailable()
        {
            var result = NewSession().ResortValueView.Result;
            Assert.IsTrue(result.IsAvailable(ResortFactor.LiftService));
            Assert.IsTrue(result.IsAvailable(ResortFactor.Accommodation));
            Assert.IsTrue(result.IsAvailable(ResortFactor.Services));
            Assert.IsFalse(result.IsAvailable(ResortFactor.Terrain));
            Assert.IsFalse(result.IsAvailable(ResortFactor.FoodAndDrink));
            Assert.IsFalse(result.IsAvailable(ResortFactor.ValueForMoney));
            Assert.AreEqual(0f, result.Score(ResortFactor.LiftService));
            Assert.LessOrEqual(result.Value, 15f);
        }

        [Test]
        public void ConfirmingALift_UpdatesTheValue_WithinOneStep()
        {
            var session = NewSession();
            var before = session.ResortValueView.Result.Value;
            var changes = 0;
            session.ResortValueView.Changed += () => changes++;
            var built = new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, TopFor(300f, 15f)).Execute(session);
            Assert.IsTrue(built.Built, built.ToString());
            session.Step();
            Assert.AreEqual(1, changes);
            Assert.Greater(session.ResortValueView.Result.Value, before);
            Assert.Greater(session.ResortValueView.Result.Score(ResortFactor.LiftService), 60f);
            session.Step();
            Assert.AreEqual(1, changes, "nothing changed, so no new calculation");
        }

        [Test]
        public void TheSameState_GivesIdenticalResults()
        {
            var session = NewSession();
            new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, TopFor(300f, 15f)).Execute(session);
            var a = session.ResortValue.Recompute();
            var b = session.ResortValue.Recompute();
            var other = NewSession();
            new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, TopFor(300f, 15f)).Execute(other);
            var c = other.ResortValue.Recompute();
            foreach (var r in new[] { b, c })
            {
                Assert.AreEqual(a.Value, r.Value);
                for (var s = 0; s < SegmentTable.SegmentCount; s++)
                {
                    Assert.AreEqual(a.Appeal(s), r.Appeal(s));
                    for (var f = 0; f < ResortFactors.Count; f++)
                    {
                        Assert.AreEqual(a.Score((ResortFactor)f, s), r.Score((ResortFactor)f, s));
                    }
                }

                CollectionAssert.AreEqual(a.Reasons, r.Reasons);
            }
        }
    }
}
