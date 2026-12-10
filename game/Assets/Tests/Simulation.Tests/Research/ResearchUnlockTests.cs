using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Research;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Research
{
    /// <summary>Build availability from the start set and the invented nodes (game-research-tree task 2.2).</summary>
    public sealed class ResearchUnlockTests
    {
        [Test]
        public void NewGame_OnlyTheStartSetIsAvailable()
        {
            var r = new ResearchSystem();
            Assert.IsTrue(r.IsUnlocked(TowLiftCatalogue.ButtonId));
            Assert.IsTrue(r.IsUnlocked(ChairLiftCatalogue.DoubleId));
            Assert.IsTrue(r.IsUnlocked(TowLiftCatalogue.TBarId), "the T-bar is a start lift (game-play-tbar-start-lift)");
            foreach (var id in new[]
                     {
                         ChairLiftCatalogue.TripleId, ChairLiftCatalogue.QuadId,
                         DetachableLiftCatalogue.QuadId, DetachableLiftCatalogue.SixId, DetachableLiftCatalogue.EightId,
                         Mogul.Simulation.Lifts.Gondola.GondolaLiftCatalogue.Gondola8Id, Mogul.Simulation.Lifts.Gondola.GondolaLiftCatalogue.Gondola10Id,
                         Mogul.Simulation.Lifts.CableCar.CableCarCatalogue.CableCar80Id, Mogul.Simulation.Lifts.CableCar.CableCarCatalogue.CableCar100Id,
                         Mogul.Simulation.Lifts.CableCar.CableCarCatalogue.CableCar150Id,
                     })
            {
                Assert.IsFalse(r.IsUnlocked(id), id);
            }

            foreach (var hotel in HotelCatalogue.All)
            {
                Assert.IsFalse(r.IsUnlocked(hotel.Id), hotel.Id);
            }

            foreach (var item in ResearchItems.CatalogueIds())
            {
                Assert.AreEqual(System.Linq.Enumerable.Contains(ResearchCatalogue.Tree.StartSet, item), r.IsUnlocked(item), item);
            }
        }

        [Test]
        public void InventingHotels_UnlocksTheThreeRegularHotelsOnly()
        {
            var r = new ResearchSystem();
            Assert.IsTrue(r.Invent("research.hospitality.hotels"));
            foreach (var hotel in HotelCatalogue.All)
            {
                Assert.AreEqual(hotel.Variant == HotelVariant.Regular, r.IsUnlocked(hotel.Id), hotel.Id);
            }

            Assert.IsFalse(r.IsUnlocked(ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Luxurious)));
        }

        [Test]
        public void LuxuriousApartment_InANewGame_IsRefusedAsLocked_RegularIsBuilt()
        {
            var session = MaintenanceTestWorld.Session();
            var lux = new BuildApartmentCommand(ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Luxurious), new float2(600f, 150f), 0f).Execute(session);
            Assert.IsFalse(lux.Built);
            Assert.AreEqual(AffordabilityKind.Locked, lux.Affordability.Kind);
            Assert.IsTrue(new BuildApartmentCommand(ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular), new float2(600f, 150f), 0f).Execute(session).Built);
        }

        [Test]
        public void DebugInventAll_UnlocksEveryCatalogueItem_AndNoPlannedNode()
        {
            var session = MaintenanceTestWorld.Session();
            Assert.Greater(session.DebugInventAll(), 0);
            foreach (var item in ResearchItems.CatalogueIds())
            {
                Assert.IsTrue(session.IsUnlocked(item), item);
            }

            Assert.IsTrue(session.Research.IsInvented("research.lifts.gondola"), "a real node since game-play-tbar-start-lift");
            Assert.IsFalse(session.Research.IsInvented("research.snow.grooming-basics"), "planned nodes are never invented");
        }
    }
}
