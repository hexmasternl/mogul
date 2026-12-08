using System.Linq;
using Mogul.Simulation.Services.Retail;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services
{
    /// <summary>The retail-catalogue spec (game-play-ski-rental-and-shop task 1.1).</summary>
    public sealed class RetailCatalogueTests
    {
        [Test]
        public void FullCatalogue_InOrderWithStableIds()
        {
            CollectionAssert.AreEqual(new[] { "Ski rental", "Slope-side rental", "Sports shop", "Slope-side shop" },
                RetailCatalogue.All.Select(d => d.Name).ToArray());
            CollectionAssert.AreEqual(new[] { "retail.ski-rental", "retail.slope-side-rental", "retail.sports-shop", "retail.slope-side-shop" },
                RetailCatalogue.All.Select(d => d.Id).ToArray());
            foreach (var d in RetailCatalogue.All)
            {
                Assert.AreEqual(d, RetailCatalogue.Get(d.Id));
            }

            Assert.IsFalse(RetailCatalogue.TryGet("retail.unknown", out _));
        }

        [Test]
        public void Kinds()
        {
            CollectionAssert.AreEqual(new[] { RetailKind.Rental, RetailKind.Rental, RetailKind.Shop, RetailKind.Shop },
                RetailCatalogue.All.Select(d => d.Kind).ToArray());
        }

        [Test]
        public void Footprints_AndEntranceOnTheFrontEdge()
        {
            CollectionAssert.AreEqual(new[] { new float2(16f, 12f), new float2(10f, 8f), new float2(14f, 10f), new float2(8f, 6f) },
                RetailCatalogue.All.Select(d => d.FootprintM).ToArray());
            foreach (var d in RetailCatalogue.All)
            {
                Assert.AreEqual(d.FootprintM.y * 0.5f, d.Entrance.y, d.Id);
            }
        }

        [Test]
        public void AllowedRegions()
        {
            CollectionAssert.AreEqual(new[] { true, false, true, false }, RetailCatalogue.All.Select(d => d.ValleyOnly).ToArray());
        }

        [Test]
        public void RatesAndCapacities()
        {
            Assert.AreEqual(90, RetailCatalogue.Get(RetailCatalogue.SkiRentalId).ServicePerHour);
            Assert.AreEqual(45, RetailCatalogue.Get(RetailCatalogue.SlopeSideRentalId).ServicePerHour);
            Assert.AreEqual(20, RetailCatalogue.Get(RetailCatalogue.SportsShopId).Capacity);
            Assert.AreEqual(8, RetailCatalogue.Get(RetailCatalogue.SlopeSideShopId).Capacity);
        }
    }
}
