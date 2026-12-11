using System.Linq;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>lodging-guests "Stay guests in lodging", visitor-arrivals "Arrival in a hostel" (game-play-chalets-guesthouses-hostels 6.1).</summary>
    public sealed class LodgingGuestTests
    {
        private static readonly StructureRef HostelRef = new StructureRef(StructureKind.Lodging, 1);
        private static readonly float2 HostelAt = new float2(1000f, 200f);

        /// <summary>A Medium hostel (lodging id 1, 48 beds, value Tl 35) and a parking lot by the bottom of a one-lift loop.</summary>
        internal static (VisitorSystem, FixedVisitorWorld) HostelWorld(int capacity = 48, double value = 35.0)
        {
            var world = new FixedVisitorWorld
            {
                Network = VisitorTestWorld.Loop(Mogul.Simulation.Economy.ResortValue.PisteColour.Blue,
                    new NetworkPlace(NetworkPlaceKind.Lodging, 1, HostelAt, "Medium hostel 1"), VisitorTestWorld.Lot(1, 1100f, 200f)),
            };
            world.AccommodationList.Add(new VisitorHome(VisitorHomeKind.Lodging, 1, HostelAt, capacity, value, "Medium hostel 1",
                LodgingCatalogue.HostelBudgets));
            world.ParkingLotList.Add(new VisitorHome(VisitorHomeKind.ParkingLot, 1, new float2(1100f, 200f), 150, 0.0, "Lot 1"));
            var system = new VisitorSystem();
            system.SetOpenToPublic(true);
            return (system, world);
        }

        [Test]
        public void TheHome_IsTheLodgingStructure()
        {
            var home = new VisitorHome(VisitorHomeKind.Lodging, 4, float2.zero, 24, 35.0, "Small hostel 4");
            Assert.AreEqual(new StructureRef(StructureKind.Lodging, 4), home.Structure);
            Assert.AreEqual(NetworkPlaceKind.Lodging, home.PlaceKind);
            Assert.AreEqual(VisitorHomeKind.Lodging, VisitorHomeKinds.Of(StructureKind.Lodging));
        }

        [Test]
        public void TheSessionWorld_ListsBuiltLodging_WithCapacityValueAndBudgets()
        {
            var session = Mogul.Tests.Accommodation.OptionTestWorld.Session();
            var hostel = Mogul.Tests.Accommodation.OptionTestWorld.Lodging(session, LodgingType.Hostel, LodgingSize.Small);
            VisitorHome? found = null;
            foreach (var home in session.VisitorWorld.Accommodations)
            {
                if (home.Kind == VisitorHomeKind.Lodging && home.Id == hostel.Id)
                {
                    found = home;
                }
            }

            Assert.IsTrue(found.HasValue, "the hostel is a stay-guest home");
            Assert.AreEqual(24, found.Value.Capacity);
            Assert.AreEqual(35.0, found.Value.NightlyValue, 1e-9);
            Assert.AreEqual(LodgingCatalogue.HostelBudgets, found.Value.Budgets);
            Assert.AreEqual(hostel, found.Value.Structure);
            Assert.GreaterOrEqual(session.VisitorWorld.Network.Place(NetworkPlaceKind.Lodging, hostel.Id), 0, "a place in the network");
        }

        [Test]
        public void AWeekInAHostel_Pays840_AsAccommodationIncome_AndTakesThreeBeds()
        {
            var (system, world) = HostelWorld(24);
            system.Prices.SetPrice(HostelRef, 40);
            var day = VisitorSim.DayOf(2027, 1, 12);
            var now = VisitorSystem.At(day, 12.0);
            system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 3, 7, now);
            Assert.AreEqual(840, system.Income.AccommodationToday);
            Assert.AreEqual(840, system.Income.ByAccommodationToday[HostelRef]);
            Assert.AreEqual(21, system.FreeBeds(world.AccommodationList[0], day, 7), "3 fewer free beds for those nights");
            Assert.AreEqual(3, system.GuestsOn(VisitorHomeKind.Lodging, 1, day + 6));
            Assert.AreEqual(24, system.FreeBeds(world.AccommodationList[0], day + 7, 1), "free again after the stay");
        }

        [Test]
        public void TheGenerator_BooksGroupsIntoTheHostel()
        {
            var (system, world) = HostelWorld();
            world.ParkingLotList.Clear(); // day visitors still come by car (game-play-main-road-cars); only stays count here
            var day = VisitorSim.DayOf(2027, 1, 12);
            system.Step(world, VisitorSystem.At(day, 5.9), VisitorSystem.At(day, 6.1));
            var stays = system.Registry.Groups.Where(g => g.Kind == VisitorKind.StayGuest).ToList();
            Assert.Greater(stays.Count, 0, "groups book the hostel");
            foreach (var group in stays)
            {
                Assert.AreEqual(VisitorHomeKind.Lodging, group.HomeKind);
                Assert.AreEqual(1, group.HomeId);
                Assert.AreEqual(35, group.NightlyPriceTaler);
            }
        }

        [Test]
        public void RefusalsAtAHostel_RaiseThePriceWarning()
        {
            var (system, world) = HostelWorld(200);
            system.Prices.SetPrice(HostelRef, 300);
            world.ParkingLotList.Clear();
            Notification warning = null;
            system.Raised += n => warning ??= n;
            var day = VisitorSim.DayOf(2027, 1, 12);
            system.Step(world, VisitorSystem.At(day, 5.9), VisitorSystem.At(day, 6.1));
            Assert.AreEqual(0, system.Registry.Groups.Count(g => g.Kind == VisitorKind.StayGuest), "no stay guest books");
            Assert.GreaterOrEqual(system.Refusals.CountOn(HostelRef, day, 7), 3);
            Assert.IsNotNull(warning, "the price Warning");
            StringAssert.Contains("Medium hostel 1", warning.Title);
        }
    }
}
