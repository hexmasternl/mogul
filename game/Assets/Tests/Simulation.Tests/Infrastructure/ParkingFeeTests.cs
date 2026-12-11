using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The parking fee, the willingness to pay and the Parking income (parking-fees spec; game-play-parking-lot-upgrade 4.1).</summary>
    public sealed class ParkingFeeTests
    {
        internal const long Day = 10;

        /// <summary>A day visitor group that chooses its lot when its car enters (no lot yet).</summary>
        internal static VisitorGroup ChoosingGroup(GameSession session, double arriveHour, float tolerance = 1f, bool seasonHolder = false)
        {
            var group = session.Visitors.Registry.AddGroup(new VisitorGroup
            {
                Kind = VisitorKind.DayVisitor,
                HomeKind = VisitorHomeKind.ParkingLot,
                HomeId = -1,
                StayStartDay = Day,
                StayDays = 1,
                ArriveAt = VisitorSystem.At(Day, arriveHour),
                LeaveAt = VisitorSystem.At(Day, 17.0),
                Tolerance = tolerance,
            });
            if (seasonHolder)
            {
                session.Visitors.Registry.AddMember(group, new Visitor { IsSeasonHolder = true });
            }

            return group;
        }

        internal static void Run(GameSession session, double fromHour, double toHour)
        {
            for (var t = VisitorSystem.At(Day, fromHour); t < VisitorSystem.At(Day, toHour); t += 5)
            {
                session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, t, t + 5);
            }
        }

        [Test]
        public void NewGame_StartsAtTheDefaultFee()
        {
            var session = RoadTests.Session();
            Assert.AreEqual(2, session.ParkingFees.FeeTaler);
        }

        [Test]
        public void OutOfRange_IsLimited()
        {
            var session = RoadTests.Session();
            Assert.AreEqual(50, session.SetParkingFee(80));
            Assert.AreEqual(50, session.ParkingFees.FeeTaler);
            Assert.AreEqual(0, session.SetParkingFee(-4));
        }

        [TestCase(1, 1f, 3.0)]
        [TestCase(6, 1f, 4.5)]
        [TestCase(30, 1f, 10.0)]
        [TestCase(11, 0.85f, 5.1)]
        [TestCase(0, 1f, 3.0)]
        public void Willingness_GrowsWithTheLifts(int lifts, float tolerance, double taler)
        {
            var fees = new ParkingFees(BalanceCatalogue.Shipped.Parking);
            Assert.AreEqual(taler, fees.WillingnessTaler(lifts, tolerance), 1e-4);
        }

        [Test]
        public void WillingnessFromTheFile_ReachesTheGame()
        {
            var doc = Mogul.Tests.Economy.BalanceValidatorTests.ShippedDocument();
            doc["parking"]["willingness"][0]["taler"] = 4;
            var fees = new ParkingFees(BalanceFile.Parse(doc).Parking);
            Assert.AreEqual(4, fees.WillingnessTaler(1, 1f), 1e-9);
        }

        [Test]
        public void OnePaymentPerCar_BookedAsParkingWithTheLot()
        {
            var (session, lot) = CarTests.ConnectedLot();
            session.SetParkingFee(3);
            var group = ChoosingGroup(session, 9.0);
            var income = session.Finance.Today.Of(FinanceCategory.Parking);
            Run(session, 6.0, 9.5);
            var car = session.Cars.OfGroup(group.Id);
            Assert.IsNotNull(car);
            Assert.AreEqual(CarState.Parked, car.State);
            Assert.AreEqual(income + 3, session.Finance.Today.Of(FinanceCategory.Parking), "one Parking booking of Tl 3");
            Assert.AreEqual(3, session.Finance.Today.Structures[lot.Structure].Income, "with the lot it parked at");

            session.Visitors.Registry.RemoveGroup(group.Id); // the group leaves in the afternoon
            Run(session, 9.5, 10.5);
            Assert.AreEqual(income + 3, session.Finance.Today.Of(FinanceCategory.Parking), "leaving pays nothing more");
        }

        [Test]
        public void SeasonPassHolders_PayToo()
        {
            var (session, lot) = CarTests.ConnectedLot();
            session.SetParkingFee(3);
            ChoosingGroup(session, 9.0, 1.1f, seasonHolder: true);
            Run(session, 6.0, 9.5);
            Assert.AreEqual(3, session.Finance.Today.Of(FinanceCategory.Parking));
            Assert.AreEqual(1, session.Cars.ParkedAt(lot.Id));
        }

        [Test]
        public void AFreeLot_BooksNothing()
        {
            var (session, lot) = CarTests.ConnectedLot();
            session.SetParkingFee(0);
            ChoosingGroup(session, 9.0);
            Run(session, 6.0, 9.5);
            Assert.AreEqual(1, session.Cars.ParkedAt(lot.Id));
            Assert.AreEqual(0, session.Finance.Today.Of(FinanceCategory.Parking));
        }

        [Test]
        public void LotIncome_FiftyCarsAtTl3()
        {
            var (session, lot) = CarTests.ConnectedLot();
            session.SetParkingFee(3);
            for (var i = 0; i < 50; i++)
            {
                ChoosingGroup(session, 8.0 + i * 0.02);
            }

            Run(session, 6.0, 10.0);
            Assert.AreEqual(50, session.Cars.ParkedAt(lot.Id));
            Assert.AreEqual(150, session.Finance.Today.Structures[lot.Structure].Income, "the lot's income today");
            Assert.AreEqual(150, session.Finance.Today.Of(FinanceCategory.Parking), "today's Parking total");
        }

        [Test]
        public void EveryCategoryIsClassified_ParkingIsIncome()
        {
            Assert.AreEqual(FinanceCategoryKind.Income, FinanceCategories.KindOf(FinanceCategory.Parking));
            Assert.AreEqual("Parking", FinanceCategories.DisplayName(FinanceCategory.Parking));
            Assert.AreEqual(16, (int)FinanceCategory.Parking, "appended");
            var all = FinanceCategories.All.ToList();
            Assert.AreEqual(FinanceCategories.Count, all.Distinct().Count());
            Assert.AreEqual(all.IndexOf(FinanceCategory.OtherIncome) - 1, all.IndexOf(FinanceCategory.Parking), "Parking is listed before Other income");
            Assert.IsTrue(all.Take(7).All(FinanceCategories.IsIncome), "income first");
        }

        [Test]
        public void OlderSave_KeepsItsCategories()
        {
            var session = RoadTests.Session();
            session.Ledger.Receive(700, FinanceCategory.OtherIncome);
            session.Ledger.Receive(300, FinanceCategory.LiftPasses);
            var snapshot = session.Capture();
            snapshot.Finance.Today.ByCategory = snapshot.Finance.Today.ByCategory.Take(16).ToArray(); // before the Parking category
            var restored = RoadTests.Session();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(snapshot)));
            Assert.AreEqual(700, restored.Finance.Today.Of(FinanceCategory.OtherIncome));
            Assert.AreEqual(300, restored.Finance.Today.Of(FinanceCategory.LiftPasses));
            Assert.AreEqual(0, restored.Finance.Today.Of(FinanceCategory.Parking));
        }
    }
}
