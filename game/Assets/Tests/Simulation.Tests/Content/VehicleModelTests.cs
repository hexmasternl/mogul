using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Editor.Import;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The detailed service vehicles (game-art-detail-service-vehicles 4.1, service-vehicle-models): lamp objects on both
    /// levels that switch between the shared detail and VehicleLamp materials, the Seat / Hitch / Load markers, the
    /// finished meshes (Detail UV and AO colour) and no snow. Budgets, sizes and shared materials: ServicePrefabTests.
    /// </summary>
    public sealed class VehicleModelTests
    {
        private static IEnumerable<ServiceVehicleKind> Kinds => ServiceVehicles.All;

        private static ServiceVehicleView Prefab(ServiceVehicleKind kind)
        {
            var set = AssetDatabase.LoadAssetAtPath<ServiceVehiclePrefabSet>(ServicePrefabBuilder.VehicleSetPath);
            Assert.IsNotNull(set, "vehicle prefab set");
            var view = set.Get(kind);
            Assert.IsNotNull(view, $"{kind} prefab");
            return view;
        }

        [TestCaseSource(nameof(Kinds))]
        public void Lamps_AreAnObjectPerLevel_OnTheSharedDetailMaterial_UntilLit(ServiceVehicleKind kind)
        {
            var view = Prefab(kind);
            var name = ServicePrefabBuilder.ModelName(kind);
            CollectionAssert.AreEqual(new[] { name + "_Lamps_LOD0", name + "_Lamps_LOD1" }, view.Lamps.Select(r => r.name).ToArray());
            foreach (var lamp in view.Lamps)
            {
                Assert.AreEqual(ModelImport.DetailMaterialName, lamp.sharedMaterial.name, "unlit by default");
                Assert.Greater(lamp.GetComponent<MeshFilter>().sharedMesh.vertexCount, 0);
            }

            Assert.AreEqual(0, view.GetComponentsInChildren<Light>(true).Length, "lamps add no real-time light");
        }

        [TestCaseSource(nameof(Kinds))]
        public void SetLamps_SwapsBothLevelsToTheSharedLampMaterial_AndBack(ServiceVehicleKind kind)
        {
            var view = Object.Instantiate(Prefab(kind));
            try
            {
                var lit = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.VehicleLampMaterialPath);
                Assert.IsNotNull(lit, "the shared VehicleLamp material");
                view.SetLamps(true);
                Assert.IsTrue(view.LampsLit);
                Assert.That(view.Lamps.Select(r => r.sharedMaterial), Is.All.SameAs(lit), "lit on LOD0 and LOD1");
                view.SetLamps(false);
                Assert.That(view.Lamps.Select(r => r.sharedMaterial.name), Is.All.EqualTo(ModelImport.DetailMaterialName));
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
            }
        }

        [TestCaseSource(nameof(Kinds))]
        public void Meshes_AreFinished_WithDetailUv_AndAoColour_AndNoSnowCap(ServiceVehicleKind kind)
        {
            var view = Prefab(kind);
            foreach (var f in view.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = f.sharedMesh;
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), $"{f.name}: Detail UV");
                Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), $"{f.name}: AO colour");
                StringAssert.DoesNotContain("SnowCap", f.name);
            }

            var body = view.GetComponentsInChildren<MeshFilter>(true).First(f => f.name.EndsWith("_LOD0")).sharedMesh;
            var colours = body.colors;
            Assert.Less(colours.Min(c => c.r), 0.6f, "baked AO darkens the undersides");
        }

        [Test]
        public void Groomers_HaveNoMarkers()
        {
            foreach (var kind in new[] { ServiceVehicleKind.PisteGroomer, ServiceVehicleKind.WinchGroomer })
            {
                var view = Prefab(kind);
                Assert.IsNull(view.Seat);
                Assert.IsNull(view.Hitch);
                Assert.IsNull(view.Load);
            }
        }

        [TestCase(ServiceVehicleKind.Snowmobile)]
        [TestCase(ServiceVehicleKind.SnowmobileWithRescueSled)]
        public void Snowmobiles_HaveASeatOnTop_AndAHitchAtTheRear(ServiceVehicleKind kind)
        {
            var view = Prefab(kind);
            Assert.IsNotNull(view.Seat, "Seat");
            Assert.IsNotNull(view.Hitch, "Hitch");
            Assert.AreEqual("Seat", view.Seat.name);
            Assert.AreSame(view.transform, view.Seat.parent, "markers travel with the model root");
            Assert.AreEqual(0.8f, view.Seat.localPosition.y, 0.05f, "on top of the front seat");
            Assert.AreEqual(0f, view.Seat.localPosition.x, 0.01f);
            Assert.Greater(view.Seat.localPosition.z, view.Hitch.localPosition.z + 1f, "the seat ahead of the rear hitch");
            Assert.That(view.Hitch.localPosition.y, Is.InRange(0.2f, 0.5f));
        }

        [Test]
        public void SledLoad_LiesInsideTheTub_BetweenTheRails_InFrontOfTheFootCover()
        {
            var view = Prefab(ServiceVehicleKind.SnowmobileWithRescueSled);
            Assert.IsNotNull(view.Load, "Load");
            var load = view.Load.localPosition;
            var hitch = view.Hitch.localPosition;
            Assert.Less(Mathf.Abs(load.x), 0.39f, "between the side rails (x +-0.41)");
            Assert.That(load.y, Is.InRange(0.03f, 0.15f), "on the tub floor, below the rim (0.45)");
            Assert.Less(load.z, hitch.z - 0.6f, "behind the tow bar, inside the tub (head end 0.74 m behind the hitch)");
            Assert.Greater(load.z, -2.1f, "in front of the foot cover (rear 40 % from z -2.1)");
        }
    }
}
