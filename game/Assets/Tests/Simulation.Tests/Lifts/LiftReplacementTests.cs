using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Structures;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>lift-replacement spec (game-play-lift-upgrades tasks 5.1–5.3, design §4).</summary>
    public sealed class LiftReplacementTests
    {
        private static GameSession QuietWorld()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0.0;
            session.Ledger.Receive(50_000_000, Mogul.Simulation.Economy.Finance.FinanceCategory.OtherIncome);
            return session;
        }

        /// <summary>Runs the session until lift <paramref name="liftId"/> has no works left (at most 40 game days).</summary>
        private static void RunWorksOut(GameSession session, int liftId)
        {
            var until = session.Calendar.GameSeconds + 40 * LiftWorksJob.SecondsPerDay;
            while (session.LiftWorks.HasWorks(liftId) && session.Calendar.GameSeconds < until)
            {
                session.Step();
            }

            Assert.IsFalse(session.LiftWorks.HasWorks(liftId), "the works finish");
        }

        // --- 5.1 Eligible types ----------------------------------------------------------------------------------------

        [Test]
        public void ButtonLift_CanBecomeTBarGondolaOrCableCar()
        {
            Assert.That(LiftReplacement.Targets(TowLiftCatalogue.ButtonId), Is.EqualTo(new[]
            {
                TowLiftCatalogue.TBarId,
                GondolaLiftCatalogue.Gondola8Id, GondolaLiftCatalogue.Gondola10Id,
                CableCarCatalogue.CableCar80Id, CableCarCatalogue.CableCar100Id, CableCarCatalogue.CableCar150Id,
            }));
        }

        [Test]
        public void Gondola10_CanOnlyBecomeACableCar()
        {
            Assert.That(LiftReplacement.Targets(GondolaLiftCatalogue.Gondola10Id), Is.EqualTo(new[]
            {
                CableCarCatalogue.CableCar80Id, CableCarCatalogue.CableCar100Id, CableCarCatalogue.CableCar150Id,
            }));
            Assert.That(LiftReplacement.Targets(CableCarCatalogue.CableCar150Id), Is.Empty, "nothing above the largest cable car");
        }

        [Test]
        public void SessionTargets_FollowTheLiftsType()
        {
            var session = QuietWorld();
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            Assert.That(session.ReplacementTargets(button.Id), Does.Contain(TowLiftCatalogue.TBarId));
            Assert.That(session.ReplacementTargets(999), Is.Empty);
            Assert.IsNull(session.PlanReplacement(button.Id, TowLiftCatalogue.ButtonId), "not a larger type");
        }

        // --- 5.2 Preview on the existing line ------------------------------------------------------------------------

        [Test]
        public void ButtonToTBar_IsValidOnItsOwnLine()
        {
            var session = QuietWorld();
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            var preview = session.PlanReplacement(button.Id, TowLiftCatalogue.TBarId);

            Assert.IsNotNull(preview);
            Assert.IsTrue(preview.IsValid, string.Join(", ", preview.TowPlan.Issues.Select(i => i.Kind)));
            Assert.AreEqual(session.LinePriceOf(button.Id), preview.OldLinePrice);
            Assert.AreEqual(PriceList.ReplacementPrice(preview.LinePrice, preview.OldLinePrice), preview.Price);
            Assert.AreEqual(3, preview.WorkDays);
            Assert.Greater(preview.Capacity, 0f);
        }

        [Test]
        public void ButtonToTBar_TooShortLine_IsInvalid()
        {
            var session = QuietWorld();
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 200f);
            var preview = session.PlanReplacement(button.Id, TowLiftCatalogue.TBarId);

            Assert.IsFalse(preview.IsValid);
            Assert.That(preview.TowPlan.Issues.Select(i => i.Kind), Does.Contain(TowLineIssueKind.TooShort));
            Assert.IsFalse(session.ConfirmReplacement(button.Id, TowLiftCatalogue.TBarId, out _), "an invalid replacement is refused");
            Assert.IsFalse(session.LiftWorks.HasWorks(button.Id));
        }

        [Test]
        public void LargerStationOnABuilding_IsInvalid()
        {
            var session = QuietWorld();
            session.DebugInvent(GondolaLiftCatalogue.ResearchId);
            var basePoint = new float2(400f, 280f);
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, basePoint, 1200f);
            var clean = session.PlanReplacement(tbar.Id, GondolaLiftCatalogue.Gondola8Id);
            Assert.IsTrue(clean.IsValid, "the gondola fits before anything is built: "
                + string.Join(", ", clean.GondolaPlan.Issues.Select(i => i.Kind)));

            // Put an apartment next to the T-bar's small base where the gondola's larger station would stand.
            var design = ApartmentCatalogue.All.First();
            var blocked = false;
            for (var dz = -10f; dz <= 40f && !blocked; dz += 5f)
            {
                for (var dx = -50f; dx <= 50f && !blocked; dx += 5f)
                {
                    var built = new BuildApartmentCommand(design.Id, basePoint + new float2(dx, dz), 0f).Execute(session);
                    if (!built.Built)
                    {
                        continue;
                    }

                    var preview = session.PlanReplacement(tbar.Id, GondolaLiftCatalogue.Gondola8Id);
                    blocked = preview.GondolaPlan.Issues.Any(i => i.Kind == GondolaIssueKind.Building);
                    if (blocked)
                    {
                        Assert.IsFalse(preview.IsValid);
                    }
                }
            }

            Assert.IsTrue(blocked, "an apartment next to the base blocks the gondola station");
        }

        // --- 5.3 Confirming and finishing ----------------------------------------------------------------------------

        [Test]
        public void Confirm_ChargesThePriceAndStartsReplacementWorks()
        {
            var session = QuietWorld();
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            var preview = session.PlanReplacement(button.Id, TowLiftCatalogue.TBarId);
            var before = session.BalanceTaler;

            Assert.IsTrue(session.ConfirmReplacement(button.Id, TowLiftCatalogue.TBarId, out var paid), paid.Kind.ToString());
            Assert.AreEqual(before - preview.Price, session.BalanceTaler);
            var job = session.LiftWorks.Find(button.Id);
            Assert.AreEqual(LiftWorksKind.Replacement, job.Kind);
            Assert.AreEqual(TowLiftCatalogue.TBarId, job.Replacement.TargetTypeId);
            Assert.IsFalse(session.ConfirmReplacement(button.Id, TowLiftCatalogue.TBarId, out _), "not twice");
        }

        [Test]
        public void Confirm_WithoutMoney_IsRefused()
        {
            var session = MaintenanceTestWorld.Session();
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            session.BalanceTaler = 10;

            Assert.IsFalse(session.ConfirmReplacement(button.Id, TowLiftCatalogue.TBarId, out var paid));
            Assert.IsFalse(paid.IsOk);
            Assert.AreEqual(10, session.BalanceTaler);
            Assert.IsFalse(session.LiftWorks.HasWorks(button.Id));
        }

        [Test]
        public void FinishedReplacement_KeepsIdNameAndSlopeConnections()
        {
            var session = QuietWorld();
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            var id = button.Id;
            var slope = session.BuildSlope(new SlopeRequest(new float2(440f, 840f), 120f, new float2(440f, 370f), 100f));
            Assert.IsTrue(slope.Built, string.Join(", ", slope.Estimate.Plan.Issues.Select(i => i.Text)) + " " + slope.Paid.Kind);
            var top = session.SlopeNetwork.FindZone(slope.Slope.StartZoneId);
            var bottom = session.SlopeNetwork.FindZone(slope.Slope.EndZoneId);
            Assert.That(top.ExitLifts, Does.Contain(id), "precondition: the slope starts at the lift's exit");
            var name = session.Facts.For(new StructureRef(StructureKind.Lift, id)).Name;

            Assert.IsTrue(session.ConfirmReplacement(id, TowLiftCatalogue.TBarId, out var paid), paid.Kind.ToString());
            RunWorksOut(session, id);

            Assert.AreEqual(TowLiftCatalogue.TBarId, session.Lifts.TypeIdOf(id), "the new type stands under the old id");
            Assert.AreEqual(1, session.Lifts.TowLifts.Count);
            Assert.AreEqual(name, session.Lifts.NameOf(id), "the name is kept");
            Assert.AreEqual(name, session.Facts.For(new StructureRef(StructureKind.Lift, id)).Name);
            Assert.That(session.SlopeNetwork.FindZone(top.Id).ExitLifts, Does.Contain(id), "the slope still starts at its exit");
            Assert.That(session.SlopeNetwork.FindZone(bottom.Id).EntranceLifts, Does.Contain(id), "and still ends at its entrance");
        }

        [Test]
        public void FinishedReplacement_DropsUpgradesAndStartsAtFullCondition()
        {
            var session = QuietWorld();
            session.DebugInvent(GondolaLiftCatalogue.ResearchId);
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 280f), 1200f);
            Assert.IsTrue(session.DebugFitUpgrade(tbar.Id, LiftUpgradeCatalogue.ExtraCarriersId));

            Assert.IsTrue(session.ConfirmReplacement(tbar.Id, GondolaLiftCatalogue.Gondola8Id, out var paid), paid.Kind.ToString());
            RunWorksOut(session, tbar.Id);

            Assert.AreEqual(GondolaLiftCatalogue.Gondola8Id, session.Lifts.TypeIdOf(tbar.Id));
            Assert.IsEmpty(session.Lifts.TowLifts);
            Assert.IsEmpty(session.LiftUpgrades.FittedOn(tbar.Id), "upgrades do not carry over");
            Assert.AreEqual(LiftCondition.Full, session.Maintenance.ConditionOf(tbar.Id).Percent, 1e-9);
        }
    }
}
