using System.Linq;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Grooming;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Converting to a winch groomer" (task 2.5).</summary>
    public sealed class WinchConversionTests
    {
        [Test]
        public void Convert_ChargesTl40000_AndLeavesOneStandardAndOneWinch()
        {
            var session = MaintenanceTestWorld.Session();
            var garage = MaintenanceTestWorld.Garage(session, new float2(1200f, 150f));
            session.Research.Invent(GroomingRules.GroomingBasicsResearchId);
            session.Research.Invent(GroomingRules.WinchResearchId);
            var balance = session.BalanceTaler;

            Assert.That(session.ConvertToWinchGroomer(garage.Id, 1), Is.EqualTo(WinchConversionResult.Converted));

            Assert.That(session.BalanceTaler, Is.EqualTo(balance - 40_000));
            var kinds = session.Grooming.GroomersAt(garage.Id).Select(g => g.Kind).ToArray();
            CollectionAssert.AreEqual(new[] { GroomerKind.Standard, GroomerKind.Winch }, kinds);
            Assert.That(session.ConvertToWinchGroomer(garage.Id, 1), Is.EqualTo(WinchConversionResult.AlreadyWinch), "one-way, once");
            Assert.That(session.BalanceTaler, Is.EqualTo(balance - 40_000));
        }

        [Test]
        public void BeforeTheInvention_IsRefused_AndNothingIsCharged()
        {
            var session = MaintenanceTestWorld.Session();
            var garage = MaintenanceTestWorld.Garage(session, new float2(1200f, 150f));
            var balance = session.BalanceTaler;

            Assert.That(session.ConvertToWinchGroomer(garage.Id, 0), Is.EqualTo(WinchConversionResult.NotInvented));
            Assert.That(session.BalanceTaler, Is.EqualTo(balance));
            Assert.That(session.Grooming.KindOf(garage.Id, 0), Is.EqualTo(GroomerKind.Standard));
        }

        [Test]
        public void WithoutMoney_IsRefused()
        {
            var session = MaintenanceTestWorld.Session();
            var garage = MaintenanceTestWorld.Garage(session, new float2(1200f, 150f));
            session.Research.Invent(GroomingRules.GroomingBasicsResearchId);
            session.Research.Invent(GroomingRules.WinchResearchId);
            session.Ledger.Book(session.BalanceTaler - 39_999, FinanceCategory.OtherExpenses);

            Assert.That(session.ConvertToWinchGroomer(garage.Id, 0), Is.EqualTo(WinchConversionResult.NotEnoughMoney));
            Assert.That(session.BalanceTaler, Is.EqualTo(39_999));
            Assert.That(session.Grooming.KindOf(garage.Id, 0), Is.EqualTo(GroomerKind.Standard));
        }

        [Test]
        public void DuringARun_TheGroomerOutOnTheSlopes_IsRefused()
        {
            var session = NightRunStepTests.Resort(1, out _);
            session.Research.Invent(GroomingRules.GroomingBasicsResearchId);
            session.Research.Invent(GroomingRules.WinchResearchId);
            session.Grooming.Step(At(12, 3, 18, 59), At(12, 3, 19));
            var route = session.Grooming.CurrentRun.Routes.Single(r => r.Legs.Count > 0);
            session.Calendar.Set(At(12, 3, 19, 30));
            var balance = session.BalanceTaler;

            Assert.That(session.ConvertToWinchGroomer(route.GarageId, route.Index), Is.EqualTo(WinchConversionResult.NotAtGarage));
            Assert.That(session.BalanceTaler, Is.EqualTo(balance));
            var idle = route.Index == 0 ? 1 : 0;
            Assert.That(session.ConvertToWinchGroomer(route.GarageId, idle), Is.EqualTo(WinchConversionResult.Converted), "the other groomer is at home");
        }
    }
}
