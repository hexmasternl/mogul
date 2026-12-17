using System;
using System.Linq;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.CableCarTestTerrain;

namespace Mogul.Tests.Lifts
{
    /// <summary>Building a cable car: occupancy, clearing and payment (cable car task 2.4, cable car design §4, §8).</summary>
    public sealed class CableCarBuildTests
    {
        public const float Length = 1800f;

        /// <summary>A session on the 1,800 m summit run, 4 km square, with 200 million in the bank.</summary>
        public static GameSession Session(Func<SyntheticTowTerrain, SyntheticTowTerrain> decorate = null, float length = Length, float rise = 800f)
        {
            var f = ValleyProfile(length, rise);
            var terrain = Profile(f);
            if (decorate != null)
            {
                terrain = decorate(terrain);
            }

            var session = new GameSession(terrain, terrain.RemovedTrees, GondolaTestLines.Field((x, z) => f(z - Base.y)));
            session.InPlayArea = _ => true;
            session.DebugInvent(CableCarCatalogue.ResearchId); // cable cars need research (game-play-tbar-start-lift)
            session.Ledger.Set(200_000_000);
            return session;
        }

        public static BuildCableCarResult Build(GameSession session, string type = CableCarCatalogue.CableCar100Id, float length = Length)
        {
            var plan = session.PlanCableCarLine(CableCarCatalogue.Get(type), Base, TopAt(length), null);
            Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
            return new BuildCableCarCommand(type, Base, TopAt(length), plan.Towers, session.QuoteCableCarLine(plan)).Execute(session);
        }

        [Test]
        public void Building_RemovesExactlyTheMarkedTreesAndRocks_TreesUnderTheOpenLineStay()
        {
            var session = Session(t => t
                .WithTree(TopAt(20f))                     // 0: base approach
                .WithTree(TopAt(900f) + new float2(4f, 0f)) // 1: under the open line
                .WithTree(TopAt(1810f))                   // 2: top footprint
                .WithTree(TopAt(900f) + new float2(60f, 0f)) // 3: well off the line
                .WithRock(TopAt(1805f), 2f)               // rock 0: top footprint
                .WithRock(TopAt(700f) + new float2(2f, 0f))); // rock 1: under the line
            var plan = session.PlanCableCarLine(CableCarCatalogue.CableCar100, Base, TopAt(Length), null);
            CollectionAssert.AreEqual(new[] { 0, 2 }, plan.ClearedTrees);
            CollectionAssert.AreEqual(new[] { 0 }, plan.ClearedRocks);

            var result = Build(session);
            Assert.IsTrue(result.Built);
            CollectionAssert.AreEquivalent(new[] { 0, 2 }, session.RemovedTrees.ToArray());
            CollectionAssert.AreEquivalent(new[] { 0 }, session.RemovedRocks.ToArray());
            Assert.AreEqual(1, session.Lifts.CableCars.Count);
            Assert.AreEqual(1, session.Lifts.Count);
        }

        [Test]
        public void Occupancy_IsTheFootprintsAndApproachesOnly()
        {
            var session = Session();
            var car = Build(session).CableCar;
            Assert.AreEqual(4 + car.Line.Towers.Count, car.Occupied.Count);
            Assert.IsFalse(session.Lifts.Occupied.Any(r => r.Contains(TopAt(900f))), "the open line is free for slopes and other lifts");
            Assert.IsTrue(session.Lifts.Occupied.Any(r => r.Contains(TopAt(30f))), "the base approach is taken");
        }

        [Test]
        public void LaterTowLineThroughAFootprint_HasAnotherLiftInTheWay_UnderTheLineNot()
        {
            var session = Session();
            Build(session);
            var through = session.PlanTowLine(TowLiftCatalogue.TBar, new float2(900f, 190f), new float2(900f, 190f) + new float2(400f, 0f) + new float2(0f, 1f));
            Assert.IsTrue(through.Issues.Any(i => i.Kind == TowLineIssueKind.OtherLift), string.Join(", ", through.Issues));
        }

        [Test]
        public void Building_ChargesTheQuotedPrice()
        {
            var session = Session();
            var plan = session.PlanCableCarLine(CableCarCatalogue.CableCar100, Base, TopAt(Length), null);
            var quote = session.QuoteCableCarLine(plan);
            var before = session.Ledger.BalanceTaler;
            var result = new BuildCableCarCommand(CableCarCatalogue.CableCar100Id, Base, TopAt(Length), plan.Towers, quote).Execute(session);
            Assert.IsTrue(result.Built);
            Assert.AreEqual(before - quote.TotalTaler, session.Ledger.BalanceTaler);
            var price = Mogul.Simulation.Economy.DefaultPrices.List.Lift(CableCarCatalogue.CableCar100Id);
            Assert.AreEqual(2 * price.StationTaler + (long)Math.Round(plan.Length) * price.PerMetreTaler, quote.RawTotalTaler);
        }

        [Test]
        public void InvalidOrUnaffordable_ChangesNothing()
        {
            var session = Session();
            var bad = new BuildCableCarCommand(CableCarCatalogue.CableCar100Id, Base, TopAt(600f), null).Execute(session);
            Assert.IsFalse(bad.Built);
            session.Ledger.Set(1_000);
            var poor = Build(session);
            Assert.IsFalse(poor.Built);
            Assert.AreEqual(0, session.Lifts.CableCars.Count);
            Assert.AreEqual(1_000, session.Ledger.BalanceTaler);
        }

        [Test]
        public void BuiltCableCar_RunsInTheSession()
        {
            var session = Session();
            LiftHoursOperationTests.InsideLiftHours(session); // a new game starts at 08:00, before the lifts open
            var car = Build(session).CableCar;
            session.Advance(150.0);
            Assert.AreEqual(CableCarPhase.Travel, car.State.Phase, "dwelled, then left");
            Assert.Greater(car.CabinDistance(0), 0.0);
        }
    }
}
