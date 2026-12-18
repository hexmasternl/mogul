using System;
using System.Linq;
using Mogul.Simulation.Economy.Banking;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Views;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>Saving the bank: loans, debt state and collateral in format 34 (game-play-bank-loans task 5.1).</summary>
    public sealed class BankSaveTests
    {
        private static GameSession Reload(GameSession session, Mogul.Simulation.Terrain.HeightField baseField, Mogul.Simulation.Terrain.Generation.MapCover cover)
        {
            var snapshot = session.Capture();
            SaveTestWorld.AddPresentation(snapshot);
            var (_, decoded) = SaveFormat.Decode(SaveFormat.Encode(SaveTestWorld.Header(session), snapshot, SaveFormat.Deflate));
            return GameSession.Restore(decoded, baseField, cover);
        }

        private static string Describe(Bank bank) => string.Join(";", bank.Loans.Select(l => $"{l} {l.MonthlyPaymentTaler} {l.Taken:yyyy-MM-dd}"));

        [Test]
        public void RoundTrip_TwoLoans_TakeTheSamePayments()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            session.BalanceTaler = 2_000_000;
            Assert.IsTrue(session.Bank.TakeLoan(100_000, 1).IsOk);
            Assert.IsTrue(session.Bank.TakeLoan(150_000, 2).IsOk);
            var restored = Reload(session, baseField, cover);
            Assert.AreEqual(2, restored.Bank.Loans.Count);
            Assert.AreEqual(Describe(session.Bank), Describe(restored.Bank));
            Assert.AreEqual(session.Bank.Collateral.TotalTaler, restored.Bank.Collateral.TotalTaler);
            Assert.AreEqual(session.Bank.NextLoanId, restored.Bank.NextLoanId);

            var today = session.Calendar.LocalDateTime.Date;
            var nextFirst = new DateTime(today.Year, today.Month, 1).AddMonths(1);
            session.Bank.OnDayChanged(nextFirst, session.BalanceTaler);
            restored.Bank.OnDayChanged(nextFirst, restored.BalanceTaler);
            Assert.AreEqual(Describe(session.Bank), Describe(restored.Bank));
            Assert.AreEqual(session.BalanceTaler, restored.BalanceTaler);
            Assert.AreEqual(11, restored.Bank.Loans[0].PaymentsLeft);
        }

        [Test]
        public void RoundTrip_DuringAWarning_RaisesNothingAgain()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            session.BalanceTaler = -900_000;
            session.Bank.NegativeDays = 43;
            session.Bank.WarningDaysLeft = 17;
            session.Bank.RaisedWarnings = BankWarnings.FirstNegativeDay | BankWarnings.ForcedLoanSoon;
            var restored = Reload(session, baseField, cover);
            Assert.AreEqual(DebtStatus.BankruptcyWarning, restored.Bank.Status);
            Assert.AreEqual(17, restored.Bank.WarningDaysLeft);
            Assert.AreEqual(43, restored.Bank.NegativeDays);
            Assert.AreEqual(session.Bank.RaisedWarnings, restored.Bank.RaisedWarnings);
            var raised = 0;
            restored.Bank.Raised += _ => raised++;
            restored.Bank.OnDayChanged(restored.Calendar.LocalDateTime.Date.AddDays(1), restored.BalanceTaler);
            Assert.AreEqual(16, restored.Bank.WarningDaysLeft);
            Assert.AreEqual(0, raised);
        }

        [Test]
        public void OlderSave_LoadsWithNoLoans_AndCollateralFromThePriceList()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var body = JObject.Parse(SaveFormat.ToJson(session.Capture()));
            body.Remove("Bank");
            var migrated = Migrations.Run(body, 33);
            var restored = GameSession.Restore(migrated.ToObject<SaveSnapshot>(Newtonsoft.Json.JsonSerializer.Create(SaveFormat.Settings)), baseField, cover);
            Assert.AreEqual(0, restored.Bank.Loans.Count);
            Assert.AreEqual(0, restored.Bank.NegativeDays);
            Assert.AreEqual(DebtStatus.Normal, restored.Bank.Status);
            var tow = restored.Lifts.TowLifts.First();
            var lift = new StructureRef(StructureKind.Lift, tow.Id);
            Assert.Greater(restored.LinePriceOf(tow.Id), 0);
            Assert.AreEqual(restored.LinePriceOf(tow.Id), restored.Bank.Collateral.Of(lift));
            for (var i = 0; i < 200; i++)
            {
                restored.Step();
            }
        }
    }
}
