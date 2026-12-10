using System.IO;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>Pass prices and running-cost accrual in saves (lift-pass-pricing, running-costs; game-play-economy task 7.3).</summary>
    public sealed class EconomySaveTests
    {
        private static GameSession Reload(GameSession session, Mogul.Simulation.Terrain.HeightField baseField,
            Mogul.Simulation.Terrain.Generation.MapCover cover)
        {
            var snapshot = session.Capture();
            SaveTestWorld.AddPresentation(snapshot);
            var (_, decoded) = SaveFormat.Decode(SaveFormat.Encode(SaveTestWorld.Header(session), snapshot, SaveFormat.Deflate));
            return GameSession.Restore(decoded, baseField, cover);
        }

        [Test]
        public void PassPrices_SurviveASaveAndLoad()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            session.PassPrices.Set(PassPrices.OneDayId, 0);
            var restored = Reload(session, baseField, cover);
            Assert.AreEqual(230, restored.PassPrices.Get(PassPrices.SevenDayId));
            Assert.AreEqual(0, restored.PassPrices.Get(PassPrices.OneDayId));
            Assert.AreEqual(120, restored.PassPrices.Get(PassPrices.ThreeDayId));
        }

        [Test]
        public void MidHourAccrual_BooksTheSameAfterALoad()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover, 0);
            var steps = 0;
            while (session.RunningCosts.SecondsIntoHour != 40 * 60)
            {
                session.Step();
                Assert.Less(++steps, 4_000, "40 game minutes into an hour");
            }

            Assert.Greater(session.RunningCosts.AccruedTaler, 0.0);
            var restored = Reload(session, baseField, cover);
            Assert.AreEqual(session.RunningCosts.AccruedTaler, restored.RunningCosts.AccruedTaler);
            Assert.AreEqual(40 * 60, restored.RunningCosts.SecondsIntoHour);

            for (var i = 0; i < 800; i++) // 20 game minutes
            {
                session.Step();
                restored.Step();
            }

            Assert.AreEqual(0, session.RunningCosts.SecondsIntoHour, "the hour was booked");
            Assert.AreNotEqual(987_654, session.BalanceTaler, "something was booked");
            Assert.AreEqual(session.BalanceTaler, restored.BalanceTaler);
            Assert.AreEqual(session.RunningCosts.LastBookedTaler, restored.RunningCosts.LastBookedTaler);
        }

        [Test]
        public void AVersion4Save_LoadsWithDefaultPrices()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v4.mgl")));
            Assert.AreEqual(4, header.FormatVersion);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            foreach (var type in PassPrices.Types)
            {
                Assert.AreEqual(type.DefaultPriceTaler, session.PassPrices.Get(type.Id), type.Id);
            }

            Assert.AreEqual(0.0, session.RunningCosts.AccruedTaler);
            Assert.AreEqual(session.Calendar.GameSeconds % 3600, session.RunningCosts.SecondsIntoHour, "bookings stay on the clock's hours");
            Assert.AreEqual(987_654, session.BalanceTaler, "the balance is unchanged");
        }
    }
}
