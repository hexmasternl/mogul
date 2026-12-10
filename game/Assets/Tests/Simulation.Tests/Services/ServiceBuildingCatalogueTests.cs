using System.Linq;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Services;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services
{
    /// <summary>The service-building-catalogue spec (game-play-build-service-buildings task 1.1).</summary>
    public sealed class ServiceBuildingCatalogueTests
    {
        [Test]
        public void FullCatalogue_InOrder()
        {
            CollectionAssert.AreEqual(new[] { "Maintenance garage", "Rescue station", "Medical centre" },
                ServiceBuildingCatalogue.All.Select(d => d.Name).ToArray());
            CollectionAssert.AreEqual(new[] { ServiceBuildingKind.MaintenanceGarage, ServiceBuildingKind.RescueStation, ServiceBuildingKind.MedicalCentre },
                ServiceBuildingCatalogue.All.Select(d => d.Kind).ToArray());
        }

        [Test]
        public void StableIdentifiers_ArePinned()
        {
            CollectionAssert.AreEqual(new[] { "service.maintenance-garage", "service.rescue-station", "service.medical-centre" },
                ServiceBuildingCatalogue.All.Select(d => d.Id).ToArray());
            foreach (var d in ServiceBuildingCatalogue.All)
            {
                Assert.AreEqual(d, ServiceBuildingCatalogue.Get(d.Id));
                Assert.AreEqual(d, ServiceBuildingCatalogue.Get(d.Kind));
            }

            Assert.IsFalse(ServiceBuildingCatalogue.TryGet("service.hospital", out _));
            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => ServiceBuildingCatalogue.Get("nope"));
        }

        [Test]
        public void Footprints_PerBuilding()
        {
            Assert.AreEqual(new float2(16f, 26f), ServiceBuildingCatalogue.Get(ServiceBuildingKind.MaintenanceGarage).FootprintM);
            Assert.AreEqual(new float2(12f, 16f), ServiceBuildingCatalogue.Get(ServiceBuildingKind.RescueStation).FootprintM);
            Assert.AreEqual(new float2(20f, 16f), ServiceBuildingCatalogue.Get(ServiceBuildingKind.MedicalCentre).FootprintM);
        }

        [Test]
        public void AllowedRegions_MedicalCentreValleyOnly()
        {
            Assert.IsFalse(ServiceBuildingCatalogue.Get(ServiceBuildingKind.MaintenanceGarage).ValleyOnly);
            Assert.IsFalse(ServiceBuildingCatalogue.Get(ServiceBuildingKind.RescueStation).ValleyOnly);
            Assert.IsTrue(ServiceBuildingCatalogue.Get(ServiceBuildingKind.MedicalCentre).ValleyOnly);
        }

        [Test]
        public void VehiclesPerBuilding()
        {
            CollectionAssert.AreEqual(new[] { ServiceVehicleKind.PisteGroomer, ServiceVehicleKind.PisteGroomer },
                ServiceBuildingCatalogue.Get(ServiceBuildingKind.MaintenanceGarage).Vehicles.Select(v => v.Kind).ToArray());
            CollectionAssert.AreEquivalent(new[] { ServiceVehicleKind.Snowmobile, ServiceVehicleKind.SnowmobileWithRescueSled },
                ServiceBuildingCatalogue.Get(ServiceBuildingKind.RescueStation).Vehicles.Select(v => v.Kind).ToArray());
            Assert.AreEqual(0, ServiceBuildingCatalogue.Get(ServiceBuildingKind.MedicalCentre).Vehicles.Count);
        }

        [Test]
        public void ParkingSpots_LieInsideTheFootprint_AndDoNotOverlap()
        {
            foreach (var design in ServiceBuildingCatalogue.All)
            {
                var half = design.FootprintM * 0.5f;
                var boxes = design.Vehicles.Select(Box).ToArray();
                for (var i = 0; i < boxes.Length; i++)
                {
                    boxes[i].Bounds(out var min, out var max);
                    Assert.That(min.x >= -half.x - 1e-4f && min.y >= -half.y - 1e-4f && max.x <= half.x + 1e-4f && max.y <= half.y + 1e-4f,
                        $"{design.Id} vehicle {i} ({min} … {max}) leaves the footprint ±{half}");
                    for (var j = i + 1; j < boxes.Length; j++)
                    {
                        Assert.IsFalse(boxes[i].Overlaps(boxes[j]), $"{design.Id}: vehicles {i} and {j} overlap");
                    }
                }
            }
        }

        [Test]
        public void ParkingSpots_StandOnTheForecourt_InFront()
        {
            foreach (var design in ServiceBuildingCatalogue.All)
            {
                foreach (var spot in design.Vehicles)
                {
                    Assert.Greater(spot.Position.y, 0f, $"{design.Id}: vehicles stand in the front half, on the forecourt");
                }
            }
        }

        [Test]
        public void VehicleKinds_HaveNamesAndDistinctStableIds()
        {
            CollectionAssert.AreEqual(new[] { "Piste groomer", "Winch groomer", "Snowmobile", "Snowmobile with rescue sled" },
                ServiceVehicles.All.Select(ServiceVehicles.NameOf).ToArray());
            CollectionAssert.AreEqual(new[] { "vehicle.piste-groomer", "vehicle.winch-groomer", "vehicle.snowmobile", "vehicle.snowmobile-rescue-sled" },
                ServiceVehicles.All.Select(ServiceVehicles.IdOf).ToArray());
            foreach (var kind in ServiceVehicles.All)
            {
                Assert.AreEqual(kind, ServiceVehicles.Parse(ServiceVehicles.IdOf(kind)));
            }

            Assert.IsFalse(ServiceVehicles.TryParse("vehicle.tractor", out _));
        }

        /// <summary>The vehicle's largest box in the building frame; a yaw of 0 runs its length along +Z.</summary>
        private static BuildingFootprint Box(ParkingSpot spot) =>
            new BuildingFootprint(spot.Position, spot.YawDegrees, ServiceVehicles.SizeOf(spot.Kind));
    }
}
