using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Visitors;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>Saving the price periods, the season pass sale, the counts and the holders (game-play-lift-pass-types-periods task 4.1).</summary>
    public sealed class LiftPassPeriodSaveTests
    {
        private static GameSession Reload(SaveSnapshot snapshot, GameSession session, Mogul.Simulation.Terrain.HeightField baseField,
            Mogul.Simulation.Terrain.Generation.MapCover cover)
        {
            SaveTestWorld.AddPresentation(snapshot);
            var (_, decoded) = SaveFormat.Decode(SaveFormat.Encode(SaveTestWorld.Header(session), snapshot, SaveFormat.Deflate));
            return GameSession.Restore(decoded, baseField, cover);
        }

        [Test]
        public void PeakPercentage_AndSeasonPrice_SurviveASaveAndLoad()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            session.PassPrices.SetPercent(PricePeriod.Peak, 115);
            session.PassPrices.SetPercent(PricePeriod.Low, 85);
            session.PassPrices.Set(PassPrices.SeasonId, 480);
            var restored = Reload(session.Capture(), session, baseField, cover);
            Assert.AreEqual(115, restored.PassPrices.GetPercent(PricePeriod.Peak));
            Assert.AreEqual(100, restored.PassPrices.GetPercent(PricePeriod.Standard));
            Assert.AreEqual(85, restored.PassPrices.GetPercent(PricePeriod.Low));
            Assert.AreEqual(480, restored.PassPrices.Get(PassPrices.SeasonId));
        }

        [Test]
        public void Holders_Counts_AndTheSale_SurviveASaveAndLoad()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            VisitorSaveTests.AddVisitors(session);
            var season = SeasonDemand.SeasonYearOf(session.Calendar.LocalDateTime);
            var snapshot = session.Capture();
            snapshot.Visitors.Amenities ??= new AmenityVisitsSnapshot();
            snapshot.Visitors.Amenities.SeasonPasses = new SeasonPassesSnapshot { SeasonYear = season, SaleDay = 3, Sold = 30, PriceTaler = 450 };
            snapshot.Visitors.Amenities.PassCounts = new PassCountsSnapshot { Day = 3, SeasonYear = season };
            snapshot.Visitors.Amenities.PassCounts.Today[PassPrices.OneDayId] = 120;
            snapshot.Visitors.Amenities.PassCounts.Season[PassPrices.SeasonId] = 30;
            snapshot.Visitors.Visitors[0].IsSeasonHolder = true;
            var holderId = snapshot.Visitors.Visitors[0].Id;

            var restored = Reload(snapshot, session, baseField, cover);
            Assert.AreEqual(30, restored.Visitors.SeasonPassState.Sold);
            Assert.IsTrue(restored.Visitors.SeasonPassState.SoldIn(season), "no second sale this season");
            Assert.AreEqual(3, restored.Visitors.SeasonPassState.SaleDay);
            Assert.AreEqual(120, restored.Visitors.PassCounts.Today(PassPrices.OneDayId));
            Assert.AreEqual(30, restored.Visitors.PassCounts.Season(PassPrices.SeasonId));
            Assert.IsTrue(restored.Visitors.Registry.Find(holderId).IsSeasonHolder);
            Assert.AreEqual(1, restored.Visitors.Registry.All.Count(v => v.IsSeasonHolder));

            var again = restored.Capture();
            Assert.AreEqual(30, again.Visitors.Amenities.SeasonPasses.Sold);
            Assert.IsTrue(again.Visitors.Visitors.Single(v => v.Id == holderId).IsSeasonHolder);
        }

        [Test]
        public void ASaveFromBeforePricePeriods_LoadsWithDefaults_AndNoHolders()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            VisitorSaveTests.AddVisitors(session);
            session.PassPrices.Set(PassPrices.OneDayId, 50);
            var body = JObject.Parse(SaveFormat.ToJson(session.Capture()));
            ((JObject)body["Economy"]).Remove("PricePeriodPercents");
            ((JObject)body["Economy"]["PassPrices"]).Remove(PassPrices.SeasonId);
            if (body["Visitors"]["Amenities"] is JObject amenities)
            {
                amenities.Remove("PassCounts");
                amenities.Remove("SeasonPasses");
            }

            foreach (var v in (JArray)body["Visitors"]["Visitors"])
            {
                ((JObject)v).Remove("IsSeasonHolder");
            }

            var migrated = Migrations.Run(body, 32);
            var restored = GameSession.Restore(migrated.ToObject<SaveSnapshot>(Newtonsoft.Json.JsonSerializer.Create(SaveFormat.Settings)), baseField, cover);
            foreach (var period in PricePeriods.PanelOrder)
            {
                Assert.AreEqual(100, restored.PassPrices.GetPercent(period), period.ToString());
            }

            Assert.AreEqual(50, restored.PassPrices.Get(PassPrices.OneDayId));
            Assert.AreEqual(450, restored.PassPrices.Get(PassPrices.SeasonId));
            Assert.IsFalse(restored.Visitors.Registry.All.Any(v => v.IsSeasonHolder));
            Assert.AreEqual(-1, restored.Visitors.SeasonPassState.SeasonYear, "this season's sale is still to come");
            Assert.AreEqual(0, restored.Visitors.PassCounts.Season(PassPrices.SeasonId));
        }

        [Test]
        public void AGameWithoutTheSale_SellsAtTheNextArrivals()
        {
            // An older save carries no sale; on 6 December, the first arrivals after loading, the sale runs.
            var (system, world) = SeasonPassSalesTests.World();
            world.SellsSeasonPasses = false;
            VisitorSim.Run(system, world, VisitorSystem.At(VisitorSim.DayOf(2026, 11, 1), 5.0), VisitorSystem.At(VisitorSim.DayOf(2026, 12, 5), 12.0), 600);
            Assert.IsFalse(system.SeasonPassState.SoldIn(2026));
            world.SellsSeasonPasses = true;
            VisitorSim.Run(system, world, VisitorSystem.At(VisitorSim.DayOf(2026, 12, 5), 12.0), VisitorSystem.At(VisitorSim.DayOf(2026, 12, 6), 7.0), 600);
            Assert.AreEqual(VisitorSim.DayOf(2026, 12, 6), system.SeasonPassState.SaleDay);
            Assert.AreEqual(30, system.SeasonPassState.Sold);
        }
    }
}
