using System.Linq;
using Mogul.Editor.Buildings;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Services;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Grooming
{
    /// <summary>service-vehicle-models "Winch groomer model" and service-building-catalogue "Vehicle kinds" (task 5.1).</summary>
    public sealed class WinchGroomerModelTests
    {
        private static Mesh GroomerMesh(string level)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ServicePrefabBuilder.ModelPath(ServiceVehicleKind.PisteGroomer));
            Assert.IsNotNull(model, "piste groomer model");
            return model.GetComponentsInChildren<MeshFilter>(true).First(f => f.name.EndsWith(level)).sharedMesh;
        }

        private static int Triangles(Mesh m) => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s)) / 3;

        [Test]
        public void Detailed_StaysWithin3500Triangles_AndHasABoomAboveTheCab()
        {
            var groomer = GroomerMesh("_LOD0");
            var winch = WinchGroomerMesh.Build(groomer, true);

            Assert.That(Triangles(winch), Is.LessThanOrEqualTo(3500));
            Assert.That(Triangles(winch), Is.EqualTo(Triangles(groomer) + WinchGroomerMesh.AddedTriangles(true)));
            Assert.That(winch.bounds.max.y, Is.GreaterThan(groomer.bounds.max.y + 0.3f), "the boom arm reaches up behind the cab");
            Assert.That(winch.bounds.size.x, Is.LessThanOrEqualTo(groomer.bounds.size.x + 0.01f), "keeps the groomer's width");
        }

        [Test]
        public void Simplified_StaysWithin30PercentOfTheBudget()
        {
            var winch = WinchGroomerMesh.Build(GroomerMesh("_LOD1"), false);
            Assert.That(Triangles(winch), Is.LessThanOrEqualTo(3500 * 0.3f));
        }

        [Test]
        public void TheWinchGroomer_IsAFourthVehicleKind_NotParkedAtANewGarage()
        {
            Assert.That(ServiceVehicles.NameOf(ServiceVehicleKind.WinchGroomer), Is.EqualTo("Winch groomer"));
            Assert.That(ServiceVehicles.All.Count, Is.EqualTo(4));
            Assert.That(ServiceBuildingCatalogue.Get(ServiceBuildingKind.MaintenanceGarage).Vehicles.Count(v => v.Kind == ServiceVehicleKind.WinchGroomer), Is.EqualTo(0));
            Assert.That(ServiceBuildingModels.TriangleBudget(ServiceVehicleKind.WinchGroomer), Is.EqualTo(3500));
        }
    }
}
