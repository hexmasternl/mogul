using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mogul.Tests.Content
{
    /// <summary>The service review scene (game-play-build-service-buildings task 4.4).</summary>
    public sealed class ServiceGalleryTests
    {
        private Scene _scene;

        [OneTimeSetUp]
        public void Open() => _scene = EditorSceneManager.OpenScene(ServiceGallery.ScenePath, OpenSceneMode.Additive);

        [OneTimeTearDown]
        public void Close() => EditorSceneManager.CloseScene(_scene, true);

        private T[] All<T>() where T : Component =>
            _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

        [Test]
        public void Gallery_ShowsTheThreeBuildings_SideBySide_OnValidSpots()
        {
            var views = All<ServiceBuildingView>();
            CollectionAssert.AreEquivalent(ServiceBuildingCatalogue.All.Select(d => d.Id).ToArray(), views.Select(v => v.DesignId).ToArray());
            var field = ServiceGallery.Field();
            for (var i = 0; i < ServiceBuildingCatalogue.All.Count; i++)
            {
                var design = ServiceBuildingCatalogue.All[i];
                var result = ServiceBuildingPlacement.Evaluate(field, null, design, ServiceGallery.BuildingSlot(i), ServiceGallery.Yaw, null, null);
                Assert.IsTrue(result.IsValid, $"{design.Id}: {result.Issue}");
                var view = views.Single(v => v.DesignId == design.Id);
                Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(result.FloorAltitude), view.transform.position.y, 1e-3f);
                Assert.Greater(view.PlinthDepth, 0f, "stands on its plinth");
                Assert.AreEqual(BuildingSnowLevel.Moderate, view.SnowLevelOverride);
            }

            // Side by side: no two footprints overlap.
            var footprints = ServiceBuildingCatalogue.All.Select((d, i) => ServiceBuildingPlacement.Footprint(d, ServiceGallery.BuildingSlot(i), ServiceGallery.Yaw)).ToArray();
            for (var i = 0; i < footprints.Length; i++)
            {
                for (var j = i + 1; j < footprints.Length; j++)
                {
                    Assert.IsFalse(footprints[i].Overlaps(footprints[j]), $"{i} and {j} overlap");
                }
            }
        }

        [Test]
        public void Gallery_ShowsTheThreeVehicles_OnTheirOwn_AndParkedAtTheirBuildings()
        {
            var vehicles = All<ServiceVehicleView>();
            var standalone = ServiceGallery.Standalone(vehicles).ToArray();
            CollectionAssert.AreEqual(ServiceVehicles.All.ToArray(), standalone.Select(v => v.Kind).ToArray());
            var parked = vehicles.Except(standalone).ToArray();
            Assert.AreEqual(ServiceBuildingCatalogue.All.Sum(d => d.Vehicles.Count), parked.Length, "every building with its vehicles");
        }

        [Test]
        public void Gallery_UsesTheDefaultGameCamera_AndCyclesTheSnow()
        {
            Assert.AreEqual(1, All<BuildingSnowCycle>().Length, "a snow cycle button");
            var camera = All<Camera>().Single();
            Assert.AreEqual(ServiceGallery.CameraFieldOfView, camera.fieldOfView, 1e-3f);
            var field = ServiceGallery.Field();
            var target = new Vector3(ServiceGallery.Target.x, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(field.AltitudeAt(ServiceGallery.Target.x, ServiceGallery.Target.y)), ServiceGallery.Target.y);
            Assert.AreEqual(ServiceGallery.CameraDistance, Vector3.Distance(camera.transform.position, target), 0.01f, "default distance");
            Assert.AreEqual(ServiceGallery.CameraPitch, camera.transform.eulerAngles.x, 0.01f, "default pitch");
            Assert.AreEqual(150f, ServiceGallery.CameraDistance);
        }
    }
}
