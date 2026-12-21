using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.CableCarTestTerrain;

namespace Mogul.Tests.Lifts
{
    /// <summary>Summit stations, the summit query and event, and the Summit view mark (cable car task 4.1, specs/summit-stations).</summary>
    public sealed class SummitStationTests
    {
        private const float Length = 2500f;

        /// <summary>A session whose 2,500 m summit run tops out on a ledge at 2,800 m.</summary>
        private static GameSession Session() => CableCarBuildTests.Session(null, Length, 1300f);

        private static CableCar BuildSummitCar(GameSession session) => CableCarBuildTests.Build(session, CableCarCatalogue.CableCar100Id, Length).CableCar;

        private static float2 Exit(GameSession session) => session.Lifts.CableCars[0].Line.Exit;

        [Test]
        public void ACableCarToTheSummit_IsASummitLift_AndTheFirstRaisesTheEventOnce()
        {
            var session = Session();
            var raised = new List<int>();
            session.FirstSummitLiftBuilt += id => raised.Add(id);
            Assert.IsFalse(session.ReachesSummit);
            var car = BuildSummitCar(session);
            Assert.GreaterOrEqual(car.Path.TopExitAltitude, 2780f);
            Assert.IsTrue(car.Figures.IsSummitStation(Mogul.Simulation.Terrain.MapProfile.Base));
            Assert.IsTrue(session.ReachesSummit);
            Assert.IsTrue(session.IsSummitLift(car.Id));
            CollectionAssert.AreEqual(new[] { car.Id }, raised);

            // A second summit lift: listed too, no new event.
            var second = session.Lifts.AddCableCar(CableCarPath.Build(new CableCarLine(CableCarCatalogue.CableCar80Id, Base + new float2(300f, 0f),
                TopAt(Length) + new float2(300f, 0f), null), session.TowTerrain));
            session.Step();
            CollectionAssert.AreEqual(new[] { car.Id, second.Id }, session.SummitLifts().Select(s => s.LiftId).ToArray());
            CollectionAssert.AreEqual(new[] { car.Id }, raised, "no second event");
        }

        [Test]
        public void BelowTheSummitBand_IsNotASummitLift()
        {
            var exits = new List<(int, float2)> { (1, new float2(10f, 10f)), (2, new float2(20f, 20f)) };
            var summits = SummitStations.Summits(exits, p => p.x < 15f ? 2450f : 2600f, Mogul.Simulation.Terrain.MapProfile.Base);
            CollectionAssert.AreEqual(new[] { 2 }, summits.Select(s => s.LiftId).ToArray(), "2,450 m is below the band; 2,600 m is in it");

            var session = CableCarBuildTests.Session();
            var low = CableCarBuildTests.Build(session).CableCar;
            Assert.Less(low.Path.TopExitAltitude, 2600f);
            Assert.IsFalse(session.ReachesSummit);
        }

        [Test]
        public void PanoramaRestaurantNearTheSummitStation_HasSummitView_AlpineHutNot()
        {
            var session = Session();
            var before = session.AddVenue(SummitStations.PanoramaRestaurantId, TopAt(Length + 26f) + new float2(150f + 10f, 0f));
            Assert.IsFalse(session.HasSummitView(before.Id), "no summit lift yet");
            BuildSummitCar(session);
            var exit = Exit(session);
            Assert.IsTrue(session.HasSummitView(before.Id), "built before the lift, marked when it is built (150 m)");
            var near = session.AddVenue(SummitStations.PanoramaRestaurantId, exit + new float2(-120f - 10f, 0f));
            Assert.IsTrue(session.HasSummitView(near.Id), "120 m away");
            var far = session.AddVenue(SummitStations.PanoramaRestaurantId, exit + new float2(0f, 260f));
            Assert.IsFalse(session.HasSummitView(far.Id), "more than 200 m away");
            var hut = session.AddVenue("venue.restaurant.alpine-hut", exit + new float2(50f, 0f));
            Assert.IsFalse(session.HasSummitView(hut.Id), "an Alpine hut gets no mark");
        }

        [Test]
        public void LoadingAGameWithASummitLift_KeepsTheFacts_AndRaisesNoEvent()
        {
            var session = Session();
            BuildSummitCar(session);
            var restaurant = session.AddVenue(SummitStations.PanoramaRestaurantId, Exit(session) + new float2(-60f, 0f));
            var json = SaveFormat.ToJson(session.Capture());

            var restored = CableCarBuildTests.Session(null, Length, 1300f);
            var raised = 0;
            restored.FirstSummitLiftBuilt += _ => raised++;
            restored.RestoreFrom(SaveFormat.FromJson(json));
            for (var i = 0; i < 10; i++)
            {
                restored.Step();
            }

            Assert.IsTrue(restored.SummitReached);
            Assert.IsTrue(restored.IsSummitLift(restored.Lifts.CableCars[0].Id));
            Assert.IsTrue(restored.HasSummitView(restaurant.Id));
            Assert.AreEqual(0, raised);
        }
    }
}
