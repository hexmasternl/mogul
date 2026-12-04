using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// Save and continue with service buildings, end to end through the menus (game-play-build-service-buildings task
    /// 6.1, spec service-build-tool "Save and continue"): a Maintenance garage and a Rescue station are built, Main
    /// menu saves, Continue shows both at the same place with their vehicles parked at them.
    /// </summary>
    public sealed class ServiceBuildingSaveEndToEndTests : SaveFixture
    {
        [UnityTest]
        public IEnumerator GarageAndRescueStation_SaveAndContinue_StandWithTheirVehicles()
        {
            Boot(catalog: new FileSaveCatalog());
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitForGameScene();

            var garage = ServiceBuildingCatalogue.Get(ServiceBuildingKind.MaintenanceGarage);
            var rescue = ServiceBuildingCatalogue.Get(ServiceBuildingKind.RescueStation);
            var first = new BuildServiceBuildingCommand(garage.Id,
                ServiceBuildingPresenterTests.FindSpot(Game, garage, 0f, r => r.IsValid), 0f).Execute(Game);
            Assert.IsTrue(first.Built);
            var second = new BuildServiceBuildingCommand(rescue.Id,
                ServiceBuildingPresenterTests.FindSpot(Game, rescue, 90f, r => r.IsValid, first.Building.Centre), 90f).Execute(Game);
            Assert.IsTrue(second.Built, second.Placement.Issue.ToString());
            yield return null;

            var before = Game.ServiceBuildings.All
                .Select(b => (b.Id, b.DesignId, b.Centre, b.YawDegrees, b.FloorAltitude,
                    Vehicles: string.Join(",", b.Vehicles.Select(v => $"{v.Id}:{v.Kind}:{v.ParkingSpot}"))))
                .ToArray();

            Click(GameUi.MainMenuButton);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.MainMenuScene && Menu != null, "the main menu", 1200);
            yield return null;
            Assert.IsTrue(Q("continue").enabledSelf);
            Click(Q("continue"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene, "the Game scene", 1200);
            yield return WaitForGameScene();

            var after = Game.ServiceBuildings.All
                .Select(b => (b.Id, b.DesignId, b.Centre, b.YawDegrees, b.FloorAltitude,
                    Vehicles: string.Join(",", b.Vehicles.Select(v => $"{v.Id}:{v.Kind}:{v.ParkingSpot}"))))
                .ToArray();
            CollectionAssert.AreEqual(before, after, "the same buildings with the same vehicles");

            var presenter = Object.FindAnyObjectByType<ServiceBuildingPresenter>();
            Assert.IsNotNull(presenter, "the Game scene shows service buildings");
            Assert.AreEqual(2, presenter.Views.Count);
            foreach (var building in Game.ServiceBuildings.All)
            {
                var view = presenter.ViewOf(building.Id);
                Assert.IsNotNull(view, building.DesignId);
                ServiceBuildingPresenterTests.AssertVehiclesParked(view, building);
            }

            CollectionAssert.AreEqual(new[] { ServiceVehicleKind.PisteGroomer, ServiceVehicleKind.PisteGroomer },
                presenter.ViewOf(first.Building.Id).Vehicles.Select(v => v.Kind).ToArray());
            CollectionAssert.AreEqual(new[] { ServiceVehicleKind.Snowmobile, ServiceVehicleKind.SnowmobileWithRescueSled },
                presenter.ViewOf(second.Building.Id).Vehicles.Select(v => v.Kind).ToArray());
        }
    }
}
