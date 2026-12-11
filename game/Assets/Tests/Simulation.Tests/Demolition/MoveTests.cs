using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Services;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Demolition
{
    /// <summary>Moving a building: price, rules and kept state (game-play-demolish-move-structures task 6.1).</summary>
    public sealed class MoveTests
    {
        [Test]
        public void MoveAHotel_CostsAQuarterOfItsBuildValue_PlusClearing()
        {
            var session = DemolitionTestWorld.Create();
            var hotel = DemolitionTestWorld.AddHotel(session);
            var r = new StructureRef(StructureKind.Hotel, hotel.Id);
            session.BuildValues.Record(r, 4_000_000);

            var quote = session.QuoteMove(r, new float2(400f, 400f), 0f);

            Assert.IsTrue(quote.IsValid);
            Assert.AreEqual(1_000_000, quote.Price.PartTaler(QuotePartKind.Move));
            Assert.AreEqual(1_000_000 + quote.Price.PartTaler(QuotePartKind.Clearing), quote.Price.TotalTaler);
        }

        [Test]
        public void TheClearingAtTheNewSpot_IsAddedToTheMovePrice()
        {
            var cover = new MapCover();
            var spot = new float2(300f, 200f);
            cover.Trees.Add(new TreePlacement { Position = spot + new float2(1f, 1f), Scale = 1f });
            cover.Trees.Add(new TreePlacement { Position = spot + new float2(-2f, 1f), Scale = 1f });
            var session = GameSession.FromMap(ServiceBuildingPlacementTests.Field((x, z) => 1200f), cover);
            session.InPlayArea = _ => true;
            session.BalanceTaler = 50_000_000;
            var garage = DemolitionTestWorld.BuildGarage(session);
            var r = new StructureRef(StructureKind.ServiceBuilding, garage.Id);

            var quote = session.QuoteMove(r, spot, 0f);

            Assert.IsTrue(quote.IsValid, quote.Issue);
            Assert.AreEqual(2, quote.Trees.Length);
            Assert.AreEqual(2 * session.Prices.PerTreeTaler, quote.Price.PartTaler(QuotePartKind.Clearing));
            Assert.AreEqual(ResaleValue.MovePrice(session.BuildValueOf(r)), quote.Price.PartTaler(QuotePartKind.Move));

            var before = session.BalanceTaler;
            Assert.IsTrue(session.Move(r, spot, 0f, quote.Price).IsOk);
            Assert.AreEqual(before - quote.Price.TotalTaler, session.BalanceTaler, "confirming charges exactly the shown price");
            Assert.IsTrue(System.Linq.Enumerable.Contains(session.RemovedTrees, quote.Trees[0]), "the trees are cleared");
        }

        [Test]
        public void OverlappingItsOldSpot_IsValid()
        {
            var session = DemolitionTestWorld.Create();
            var garage = DemolitionTestWorld.BuildGarage(session);

            var quote = session.QuoteMove(new StructureRef(StructureKind.ServiceBuilding, garage.Id), garage.Centre + new float2(5f, 0f), garage.YawDegrees);

            Assert.IsTrue(quote.IsValid, quote.Issue);
            Assert.AreEqual(1, session.ServiceBuildings.All.Count, "the preview changed nothing");
            Assert.AreEqual(DemolitionTestWorld.GarageSpot, session.ServiceBuildings.Find(garage.Id).Centre);
        }

        [Test]
        public void OntoAnotherBuilding_IsInvalid_WithTheBuildToolsReason()
        {
            var session = DemolitionTestWorld.Create();
            var garage = DemolitionTestWorld.BuildGarage(session);
            var other = DemolitionTestWorld.BuildGarage(session, DemolitionTestWorld.SecondGarageSpot);

            var quote = session.QuoteMove(new StructureRef(StructureKind.ServiceBuilding, garage.Id), other.Centre, 0f);

            Assert.IsFalse(quote.IsValid);
            Assert.AreEqual(session.CheckServiceBuilding(garage.Design, other.Centre, 0f).Issue.ToString(), quote.Issue);
            Assert.IsFalse(session.Move(new StructureRef(StructureKind.ServiceBuilding, garage.Id), other.Centre, 0f).IsOk);
        }

        [Test]
        public void GuestsStay_WithTheirPrice_AndTheBuildDateIsKept()
        {
            var session = DemolitionTestWorld.Create();
            var hotel = DemolitionTestWorld.AddHotel(session, 20);
            var r = new StructureRef(StructureKind.Hotel, hotel.Id);
            session.SetNightlyPrice(r, 90);
            var world = session.VisitorWorld;
            var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel && h.Id == hotel.Id);
            for (var i = 0; i < 6; i++)
            {
                session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 5, 7, session.Calendar.GameSeconds);
            }

            var built = session.BuildDates.Of(r);
            var value = session.BuildValueOf(r);
            var today = VisitorSystem.DayOf(session.Calendar.GameSeconds);

            Assert.IsTrue(session.Move(r, new float2(400f, 400f), 0f).IsOk);

            Assert.AreEqual(new float2(400f, 400f), session.Hotels.Find(hotel.Id).Position);
            Assert.AreEqual(30, session.Visitors.GuestsOn(VisitorHomeKind.Hotel, hotel.Id, today));
            Assert.AreEqual(90, session.Visitors.Prices.PriceOf(r, 0.0), "the nightly price is kept");
            Assert.AreEqual(built, session.BuildDates.Of(r));
            Assert.AreEqual(value, session.BuildValueOf(r));
        }


        [Test]
        public void OnASlope_IsInvalid_WithTheSameReasonAsBuildingThere()
        {
            var session = DemolitionTestWorld.Hill();
            var lift = DemolitionTestWorld.BuildTBar(session);
            var slope = DemolitionTestWorld.BuildSlopeBeside(session, lift.Id);
            var garden = new Mogul.Simulation.Services.SkiSchool.BuildSkiGardenCommand(new float2(800f, 400f), 0f).Execute(session);
            Assert.IsTrue(garden.Built, garden.Placement.Issue.ToString());
            var onSlope = slope.Profile.Points[slope.Profile.Points.Length / 2];

            var quote = session.QuoteMove(new StructureRef(StructureKind.SkiGarden, garden.Garden.Id), onSlope, 0f);

            Assert.IsFalse(quote.IsValid);
            Assert.AreEqual(session.CheckSkiGarden(onSlope, 0f).Issue.ToString(), quote.Issue, "the build tool's own reason");
        }
        [Test]
        public void GarageVehicles_MoveWithTheGarage()
        {
            var session = DemolitionTestWorld.Create();
            var garage = DemolitionTestWorld.BuildGarage(session);
            Assert.IsNotNull(new HireMechanicCommand(garage.Id).Execute(session));
            var vehicles = garage.Vehicles.Count;
            var moved = 0;
            session.StructureMoved += _ => moved++;

            Assert.IsTrue(session.Move(new StructureRef(StructureKind.ServiceBuilding, garage.Id), new float2(200f, 200f), 90f).IsOk);

            var same = session.ServiceBuildings.Find(garage.Id);
            Assert.AreSame(garage, same, "the same entry, id and state");
            Assert.AreEqual(new float2(200f, 200f), same.Centre);
            Assert.AreEqual(90f, same.YawDegrees);
            Assert.AreEqual(vehicles, same.Vehicles.Count, "its vehicles stay with it");
            Assert.AreEqual(1, session.Mechanics.Count);
            Assert.AreEqual(1, moved);
            Assert.IsTrue(session.CheckServiceBuilding(garage.Design, DemolitionTestWorld.GarageSpot, 0f).IsValid, "the old spot is free");
        }
    }
}
