using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Infrastructure;
using Mogul.Simulation.Infrastructure;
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
                view.Build(null, Mogul.Simulation.Terrain.MapProfile.Base, new float2(100f, 100f), 0f, new float2(60f, 25f));
                Assert.AreEqual(ParkingLotDesign.SpacesOf(new float2(60f, 25f)), view.BayCount);
                Assert.AreEqual(90, view.BayCount);
                view.Build(null, Mogul.Simulation.Terrain.MapProfile.Base, new float2(100f, 100f), 0f);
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
        public void EachCarModel_IsTheImportedModel_AtItsSize_OnItsFootprintCentre_FacingPlusZ()
        {
            foreach (CarModel model in System.Enum.GetValues(typeof(CarModel)))
            {
                for (var lod = 0; lod < CarMeshes.Levels; lod++)
                {
                    var mesh = CarMeshes.Of(model, lod);
                    Assert.IsNotNull(mesh, $"{model} LOD{lod}");
                    Assert.AreEqual(1, mesh.subMeshCount, model + ": one submesh on the shared detail material");
                    Assert.IsNotNull(CarMeshes.LampsOf(model, lod), $"{model} lamps LOD{lod}");
                }

                var size = CarMeshes.SizeOf(model);
                var b = CarMeshes.Of(model).bounds;
                Assert.AreEqual(size.y, b.max.y, 0.05f, model + " roof height");
                Assert.AreEqual(0f, b.min.y, 0.01f, model + " stands on the ground");
                Assert.AreEqual(size.z, b.size.z, 0.05f, model + " length");
                Assert.AreEqual(0f, b.center.z, 0.05f, model + " origin at the footprint centre");
                // The light lenses: head lights at the front (+Z), tail lights at the back.
                var lamps = CarMeshes.LampsOf(model).bounds;
                Assert.Greater(lamps.max.z, size.z * 0.5f - 0.1f, model + " head lights at +Z");
                Assert.Less(lamps.min.z, -size.z * 0.5f + 0.1f, model + " tail lights at -Z");
            }

            Assert.Greater(CarMeshes.SizeOf(CarModel.Van).z, CarMeshes.SizeOf(CarModel.Estate).z);
            Assert.Greater(CarMeshes.SizeOf(CarModel.Estate).z, CarMeshes.SizeOf(CarModel.Hatchback).z);
        }
        [Test]
        public void CarsOfEveryModel_AreDrawn()
        {
            var (session, lot) = CarTests.ConnectedLot();
            var models = new[] { CarModel.Hatchback, CarModel.Estate, CarModel.Van };
            for (var i = 0; i < models.Length; i++)
            {
                var group = CarTests.DayGroup(session, lot, 8.0);
                session.Cars.Restore(session.Roads, lot, group.Id, i, CarState.Parked, 0f, models[i], i, 0, 1);
            }

            var go = new GameObject("infrastructure");
            try
            {
                var presenter = go.AddComponent<InfrastructurePresenter>();
                presenter.Bind(session);
                presenter.Refresh();
                Assert.AreEqual(3, presenter.CarsDrawn);
                CollectionAssert.AreEquivalent(models, presenter.ModelsDrawn);
                Assert.That(presenter.VehicleMaterials, Has.Count.EqualTo(1), "every model on the one shared detail material");
                Assert.AreEqual(Mogul.Presentation.Infrastructure.CarMeshSet.Load().Detail, System.Linq.Enumerable.First(presenter.VehicleMaterials));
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
                Assert.That(presenter.VehicleMaterials, Has.Count.EqualTo(1), "buses on the one shared detail material");
                Assert.AreEqual(4, presenter.StopShapesDrawn, "the stop model (platform, shelter, sign post) and the line plate per stop");
                Assert.AreEqual(InfrastructurePresenter.PlateNumber(new[] { line.Id }), presenter.PlatesShown[a.Id], "the plate shows the line id");
                Assert.AreEqual(InfrastructurePresenter.StopDesign(a.Id), presenter.DesignsShown[a.Id], "the design from the stop id");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
