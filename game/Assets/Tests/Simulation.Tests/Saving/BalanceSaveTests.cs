using System;
using System.Linq;
using System.Reflection;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Tests.Economy;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>
    /// The balance is a rule of the game, never saved; a loaded game keeps its money and uses the current prices
    /// (balance-parameters "Loaded when a session starts", build-costs "Loaded game keeps its money";
    /// game-economy-balance-parameters task 3.6).
    /// </summary>
    public sealed class BalanceSaveTests
    {
        private static GameSession Reload(GameSession session, Mogul.Simulation.Terrain.HeightField baseField,
            Mogul.Simulation.Terrain.Generation.MapCover cover, BalanceParameters balance = null)
        {
            var snapshot = session.Capture();
            SaveTestWorld.AddPresentation(snapshot);
            var (_, decoded) = SaveFormat.Decode(SaveFormat.Encode(SaveTestWorld.Header(session), snapshot, SaveFormat.Deflate));
            return GameSession.Restore(decoded, baseField, cover, balance);
        }

        [Test]
        public void LoadedGame_KeepsItsMoney()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover, 0);
            session.BalanceTaler = 640_000;
            var restored = Reload(session, baseField, cover);
            Assert.AreEqual(640_000L, restored.BalanceTaler);
        }

        [Test]
        public void LoadedGame_UsesCurrentPrices()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover, 0);
            session.BalanceTaler = 640_000;
            var changed = BalanceCatalogue.Shipped.Lifts[TowLiftCatalogue.TBarId].PerMetreTaler + 50;
            var current = StartingBalanceTests.ShippedWith(@"{ ""lifts"": { ""lift.tow.tbar"": { ""perMetreTaler"": " + changed + " } } }");
            var restored = Reload(session, baseField, cover, current);
            Assert.AreEqual(640_000L, restored.BalanceTaler, "the saved balance, not the file's starting balance");
            Assert.AreSame(current, restored.Balance);
            Assert.AreEqual(changed, restored.Prices.Lift(TowLiftCatalogue.TBarId).PerMetreTaler);
            var quote = restored.Costs.QuoteLine(TowLiftCatalogue.TBarId, 400f, 0);
            Assert.AreEqual(400 * changed, quote.PartTaler(QuotePartKind.Line));
        }

        [Test]
        public void TheBalance_IsNotInTheSaveSnapshot()
        {
            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            var economyTypes = new[] { typeof(BalanceParameters), typeof(PriceList) };
            var members = typeof(SaveSnapshot).GetFields(flags).Select(f => f.FieldType)
                .Concat(typeof(SaveSnapshot).GetProperties(flags).Select(p => p.PropertyType));
            Assert.IsFalse(members.Any(t => economyTypes.Contains(t)), "no balance or price list in the snapshot");
            var balance = typeof(GameSession).GetProperty(nameof(GameSession.Balance));
            Assert.IsNotNull(balance.GetCustomAttribute<NotSavedAttribute>(), "GameSession.Balance is marked NotSaved");
        }
    }
}
