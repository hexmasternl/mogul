using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Session;
using Mogul.Simulation.Setup;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Accommodation;
using Mogul.Tests.Lifts;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Setup
{
    /// <summary>
    /// Starting money and construction prices (game-play-new-game-setup 2.2; spec game-difficulty "Starting money",
    /// "Construction prices"): "Easy start", "Hard T-bar" and one build of each kind on Hard where preview, card and
    /// booking agree.
    /// </summary>
    public sealed class DifficultyPricesTests
    {
        private static GameSetup Career(DifficultyPreset preset) => new GameSetup(GameMode.Career, DifficultyValues.FromPreset(preset));

        private static GameSession Flat(DifficultyPreset preset, MapCover cover = null) =>
            GameSession.FromMap(ApartmentPlacementTests.Field((x, z) => 1500f, 121), cover ?? new MapCover(), setup: Career(preset));

        [Test]
        public void EasyStart()
        {
            Assert.AreEqual(2_000_000, BalanceCatalogue.Shipped.Start.BalanceTaler, "the spec's example assumes the shipped Tl 2,000,000");
            Assert.AreEqual(3_000_000, Flat(DifficultyPreset.Easy).BalanceTaler, "Easy: × 1.5");
            Assert.AreEqual(2_000_000, Flat(DifficultyPreset.Normal).BalanceTaler, "Normal: the balance file's");
            Assert.AreEqual(1_200_000, Flat(DifficultyPreset.Hard).BalanceTaler, "Hard: × 0.6");
            Assert.AreEqual(2_000_000, GameSession.FromMap(ApartmentPlacementTests.Field((x, z) => 1500f, 121), new MapCover()).BalanceTaler,
                "a session without a setup");
        }

        [Test]
        public void TheStartIsRoundedToTheMoneyStep()
        {
            var odd = new GameSetup(GameMode.Career, new DifficultyValues(DifficultyPreset.Custom,
                new[] { DifficultyLevel.Hard, DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Normal },
                0.3333, 1.0, 1.0, Mogul.Simulation.Weather.WeatherHarshness.Normal, 1.0));
            var start = GameSession.StartingBalanceTaler(BalanceCatalogue.Shipped, odd);
            Assert.AreEqual(BalanceCatalogue.Shipped.Rounding.Round(666_600), start);
        }

        [Test]
        public void HardTBar_PreviewCardAndBookingAgree()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var session = new GameSession(terrain, terrain.RemovedTrees, setup: Career(DifficultyPreset.Hard));
            var station = BalanceCatalogue.Shipped.Prices.Lift(TowLiftCatalogue.TBarId).StationTaler;
            var perMetre = BalanceCatalogue.Shipped.Prices.Lift(TowLiftCatalogue.TBarId).PerMetreTaler;

            var plan = session.PlanTowLine(TowLiftCatalogue.TBar, Base, TopFor(640f, 15f));
            Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
            var quote = session.QuoteTowLine(plan);
            Assert.AreEqual(2 * station * 5 / 4, quote.RawPartTaler(QuotePartKind.Stations), "each station × 1.25");
            Assert.AreEqual((long)System.Math.Round(640 * perMetre * 1.25, System.MidpointRounding.AwayFromZero), quote.RawPartTaler(QuotePartKind.Line));

            var card = new BuildCardPrices(session.Prices).Lift(TowLiftCatalogue.TBarId, 640f);
            Assert.AreEqual(session.Costs.QuoteLine(TowLiftCatalogue.TBarId, 640f, 0).TotalTaler, card.Taler, "the card uses the same price");

            var before = session.BalanceTaler;
            var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, Base, TopFor(640f, 15f), quote).Execute(session);
            Assert.IsTrue(result.Built, result.Affordability.ToString());
            Assert.AreEqual(before - quote.TotalTaler, session.BalanceTaler, "the booking is the preview");

            var normal = new GameSession(terrain, terrain.RemovedTrees).QuoteTowLine(plan);
            Assert.Greater(quote.TotalTaler, normal.TotalTaler);
            Assert.AreEqual(session.Prices.Lift(TowLiftCatalogue.TBarId).RunningPerHourTaler,
                BalanceCatalogue.Shipped.Prices.Lift(TowLiftCatalogue.TBarId).RunningPerHourTaler, "running costs are not multiplied");
        }

        [Test]
        public void HardApartment_PreviewCardAndBookingAgree()
        {
            var id = ApartmentCatalogue.IdOf(ApartmentSize.Medium, ApartmentVariant.Regular);
            var session = Flat(DifficultyPreset.Hard);
            var design = ApartmentCatalogue.Get(id);
            var placement = session.CheckApartment(design, new float2(60f, 60f), 0f);
            Assert.IsTrue(placement.IsValid, placement.Issue.ToString());
            var quote = session.QuoteApartment(design, placement);
            var raw = BalanceCatalogue.Shipped.Prices.Building(id).BuildTaler;
            Assert.AreEqual(session.Prices.Construction(raw), quote.RawPartTaler(QuotePartKind.Building));
            Assert.AreEqual((long)System.Math.Round(raw * 1.25, System.MidpointRounding.AwayFromZero), quote.RawPartTaler(QuotePartKind.Building));
            Assert.AreEqual(new BuildCardPrices(session.Prices).Building(id).Taler, quote.TotalTaler, "card and preview");
        }

        [Test]
        public void HardFlatten_ChargesTheMultipliedQuote()
        {
            var normal = GameSession.FromMap(FlattenCheckTests.Slope(8f), new MapCover());
            var hard = GameSession.FromMap(FlattenCheckTests.Slope(8f), new MapCover(), setup: Career(DifficultyPreset.Hard));
            var plan = hard.PlanFlatten(new float2(400f, 400f), 16f);
            Assert.IsEmpty(hard.CheckFlatten(plan));
            var quote = hard.QuoteFlatten(plan);
            Assert.AreEqual(hard.Prices.Construction(normal.QuoteFlatten(plan).RawPartTaler(QuotePartKind.Earthworks)),
                quote.RawPartTaler(QuotePartKind.Earthworks));
            var before = hard.BalanceTaler;
            Assert.IsTrue(hard.Flatten(plan, quote).Applied);
            Assert.AreEqual(before - quote.TotalTaler, hard.BalanceTaler);
        }

        [Test]
        public void HardSlope_IsMultiplied()
        {
            var normal = Flat(DifficultyPreset.Normal).Costs.QuoteSlope(400f, 3, 1, 120.0, 40.0);
            var hard = Flat(DifficultyPreset.Hard).Costs.QuoteSlope(400f, 3, 1, 120.0, 40.0);
            foreach (var kind in new[] { QuotePartKind.Slope, QuotePartKind.Clearing, QuotePartKind.Earthworks })
            {
                Assert.AreEqual((long)System.Math.Round(normal.RawPartTaler(kind) * 1.25, System.MidpointRounding.AwayFromZero), hard.RawPartTaler(kind), kind.ToString());
            }
        }

        [Test]
        public void HardOption_PreviewAndBookingAgree()
        {
            var session = Flat(DifficultyPreset.Hard);
            session.InPlayArea = _ => true;
            var hotel = session.AddHotel(HotelCatalogue.All.First().Id, 10, new float2(150f, 150f));
            var building = new StructureRef(StructureKind.Hotel, hotel.Id);
            var quote = EnableOptionCommand.QuoteOf(AccommodationOption.Sauna, session.Prices);
            var raw = AccommodationOptionTable.Get(AccommodationOption.Sauna).PriceTaler;
            Assert.AreEqual(session.Prices.Construction(raw), quote.RawTotalTaler);
            Assert.Greater(quote.TotalTaler, EnableOptionCommand.QuoteOf(AccommodationOption.Sauna).TotalTaler);

            var before = session.BalanceTaler;
            var result = new EnableOptionCommand(building, AccommodationOption.Sauna).Execute(session);
            Assert.AreEqual(OptionChangeKind.Enabled, result.Kind);
            Assert.AreEqual(before - quote.TotalTaler, session.BalanceTaler);
        }

        [Test]
        public void HardLand_IsMultiplied()
        {
            var offer = new AreaOffer("test-area", 400_000, new AreaRequirement[0]);
            var hard = Flat(DifficultyPreset.Hard);
            Assert.AreEqual(500_000, hard.LandPriceTaler(offer));
            Assert.AreEqual(400_000, Flat(DifficultyPreset.Normal).LandPriceTaler(offer));
            Assert.AreEqual(400_000, GameSession.LandQuote(offer).TotalTaler, "without a price list: the shipped one");
        }

        [Test]
        public void NormalKeepsTheBalanceFilesPriceList()
        {
            Assert.AreSame(BalanceCatalogue.Shipped.Prices, Flat(DifficultyPreset.Normal).Prices);
            Assert.AreEqual(1.25, Flat(DifficultyPreset.Hard).Prices.ConstructionFactor);
        }

        [Test]
        public void ALoadedGame_KeepsItsConstructionPrices()
        {
            var session = Flat(DifficultyPreset.Hard);
            var loaded = GameSession.Restore(session.Capture(), ApartmentPlacementTests.Field((x, z) => 1500f, 121), new MapCover());
            Assert.AreEqual(1.25, loaded.Prices.ConstructionFactor);
            Assert.AreEqual(session.BalanceTaler, loaded.BalanceTaler);
        }
    }
}
