using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using System.Linq;
using Mogul.Simulation.Slopes;
using Mogul.Tests.Maintenance;
using Unity.Mathematics;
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
            Assert.IsTrue(result.IsAvailable(ResortFactor.Terrain));
            Assert.IsTrue(result.IsAvailable(ResortFactor.FoodAndDrink));
            Assert.IsTrue(result.IsAvailable(ResortFactor.ValueForMoney));
            Assert.IsFalse(result.IsAvailable(ResortFactor.PisteQuality), "no grooming or surfaces yet");
            Assert.IsFalse(result.IsAvailable(ResortFactor.SnowConditions), "no conditions score yet");
            Assert.AreEqual(0f, result.Score(ResortFactor.Terrain));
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
        public void ALiftClosedForTheHours_KeepsItsLiftService()
        {
            var session = NewSession();
            var built = new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, TopFor(300f, 15f)).Execute(session);
            Assert.IsTrue(built.Built, built.ToString());
            LiftHoursOperationTests.InsideLiftHours(session);
            session.Step();
            var open = session.ResortValueView.Result.Score(ResortFactor.LiftService);
            Assert.Greater(open, 60f);

            session.Calendar.Set(Mogul.Simulation.Visitors.VisitorSystem.At(Mogul.Simulation.Visitors.VisitorSystem.DayOf(session.Calendar.GameSeconds), 19.0));
            session.Step();
            Assert.IsFalse(built.Lift.State.Running, "the lift stands still outside the lift hours");
            Assert.AreEqual(open, session.ResortValueView.Result.Score(ResortFactor.LiftService), "the evening does not lower the value (game-play-lift-opening-hours)");
        }

        // ---- game-visitor-park-evaluation 3.3: every buildable system is valued ----

        private static GameSession WorldWithLift()
        {
            var session = MaintenanceTestWorld.Session();
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            session.Step();
            return session;
        }

        private static float BeginnerTerrain(ResortValueResult result) =>
            result.Score(ResortFactor.Terrain, Factors.Segment(SkillProfile.Beginner).Index);

        [Test]
        public void BuildingASlope_RaisesBeginnerTerrain_AndTheValue()
        {
            var session = WorldWithLift();
            var before = session.ResortValueView.Result;
            Assert.AreEqual(0f, BeginnerTerrain(before));

            var slope = session.BuildSlope(new SlopeRequest(new float2(440f, 840f), 120f, new float2(700f, 500f), 100f));
            Assert.IsTrue(slope.Built, string.Join(", ", slope.Estimate.Plan.Issues.Select(i => i.Text)) + " " + slope.Paid.Kind);
            Assert.AreEqual(PisteColour.Green, slope.Slope.Colour);
            session.Step();

            var after = session.ResortValueView.Result;
            Assert.Greater(BeginnerTerrain(after), 0f);
            Assert.Greater(after.Value, before.Value);
        }

        [Test]
        public void BuildingAHotel_CountsItsGuestsAsBeds_ForAccommodationAndThePeakDemand()
        {
            var session = WorldWithLift();
            var before = session.ResortValueView.Result;

            session.AddHotel("hotel.small.regular", 20);
            session.Step();

            var after = session.ResortValueView.Result;
            Assert.AreEqual(before.PeakDemand + 40f, after.PeakDemand, 1e-3f);
            Assert.Greater(after.Score(ResortFactor.Accommodation), before.Score(ResortFactor.Accommodation));
            StringAssert.StartsWith("40 beds (40 regular, 0 luxurious)", session.ResortValueView.Describe(ResortFactor.Accommodation));
        }

        [Test]
        public void BuildingARestaurant_CountsItsPlacesAsSeats()
        {
            var session = WorldWithLift();
            Assert.AreEqual(0f, session.ResortValueView.Result.Score(ResortFactor.FoodAndDrink));

            session.AddVenue("venue.restaurant.regular");
            session.Step();

            Assert.Greater(session.ResortValueView.Result.Score(ResortFactor.FoodAndDrink), 0f);
            StringAssert.StartsWith("80 seats", session.ResortValueView.Describe(ResortFactor.FoodAndDrink));
        }

        [Test]
        public void LiftsWithoutSlopes_ScoreTerrainZero_AndCapTheValueAtFifteen()
        {
            var session = WorldWithLift();
            session.AddHotel("hotel.medium.regular", 60);
            session.AddVenue("venue.restaurant.regular");
            session.Step();

            var result = session.ResortValueView.Result;
            Assert.Greater(result.Score(ResortFactor.LiftService), 0f);
            Assert.IsTrue(result.IsAvailable(ResortFactor.Terrain));
            Assert.AreEqual(0f, result.Score(ResortFactor.Terrain));
            Assert.LessOrEqual(result.Value, 15f);
            Assert.AreEqual(ValueBand.Poor, result.Band);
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
