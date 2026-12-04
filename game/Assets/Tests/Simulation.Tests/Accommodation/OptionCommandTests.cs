using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Structures;
using NUnit.Framework;

namespace Mogul.Tests.Accommodation
{
    /// <summary>accommodation-options spec "Enabling an option", "Cannot enable without the money", "Disabling an option" (task 2.2).</summary>
    public sealed class OptionCommandTests
    {
        [Test]
        public void EnableSauna_ChargesThePrice_AndRaisesTheRunningCost()
        {
            var session = OptionTestWorld.Session();
            var hotel = OptionTestWorld.Hotel(session, HotelSize.Small, HotelVariant.Regular);
            var balance = session.BalanceTaler;
            var costBefore = session.RunningCostPerHourTaler(hotel);
            var totalBefore = session.RunningCostPerHourTaler();
            var changed = new List<StructureRef>();
            session.AccommodationChanged += changed.Add;

            var result = new EnableOptionCommand(hotel, AccommodationOption.Sauna).Execute(session);

            Assert.AreEqual(OptionChangeKind.Enabled, result.Kind);
            Assert.AreEqual(balance - 60_000, session.BalanceTaler);
            Assert.IsTrue(session.AccommodationOptions.Of(hotel).IsEnabled(AccommodationOption.Sauna));
            Assert.AreEqual(60_000, session.AccommodationOptions.Of(hotel).PaidTaler(AccommodationOption.Sauna));
            Assert.AreEqual(costBefore + 5.0, session.RunningCostPerHourTaler(hotel), 1e-9);
            Assert.AreEqual(totalBefore + 5.0, session.RunningCostPerHourTaler(), 1e-9);
            CollectionAssert.AreEqual(new[] { hotel }, changed);
        }

        [Test]
        public void DisableSauna_RefundsHalfOfWhatWasPaid_AndDropsTheRunningCost()
        {
            var session = OptionTestWorld.Session();
            var hotel = OptionTestWorld.Hotel(session, HotelSize.Small, HotelVariant.Regular);
            new EnableOptionCommand(hotel, AccommodationOption.Sauna).Execute(session);
            var balance = session.BalanceTaler;
            var cost = session.RunningCostPerHourTaler(hotel);

            var result = new DisableOptionCommand(hotel, AccommodationOption.Sauna).Execute(session);

            Assert.AreEqual(OptionChangeKind.Disabled, result.Kind);
            Assert.AreEqual(30_000, result.Taler);
            Assert.AreEqual(balance + 30_000, session.BalanceTaler);
            Assert.IsFalse(session.AccommodationOptions.Of(hotel).IsEnabled(AccommodationOption.Sauna));
            Assert.AreEqual(cost - 5.0, session.RunningCostPerHourTaler(hotel), 1e-9);
        }

        [Test]
        public void UnaffordablePool_IsRefused_AndChangesNothing()
        {
            var session = OptionTestWorld.Session();
            var hotel = OptionTestWorld.Hotel(session, HotelSize.Small, HotelVariant.Regular);
            session.BalanceTaler = 50_000;

            var result = new EnableOptionCommand(hotel, AccommodationOption.SwimmingPool).Execute(session);

            Assert.AreEqual(OptionChangeKind.CannotAfford, result.Kind);
            Assert.AreEqual(AffordabilityKind.TooExpensive, result.Affordability.Kind);
            Assert.AreEqual(50_000, session.BalanceTaler);
            Assert.AreEqual(0, session.AccommodationOptions.Of(hotel).Flags);
            Assert.AreEqual(AffordabilityKind.TooExpensive,
                session.CanAfford(EnableOptionCommand.QuoteOf(AccommodationOption.SwimmingPool)).Kind, "the dialog's check agrees");
        }

        [Test]
        public void NegativeBalance_RefusesEvenACheapOption()
        {
            var session = OptionTestWorld.Session();
            var apartment = OptionTestWorld.Apartment(session);
            session.BalanceTaler = -1;

            var result = new EnableOptionCommand(apartment, AccommodationOption.GroceryDelivery).Execute(session);

            Assert.AreEqual(AffordabilityKind.NegativeBalance, result.Affordability.Kind);
            Assert.AreEqual(0, session.AccommodationOptions.Of(apartment).Flags);
        }

        [Test]
        public void LuxuryOnlyOption_OnARegularHotel_IsRefused()
        {
            var session = OptionTestWorld.Session();
            var hotel = OptionTestWorld.Hotel(session, HotelSize.Small, HotelVariant.Regular);
            var balance = session.BalanceTaler;

            var result = new EnableOptionCommand(hotel, AccommodationOption.Spa).Execute(session);

            Assert.AreEqual(OptionChangeKind.NotAllowed, result.Kind);
            Assert.AreEqual(balance, session.BalanceTaler);
            Assert.AreEqual(OptionChangeKind.NotAllowed, new EnableOptionCommand(
                OptionTestWorld.Apartment(session), AccommodationOption.Sauna).Execute(session).Kind, "no hotel options on apartments");
        }

        [Test]
        public void EnableThenDisable_NeverGainsMoney()
        {
            var session = OptionTestWorld.Session();
            var apartment = OptionTestWorld.Apartment(session);
            var balance = session.BalanceTaler;
            new EnableOptionCommand(apartment, AccommodationOption.SkiRoom).Execute(session);
            new DisableOptionCommand(apartment, AccommodationOption.SkiRoom).Execute(session);
            Assert.AreEqual(balance - 20_000, session.BalanceTaler);
            Assert.AreEqual(OptionChangeKind.Unchanged, new DisableOptionCommand(apartment, AccommodationOption.SkiRoom).Execute(session).Kind);
        }
    }
}
