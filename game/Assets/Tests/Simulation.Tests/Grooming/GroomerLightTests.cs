using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Grooming;
using Mogul.Simulation.Services;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Grooming
{
    /// <summary>
    /// groomer-visuals "Groomer lights" (game-art-detail-service-vehicles 4.2): away from its spot a groomer shows its
    /// two headlights and the beacon and its lamp lenses glow; parked, no light and no lit lens.
    /// </summary>
    public sealed class GroomerLightTests
    {
        private GameObject _made;

        [TearDown]
        public void TearDown()
        {
            if (_made != null)
            {
                Object.DestroyImmediate(_made);
            }
        }

        private ServiceVehicleView Spawn(ServiceVehicleKind kind)
        {
            var set = AssetDatabase.LoadAssetAtPath<ServiceVehiclePrefabSet>(ServicePrefabBuilder.VehicleSetPath);
            var view = Object.Instantiate(set.Get(kind));
            _made = view.gameObject;
            return view;
        }

        [Test]
        public void Away_LightsTheHeadlights_TheBeacon_AndTheLenses()
        {
            var view = Spawn(ServiceVehicleKind.PisteGroomer);
            var rig = GroomerPresenter.ShowLights(view, true);

            Assert.IsNotNull(rig);
            Assert.IsTrue(rig.activeSelf);
            var lights = rig.GetComponentsInChildren<Light>();
            Assert.AreEqual(2, lights.Count(l => l.type == LightType.Spot), "two headlights");
            Assert.AreEqual(1, lights.Count(l => l.type == LightType.Point), "the beacon");
            Assert.IsTrue(view.LampsLit, "head, work, tail and beacon lenses glow");
            Assert.That(view.Lamps.Select(r => r.sharedMaterial.name), Is.All.EqualTo("VehicleLamp"));
        }

        [Test]
        public void Parked_ShowsNoLight_AndNoLitLens()
        {
            var view = Spawn(ServiceVehicleKind.PisteGroomer);
            Assert.IsNull(GroomerPresenter.ShowLights(view, false), "never away: no light rig at all");
            Assert.IsFalse(view.LampsLit);

            var rig = GroomerPresenter.ShowLights(view, true);
            GroomerPresenter.ShowLights(view, false);
            Assert.IsFalse(rig.activeSelf, "back on its spot: lights off");
            Assert.IsFalse(view.LampsLit);
            Assert.That(view.Lamps.Select(r => r.sharedMaterial.name), Is.All.Not.EqualTo("VehicleLamp"));
        }

        [Test]
        public void AWinchGroomerModel_ShownInsideTheGroomer_LightsItsLensesToo()
        {
            var view = Spawn(ServiceVehicleKind.PisteGroomer);
            var set = AssetDatabase.LoadAssetAtPath<ServiceVehiclePrefabSet>(ServicePrefabBuilder.VehicleSetPath);
            var winch = Object.Instantiate(set.Get(ServiceVehicleKind.WinchGroomer), view.transform);

            GroomerPresenter.ShowLights(view, true);
            Assert.IsTrue(winch.LampsLit);
            GroomerPresenter.ShowLights(view, false);
            Assert.IsFalse(winch.LampsLit);
        }
    }
}
