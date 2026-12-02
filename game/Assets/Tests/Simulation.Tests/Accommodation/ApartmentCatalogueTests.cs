using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The apartment-catalogue spec, value by value (design §1).</summary>
    public sealed class ApartmentCatalogueTests
    {
        private static readonly string[] PinnedIds =
        {
            "apartment.small.regular", "apartment.small.luxurious",
            "apartment.medium.regular", "apartment.medium.luxurious",
            "apartment.double.regular", "apartment.double.luxurious",
            "apartment.large.regular", "apartment.large.luxurious",
        };

        [Test]
        public void HasEightDesigns_OnePerSizeAndVariant()
        {
            Assert.AreEqual(8, ApartmentCatalogue.All.Count);
            foreach (var size in new[] { ApartmentSize.Small, ApartmentSize.Medium, ApartmentSize.Double, ApartmentSize.Large })
            {
                foreach (var variant in new[] { ApartmentVariant.Regular, ApartmentVariant.Luxurious })
                {
                    Assert.AreEqual(1, ApartmentCatalogue.All.Count(d => d.Size == size && d.Variant == variant), $"{size} {variant}");
                }
            }
        }

        [Test]
        public void Ids_AreUniqueAndPinned()
        {
            var ids = ApartmentCatalogue.All.Select(d => d.Id).ToArray();
            CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.AreEquivalent(PinnedIds, ids);
            foreach (var id in PinnedIds)
            {
                Assert.AreEqual(id, ApartmentCatalogue.Get(id).Id);
            }
        }

        [TestCase(ApartmentSize.Small, 6)]
        [TestCase(ApartmentSize.Medium, 8)]
        [TestCase(ApartmentSize.Double, 16)]
        [TestCase(ApartmentSize.Large, 18)]
        public void Capacity_BySize_ForBothVariants(ApartmentSize size, int guests)
        {
            Assert.AreEqual(guests, ApartmentCatalogue.Get(size, ApartmentVariant.Regular).MaxGuests);
            Assert.AreEqual(guests, ApartmentCatalogue.Get(size, ApartmentVariant.Luxurious).MaxGuests);
        }

        [Test]
        public void Double_HoldsTwoFamiliesOfEight()
        {
            var d = ApartmentCatalogue.Get(ApartmentSize.Double, ApartmentVariant.Regular);
            Assert.AreEqual(2, d.Units);
            Assert.AreEqual(8, d.GuestsPerUnit);
            Assert.AreEqual(16, d.MaxGuests);
        }

        [TestCase(ApartmentSize.Small, 9f, 8f, 1)]
        [TestCase(ApartmentSize.Medium, 12f, 9f, 1)]
        [TestCase(ApartmentSize.Double, 12f, 9f, 2)]
        [TestCase(ApartmentSize.Large, 15f, 11f, 3)]
        public void FootprintAndLevels(ApartmentSize size, float width, float depth, int levels)
        {
            var d = ApartmentCatalogue.Get(size, ApartmentVariant.Regular);
            Assert.AreEqual(new float2(width, depth), d.FootprintM);
            Assert.AreEqual(levels, d.LivingLevels);
        }

        [Test]
        public void Medium_And_Double_ShareTheFootprint()
        {
            var medium = ApartmentCatalogue.Get(ApartmentSize.Medium, ApartmentVariant.Regular);
            var dbl = ApartmentCatalogue.Get(ApartmentSize.Double, ApartmentVariant.Regular);
            Assert.AreEqual(medium.FootprintM, dbl.FootprintM);
            Assert.AreEqual(medium.LivingLevels + 1, dbl.LivingLevels);
        }

        [Test]
        public void Luxurious_IsRegularPlusAGarageLevel()
        {
            foreach (var regular in ApartmentCatalogue.All.Where(d => d.Variant == ApartmentVariant.Regular))
            {
                var lux = ApartmentCatalogue.Get(regular.Size, ApartmentVariant.Luxurious);
                Assert.IsFalse(regular.HasGarage, regular.Id);
                Assert.IsTrue(lux.HasGarage, lux.Id);
                Assert.AreEqual(regular.FootprintM, lux.FootprintM);
                Assert.AreEqual(regular.LivingLevels, lux.LivingLevels);
                Assert.AreEqual(regular.MaxGuests, lux.MaxGuests);
                Assert.AreEqual(regular.TotalLevels + 1, lux.TotalLevels);
            }

            Assert.AreEqual(4, ApartmentCatalogue.Get(ApartmentSize.Large, ApartmentVariant.Luxurious).TotalLevels);
        }

        [Test]
        public void Services_AreFixedByVariant()
        {
            const ApartmentService regular = ApartmentService.Sauna | ApartmentService.ExtraBathroom | ApartmentService.Breakfast;
            const ApartmentService luxurious = regular | ApartmentService.Whirlpool | ApartmentService.IndoorPool | ApartmentService.Butler;
            foreach (var d in ApartmentCatalogue.All)
            {
                Assert.AreEqual(d.Variant == ApartmentVariant.Regular ? regular : luxurious, d.IncludedServices, d.Id);
            }
        }

        [Test]
        public void UnknownId_IsNotFound()
        {
            Assert.IsFalse(ApartmentCatalogue.TryGet("apartment.huge.regular", out _));
            Assert.IsFalse(ApartmentCatalogue.TryGet(null, out _));
        }
    }
}
