using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Structures;
using NUnit.Framework;

namespace Mogul.Tests.Accommodation
{
    /// <summary>accommodation-options spec "Lodging options" (game-play-chalets-guesthouses-hostels task 5.1).</summary>
    public sealed class LodgingOptionTests
    {
        [TestCase(AccommodationOption.HotTub, "Hot tub", 40_000, 90)]
        [TestCase(AccommodationOption.PrivateChef, "Private chef", 30_000, 450)]
        [TestCase(AccommodationOption.HalfBoard, "Half board", 50_000, 200)]
        [TestCase(AccommodationOption.PetFriendly, "Pet-friendly", 5_000, 20)]
        [TestCase(AccommodationOption.ApreSkiBar, "Après-ski bar", 120_000, 350)]
        [TestCase(AccommodationOption.Sauna, "Sauna", 60_000, 120)]
        [TestCase(AccommodationOption.GroceryDelivery, "Grocery delivery", 10_000, 60)]
        [TestCase(AccommodationOption.SkiRoom, "Ski room", 40_000, 30)]
        [TestCase(AccommodationOption.Bar, "Bar", 80_000, 250)]
        [TestCase(AccommodationOption.Laundry, "Laundry", 20_000, 30)]
        public void Table_HasTheSpecPrices(AccommodationOption option, string name, long price, long perDay)
        {
            var row = AccommodationOptionTable.Get(option);
            Assert.AreEqual(option, row.Option);
            Assert.AreEqual(name, row.Name);
            Assert.AreEqual(price, row.PriceTaler);
            Assert.AreEqual(perDay, row.RunningPerDayTaler);
            Assert.AreEqual(perDay / 24.0, row.RunningPerHourTaler, 1e-9);
        }

        [Test]
        public void TheOptionFlags_StillFitTheFlagWord()
        {
            Assert.LessOrEqual(AccommodationOptionTable.All.Count, 31, "AccommodationOptions.Flags is an int");
            for (var i = 0; i < AccommodationOptionTable.All.Count; i++)
            {
                Assert.AreEqual((AccommodationOption)i, AccommodationOptionTable.All[i].Option, "the table is in ordinal order");
            }

            Assert.AreEqual(Mogul.Simulation.Accommodation.Hotels.HotelAddOn.None, AccommodationOptionTable.ToHotelAddOn(AccommodationOption.HotTub));
            Assert.AreEqual(ApartmentAddOn.None, AccommodationOptionTable.ToApartmentAddOn(AccommodationOption.ApreSkiBar));
        }

        [Test]
        public void PerTypeLists_FollowTheSpec()
        {
            CollectionAssert.AreEqual(
                new[] { AccommodationOption.Sauna, AccommodationOption.HotTub, AccommodationOption.PrivateChef, AccommodationOption.GroceryDelivery },
                AccommodationOptionTable.OptionsFor(LodgingType.Chalet));
            CollectionAssert.AreEqual(
                new[] { AccommodationOption.HalfBoard, AccommodationOption.Sauna, AccommodationOption.SkiRoom, AccommodationOption.PetFriendly },
                AccommodationOptionTable.OptionsFor(LodgingType.Guesthouse));
            CollectionAssert.AreEqual(
                new[] { AccommodationOption.Bar, AccommodationOption.ApreSkiBar, AccommodationOption.SkiRoom, AccommodationOption.Laundry },
                AccommodationOptionTable.OptionsFor(LodgingType.Hostel));
        }

        [Test]
        public void ChaletPanel_ListsItsFourOptions()
        {
            var session = OptionTestWorld.Session();
            var chalet = OptionTestWorld.Lodging(session, LodgingType.Chalet);
            CollectionAssert.AreEqual(AccommodationOptionTable.OptionsFor(LodgingType.Chalet), session.OptionsOf(chalet));
            Assert.IsTrue(session.AccommodationExists(chalet));
        }

        [Test]
        public void EnableAHostelBar_ChargesItsPrice_AndRaisesTheRunningCost()
        {
            var session = OptionTestWorld.Session();
            var hostel = OptionTestWorld.Lodging(session, LodgingType.Hostel, LodgingSize.Small);
            var balance = session.BalanceTaler;
            var running = session.RunningCostPerHourTaler(hostel);
            var changed = 0;
            session.AccommodationChanged += b => changed += b.Equals(hostel) ? 1 : 0;

            var result = new EnableOptionCommand(hostel, AccommodationOption.Bar).Execute(session);

            Assert.AreEqual(OptionChangeKind.Enabled, result.Kind);
            Assert.AreEqual(80_000, result.Taler);
            Assert.AreEqual(balance - 80_000, session.BalanceTaler);
            Assert.AreEqual(running + 250 / 24.0, session.RunningCostPerHourTaler(hostel), 1e-9);
            Assert.AreEqual(1, changed);
        }

        [Test]
        public void DisablingALodgingOption_RefundsHalf()
        {
            var session = OptionTestWorld.Session();
            var guesthouse = OptionTestWorld.Lodging(session, LodgingType.Guesthouse, LodgingSize.Small);
            new EnableOptionCommand(guesthouse, AccommodationOption.PetFriendly).Execute(session);
            var balance = session.BalanceTaler;
            var result = new DisableOptionCommand(guesthouse, AccommodationOption.PetFriendly).Execute(session);
            Assert.AreEqual(OptionChangeKind.Disabled, result.Kind);
            Assert.AreEqual(balance + 2_500, session.BalanceTaler);
        }

        [Test]
        public void AnOptionOfAnotherType_IsNotAllowed()
        {
            var session = OptionTestWorld.Session();
            var hostel = OptionTestWorld.Lodging(session, LodgingType.Hostel, LodgingSize.Small);
            Assert.AreEqual(OptionChangeKind.NotAllowed, new EnableOptionCommand(hostel, AccommodationOption.HotTub).Execute(session).Kind);
            Assert.AreEqual(OptionChangeKind.NotFound,
                new EnableOptionCommand(new StructureRef(StructureKind.Lodging, 99), AccommodationOption.Bar).Execute(session).Kind);
        }

        [Test]
        public void Unaffordable_ChangesNothing()
        {
            var session = OptionTestWorld.Session();
            var hostel = OptionTestWorld.Lodging(session, LodgingType.Hostel, LodgingSize.Small);
            session.BalanceTaler = 1_000;
            var result = new EnableOptionCommand(hostel, AccommodationOption.ApreSkiBar).Execute(session);
            Assert.AreEqual(OptionChangeKind.CannotAfford, result.Kind);
            Assert.AreEqual(0, session.AccommodationOptions.Of(hostel).EnabledCount);
        }
    }
}
