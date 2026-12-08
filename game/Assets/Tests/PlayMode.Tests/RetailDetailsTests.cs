using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests
{
    /// <summary>The Ski rental and Sports shop details contents (game-play-ski-rental-and-shop task 7.2).</summary>
    public sealed class RetailDetailsTests
    {
        private static GameSession Session()
        {
            var f = new HeightField(151, 151, 2f);
            for (var z = 0; z < 151; z++)
            {
                for (var x = 0; x < 151; x++)
                {
                    f[x, z] = 1200f;
                }
            }

            return GameSession.FromMap(f, new MapCover());
        }

        private static readonly ServiceBuildingPlacementResult Placed = new ServiceBuildingPlacementResult(ServicePlacementIssue.None, 1200f, 1200f, null, null);

        [Test]
        public void ThreeTapsOnPlus_From25_Give28_ForEveryRental()
        {
            var session = Session();
            var a = session.Retail.Add(RetailCatalogue.SkiRentalId, new float2(50f, 50f), 0f, Placed);
            var b = session.Retail.Add(RetailCatalogue.SlopeSideRentalId, new float2(150f, 150f), 0f, Placed);
            var first = new RetailDetailsContent(() => session, a.Id);
            first.Refresh();
            Assert.AreEqual(25, first.Price);
            for (var i = 0; i < 3; i++)
            {
                first.SetPrice(first.Price + 1); // what a tap on + does (the button's clicked handler)
            }

            Assert.AreEqual(28, first.Price);
            Assert.AreEqual(28, session.Visitors.RentalPricing.Price);
            StringAssert.Contains("30", first.ValueLabel.text, "the rental value beside the price");
            var second = new RetailDetailsContent(() => session, b.Id);
            second.Refresh();
            Assert.AreEqual(28, second.Price, "one price for every rental");
            Assert.AreEqual("28", second.PriceField.value);
        }

        [Test]
        public void Refresh_UpdatesTheFigures_WithoutReopening()
        {
            var session = Session();
            var rental = session.Retail.Add(RetailCatalogue.SkiRentalId, new float2(50f, 50f), 0f, Placed);
            var content = new RetailDetailsContent(() => session, rental.Id);
            content.Refresh();
            Assert.AreEqual("0", content.LineLabel.text);
            var before = content.IncomeLabel.text;
            session.Visitors.Income.Rental(new StructureRef(StructureKind.Retail, rental.Id), 125);
            content.Refresh();
            Assert.AreNotEqual(before, content.IncomeLabel.text);
            StringAssert.Contains("125", content.IncomeLabel.text);
        }

        [Test]
        public void AShop_ShowsShoppersAgainstCapacity_AndHasNoPriceRow()
        {
            var session = Session();
            var shop = session.Retail.Add(RetailCatalogue.SportsShopId, new float2(50f, 50f), 0f, Placed);
            var content = new RetailDetailsContent(() => session, shop.Id);
            content.Refresh();
            Assert.AreEqual("0 / 20", content.ShoppersLabel.text);
            Assert.IsNull(content.PricePlus);
            Assert.AreEqual("Sports shop", content.Title);
        }

        [Test]
        public void PriceButtons_AreAtLeast44ReferencePixels()
        {
            var session = Session();
            var rental = session.Retail.Add(RetailCatalogue.SlopeSideRentalId, new float2(50f, 50f), 0f, Placed);
            var content = new RetailDetailsContent(() => session, rental.Id);
            foreach (var button in new[] { content.PriceMinus, content.PricePlus })
            {
                Assert.GreaterOrEqual(button.style.minWidth.value.value, 44f);
                Assert.GreaterOrEqual(button.style.minHeight.value.value, 44f);
            }
        }
    }
}
