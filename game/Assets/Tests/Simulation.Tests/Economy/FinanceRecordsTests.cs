using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Economy
{
    /// <summary>Finance records, tagging and running-cost parts (game-play-finance-panel tasks 1.3, 2.x, 3.1-3.3).</summary>
    public sealed class FinanceRecordsTests
    {
        private static readonly StructureRef LiftA = new StructureRef(StructureKind.Lift, 1);
        private static readonly StructureRef LiftB = new StructureRef(StructureKind.Lift, 2);
        private static readonly StructureRef LiftC = new StructureRef(StructureKind.Lift, 3);
        private static readonly StructureRef Hotel = new StructureRef(StructureKind.Hotel, 1);

        private DateTime _date;
        private Ledger _ledger;
        private FinanceRecords _records;

        [SetUp]
        public void SetUp() => Start(new DateTime(2027, 1, 15));

        private void Start(DateTime date)
        {
            _date = date;
            _ledger = new Ledger(500_000);
            _records = new FinanceRecords(_ledger, () => _date);
            _ = _records.Date;
        }

        private void NextDay(Func<int, int> rise = null)
        {
            _date = _date.AddDays(1);
            _records.OnDayChanged(_date, _ledger.BalanceTaler, rise ?? (_ => 100));
        }

        [Test]
        public void Totals_AddUp()
        {
            _ledger.Receive(12_000, FinanceCategory.LiftPasses);
            _ledger.Book(3_400, FinanceCategory.RunningCosts);
            _ledger.Book(460, FinanceCategory.Wages);
            Assert.AreEqual(12_000, _records.Today.Of(FinanceCategory.LiftPasses));
            Assert.AreEqual(3_400, _records.Today.Of(FinanceCategory.RunningCosts));
            Assert.AreEqual(460, _records.Today.Of(FinanceCategory.Wages));
            Assert.AreEqual(8_140, _records.Today.Result);
            Assert.AreEqual(508_140, _ledger.BalanceTaler);
        }

        /// <summary>finance-records "Totals add up with a loan" (game-play-bank-loans 1.2).</summary>
        [Test]
        public void Totals_AddUp_WithALoan()
        {
            _ledger.ReceiveFinancing(1_200_000);
            _ledger.Book(3_400, FinanceCategory.RunningCosts);
            Assert.AreEqual(1_200_000, _records.Today.Of(FinanceCategory.LoanReceived));
            Assert.AreEqual(0, _records.Today.Income);
            Assert.AreEqual(-3_400, _records.Today.Result);
            Assert.AreEqual(1_696_600, _ledger.BalanceTaler);
            Assert.AreEqual(_ledger.BalanceTaler - 500_000, _records.Today.Result + _records.Today.NetFinancing);
            _ledger.PayFinancing(97_729);
            Assert.AreEqual(97_729, _records.Today.Of(FinanceCategory.LoanRepaid));
            Assert.AreEqual(-3_400, _records.Today.Result);
            Assert.AreEqual(_ledger.BalanceTaler - 500_000, _records.Today.Result + _records.Today.NetFinancing);
        }

        /// <summary>finance-records "Loan month": a loan never changes the monthly result (game-play-bank-loans 1.2).</summary>
        [Test]
        public void LoanMonth_ResultIgnoresTheLoan()
        {
            _ledger.Receive(400_000, FinanceCategory.LiftPasses);
            _ledger.Book(300_000, FinanceCategory.Wages);
            _ledger.ReceiveFinancing(1_000_000);
            _ledger.PayFinancing(50_000);
            var month = FinanceRecords.MonthIndexOf(_date);
            Assert.AreEqual(100_000, _records.MonthIncome[month] - _records.MonthExpenses[month]);
            Assert.AreEqual(100_000, _records.ThisMonth.Result);
            Assert.AreEqual(100_000, _records.Season.Result);
        }

        [Test]
        public void Hotel_Profit_IsIncomeMinusRunningCosts_AndBuildCostIsSeparate()
        {
            _ledger.Receive(3_000, FinanceCategory.Accommodation, Hotel);
            _ledger.Book(1_100, FinanceCategory.RunningCosts, Hotel);
            _ledger.Book(9_000, FinanceCategory.Construction);
            _records.AssignBuildCost(Hotel, 9_000);
            var t = _records.ThisMonth.Structures[Hotel];
            Assert.AreEqual(3_000, t.Income);
            Assert.AreEqual(1_100, t.RunningCosts);
            Assert.AreEqual(1_900, t.Profit);
            Assert.AreEqual(9_000, t.BuildCost);
        }

        [Test]
        public void ResortWideBookings_AreNotSpreadOverStructures()
        {
            _ledger.Book(460, FinanceCategory.Wages);
            Assert.AreEqual(0, _records.Today.Structures.Count);
        }

        [Test]
        public void NewMonth_ClearsTheMonth_KeepsTheSeason()
        {
            Start(new DateTime(2027, 1, 31));
            _ledger.Receive(100, FinanceCategory.LiftPasses);
            NextDay();
            Assert.AreEqual(new DateTime(2027, 2, 1), _records.Date);
            Assert.AreEqual(0, _records.ThisMonth.Income);
            Assert.AreEqual(0, _records.Today.Income);
            Assert.AreEqual(100, _records.Season.Income);
            Assert.AreEqual(100, _records.MonthIncome[2], "January is the third month of the season year");
        }

        [Test]
        public void NewSeasonYear_ClearsSeason_KeepsMonthlyHistory()
        {
            Start(new DateTime(2027, 10, 31));
            _ledger.Receive(500, FinanceCategory.LiftPasses);
            _ledger.Book(200, FinanceCategory.Wages);
            NextDay();
            Assert.AreEqual(0, _records.Season.Income);
            Assert.AreEqual(2026, _records.History.Count == 1 ? _records.History[0].StartYear : -1);
            Assert.AreEqual(500, _records.History[0].Income[11]);
            Assert.AreEqual(200, _records.History[0].Expenses[11]);
            Assert.AreEqual(0, _records.MonthIncome[11]);
            Assert.AreEqual(2027, _records.SeasonStartYear);
            Assert.AreEqual(0, _records.DayOfSeason);
        }

        [Test]
        public void ClosingBalance_IsStoredForTheEndedDay()
        {
            Start(new DateTime(2027, 1, 14));
            _ledger.Set(842_300);
            NextDay();
            Assert.AreEqual(842_300, _records.ClosingBalances[FinanceRecords.DayOfSeasonOf(new DateTime(2027, 1, 14))]);
            Assert.AreEqual(FinanceRecords.NoBalance, _records.ClosingBalances[FinanceRecords.DayOfSeasonOf(new DateTime(2027, 1, 20))]);
        }

        [Test]
        public void LeapYear_FebruaryHas29Days_AndTheSeasonYearHas366()
        {
            Start(new DateTime(2028, 2, 28));
            NextDay();
            Assert.AreEqual(new DateTime(2028, 2, 29), _records.Date);
            Assert.AreEqual(FinanceRecords.DayOfSeasonOf(new DateTime(2028, 2, 28)) + 1, _records.DayOfSeason);
            Assert.AreEqual(365, FinanceRecords.DayOfSeasonOf(new DateTime(2028, 10, 31)));
            Start(new DateTime(2028, 2, 29));
            _ledger.Receive(10, FinanceCategory.LiftPasses);
            NextDay();
            Assert.AreEqual(new DateTime(2028, 3, 1), _records.Date);
            Assert.AreEqual(0, _records.ThisMonth.Income);
        }

        [Test]
        public void LiftPassShare_TwoLifts_ByRidesTimesRise_AndBalanceUnchanged()
        {
            _ledger.Receive(1_000, FinanceCategory.LiftPasses);
            Ride(LiftA, 100);
            Ride(LiftB, 100);
            var balance = _ledger.BalanceTaler;
            NextDay(id => id == 1 ? 100 : 300);
            Assert.AreEqual(250, _records.LastShares[1]);
            Assert.AreEqual(750, _records.LastShares[2]);
            Assert.AreEqual(250, _records.ThisMonth.Structures[LiftA].Income);
            Assert.AreEqual(750, _records.Season.Structures[LiftB].Income);
            Assert.AreEqual(balance, _ledger.BalanceTaler);
            Assert.AreEqual(1_000, _records.Season.Of(FinanceCategory.LiftPasses), "the category total is not touched");
        }

        [Test]
        public void LiftPassShare_Rounding_RemainderGoesToTheLowestIdOnATie()
        {
            _ledger.Receive(100, FinanceCategory.LiftPasses);
            Ride(LiftA, 10);
            Ride(LiftB, 10);
            Ride(LiftC, 10);
            NextDay(_ => 200);
            Assert.AreEqual(34, _records.LastShares[1]);
            Assert.AreEqual(33, _records.LastShares[2]);
            Assert.AreEqual(33, _records.LastShares[3]);
        }

        [Test]
        public void LiftPassShare_NoRides_SharesNothing()
        {
            _ledger.Receive(100, FinanceCategory.LiftPasses);
            NextDay();
            Assert.AreEqual(0, _records.LastShares.Count);
            Assert.AreEqual(0, _records.Season.Structures.Count);
        }

        private void Ride(StructureRef lift, int times)
        {
            for (var i = 0; i < times; i++)
            {
                _records.RecordRide(lift.Id);
            }
        }

        // --- tagging and running-cost parts on a session ------------------------------------------------------------

        private static GameSession NewSession()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            return new GameSession(terrain, terrain.RemovedTrees);
        }

        private static TowLift Build(GameSession session, string typeId, float x = 0f)
        {
            var b = Base + new Unity.Mathematics.float2(x, 0f);
            var result = new BuildTowLiftCommand(typeId, b, b + (TopFor(300f, 15f) - Base)).Execute(session);
            Assert.IsTrue(result.Built, string.Join(", ", result.Plan.Issues));
            return result.Lift;
        }

        [Test]
        public void BuildingALift_BooksConstruction_ForThatLift()
        {
            var session = NewSession();
            var booked = new List<FinanceBooking>();
            session.Ledger.Booked += booked.Add;
            var lift = Build(session, TowLiftCatalogue.TBarId);
            var price = Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Start.BalanceTaler - session.BalanceTaler;
            Assert.AreEqual(1, booked.FindAll(b => b.Category == FinanceCategory.Construction).Count);
            Assert.AreEqual(price, session.Finance.Today.Of(FinanceCategory.Construction));
            Assert.AreEqual(price, session.Finance.Today.Structures[new StructureRef(StructureKind.Lift, lift.Id)].BuildCost);
        }

        [Test]
        public void RunningCosts_OnePartPerLift_AddUpToTheDrop()
        {
            var session = NewSession();
            var a = Build(session, TowLiftCatalogue.ButtonId);
            var b = Build(session, TowLiftCatalogue.TBarId, 100f);
            var rates = new List<RunningCostRate>();
            session.CollectRunningCostRates(rates);
            Assert.AreEqual(2, rates.Count);
            double sum = 0;
            foreach (var r in rates)
            {
                Assert.AreEqual(FinanceCategory.RunningCosts, r.Category);
                Assert.IsTrue(r.Structure.HasValue);
                sum += r.PerHourTaler;
            }

            Assert.AreEqual(session.RunningCostPerHourTaler(), sum, 1e-9);
            var parts = new List<FinanceBooking>();
            session.Ledger.Booked += parts.Add;
            var before = session.BalanceTaler;
            for (var i = 0; i < 2_400; i++) // one game hour
            {
                session.Step();
            }

            var running = parts.FindAll(p => p.Category == FinanceCategory.RunningCosts);
            Assert.AreEqual(2, running.Count);
            long total = 0;
            foreach (var p in running)
            {
                total += p.Amount;
            }

            Assert.AreEqual(before + total, session.BalanceTaler);
            CollectionAssert.AreEquivalent(
                new[] { new StructureRef(StructureKind.Lift, a.Id), new StructureRef(StructureKind.Lift, b.Id) },
                running.ConvertAll(p => p.Structure.Value));
        }

        [Test]
        public void NothingFallsThrough_ADayWithALiftBooksNoOther()
        {
            var session = NewSession();
            Build(session, TowLiftCatalogue.ButtonId);
            var other = 0;
            session.Ledger.Booked += b =>
            {
                if (b.Category == FinanceCategory.OtherIncome || b.Category == FinanceCategory.OtherExpenses)
                {
                    other++;
                }
            };
            for (var i = 0; i < 14_400; i++)
            {
                session.Step();
            }

            Assert.AreEqual(0, other);
            Assert.Greater(session.Finance.Season.Of(FinanceCategory.RunningCosts), 0);
        }

        [Test]
        public void Speed_SameTotalsAtTwoGameSpeeds()
        {
            long Run(double frameSeconds)
            {
                var session = NewSession();
                Build(session, TowLiftCatalogue.ButtonId);
                while (session.Clock.Steps < 3 * 24 * 600)
                {
                    session.Advance(frameSeconds);
                }

                return session.Finance.Season.Of(FinanceCategory.RunningCosts) * 1_000_000_000L + session.BalanceTaler;
            }

            Assert.AreEqual(Run(1.0 / 60.0), Run(5.0 / 60.0));
        }
    }
}
