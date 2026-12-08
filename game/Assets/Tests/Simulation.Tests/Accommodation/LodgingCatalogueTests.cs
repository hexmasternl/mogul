using System.Linq;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The lodging-catalogue spec, scenario by scenario (game-play-chalets-guesthouses-hostels task 1.1).</summary>
    public sealed class LodgingCatalogueTests
    {
        private static readonly string[] PinnedIds =
        {
            "chalet.small", "chalet.medium", "chalet.large",
            "guesthouse.small", "guesthouse.medium", "guesthouse.large",
            "hostel.small", "hostel.medium", "hostel.large",
        };

        [Test]
        public void FullCatalogue_NineDesigns_EachSizeOncePerType()
        {
            Assert.AreEqual(9, LodgingCatalogue.All.Count);
            foreach (var type in new[] { LodgingType.Chalet, LodgingType.Guesthouse, LodgingType.Hostel })
            {
                foreach (var size in new[] { LodgingSize.Small, LodgingSize.Medium, LodgingSize.Large })
                {
                    Assert.AreEqual(1, LodgingCatalogue.All.Count(d => d.Type == type && d.Size == size), $"{type} {size}");
                }
            }
        }

        [Test]
        public void StableIdentifiers_UniqueAndPinned()
        {
            var ids = LodgingCatalogue.All.Select(d => d.Id).ToArray();
            CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.AreEqual(PinnedIds, ids);
            CollectionAssert.IsSubsetOf(new[] { "chalet.small", "guesthouse.medium", "hostel.large" }, ids);
            foreach (var id in PinnedIds)
            {
                Assert.AreEqual(id, LodgingCatalogue.Get(id).Id);
            }

            Assert.IsFalse(LodgingCatalogue.TryGet("apartment.small.regular", out _));
        }

        [TestCase("chalet.small", 1, 6, 10f, 8f, 2)]
        [TestCase("chalet.medium", 1, 8, 12f, 9f, 2)]
        [TestCase("chalet.large", 1, 12, 14f, 11f, 3)]
        [TestCase("guesthouse.small", 6, 12, 12f, 10f, 2)]
        [TestCase("guesthouse.medium", 10, 20, 14f, 11f, 3)]
        [TestCase("guesthouse.large", 15, 30, 18f, 12f, 3)]
        [TestCase("hostel.small", 24, 24, 14f, 10f, 2)]
        [TestCase("hostel.medium", 48, 48, 18f, 12f, 3)]
        [TestCase("hostel.large", 80, 80, 24f, 12f, 4)]
        public void CapacityFootprintAndLevels(string id, int units, int guests, float width, float depth, int levels)
        {
            var d = LodgingCatalogue.Get(id);
            Assert.AreEqual(units, d.Units);
            Assert.AreEqual(guests, d.Guests);
            Assert.AreEqual(new float2(width, depth), d.FootprintM);
            Assert.AreEqual(levels, d.Levels);
        }

        [Test]
        public void ChaletCapacities()
        {
            Assert.AreEqual(6, LodgingCatalogue.Get(LodgingType.Chalet, LodgingSize.Small).Guests);
            Assert.AreEqual(8, LodgingCatalogue.Get(LodgingType.Chalet, LodgingSize.Medium).Guests);
            Assert.AreEqual(12, LodgingCatalogue.Get(LodgingType.Chalet, LodgingSize.Large).Guests);
        }

        [Test]
        public void HostelLarge()
        {
            var d = LodgingCatalogue.Get(LodgingType.Hostel, LodgingSize.Large);
            Assert.AreEqual(80, d.Units);
            Assert.AreEqual(new float2(24f, 12f), d.FootprintM);
            Assert.AreEqual(4, d.Levels);
        }

        [Test]
        public void IncludedServices_ByType()
        {
            foreach (var d in LodgingCatalogue.All)
            {
                var expected = d.Type switch
                {
                    LodgingType.Chalet => LodgingService.PrivateKitchen | LodgingService.Fireplace,
                    LodgingType.Guesthouse => LodgingService.Breakfast,
                    _ => LodgingService.SharedKitchen | LodgingService.CommonRoom,
                };
                Assert.AreEqual(expected, d.IncludedServices, d.Id);
            }
        }

        [Test]
        public void GuesthouseBreakfast_AndNothingElse()
        {
            foreach (var d in LodgingCatalogue.All.Where(d => d.Type == LodgingType.Guesthouse))
            {
                Assert.AreEqual(LodgingService.Breakfast, d.IncludedServices, d.Id);
            }
        }

        [Test]
        public void TypesAndRegions()
        {
            foreach (var d in LodgingCatalogue.All)
            {
                if (d.Type == LodgingType.Chalet)
                {
                    Assert.AreEqual(LodgingRegions.Valley | LodgingRegions.Mountain, d.AllowedRegions, d.Id);
                    Assert.IsFalse(d.ValleyOnly, d.Id);
                }
                else
                {
                    Assert.AreEqual(LodgingRegions.Valley, d.AllowedRegions, d.Id);
                    Assert.IsTrue(d.ValleyOnly, d.Id);
                }
            }
        }

        [Test]
        public void ChaletBudgets_HalfPremiumHalfLuxury()
        {
            foreach (var d in LodgingCatalogue.All.Where(d => d.Type == LodgingType.Chalet))
            {
                Assert.AreEqual(50, d.BudgetMix.PercentOf(VisitorBudget.Premium), d.Id);
                Assert.AreEqual(50, d.BudgetMix.PercentOf(VisitorBudget.Luxury), d.Id);
                Assert.AreEqual(0, d.BudgetMix.PercentOf(VisitorBudget.Economy), d.Id);
                Assert.AreEqual(0, d.BudgetMix.PercentOf(VisitorBudget.Standard), d.Id);
            }
        }

        [Test]
        public void BudgetMix_ByType_SumsToHundred()
        {
            foreach (var d in LodgingCatalogue.All)
            {
                var m = d.BudgetMix;
                Assert.AreEqual(100, m.Economy + m.Standard + m.Premium + m.Luxury, d.Id);
                var expected = d.Type switch
                {
                    LodgingType.Chalet => new BudgetMix(0, 0, 50, 50),
                    LodgingType.Guesthouse => new BudgetMix(40, 60, 0, 0),
                    _ => new BudgetMix(100, 0, 0, 0),
                };
                Assert.AreEqual(expected, m, d.Id);
            }
        }

        [Test]
        public void BudgetMix_RejectsShares_NotSummingToHundred()
        {
            Assert.Throws<System.ArgumentException>(() => new BudgetMix(50, 0, 0, 0));
            Assert.Throws<System.ArgumentException>(() => new BudgetMix(-10, 110, 0, 0));
        }
    }
}
