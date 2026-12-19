using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Grooming
{
    /// <summary>
    /// service-vehicle-models "Winch groomer model" (game-art-detail-service-vehicles 3.2): the winch groomer is its own
    /// Blender model (drum, boom and fairlead), not geometry built at runtime; and service-building-catalogue "Vehicle kinds".
    /// </summary>
    public sealed class WinchGroomerModelTests
    {
        private static ServiceVehicleView Prefab(ServiceVehicleKind kind)
        {
            var set = AssetDatabase.LoadAssetAtPath<ServiceVehiclePrefabSet>(ServicePrefabBuilder.VehicleSetPath);
            Assert.IsNotNull(set, "vehicle prefab set");
            return set.Get(kind);
        }

        private static Mesh Body(ServiceVehicleKind kind, string level) =>
            Prefab(kind).GetComponentsInChildren<MeshFilter>(true).First(f => f.name == ServicePrefabBuilder.ModelName(kind) + level).sharedMesh;

        private static int Triangles(Mesh m) => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s)) / 3;

        [Test]
        public void Detailed_IsTheImportedModel_WithABoomAboveTheGroomer()
        {
            var winch = Body(ServiceVehicleKind.WinchGroomer, "_LOD0");
            var groomer = Body(ServiceVehicleKind.PisteGroomer, "_LOD0");

            StringAssert.EndsWith("Vehicle_WinchGroomer.fbx", AssetDatabase.GetAssetPath(winch), "imported, not built at runtime");
            Assert.That(winch.bounds.max.y, Is.GreaterThan(groomer.bounds.max.y + 0.1f), "the boom and fairlead rise above the cab");
            Assert.That(winch.bounds.max.y, Is.LessThanOrEqualTo(3.2f), "keeps the groomer's height limit");
            Assert.That(winch.bounds.size.x, Is.LessThanOrEqualTo(groomer.bounds.size.x + 0.01f), "keeps the groomer's width");
            Assert.That(winch.bounds.size.z, Is.EqualTo(groomer.bounds.size.z).Within(0.05f), "keeps the groomer's length and pivot");
        }

        [Test]
        public void Budgets_9000AtLod0_And30PercentAtLod1_LampsIncluded()
        {
            var lods = Prefab(ServiceVehicleKind.WinchGroomer).GetComponent<LODGroup>().GetLODs();
            int Sum(LOD lod) => lod.renderers.Sum(r => Triangles(r.GetComponent<MeshFilter>().sharedMesh));
            Assert.That(Sum(lods[0]), Is.LessThanOrEqualTo(9000));
            Assert.That(Sum(lods[1]), Is.LessThanOrEqualTo(9000 * 0.3f));
        }

        [Test]
        public void TheOldRuntimeMeshes_AreGone()
        {
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<Mesh>(ServicePrefabBuilder.VehicleModelFolder + "Vehicle_WinchGroomer_LOD0.asset"));
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<Mesh>(ServicePrefabBuilder.VehicleModelFolder + "Vehicle_WinchGroomer_LOD1.asset"));
        }

        [Test]
        public void TheWinchGroomer_IsAFourthVehicleKind_NotParkedAtANewGarage()
        {
            Assert.That(ServiceVehicles.NameOf(ServiceVehicleKind.WinchGroomer), Is.EqualTo("Winch groomer"));
            Assert.That(ServiceVehicles.All.Count, Is.EqualTo(4));
            Assert.That(ServiceBuildingCatalogue.Get(ServiceBuildingKind.MaintenanceGarage).Vehicles.Count(v => v.Kind == ServiceVehicleKind.WinchGroomer), Is.EqualTo(0));
            Assert.That(ServiceBuildingModels.TriangleBudget(ServiceVehicleKind.WinchGroomer), Is.EqualTo(9000));
        }
    }
}
