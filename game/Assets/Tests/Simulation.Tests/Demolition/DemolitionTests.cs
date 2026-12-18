using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Demolition
{
    /// <summary>The demolition quote and flow, removal from every registry and the ground left behind (game-play-demolish-move-structures tasks 3.1–3.3).</summary>
    public sealed class DemolitionTests
    {
        private const long Month = 30L * 24 * 3600;

        // --- 3.1 quote and confirm --------------------------------------------------------------------------------

        [Test]
        public void LiftAmounts_RefundFollowsValueAgeAndCondition_AndTheFeeIsFivePercent()
        {
            var session = DemolitionTestWorld.Hill();
            var lift = DemolitionTestWorld.BuildTBar(session);
            var r = new StructureRef(StructureKind.Lift, lift.Id);
            session.BuildValues.Record(r, 600_000);
            session.BuildDates.Record(r, session.Calendar.GameSeconds - 8 * Month);
            var condition = session.Maintenance.ConditionOf(lift.Id).Percent / 100.0;

            var quote = session.QuoteDemolition(r);

            Assert.IsTrue(quote.Exists);
            Assert.AreEqual(ResaleValue.Refund(600_000, 8 * Month, condition), quote.RefundTaler);
            Assert.AreEqual(30_000, quote.FeeTaler);
            Assert.AreEqual(quote.RefundTaler - 30_000, quote.NetTaler);
            if (condition >= 0.999)
            {
                Assert.AreEqual(300_000, quote.RefundTaler, "50 % of Tl 600,000 at full condition");
            }
        }

        [Test]
        public void Income_ConfirmBooksTheNetAtOnce()
        {
            var session = DemolitionTestWorld.Create();
            var hotel = DemolitionTestWorld.AddHotel(session); // venues have no price-list line yet, so a hotel has a value to refund
            var r = new StructureRef(StructureKind.Hotel, hotel.Id);
            session.BalanceTaler = 1_000_000;
            var quote = session.QuoteDemolition(r);
            Assert.Greater(quote.NetTaler, 0);

            Assert.AreEqual(DemolitionOutcome.Removed, session.Demolish(r));

            Assert.AreEqual(1_000_000 + quote.NetTaler, session.BalanceTaler);
            Assert.IsNull(session.Hotels.Find(hotel.Id));
        }

        [Test]
        public void CannotPayTheFee_ConfirmIsBlocked_AndNothingChanges()
        {
            var session = DemolitionTestWorld.Hill();
            var lift = DemolitionTestWorld.BuildTBar(session);
            var r = new StructureRef(StructureKind.Lift, lift.Id);
            session.BuildValues.Record(r, 10_000);
            session.BuildDates.Record(r, session.Calendar.GameSeconds - 6 * ResaleValue.GameYearSeconds);
            session.BalanceTaler = 3_000;

            var quote = session.QuoteDemolition(r);

            Assert.Less(quote.NetTaler, -3_000);
            Assert.IsFalse(quote.CanConfirm(session.BalanceTaler));
            Assert.AreEqual("Not enough money: " + DemolitionQuote.Taler(-quote.NetTaler) + " needed.", quote.BlockedText(session.BalanceTaler));
            Assert.AreEqual(DemolitionOutcome.NotEnoughMoney, session.Demolish(r));
            Assert.AreEqual(3_000, session.BalanceTaler);
            Assert.IsNotNull(session.Lifts.Find(lift.Id));
        }

        [Test]
        public void NoFeeForABuilding_AndASlopeRefundsNothing()
        {
            var session = DemolitionTestWorld.Hill();
            var lift = DemolitionTestWorld.BuildTBar(session);
            var slope = DemolitionTestWorld.BuildSlopeBeside(session, lift.Id);
            var bar = DemolitionTestWorld.AddBar(session);

            var barQuote = session.QuoteDemolition(new StructureRef(StructureKind.Venue, bar.Id));
            var slopeQuote = session.QuoteDemolition(new StructureRef(StructureKind.Slope, slope.Id));

            Assert.AreEqual(0, barQuote.FeeTaler);
            Assert.AreEqual(0, slopeQuote.RefundTaler);
            Assert.AreEqual(0, slopeQuote.FeeTaler);
            Assert.AreEqual(0, slopeQuote.NetTaler);
        }

        [Test]
        public void AnUnknownStructure_CannotBeDemolished()
        {
            var session = DemolitionTestWorld.Create();
            var quote = session.QuoteDemolition(new StructureRef(StructureKind.Hotel, 99));
            Assert.IsFalse(quote.Exists);
            Assert.AreEqual(DemolitionOutcome.Unknown, session.Demolish(new StructureRef(StructureKind.Hotel, 99)));
        }

        // --- 3.2 removal everywhere --------------------------------------------------------------------------------

        [Test]
        public void RunningCostStops_WhenAHotelIsDemolished()
        {
            var session = DemolitionTestWorld.Create();
            var hotel = DemolitionTestWorld.AddHotel(session); // venues have no running cost line yet
            var r = new StructureRef(StructureKind.Hotel, hotel.Id);
            Assert.Greater(session.RunningCostPerHourTaler(r), 0.0);

            session.Demolish(r);

            Assert.AreEqual(0.0, session.RunningCostPerHourTaler(r));
            var before = session.BalanceTaler;
            DemolitionTestWorld.RunGameSeconds(session, 3600);
            Assert.AreEqual(before, session.BalanceTaler, "nothing else runs in this world, so the next hour books nothing");
        }

        [Test]
        public void OneOfEachKind_IsDemolished_AndADayRunsWithoutADanglingId()
        {
            var flat = DemolitionTestWorld.Create();
            var removed = new System.Collections.Generic.List<StructureRef>();
            flat.StructureRemoved += removed.Add;
            var apartment = new BuildApartmentCommand(ApartmentCatalogue.All.First().Id, new float2(100f, 100f), 0f).Execute(flat);
            Assert.IsTrue(apartment.Built, apartment.Placement.Issue.ToString());
            var hotel = DemolitionTestWorld.AddHotel(flat);
            var bar = DemolitionTestWorld.AddBar(flat);
            var garage = DemolitionTestWorld.BuildGarage(flat);
            var retail = new BuildRetailCommand(RetailCatalogue.All.First().Id, new float2(100f, 500f), 0f).Execute(flat);
            Assert.IsTrue(retail.Built, retail.Placement.Issue.ToString());
            var amenity = new BuildAmenityCommand(AmenityCatalogue.All.First().Id, new float2(500f, 100f), 0f).Execute(flat);
            Assert.IsTrue(amenity.Built, amenity.Placement.Issue.ToString());
            var garden = new BuildSkiGardenCommand(new float2(500f, 500f), 0f).Execute(flat); // a school needs a ski garden first
            Assert.IsTrue(garden.Built, garden.Placement.Issue.ToString());
            var school = new BuildSkiSchoolCommand(new float2(300f, 500f), 0f).Execute(flat);
            Assert.IsTrue(school.Built, school.Placement.Issue.ToString());
            var lot = DemolitionTestWorld.BuildParkingLot(flat);

            var refs = new[]
            {
                new StructureRef(StructureKind.Apartment, apartment.Apartment.Id), new StructureRef(StructureKind.Hotel, hotel.Id),
                new StructureRef(StructureKind.Venue, bar.Id), new StructureRef(StructureKind.ServiceBuilding, garage.Id),
                new StructureRef(StructureKind.Retail, retail.Building.Id), new StructureRef(StructureKind.Amenity, amenity.Amenity.Id),
                new StructureRef(StructureKind.SkiSchool, school.School.Id), new StructureRef(StructureKind.SkiGarden, garden.Garden.Id),
                lot.Structure,
            };
            foreach (var r in refs)
            {
                Assert.AreEqual(DemolitionOutcome.Removed, flat.Demolish(r), r.ToString());
            }

            CollectionAssert.AreEquivalent(refs, removed);
            Assert.DoesNotThrow(() => DemolitionTestWorld.RunGameSeconds(flat, 24 * 3600));
            foreach (var r in refs)
            {
                Assert.IsNull(flat.BuildDates.Of(r), r + " build date");
                Assert.IsNull(flat.BuildValues.Of(r), r + " build value");
                Assert.IsNull(flat.Facts.For(r), r + " facts");
                Assert.IsFalse(flat.Bank.Collateral.Remove(r), r + " collateral");
            }

            Assert.AreEqual(0, flat.BuiltFootprints.Count, "no footprint is left");

            var hill = DemolitionTestWorld.Hill();
            var lift = DemolitionTestWorld.BuildTBar(hill);
            var slope = DemolitionTestWorld.BuildSlopeBeside(hill, lift.Id);
            Assert.AreEqual(DemolitionOutcome.Removed, hill.Demolish(new StructureRef(StructureKind.Slope, slope.Id)));
            Assert.AreEqual(DemolitionOutcome.Removed, hill.Demolish(new StructureRef(StructureKind.Lift, lift.Id)));
            Assert.DoesNotThrow(() => DemolitionTestWorld.RunGameSeconds(hill, 24 * 3600));
            Assert.AreEqual(0, hill.Lifts.Count);
            Assert.AreEqual(0, hill.SlopeNetwork.Slopes.Count);
            Assert.AreEqual(0, hill.SlopeNetwork.Zones.Count, "the slope's zones go with it");
            Assert.IsNull(hill.Maintenance.ConditionOf(lift.Id));
            Assert.AreEqual(0, hill.Lifts.Occupied.Count, "the lift's ground is free");
        }

        [Test]
        public void FreedIds_AreNotGivenOutAgain()
        {
            var session = DemolitionTestWorld.Create();
            var first = DemolitionTestWorld.BuildGarage(session);
            session.Demolish(new StructureRef(StructureKind.ServiceBuilding, first.Id));
            var second = DemolitionTestWorld.BuildGarage(session);
            Assert.AreNotEqual(first.Id, second.Id);
        }

        // --- 3.3 the ground stays ------------------------------------------------------------------------------------

        [Test]
        public void BuildOnTheOldSpot_NeedsNoClearing_AndTheGroundIsUnchanged()
        {
            var session = DemolitionTestWorld.Create();
            var design = ApartmentCatalogue.All.First();
            var spot = new float2(200f, 200f);
            var first = new BuildApartmentCommand(design.Id, spot, 0f).Execute(session);
            Assert.IsTrue(first.Built, first.Placement.Issue.ToString());
            var height = session.Field.AltitudeAt(spot.x, spot.y);

            session.Demolish(new StructureRef(StructureKind.Apartment, first.Apartment.Id));

            Assert.AreEqual(height, session.Field.AltitudeAt(spot.x, spot.y), 1e-4f, "demolishing does not change the terrain");
            var again = new BuildApartmentCommand(design.Id, spot, 0f).Execute(session);
            Assert.IsTrue(again.Built, "the freed footprint is free: " + again.Placement.Issue.ToString());
            Assert.AreEqual(0, again.Quote.PartTaler(QuotePartKind.Clearing));
        }
    }
}
