using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Infrastructure;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>
    /// Drawing lots, roads and cars (game-play-parking-roads-shuttle 3.2 and 6.5). The look itself is checked by eye in
    /// Play mode; these check the counts the views draw.
    /// </summary>
    public sealed class InfrastructureViewTests
    {
        [Test]
        public void AResizedLot_ShowsOneBayPerSpace()
        {
            var view = ParkingLotView.Create(null, "lot");
            try
            {
                view.Build(null, new float2(100f, 100f), 0f, new float2(60f, 25f));
                Assert.AreEqual(ParkingLotDesign.SpacesOf(new float2(60f, 25f)), view.BayCount);
                Assert.AreEqual(90, view.BayCount);
                view.Build(null, new float2(100f, 100f), 0f);
                Assert.AreEqual(60, view.BayCount);
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void TwelveParkedGroups_ShowTwelveCars_AndRoadsAreDrawn()
        {
            var (session, lot) = CarTests.ConnectedLot();
            for (var i = 0; i < 12; i++)
            {
                CarTests.DayGroup(session, lot, 8.0 + i * 0.1);
            }

            session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, VisitorSystem.At(10, 6.0), VisitorSystem.At(10, 10.0));
            var go = new GameObject("infrastructure");
            try
            {
                var presenter = go.AddComponent<InfrastructurePresenter>();
                presenter.Bind(session);
                presenter.Refresh();
                Assert.AreEqual(12, presenter.CarsDrawn);
                Assert.AreEqual(session.Roads.Edges.Count, presenter.RoadSegments);
                Assert.Greater(presenter.BankSegments, 0, "a built road draws its snow banks (game-play-main-road-cars 4.1)");
                Assert.Greater(presenter.PostsDrawn, 0, "and its edge posts");
                Assert.That(presenter.PostsDrawn % 2, Is.Zero, "posts come in pairs, one each side");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void StopsAndBuses_AreDrawn()
        {
            var (session, a, b) = ShuttleTests.TwoStops();
            var line = new Mogul.Simulation.Session.CreateShuttleLineCommand(new[] { a.Id, b.Id }).Execute(session).Line;
            Assert.IsNotNull(line);
            Assert.IsTrue(session.Shuttle.AddBus(line, session.Calendar.GameSeconds));
            var go = new GameObject("infrastructure");
            try
            {
                var presenter = go.AddComponent<InfrastructurePresenter>();
                presenter.Bind(session);
                presenter.Refresh();
                Assert.AreEqual(2, presenter.BusesDrawn);
                Assert.AreEqual(6, presenter.StopShapesDrawn, "platform, shelter and sign post per stop");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
