using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// Built service buildings in the Game scene (game-play-build-service-buildings task 4.2): floor, plinth and
    /// parked vehicles, built through the session and restored from the registry; the snow levels and clear doors.
    /// </summary>
    public sealed partial class ServiceBuildingPresenterTests : MogulUiFixture
    {
        public const string PrefabSetPath = "Assets/Mogul/Content/Prefabs/Buildings/Services/ServiceBuildingPrefabSet.asset";
        public const string TowPrefabSetPath = ApartmentPresenterTests.TowPrefabSetPath;

        private sealed class FakeSnow : ISnowControls
        {
            public float RateCmPerHour => 0f;

            public float NewSnowCm { get; set; }

            public void SetRate(float centimetresPerHour)
            {
            }

            public void ResetSnow() => NewSnowCm = 0f;
        }

        private ISnowControls _previousSnow;
        private bool _snowReplaced;

        [UnityTearDown]
        public IEnumerator LeaveTheGame()
        {
            if (_snowReplaced)
            {
                SnowControls.Current = _previousSnow;
                _snowReplaced = false;
            }

            yield return LeaveToEmptyScene();
        }

        private static GameSession Session => SimulationRunner.Current.Session;

        private static ServiceBuildingPrefabSet Prefabs => AssetDatabase.LoadAssetAtPath<ServiceBuildingPrefabSet>(PrefabSetPath);

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }
                                       && Object.FindAnyObjectByType<GameSceneController>() != null
                                       && SimulationRunner.Current != null && SimulationRunner.Current.Session != null, "Game scene");
            yield return null;
        }

        private static ServiceBuildingPresenter Presenter()
        {
            var presenter = Object.FindAnyObjectByType<ServiceBuildingPresenter>();
            if (presenter == null)
            {
                presenter = new GameObject("Service buildings").AddComponent<ServiceBuildingPresenter>();
                presenter.Prefabs = Prefabs;
                presenter.Runner = SimulationRunner.Current;
            }

            presenter.Attach();
            return presenter;
        }

        /// <summary>The first spot on a coarse grid where the check gives what <paramref name="wanted"/> asks for.</summary>
        internal static float2 FindSpot(GameSession session, ServiceBuildingDesign design, float yaw,
            System.Func<ServiceBuildingPlacementResult, bool> wanted, float2? avoid = null)
        {
            for (var z = 150f; z < MapAltitude.MapSize - 150f; z += 23f)
            {
                for (var x = 150f; x < MapAltitude.MapSize - 150f; x += 23f)
                {
                    var p = new float2(x, z);
                    if (avoid.HasValue && math.distance(p, avoid.Value) < 60f)
                    {
                        continue;
                    }

                    if (wanted(session.CheckServiceBuilding(design, p, yaw)))
                    {
                        return p;
                    }
                }
            }

            Assert.Fail("no such spot on the base map");
            return default;
        }

        /// <summary>A garage on the most uneven valid ground found, so the plinth has something to reach down to.</summary>
        private static float2 UnevenGarageSpot(ServiceBuildingDesign design, float yaw) =>
            FindSpot(Session, design, yaw, r => r.IsValid && r.FloorAltitude - r.MinGroundAltitude > 0.4f);

        private static void AssertStandsOnItsPlinth(ServiceBuildingView view, BuiltServiceBuilding building, HeightField field)
        {
            var floorY = Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(building.FloorAltitude);
            Assert.AreEqual(floorY, view.transform.position.y, 1e-3f, "floor at the stored floor altitude");
            Assert.AreEqual(building.Centre.x, view.transform.position.x, 1e-3f);
            Assert.AreEqual(building.Centre.y, view.transform.position.z, 1e-3f);
            Assert.AreEqual(building.YawDegrees, view.transform.eulerAngles.y, 1e-2f);

            var mesh = view.Plinth.sharedMesh;
            Assert.IsNotNull(mesh, "the plinth is built");
            var local = mesh.vertices;
            Assert.AreEqual(0f, local.Max(v => v.y), 1e-4f, "plinth top at the floor");
            var bottom = floorY + local.Min(v => v.y);

            // Walk the whole outline every 0.5 m: the plinth's bottom edge is under the ground everywhere.
            var half = building.Design.FootprintM * 0.5f;
            var corners = new[] { new float2(-half.x, half.y), new float2(half.x, half.y), new float2(half.x, -half.y), new float2(-half.x, -half.y) };
            var samples = 0;
            for (var e = 0; e < 4; e++)
            {
                var a = corners[e];
                var b = corners[(e + 1) % 4];
                var n = (int)math.ceil(math.distance(a, b) / 0.5f);
                for (var k = 0; k <= n; k++)
                {
                    var p = ServiceBuildingPlacement.ToWorld(building.Centre, building.YawDegrees, math.lerp(a, b, k / (float)n));
                    var ground = Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(p.x, p.y));
                    Assert.Less(bottom, ground, $"the plinth reaches the ground at {p}");
                    // The floor is the highest ground sample on the 2 m grid; between samples the ground may rise a few cm.
                    Assert.LessOrEqual(ground, floorY + 0.1f, $"the floor is not below the ground at {p}");
                    samples++;
                }
            }

            Assert.Greater(samples, 80);
            // The plinth's outer faces are on the footprint outline.
            Assert.AreEqual(half.x, local.Max(v => v.x), 1e-3f);
            Assert.AreEqual(half.y, local.Max(v => v.z), 1e-3f);
        }

        internal static void AssertVehiclesParked(ServiceBuildingView view, BuiltServiceBuilding building)
        {
            var design = building.Design;
            Assert.AreEqual(design.Vehicles.Count, view.Vehicles.Count, "one vehicle per parking spot");
            for (var i = 0; i < view.Vehicles.Count; i++)
            {
                var vehicle = view.Vehicles[i];
                var record = building.Vehicles[i];
                var spot = design.Vehicles[record.ParkingSpot];
                Assert.AreEqual(record.Kind, vehicle.Kind);
                Assert.AreEqual(record.Id, vehicle.VehicleId);
                Assert.AreEqual(record.ParkingSpot, vehicle.ParkingSpot);
                var at = ServiceBuildingPlacement.ToWorld(building.Centre, building.YawDegrees, spot.Position);
                Assert.AreEqual(at.x, vehicle.transform.position.x, 1e-3f, $"{vehicle.name} x");
                Assert.AreEqual(at.y, vehicle.transform.position.z, 1e-3f, $"{vehicle.name} z");
                Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(building.FloorAltitude), vehicle.transform.position.y, 1e-3f, $"{vehicle.name} on the floor");
                Assert.AreEqual(Mathf.Repeat(building.YawDegrees + spot.YawDegrees, 360f), vehicle.transform.eulerAngles.y, 1e-2f, $"{vehicle.name} heading");
                Assert.IsNull(vehicle.GetComponent<IBuildingSnowView>(), "vehicles carry no snow");
            }
        }

        [UnityTest]
        public IEnumerator ABuiltMaintenanceGarage_StandsOnItsFloorAndPlinth_WithTwoGroomersParked()
        {
            yield return NewGame();
            var presenter = Presenter();
            var design = ServiceBuildingCatalogue.Get(ServiceBuildingKind.MaintenanceGarage);
            var spot = UnevenGarageSpot(design, 30f);
            var before = presenter.Views.Count;

            var result = new BuildServiceBuildingCommand(design.Id, spot, 30f).Execute(Session);
            yield return null;

            Assert.IsTrue(result.Built, result.Placement.Issue.ToString());
            Assert.AreEqual(before + 1, presenter.Views.Count);
            var view = presenter.Views[presenter.Views.Count - 1];
            Assert.AreEqual(design.Id, view.DesignId);
            Assert.AreEqual(result.Building.Id, view.BuildingId);
            Assert.AreSame(view, presenter.ViewOf(result.Building.Id));
            Assert.IsFalse(view.IsPreview);
            CollectionAssert.Contains(ServiceBuildingView.All.ToList(), view);
            CollectionAssert.Contains(BuildingSnowViews.All.ToList(), view, "a built service building gets snow");
            Assert.AreEqual(result.Placement.FloorAltitude - result.Placement.MinGroundAltitude + ServiceBuildingView.PlinthBelowM,
                view.PlinthDepth, 1e-3f, "the plinth reaches 0.3 m below the lowest ground the check found");
            AssertStandsOnItsPlinth(view, result.Building, Session.Field);

            Assert.AreEqual(2, view.Vehicles.Count);
            Assert.IsTrue(view.Vehicles.All(v => v.Kind == ServiceVehicleKind.PisteGroomer), "2 piste groomers");
            AssertVehiclesParked(view, result.Building);
        }

        [UnityTest]
        public IEnumerator BuildingsAlreadyInTheSession_AreShownWhenThePresenterAttaches()
        {
            yield return NewGame();
            var garage = ServiceBuildingCatalogue.Get(ServiceBuildingKind.MaintenanceGarage);
            var rescue = ServiceBuildingCatalogue.Get(ServiceBuildingKind.RescueStation);
            var first = new BuildServiceBuildingCommand(garage.Id, FindSpot(Session, garage, 0f, r => r.IsValid), 0f).Execute(Session);
            Assert.IsTrue(first.Built);
            var second = new BuildServiceBuildingCommand(rescue.Id,
                FindSpot(Session, rescue, 90f, r => r.IsValid, first.Building.Centre), 90f).Execute(Session);
            Assert.IsTrue(second.Built, second.Placement.Issue.ToString());

            // As after loading a save: the registry is filled before any presenter listens.
            var presenter = Presenter();
            yield return null;

            Assert.AreEqual(2, presenter.Views.Count);
            foreach (var building in Session.ServiceBuildings.All)
            {
                var view = presenter.ViewOf(building.Id);
                Assert.IsNotNull(view, building.DesignId);
                Assert.AreEqual(building.DesignId, view.DesignId);
                AssertStandsOnItsPlinth(view, building, Session.Field);
                AssertVehiclesParked(view, building);
            }

            var station = presenter.ViewOf(second.Building.Id);
            CollectionAssert.AreEqual(new[] { ServiceVehicleKind.Snowmobile, ServiceVehicleKind.SnowmobileWithRescueSled },
                station.Vehicles.Select(v => v.Kind).ToArray());
        }

        [UnityTest]
        public IEnumerator ANewBuilding_ShowsModerate_FollowsTheSnow_AndKeepsItsDoorsClearAtHeavy()
        {
            yield return NewGame();
            var presenter = Presenter();
            var design = ServiceBuildingCatalogue.Get(ServiceBuildingKind.MaintenanceGarage);
            var result = new BuildServiceBuildingCommand(design.Id, FindSpot(Session, design, 0f, r => r.IsValid), 0f).Execute(Session);
            yield return null;
            var view = presenter.ViewOf(result.Building.Id);
            Assert.IsNotNull(BuildingSnowPresenter.Current, "the Game scene has the building snow presenter");

            Assert.AreEqual(BuildingSnowLevel.Moderate, view.SnowLevel, "a new game: Moderate, like apartments");
            Assert.IsFalse(view.HeavyCap.activeSelf);
            foreach (var r in view.RoofRenderers)
            {
                Assert.AreSame(view.RoofMaterial(BuildingSnowLevel.Moderate), r.sharedMaterials[view.RoofSlot]);
            }

            _previousSnow = SnowControls.Current;
            _snowReplaced = true;
            var snow = new FakeSnow { NewSnowCm = 15f };
            SnowControls.Current = snow;
            yield return null;
            yield return null;
            Assert.AreEqual(BuildingSnowLevel.Heavy, view.SnowLevel, "15 cm of new snow");
            Assert.IsTrue(view.HeavyCap.activeSelf, "the heavy snow cap is on the roof");
            foreach (var r in view.RoofRenderers)
            {
                Assert.AreSame(view.RoofMaterial(BuildingSnowLevel.Heavy), r.sharedMaterials[view.RoofSlot]);
            }

            // Doors clear: the Heavy cap now also holds the banks on the ground (game-art-detail-amenities-services
            // 3.6), so its bounds reach the floor; the imported meshes are not CPU-readable in play mode. The edit-mode
            // ServicePrefabTests.GarageDoors_CollectNoSnow checks the vertices: no snow in an opening, a bank gap across
            // every door. Here: the shown cap reaches the roof above the door tops.
            var caps = view.HeavyCap.GetComponentsInChildren<MeshFilter>();
            Assert.Greater(caps.Length, 0);
            foreach (var door in ServiceBuildingModels.Doors(ServiceBuildingKind.MaintenanceGarage))
            {
                Assert.Greater(caps.Max(cap => cap.sharedMesh.bounds.max.y), door.Height, $"the roof snow above the door at x {door.CentreX}");
            }

            snow.NewSnowCm = 0f;
            yield return null;
            yield return null;
            Assert.AreEqual(BuildingSnowLevel.Moderate, view.SnowLevel, "back to the standing snow");
            Assert.IsFalse(view.HeavyCap.activeSelf);
        }
    }
}
