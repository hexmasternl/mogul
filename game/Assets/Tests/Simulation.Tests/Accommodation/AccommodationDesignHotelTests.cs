using System.Linq;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Hotels;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>Hotels as a third accommodation family (game-play-hotel-build-tool task 4.1, design D1).</summary>
    public sealed class AccommodationDesignHotelTests
    {
        [Test]
        public void All_Lists23Designs_EndingWithTheSixHotelsInCatalogueOrder()
        {
            var all = AccommodationDesign.All;
            Assert.AreEqual(23, all.Count);
            var hotels = all.Skip(17).ToArray();
            CollectionAssert.AreEqual(HotelCatalogue.All.Select(h => h.Id).ToArray(), hotels.Select(d => d.Id).ToArray());
            Assert.IsTrue(hotels.All(d => d.IsHotel && d.Family == AccommodationFamily.Hotel && d.Type == AccommodationType.Hotel));
            Assert.IsTrue(all.Take(17).All(d => !d.IsHotel));
            CollectionAssert.AreEqual(
                new[] { "hotel.small.regular", "hotel.small.luxurious", "hotel.medium.regular", "hotel.medium.luxurious", "hotel.large.regular", "hotel.large.luxurious" },
                hotels.Select(d => d.Id).ToArray());
        }

        [Test]
        public void HotelNoun_IsHotel()
        {
            AccommodationDesign design = HotelCatalogue.Get(HotelSize.Small, HotelVariant.Regular);
            Assert.AreEqual("hotel", design.TypeNoun);
            Assert.AreEqual("hotel", AccommodationDesign.NounOf(AccommodationType.Hotel));
        }

        [Test]
        public void Hotel_HasTheSmallestLayoutsGuestsFootprintAndStories()
        {
            var small = HotelCatalogue.Get(HotelSize.Small, HotelVariant.Regular);
            AccommodationDesign design = small;
            Assert.AreEqual(36, design.MaxGuests, "3 guest floors x 6 rooms x 2");
            Assert.AreEqual(new float2(28f, 16f), design.FootprintM);
            Assert.AreEqual(4, design.Levels);
            Assert.AreEqual(new HotelLayout(small, HotelShape.Straight), design.SmallestHotelLayout);
            Assert.AreEqual(small, design.Hotel);
            Assert.Throws<System.InvalidOperationException>(() => _ = design.Lodging.Id);
        }
    }
}
