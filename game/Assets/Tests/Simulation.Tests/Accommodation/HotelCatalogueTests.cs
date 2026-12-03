using System;
using System.Linq;
using Mogul.Simulation.Accommodation.Hotels;
using NUnit.Framework;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The hotel-catalogue spec and add-ons (design §1).</summary>
    public sealed class HotelCatalogueTests
    {
        private static readonly string[] PinnedIds =
        {
            "hotel.small.regular", "hotel.small.luxurious",
            "hotel.medium.regular", "hotel.medium.luxurious",
            "hotel.large.regular", "hotel.large.luxurious",
        };

        private static readonly HotelAddOn[] AllAddOns = Enum.GetValues(typeof(HotelAddOn)).Cast<HotelAddOn>().Where(a => a != HotelAddOn.None).ToArray();

        [Test]
        public void HasSixDesigns_WithUniquePinnedIds()
        {
            Assert.AreEqual(6, HotelCatalogue.All.Count);
            var ids = HotelCatalogue.All.Select(d => d.Id).ToArray();
            CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.AreEquivalent(PinnedIds, ids);
            foreach (var id in PinnedIds)
            {
                Assert.AreEqual(id, HotelCatalogue.Get(id).Id);
            }
        }

        [TestCase(HotelSize.Small, 4, 3, 4)]
        [TestCase(HotelSize.Medium, 8, 7, 6)]
        [TestCase(HotelSize.Large, 20, 19, 8)]
        public void StoriesAndLimits_EqualForBothVariants(HotelSize size, int stories, int guestFloors, int maxSections)
        {
            foreach (var variant in new[] { HotelVariant.Regular, HotelVariant.Luxurious })
            {
                var d = HotelCatalogue.Get(size, variant);
                Assert.AreEqual(size, d.Size);
                Assert.AreEqual(variant, d.Variant);
                Assert.AreEqual(stories, d.Stories);
                Assert.AreEqual(guestFloors, d.GuestFloors);
                Assert.AreEqual(maxSections, d.MaxSectionsPerWing);
            }
        }

        [Test]
        public void Regular_AllowsExactlyPoolSaunaBarRestaurant()
        {
            var expected = HotelAddOn.SwimmingPool | HotelAddOn.Sauna | HotelAddOn.Bar | HotelAddOn.Restaurant;
            foreach (var d in HotelCatalogue.All.Where(d => d.Variant == HotelVariant.Regular))
            {
                Assert.AreEqual(expected, d.AllowedAddOns, d.Id);
            }
        }

        [Test]
        public void Luxurious_AllowsRegularPlusSpaMassageNightclubSushi()
        {
            var expected = HotelAddOn.SwimmingPool | HotelAddOn.Sauna | HotelAddOn.Bar | HotelAddOn.Restaurant
                           | HotelAddOn.Spa | HotelAddOn.MassageSalon | HotelAddOn.Nightclub | HotelAddOn.SushiRestaurant;
            foreach (var d in HotelCatalogue.All.Where(d => d.Variant == HotelVariant.Luxurious))
            {
                Assert.AreEqual(expected, d.AllowedAddOns, d.Id);
            }
        }

        [Test]
        public void UnknownId_Throws()
        {
            Assert.IsFalse(HotelCatalogue.TryGet("hotel.huge.regular", out _));
            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => HotelCatalogue.Get("hotel.huge.regular"));
        }

        [Test]
        public void EveryAllowedAddOn_SwitchesOnAndOffIndependently()
        {
            foreach (var design in HotelCatalogue.All)
            {
                var allowed = AllAddOns.Where(a => (design.AllowedAddOns & a) != 0).ToArray();
                foreach (var addOn in allowed)
                {
                    // Start with every other allowed add-on on; only this one may change.
                    var others = allowed.Where(a => a != addOn).Aggregate(HotelAddOn.None, (s, a) => s | a);
                    Assert.IsTrue(HotelAddOns.TrySet(design, others, addOn, true, out var on), $"{design.Id} {addOn} on");
                    Assert.AreEqual(others | addOn, on);
                    Assert.IsTrue(HotelAddOns.TrySet(design, on, addOn, false, out var off), $"{design.Id} {addOn} off");
                    Assert.AreEqual(others, off);
                    Assert.IsTrue(HotelAddOns.TrySet(design, HotelAddOn.None, addOn, true, out var only));
                    Assert.AreEqual(addOn, only);
                }
            }
        }

        [Test]
        public void LuxuriousOnlyAddOn_OnRegular_IsRefusedAndUnchanged()
        {
            var regular = HotelCatalogue.Get(HotelSize.Medium, HotelVariant.Regular);
            var current = HotelAddOn.Bar | HotelAddOn.Sauna;
            foreach (var addOn in new[] { HotelAddOn.Spa, HotelAddOn.MassageSalon, HotelAddOn.Nightclub, HotelAddOn.SushiRestaurant })
            {
                Assert.IsFalse(HotelAddOns.TrySet(regular, current, addOn, true, out var next), addOn.ToString());
                Assert.AreEqual(current, next);
            }

            Assert.IsFalse(HotelAddOns.TrySet(regular, current, HotelAddOn.Bar | HotelAddOn.Restaurant, true, out var multi), "only one flag at a time");
            Assert.AreEqual(current, multi);
        }

        [Test]
        public void SwitchingAddOns_NeverChangesRooms()
        {
            foreach (var design in HotelCatalogue.All)
            {
                var layout = new HotelLayout(design, HotelShape.Angled, 1, 2);
                var rooms = HotelCapacity.Rooms(layout);
                var addOns = HotelAddOn.None;
                foreach (var addOn in AllAddOns)
                {
                    HotelAddOns.TrySet(design, addOns, addOn, true, out addOns);
                    Assert.AreEqual(rooms, HotelCapacity.Rooms(layout), $"{design.Id} with {addOns}");
                }

                Assert.AreEqual(design.AllowedAddOns, addOns);
            }
        }
    }
}
