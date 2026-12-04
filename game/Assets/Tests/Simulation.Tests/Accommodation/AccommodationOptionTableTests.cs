using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Options;
using NUnit.Framework;

namespace Mogul.Tests.Accommodation
{
    /// <summary>accommodation-options spec "Hotel options", "Apartment options", "Option price and running cost" (task 2.1).</summary>
    public sealed class AccommodationOptionTableTests
    {
        [Test]
        public void LuxuriousHotel_AllowsEightOptions()
        {
            var session = OptionTestWorld.Session();
            Assert.AreEqual(8, session.OptionsOf(OptionTestWorld.Hotel(session, HotelSize.Large, HotelVariant.Luxurious)).Count);
        }

        [Test]
        public void RegularHotel_AllowsFourOptions()
        {
            var session = OptionTestWorld.Session();
            CollectionAssert.AreEqual(
                new[] { AccommodationOption.SwimmingPool, AccommodationOption.Sauna, AccommodationOption.Bar, AccommodationOption.Restaurant },
                session.OptionsOf(OptionTestWorld.Hotel(session, HotelSize.Small, HotelVariant.Regular)));
        }

        [Test]
        public void EveryApartment_HasFiveOptions()
        {
            var session = OptionTestWorld.Session();
            var apartment = OptionTestWorld.Apartment(session, Mogul.Simulation.Accommodation.Apartments.ApartmentVariant.Luxurious);
            CollectionAssert.AreEqual(
                new[]
                {
                    AccommodationOption.SkiRoom, AccommodationOption.Playroom, AccommodationOption.Laundry, AccommodationOption.GroceryDelivery,
                    AccommodationOption.SkiPassDesk,
                },
                session.OptionsOf(apartment));
        }

        [Test]
        public void NewBuilding_HasNoOptionEnabled()
        {
            var session = OptionTestWorld.Session();
            var hotel = OptionTestWorld.Hotel(session, HotelSize.Medium, HotelVariant.Luxurious);
            var apartment = OptionTestWorld.Apartment(session);
            Assert.AreEqual(0, session.AccommodationOptions.Of(hotel).Flags);
            Assert.AreEqual(0, session.AccommodationOptions.Of(apartment).EnabledCount);
            Assert.AreEqual(HotelAddOn.None, session.AccommodationOptions.Of(hotel).HotelAddOns);
        }

        [Test]
        public void Table_HasDesignPricesAndHourlyRunningCost()
        {
            var sauna = AccommodationOptionTable.Get(AccommodationOption.Sauna);
            Assert.AreEqual(60_000, sauna.PriceTaler);
            Assert.AreEqual(5.0, sauna.RunningPerHourTaler, 1e-9, "Tl 120 a day is Tl 5 an hour");
            Assert.AreEqual(900_000, AccommodationOptionTable.Get(AccommodationOption.SwimmingPool).PriceTaler);
            Assert.AreEqual(HotelAddOn.Nightclub, AccommodationOptionTable.ToHotelAddOn(AccommodationOption.Nightclub));
            Assert.AreEqual(ApartmentAddOn.Laundry, AccommodationOptionTable.ToApartmentAddOn(AccommodationOption.Laundry));
        }
    }
}
