using System.Linq;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Demolition
{
    /// <summary>Slopes empty, visitors and cars leave, stay guests move or are refunded, staff move or go (game-play-demolish-move-structures tasks 5.2–5.5).</summary>
    public sealed class RemovalStateTests
    {
        // --- 5.2 slopes ----------------------------------------------------------------------------------------------

        [Test]
        public void SkiersFinish_ThenTheSlopeIsGone()
        {
            var session = LiftDemolitionTests.Busy();
            var slopeId = -1;
            for (var i = 0; i < 20000 && slopeId < 0; i++)
            {
                session.Step();
                foreach (var s in session.SlopeNetwork.Slopes)
                {
                    if (session.Visitors.SkiersOn(s.Id) > 0)
                    {
                        slopeId = s.Id;
                    }
                }
            }

            Assert.GreaterOrEqual(slopeId, 0, "someone skis a slope");
            Assert.AreEqual(DemolitionOutcome.Emptying, session.Demolish(new StructureRef(StructureKind.Slope, slopeId)));
            Assert.IsTrue(session.IsSlopeClosing(slopeId));
            Assert.IsTrue(session.Visitors.IsSlopeClosed(slopeId), "route planning sees it closed");

            var skiers = session.Visitors.SkiersOn(slopeId);
            var steps = 0;
            while (session.SlopeNetwork.FindSlope(slopeId) != null && steps++ < 20000)
            {
                Assert.LessOrEqual(session.Visitors.SkiersOn(slopeId), skiers, "no new skier enters it");
                skiers = session.Visitors.SkiersOn(slopeId);
                session.Step();
            }

            Assert.IsNull(session.SlopeNetwork.FindSlope(slopeId), "the slope is gone once its skiers are off");
            Assert.IsFalse(session.IsSlopeClosing(slopeId));
        }

        // --- 5.3 buildings and lots ----------------------------------------------------------------------------------

        [Test]
        public void RestaurantGuests_StandAtItsFormerEntrance_AndChooseAgain()
        {
            var session = LiftDemolitionTests.Busy();
            var at = new float2(1500f, 600f);
            var bar = session.AddVenue(Mogul.Simulation.Services.FoodAndDrink.VenueCatalogue.All.First().Id, at);
            var guests = session.Visitors.Registry.All.Take(20).ToList();
            foreach (var v in guests)
            {
                v.State = VisitorState.InVenue;
                v.VenueId = bar.Id;
                v.WaitUntil = session.Calendar.GameSeconds + 3600;
            }

            session.Demolish(new StructureRef(StructureKind.Venue, bar.Id));

            Assert.IsNull(session.Venues.Find(bar.Id));
            foreach (var v in guests)
            {
                Assert.AreEqual(VisitorState.Walking, v.State);
                Assert.AreEqual(-1, v.VenueId);
                Assert.AreEqual(at, v.Position);
            }

            Assert.DoesNotThrow(() => DemolitionTestWorld.RunGameSeconds(session, 600));
        }

        [Test]
        public void ParkedCars_MoveToAnotherLotWithRoom()
        {
            var session = Mogul.Tests.Saving.SaveTestWorld.Rich(out _, out _, steps: 5);
            var first = VisitorSaveTests.BuildALot(session);
            var second = VisitorSaveTests.BuildALot(session, new float2(1700f, 300f)); // beside the first: its flattened spot is taken
            Assert.AreNotEqual(first.Id, second.Id);
            var world = session.VisitorWorld;
            var home = world.ParkingLots.First(l => l.Id == first.Id);
            var group = session.Visitors.Spawn(world, VisitorKind.DayVisitor, home, 3, 1, session.Calendar.GameSeconds);
            session.Cars.Park(session.Roads, first, group.Id, 3);

            session.Demolish(first.Structure);

            Assert.IsNull(session.ParkingLots.Find(first.Id));
            Assert.AreEqual(0, session.Cars.ParkedAt(first.Id));
            Assert.AreEqual(second.Id, session.Cars.OfGroup(group.Id).LotId, "the car moved to the other lot");
            Assert.AreEqual(second.Id, group.HomeId, "the group goes back to that lot");
            Assert.DoesNotThrow(() => DemolitionTestWorld.RunGameSeconds(session, 600));
        }

        // --- 5.4 stay guests -----------------------------------------------------------------------------------------

        private static VisitorHome HomeOf(GameSession session, int hotelId) =>
            session.VisitorWorld.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel && h.Id == hotelId);

        [Test]
        public void ReHoused_GuestsStayInTheOtherHotel_AndNothingIsRefunded()
        {
            var session = DemolitionTestWorld.Create();
            var first = DemolitionTestWorld.AddHotel(session, 6, new float2(150f, 150f));
            var other = DemolitionTestWorld.AddHotel(session, 10, new float2(450f, 150f));
            var world = session.VisitorWorld;
            var groups = new[]
            {
                session.Visitors.Spawn(world, VisitorKind.StayGuest, HomeOf(session, first.Id), 4, 7, session.Calendar.GameSeconds),
                session.Visitors.Spawn(world, VisitorKind.StayGuest, HomeOf(session, first.Id), 4, 7, session.Calendar.GameSeconds),
                session.Visitors.Spawn(world, VisitorKind.StayGuest, HomeOf(session, first.Id), 4, 7, session.Calendar.GameSeconds),
            };
            var r = new StructureRef(StructureKind.Hotel, first.Id);
            var quote = session.QuoteDemolition(r);
            Assert.AreEqual(12, quote.GuestsRehoused);
            Assert.AreEqual(0, quote.GuestRefundTaler);
            var before = session.BalanceTaler;

            session.Demolish(r);

            Assert.AreEqual(before + quote.NetTaler, session.BalanceTaler, "no money is refunded");
            foreach (var g in groups)
            {
                Assert.AreEqual(other.Id, g.HomeId);
                Assert.AreEqual(VisitorHomeKind.Hotel, g.HomeKind);
            }

            var today = VisitorSystem.DayOf(session.Calendar.GameSeconds);
            for (var d = today; d < today + 7; d++)
            {
                Assert.LessOrEqual(session.Visitors.GuestsOn(VisitorHomeKind.Hotel, other.Id, d), other.MaxGuests, "no night is overbooked");
            }
        }

        [Test]
        public void ReHousing_NeverOverbooks_AGroupThatDoesNotFitIsRefunded()
        {
            var session = DemolitionTestWorld.Create();
            var first = DemolitionTestWorld.AddHotel(session, 6, new float2(150f, 150f));
            var other = DemolitionTestWorld.AddHotel(session, 3, new float2(450f, 150f)); // 6 beds
            var world = session.VisitorWorld;
            var a = session.Visitors.Spawn(world, VisitorKind.StayGuest, HomeOf(session, first.Id), 4, 3, session.Calendar.GameSeconds);
            var b = session.Visitors.Spawn(world, VisitorKind.StayGuest, HomeOf(session, first.Id), 4, 3, session.Calendar.GameSeconds);
            a.HasArrived = b.HasArrived = true;

            var quote = session.QuoteDemolition(new StructureRef(StructureKind.Hotel, first.Id));

            Assert.AreEqual(4, quote.GuestsRehoused);
            Assert.AreEqual(4, quote.GuestsRefunded);
        }

        [Test]
        public void Refunded_RemainingNights_AreAnAccommodationExpense_AndTheGroupLeaves()
        {
            var session = DemolitionTestWorld.Create();
            var chalet = DemolitionTestWorld.AddHotel(session, 2, new float2(150f, 150f));
            var world = session.VisitorWorld;
            var group = session.Visitors.Spawn(world, VisitorKind.StayGuest, HomeOf(session, chalet.Id), 4, 3, session.Calendar.GameSeconds);
            group.NightlyPriceTaler = 60;
            group.HasArrived = true;
            var r = new StructureRef(StructureKind.Hotel, chalet.Id);
            var quote = session.QuoteDemolition(r);
            Assert.AreEqual(4, quote.GuestsRefunded);
            Assert.AreEqual(720, quote.GuestRefundTaler);
            var before = session.BalanceTaler;

            session.Demolish(r);

            Assert.AreEqual(before + quote.NetTaler - 720, session.BalanceTaler);
            Assert.IsNull(session.Visitors.Registry.FindGroup(group.Id), "the group left the resort");
        }

        // --- 5.5 staff -----------------------------------------------------------------------------------------------

        [Test]
        public void LastGarage_ItsMechanicsAreDismissed()
        {
            var session = DemolitionTestWorld.Create();
            var garage = DemolitionTestWorld.BuildGarage(session);
            Assert.IsNotNull(new HireMechanicCommand(garage.Id).Execute(session));
            Assert.IsNotNull(new HireMechanicCommand(garage.Id).Execute(session));
            var r = new StructureRef(StructureKind.ServiceBuilding, garage.Id);

            var quote = session.QuoteDemolition(r);
            Assert.AreEqual("mechanics", quote.StaffNoun);
            Assert.AreEqual(2, quote.StaffDismissed);
            Assert.AreEqual(0, quote.StaffMoved);

            session.Demolish(r);

            Assert.AreEqual(0, session.Mechanics.Count);
        }

        [Test]
        public void MechanicsMove_ToASecondGarageWithRoom()
        {
            var session = DemolitionTestWorld.Create();
            var garage = DemolitionTestWorld.BuildGarage(session);
            var second = DemolitionTestWorld.BuildGarage(session, DemolitionTestWorld.SecondGarageSpot);
            var hired = new[] { new HireMechanicCommand(garage.Id).Execute(session).Id, new HireMechanicCommand(garage.Id).Execute(session).Id };
            var r = new StructureRef(StructureKind.ServiceBuilding, garage.Id);

            var quote = session.QuoteDemolition(r);
            Assert.AreEqual(2, quote.StaffMoved);
            Assert.AreEqual(0, quote.StaffDismissed);
            var balance = session.BalanceTaler;

            session.Demolish(r);

            Assert.AreEqual(2, session.Mechanics.Count);
            foreach (var id in hired)
            {
                Assert.AreEqual(second.Id, session.Maintenance.State.FindMechanic(id).GarageId, "same mechanic, new base");
            }

            Assert.AreEqual(balance + quote.NetTaler, session.BalanceTaler, "moving charges no new wage");
        }
    }
}
