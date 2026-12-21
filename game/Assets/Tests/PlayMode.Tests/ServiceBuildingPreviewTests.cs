using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Services;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The service building build preview (game-play-build-service-buildings task 4.3).</summary>
    public sealed partial class ServiceBuildingPresenterTests
    {
        [UnityTest]
        public IEnumerator Preview_ShowingAndMoving_ChangesNothing_AndIsTintedWhenInvalid()
        {
            yield return NewGame();
            var design = ServiceBuildingCatalogue.Get(ServiceBuildingKind.MaintenanceGarage);
            var marker = AssetDatabase.LoadAssetAtPath<TowLiftPrefabSet>(TowPrefabSetPath).Marker;
            var holder = new GameObject("Preview holder");
            var buildings = ServiceBuildingView.All.Count;
            var snowViews = BuildingSnowViews.All.Count;
            var removed = Session.RemovedTrees.Count();

            var preview = ServiceBuildingPreview.Create(holder.transform, Prefabs, design.Id, marker);
            Session.InPlayArea = _ => true; // the regenerated map has no forest on a valid spot inside the start area
            var forest = FindSpot(Session, design, 0f, r => r.IsValid && r.Trees.Length >= 2);
            var clear = FindSpot(Session, design, 0f, r => r.IsValid && r.Trees.Length == 0);
            var steep = FindSpot(Session, design, 0f, r => r.Issue == ServicePlacementIssue.TooSteep);

            // A valid spot in a forest: own colours, one ring per tree that would go, the vehicles parked.
            var check = Session.CheckServiceBuilding(design, forest, 0f);
            preview.Show(check, forest, 0f, Session.Field, Session.Profile, Session.Trees);
            yield return null;
            Assert.IsTrue(preview.IsValid);
            Assert.IsFalse(preview.IsTinted, "a valid preview shows its own colours");
            Assert.AreEqual(check.Trees.Length, preview.MarkedTrees);
            Assert.AreEqual(check.Trees.Length, preview.GetComponentsInChildren<MeshRenderer>().Count(r => r.name == "Removed tree"));
            Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(check.FloorAltitude), preview.View.transform.position.y, 1e-3f);
            Assert.AreEqual(2, preview.View.Vehicles.Count, "the preview shows the building with its vehicles");
            Assert.IsTrue(preview.View.Vehicles.All(v => v.Kind == ServiceVehicleKind.PisteGroomer && v.VehicleId == 0));
            Assert.IsNotNull(preview.View.Plinth.sharedMesh, "the preview stands on its plinth");

            // Moving it: to a clear spot and turned, then onto a steep bank.
            var turned = Session.CheckServiceBuilding(design, clear, 45f);
            preview.Show(turned, clear, 45f, Session.Field, Session.Profile, Session.Trees);
            yield return null;
            Assert.AreEqual(turned.IsValid, preview.IsValid);
            Assert.AreEqual(0, preview.MarkedTrees);
            Assert.AreEqual(clear.x, preview.View.transform.position.x, 1e-3f);
            Assert.AreEqual(45f, preview.View.transform.eulerAngles.y, 1e-2f);

            preview.Show(Session.CheckServiceBuilding(design, steep, 0f), steep, 0f, Session.Field, Session.Profile, Session.Trees);
            yield return null;
            Assert.IsFalse(preview.IsValid);
            Assert.AreEqual(ServicePlacementIssue.TooSteep, preview.Issue);
            Assert.IsTrue(preview.IsTinted, "an invalid preview is tinted");
            Assert.IsTrue(preview.IsFullyTinted, "the building and its vehicles are all tinted");
            Assert.AreEqual(0, preview.MarkedTrees, "trees are marked only while valid");
            Assert.AreEqual(ServiceBuildingPreview.InvalidColour, ApartmentPreview.InvalidColour, "the invalid token colour");

            // Off the map: hidden, still nothing changed.
            preview.Show(Session.CheckServiceBuilding(design, new float2(-50f, -50f), 0f), new float2(-50f, -50f), 0f, Session.Field, Session.Profile, Session.Trees);
            yield return null;
            Assert.IsFalse(preview.View.gameObject.activeSelf, "nothing to show outside the map");

            Assert.AreEqual(buildings, ServiceBuildingView.All.Count, "the preview is not a service building");
            Assert.AreEqual(snowViews, BuildingSnowViews.All.Count, "the preview is not a building snow view");
            CollectionAssert.DoesNotContain(BuildingSnowViews.All.ToList(), preview.View);
            Assert.IsTrue(preview.View.IsPreview);
            Assert.AreEqual(removed, Session.RemovedTrees.Count(), "a preview removes no tree");
            Assert.AreEqual(0, Session.ServiceBuildings.Count, "the registry is unchanged");
            Assert.AreEqual(0, Session.ServiceBuildings.Vehicles.Count());
            Assert.IsTrue(preview.GetComponentsInChildren<Collider>(true).All(c => !c.enabled), "colliders are off");

            preview.Dispose();
            Object.Destroy(holder);
        }
    }
}
