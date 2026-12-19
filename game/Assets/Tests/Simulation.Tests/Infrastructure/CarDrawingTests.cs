using System.Linq;
using Mogul.Presentation.Infrastructure;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>
    /// How cars and buses are drawn (game-art-detail-cars-buses 6.2, design D6, D7, D9): the level by camera distance
    /// with hysteresis, roof loads from the car id (stable, never a rack on a Van), and lights lit only for driving
    /// cars and buses in service while the night-light signal is on, never by day or for parked cars.
    /// </summary>
    public sealed class CarDrawingTests
    {
        [Test]
        public void TheLevel_FollowsTheCameraDistance_WithHysteresis()
        {
            Assert.AreEqual(0, CarMeshes.LodFor(40f));
            Assert.AreEqual(1, CarMeshes.LodFor(150f));
            Assert.AreEqual(2, CarMeshes.LodFor(350f));
            Assert.AreEqual(0, CarMeshes.LodFor(82f, 0), "within 5 m past the edge: keeps LOD0");
            Assert.AreEqual(1, CarMeshes.LodFor(86f, 0), "beyond the hysteresis: LOD1");
            Assert.AreEqual(1, CarMeshes.LodFor(78f, 1), "coming back: keeps LOD1 until 75 m");
            Assert.AreEqual(0, CarMeshes.LodFor(74f, 1));
            Assert.AreEqual(1, CarMeshes.LodFor(253f, 1));
            Assert.AreEqual(2, CarMeshes.LodFor(256f, 1));
            Assert.AreEqual(2, CarMeshes.LodFor(400f, 0), "a jump picks the level outright");
        }

        [Test]
        public void RoofLoads_AreStableForACar_MostCarsCarryNone_AndAVanNeverARack()
        {
            var counts = new int[3];
            for (var id = 0; id < 1000; id++)
            {
                var load = CarMeshes.RoofLoadOf(id, CarModel.Estate);
                Assert.AreEqual(load, CarMeshes.RoofLoadOf(id, CarModel.Estate), "the same car, the same load");
                counts[(int)load]++;
                Assert.AreNotEqual(RoofLoad.Rack, CarMeshes.RoofLoadOf(id, CarModel.Van), "no ski rack on a Van");
            }

            Assert.Greater(counts[0], 400, "most carry nothing");
            Assert.Greater(counts[1], 200, "some carry a roof box");
            Assert.Greater(counts[2], 100, "some carry a ski rack");
        }

        private static (InfrastructurePresenter Presenter, GameObject Go) Presenter(Mogul.Simulation.Session.GameSession session, float light)
        {
            var go = new GameObject("infrastructure");
            var presenter = go.AddComponent<InfrastructurePresenter>();
            presenter.Bind(session);
            presenter.LightLevelOverride = light;
            return (presenter, go);
        }

        [Test]
        public void AtNight_DrivingCarsAreLit_ParkedCarsAreNot_AndByDayNoneAre()
        {
            var (session, lot) = CarTests.ConnectedLot();
            var parked = CarTests.DayGroup(session, lot, 8.0);
            session.Cars.Restore(session.Roads, lot, parked.Id, 0, CarState.Parked, 0f, CarModel.Estate, 0, 0, 1);
            var leaving = CarTests.DayGroup(session, lot, 8.0);
            session.Cars.Restore(session.Roads, lot, leaving.Id, 1, CarState.DrivingOut, 1f, CarModel.Van, 1, 0, 1);
            var arriving = CarTests.DayGroup(session, lot, 8.0);
            session.Cars.Restore(session.Roads, lot, arriving.Id, 2, CarState.DrivingIn, 1f, CarModel.Hatchback, 2, 0, 1);
            var (presenter, go) = Presenter(session, 1f);
            try
            {
                presenter.Refresh();
                Assert.AreEqual(3, presenter.CarsDrawn);
                Assert.AreEqual(2, presenter.LitCarsDrawn, "driving in and out: lit; parked: dark");
                presenter.LightLevelOverride = 0f;
                presenter.Refresh();
                Assert.AreEqual(0, presenter.LitCarsDrawn, "no lights by day");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AtNight_BusesInServiceAreLit_AndWaitingBusesAreNot()
        {
            var (session, a, b) = ShuttleTests.TwoStops();
            var line = new Mogul.Simulation.Session.CreateShuttleLineCommand(new[] { a.Id, b.Id }).Execute(session).Line;
            Assert.IsTrue(session.Shuttle.AddBus(line, session.Calendar.GameSeconds));
            var (presenter, go) = Presenter(session, 1f);
            try
            {
                session.Calendar.Set(VisitorSystem.At(10, 17.75));
                presenter.Refresh();
                Assert.Greater(presenter.BusesDrawn, 0);
                Assert.AreEqual(presenter.BusesDrawn, presenter.LitBusesDrawn, "17:45 in service: lit");
                session.Calendar.Set(VisitorSystem.At(10, 21.0));
                presenter.Refresh();
                Assert.AreEqual(0, presenter.LitBusesDrawn, "21:00 waiting at the first stop: dark");
                session.Calendar.Set(VisitorSystem.At(10, 12.0));
                presenter.LightLevelOverride = 0f;
                presenter.Refresh();
                Assert.AreEqual(0, presenter.LitBusesDrawn, "no lights by day");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TheCamera_PicksEachCarsLevel_AndRoofLoadsComeFromTheCarId()
        {
            var (session, lot) = CarTests.ConnectedLot();
            for (var i = 0; i < 6; i++)
            {
                var group = CarTests.DayGroup(session, lot, 8.0);
                session.Cars.Restore(session.Roads, lot, group.Id, i, CarState.Parked, 0f, (CarModel)(i % 3), i, 0, 1);
            }

            var (presenter, go) = Presenter(session, 0f);
            var camGo = new GameObject("camera");
            try
            {
                var cam = camGo.AddComponent<Camera>();
                presenter.LodCamera = cam;
                var at = presenter.CarPosition(session.Cars.Cars[0]);
                foreach (var (distance, lod) in new[] { (30f, 0), (150f, 1), (400f, 2) })
                {
                    cam.transform.position = at + Vector3.up * distance;
                    presenter.Refresh();
                    Assert.That(presenter.Lods.Where(kv => kv.Key >= 0).Select(kv => kv.Value), Is.All.EqualTo(lod), $"{distance} m");
                }

                foreach (var car in session.Cars.Cars)
                {
                    Assert.AreEqual(CarMeshes.RoofLoadOf(car.GroupId, car.Model), presenter.RoofLoadsShown[car.GroupId]);
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(camGo);
            }
        }
    }
}
