using System.Collections;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Maintenance;
using Mogul.Presentation.Session;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>Mechanic presentation (game-play-lift-maintenance tasks 5.1 and 5.2).</summary>
    public sealed class MechanicViewTests : HudFixture
    {
        private static GameSession Session => SimulationRunner.Current.Session;

        private static (Mechanic Mechanic, int Lift) MechanicRidingToALift()
        {
            var design = ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.MaintenanceGarageId);
            var spot = ServiceBuildingPresenterTests.FindSpot(Session, design, 0f, r => r.IsValid);
            var garage = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, spot, 0f).Execute(Session).Building;
            var lift = WorldSelectionTests.ChairInView();
            var m = Session.Maintenance;
            m.BreakdownScale = 0;
            var mechanic = new HireMechanicCommand(garage.Id).Execute(Session);
            m.SetCondition(lift, 70.0);
            m.FindWorkForIdleMechanics();
            Assert.AreEqual(MechanicActivity.Riding, mechanic.Activity);
            return (mechanic, lift);
        }

        /// <summary>A simulated position (altitude) in the scene (world Y below the valley floor).</summary>
        private static float3 World(float3 p) => new float3(p.x, Mogul.Simulation.Terrain.MapAltitude.ToWorldY(p.y), p.z);

        private static MechanicPresenter NewPresenter() => new GameObject("Test mechanics").AddComponent<MechanicPresenter>();

        [UnityTest]
        public IEnumerator Figure_IsOrange_AndHasNoColliders()
        {
            yield return NewGame();
            var root = new GameObject("Figure test").transform;
            var figure = MechanicFigure.Create(root);
            yield return null;
            Color.RGBToHSV(MechanicFigure.SuitOrange, out var hue, out var saturation, out _);
            Assert.That(hue * 360f, Is.InRange(15f, 40f), "the suit reads as orange");
            Assert.Greater(saturation, 0.6f);
            Assert.AreEqual(0, figure.GetComponentsInChildren<Collider>().Length, "never blocks a world pick");
            var bounds = new Bounds(figure.position, Vector3.zero);
            foreach (var r in figure.GetComponentsInChildren<Renderer>())
            {
                bounds.Encapsulate(r.bounds);
            }

            Assert.AreEqual(MechanicFigure.Height, bounds.max.y - figure.position.y, 0.1f, "a person's height");
            Object.Destroy(root.gameObject);
        }

        [UnityTest]
        public IEnumerator View_MatchesTheSimulatedPosition_AtStepBoundaries()
        {
            yield return NewGame();
            var (mechanic, _) = MechanicRidingToALift();
            var presenter = NewPresenter();
            Assert.Greater(mechanic.RemainingSeconds, 12.0, "a ride longer than two steps");
            var session = Session;
            for (var step = 0; step < 3; step++)
            {
                presenter.Sync(session, 0f);
                var view = presenter.ViewOf(mechanic.Id);
                Assert.IsTrue(view.gameObject.activeSelf, "shown while riding");
                Assert.AreEqual(0f, math.distance((float3)view.Snowmobile.position, World(mechanic.Position)), 0.1f, $"step {step}, at the boundary");

                presenter.Sync(session, 1f); // the end of this step, interpolated...
                var interpolated = (float3)view.Snowmobile.position;
                session.Step(); // ...is where the next step puts the mechanic
                Assert.AreEqual(0f, math.distance(interpolated, World(mechanic.Position)), 0.1f, $"step {step}, interpolated to the next boundary");
            }

            Object.Destroy(presenter.gameObject);
        }

        [UnityTest]
        public IEnumerator ParkedSnowmobile_HidesWhileTheMechanicIsAway_AndTheFigureStandsWhileWorking()
        {
            yield return NewGame();
            yield return null; // the service building presenter spawns the forecourt vehicles
            var (mechanic, _) = MechanicRidingToALift();
            yield return null;
            ServiceVehicleView parked = null;
            foreach (var v in Object.FindObjectsByType<ServiceVehicleView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (v.VehicleId == mechanic.SnowmobileVehicleId)
                {
                    parked = v;
                }
            }

            Assert.IsNotNull(parked, "the mechanic's snowmobile is parked on the forecourt");
            var presenter = NewPresenter();
            presenter.Sync(Session, 0f);
            Assert.IsFalse(parked.gameObject.activeSelf, "hidden while the mechanic is away");

            Session.Maintenance.AdvanceMechanics(mechanic.RemainingSeconds + MaintenanceSystem.StepOffSeconds + 1.0);
            Assert.AreEqual(MechanicActivity.Working, mechanic.Activity);
            presenter.Sync(Session, 0f);
            var view = presenter.ViewOf(mechanic.Id);
            Assert.AreEqual(1f, view.Standing);
            Assert.Greater(math.distance(((float3)view.Figure.position).xz, ((float3)view.Snowmobile.position).xz), 1f, "standing beside the parked snowmobile");

            new DismissMechanicCommand(mechanic.Id).Execute(Session);
            presenter.Sync(Session, 0f);
            yield return null;
            Assert.IsNull(presenter.ViewOf(mechanic.Id), "a dismissed mechanic's view goes");
            Object.Destroy(presenter.gameObject);
        }

        [UnityTest]
        public IEnumerator Driver_RidesToAnotherGarageOnTheSnowmobile_WhileAnOwnDriverStaysParked()
        {
            yield return NewGame();
            var design = ServiceBuildingCatalogue.Get(ServiceBuildingCatalogue.MaintenanceGarageId);
            var a = new BuildServiceBuildingCommand(design.Id, ServiceBuildingPresenterTests.FindSpot(Session, design, 0f, r => r.IsValid), 0f).Execute(Session).Building;
            var b = new BuildServiceBuildingCommand(design.Id, ServiceBuildingPresenterTests.FindSpot(Session, design, 0f, r => r.IsValid), 0f).Execute(Session).Building;
            Assert.IsNotNull(a);
            Assert.IsNotNull(b);
            for (var i = 0; i < 3; i++)
            {
                new HireMechanicCommand(a.Id).Execute(Session);
            }

            yield return null; // the service building presenter spawns the forecourt vehicles
            var day = Mogul.Simulation.Time.GameCalendar.DayIndexAt(Session.Calendar.GameSeconds);
            var start = Mogul.Simulation.Grooming.GroomingRules.AtLocal(day, Mogul.Simulation.Grooming.GroomingRules.RunStartHour);
            Session.Calendar.Set(start);
            Session.Grooming.Step(start - 1, start);
            var away = System.Linq.Enumerable.Single(Session.Grooming.Drivers, d => d.AtAnotherGarage);
            var own = System.Linq.Enumerable.First(Session.Grooming.Drivers, d => !d.AtAnotherGarage);
            Assert.Greater(away.RideInSeconds, 2.0);
            Session.Calendar.Set(start + (long)(away.RideInSeconds * 0.5));

            var presenter = NewPresenter();
            presenter.Sync(Session, 0f);

            var view = presenter.ViewOf(away.MechanicId);
            Assert.IsTrue(view.gameObject.activeSelf, "riding to the other garage");
            Assert.IsTrue(view.Figure.gameObject.activeSelf, "seated on the snowmobile");
            var expected = math.lerp(away.From, away.GroomerHome, (float)((Session.Calendar.GameSeconds - start) / away.RideInSeconds));
            Assert.Less(math.distance(((float3)view.Snowmobile.position).xz, expected), 1f);
            Assert.IsFalse(presenter.ViewOf(own.MechanicId).gameObject.activeSelf, "an own-garage driver's snowmobile stays in its spot");
            Object.Destroy(presenter.gameObject);
        }
    }
}
