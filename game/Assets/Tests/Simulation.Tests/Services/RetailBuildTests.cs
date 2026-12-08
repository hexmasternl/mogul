using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services
{
    /// <summary>Retail prices, running costs, placement and building (game-play-ski-rental-and-shop tasks 1.2–1.4).</summary>
    public sealed class RetailBuildTests
    {
        private static readonly float2 At = new float2(150f, 150f);

        private static GameSession Flat() => BuildServiceBuildingCommandTests.Session();

        private static GameSession WithTree(float2 tree)
        {
            var field = ServiceBuildingPlacementTests.Field((x, z) => 1200f);
            var cover = new MapCover();
            cover.Trees.Add(new TreePlacement { Position = tree, Scale = 1f });
            return GameSession.FromMap(field, cover);
        }

        private static BuildRetailResult Build(GameSession session, string id, float2? at = null, float yaw = 0f) =>
            new BuildRetailCommand(id, at ?? At, yaw).Execute(session);

        // 1.2 prices and running costs

        [Test]
        public void EveryRetailDesign_IsPriced_VillageCostsMore()
        {
            foreach (var d in RetailCatalogue.All)
            {
                Assert.IsTrue(DefaultPrices.List.TryGetBuilding(d.Id, out var p), d.Id);
                Assert.Greater(p.BuildTaler, 0, d.Id);
                Assert.Greater(p.RunningPerHourTaler, 0, d.Id);
            }

            var prices = DefaultPrices.List;
            Assert.Greater(prices.Building(RetailCatalogue.SkiRentalId).BuildTaler, prices.Building(RetailCatalogue.SlopeSideRentalId).BuildTaler);
            Assert.Greater(prices.Building(RetailCatalogue.SkiRentalId).RunningPerHourTaler,
                prices.Building(RetailCatalogue.SlopeSideRentalId).RunningPerHourTaler);
            Assert.Greater(prices.Building(RetailCatalogue.SportsShopId).BuildTaler, prices.Building(RetailCatalogue.SlopeSideShopId).BuildTaler);
            Assert.Greater(prices.Building(RetailCatalogue.SportsShopId).RunningPerHourTaler,
                prices.Building(RetailCatalogue.SlopeSideShopId).RunningPerHourTaler);
        }

        [Test]
        public void ProvisionalPrices()
        {
            var prices = DefaultPrices.List;
            Assert.AreEqual(250_000, prices.Building(RetailCatalogue.SkiRentalId).BuildTaler);
            Assert.AreEqual(20, prices.Building(RetailCatalogue.SkiRentalId).RunningPerHourTaler);
            Assert.AreEqual(150_000, prices.Building(RetailCatalogue.SlopeSideRentalId).BuildTaler);
            Assert.AreEqual(14, prices.Building(RetailCatalogue.SlopeSideRentalId).RunningPerHourTaler);
            Assert.AreEqual(180_000, prices.Building(RetailCatalogue.SportsShopId).BuildTaler);
            Assert.AreEqual(15, prices.Building(RetailCatalogue.SportsShopId).RunningPerHourTaler);
            Assert.AreEqual(90_000, prices.Building(RetailCatalogue.SlopeSideShopId).BuildTaler);
            Assert.AreEqual(10, prices.Building(RetailCatalogue.SlopeSideShopId).RunningPerHourTaler);
        }

        [Test]
        public void SportsShop_StandingOneGameHour_BooksTl15()
        {
            var session = Flat();
            var before = session.RunningCostPerHourTaler();
            var shop = Build(session, RetailCatalogue.SportsShopId).Building;
            Assert.IsNotNull(shop);
            Assert.AreEqual(before + 15.0, session.RunningCostPerHourTaler(), 1e-9);
            Assert.AreEqual(15.0, session.RunningCostPerHourTaler(new StructureRef(StructureKind.Retail, shop.Id)), 1e-9);

            Assert.AreEqual(0.0, before, 1e-9, "nothing else costs money on this map");

            session.Step();
            while (session.Calendar.GameSeconds % 3600 != 0)
            {
                session.Step(); // reach the next whole game hour
            }

            var afterFirst = session.BalanceTaler;
            var hourStart = session.Calendar.GameSeconds;
            while (session.Calendar.GameSeconds - hourStart < 3600)
            {
                session.Step();
            }

            Assert.AreEqual(afterFirst - 15, session.BalanceTaler, "one full hour's booking");
        }

        // 1.3 placement

        [Test]
        public void SlopeSideRental_OnTheMountain_IsValid_ButTheSkiRentalIsNot()
        {
            var session = Flat();
            session.Regions = ServiceBuildingPlacementTests.AllMountain;
            Assert.IsTrue(session.CheckRetail(RetailCatalogue.Get(RetailCatalogue.SlopeSideRentalId), At, 0f).IsValid);
            Assert.AreEqual(ServicePlacementIssue.OutsideValley,
                session.CheckRetail(RetailCatalogue.Get(RetailCatalogue.SkiRentalId), At, 0f).Issue);
        }

        [Test]
        public void Shop_InTheValley_IsValid()
        {
            var session = Flat();
            session.Regions = ServiceBuildingPlacementTests.AllValley;
            Assert.IsTrue(session.CheckRetail(RetailCatalogue.Get(RetailCatalogue.SportsShopId), At, 0f).IsValid);
        }

        [Test]
        public void TooSteep_IsRefused()
        {
            var session = BuildServiceBuildingCommandTests.Session(12f);
            var r = session.CheckRetail(RetailCatalogue.Get(RetailCatalogue.SlopeSideShopId), At, 0f);
            Assert.IsFalse(r.IsValid);
            Assert.AreEqual(ServicePlacementIssue.TooSteep, r.Issue);
        }

        [Test]
        public void ShopOnARental_AndApartmentOnAShop_AreRefused_SideBySideIsValid()
        {
            var session = Flat();
            Assert.IsTrue(Build(session, RetailCatalogue.SkiRentalId).Built);
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken,
                session.CheckRetail(RetailCatalogue.Get(RetailCatalogue.SportsShopId), At + new float2(4f, 0f), 0f).Issue);
            Assert.IsTrue(session.CheckRetail(RetailCatalogue.Get(RetailCatalogue.SportsShopId), At + new float2(16f, 0f), 0f).IsValid,
                "side by side: the rental's east edge is at +8, the shop's west edge at +9");

            var shop = Build(session, RetailCatalogue.SportsShopId, At + new float2(0f, 60f)).Building;
            Assert.IsNotNull(shop);
            var apartment = ApartmentCatalogue.Get(ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular));
            Assert.IsFalse(session.CheckApartment(apartment, shop.Centre, 0f).IsValid);
        }

        [Test]
        public void FloorHeight_IsTheHighestPointUnderTheFootprint()
        {
            var session = BuildServiceBuildingCommandTests.Session(3f);
            var shop = Build(session, RetailCatalogue.SlopeSideShopId).Building;
            Assert.IsNotNull(shop);
            var top = 1200f + (At.y + 3f) * math.tan(math.radians(3f));
            Assert.AreEqual(top, shop.FloorAltitude, 0.05f);
        }

        [Test]
        public void TreesUnderTheFootprint_AreMarkedAndRemoved()
        {
            var session = WithTree(At + new float2(1f, 1f));
            var placement = session.CheckRetail(RetailCatalogue.Get(RetailCatalogue.SlopeSideShopId), At, 0f);
            Assert.IsTrue(placement.IsValid);
            Assert.AreEqual(1, placement.Trees.Length);
            int[] cleared = null;
            session.TreesCleared += t => cleared = t;
            Assert.IsTrue(Build(session, RetailCatalogue.SlopeSideShopId).Built);
            CollectionAssert.AreEqual(placement.Trees, cleared);
        }

        [Test]
        public void SamePlacement_GivesTheSameResult()
        {
            var a = Flat().CheckRetail(RetailCatalogue.Get(RetailCatalogue.SkiRentalId), At, 33f);
            var b = Flat().CheckRetail(RetailCatalogue.Get(RetailCatalogue.SkiRentalId), At, 33f);
            Assert.AreEqual(a.Issue, b.Issue);
            Assert.AreEqual(a.FloorAltitude, b.FloorAltitude);
            CollectionAssert.AreEqual(a.Outline, b.Outline);
        }

        // 1.4 building

        [Test]
        public void SkiRental_WithEnoughMoney_IsChargedAndRegistered()
        {
            var session = Flat();
            var before = session.BalanceTaler;
            var result = Build(session, RetailCatalogue.SkiRentalId, null, 30f);
            Assert.IsTrue(result.Built, result.Placement.Issue + " " + result.Affordability.Kind);
            Assert.AreEqual(before - 250_000, session.BalanceTaler);
            Assert.AreEqual(1, session.Retail.Count);
            var b = session.Retail.All[0];
            Assert.AreEqual(RetailCatalogue.SkiRentalId, b.DesignId);
            Assert.AreEqual(At, b.Centre);
            Assert.AreEqual(30f, b.YawDegrees);
            Assert.AreEqual(1200f, b.FloorAltitude, 1e-3f);
            Assert.IsTrue(session.BuildingFootprints().Contains(b.Footprint));
        }

        [Test]
        public void Unaffordable_ChangesNothing()
        {
            var session = Flat();
            session.BalanceTaler = 100_000;
            var result = Build(session, RetailCatalogue.SkiRentalId);
            Assert.IsFalse(result.Built);
            Assert.AreNotEqual(AffordabilityKind.Ok, result.Affordability.Kind);
            Assert.AreEqual(100_000, session.BalanceTaler);
            Assert.AreEqual(0, session.Retail.Count);
        }

        [Test]
        public void InvalidSpot_ChangesNothing()
        {
            var session = BuildServiceBuildingCommandTests.Session(12f);
            var before = session.BalanceTaler;
            Assert.IsFalse(Build(session, RetailCatalogue.SkiRentalId).Built);
            Assert.AreEqual(before, session.BalanceTaler);
            Assert.AreEqual(0, session.Retail.Count);
        }
    }
}
