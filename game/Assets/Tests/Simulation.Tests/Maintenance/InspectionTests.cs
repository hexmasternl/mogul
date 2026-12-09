using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>
    /// game-play-lift-inspections: certificates and the run gate, the schedule, the pass chance and the results, the
    /// mechanics hook and major incidents (specs/lift-inspections, lift-condition and resort-reputation deltas).
    /// </summary>
    public sealed class InspectionTests
    {
        internal static long At(int year, int month, int day, int hour = 0, int minute = 0) =>
            InspectionSystem.ToGameSeconds(new DateTime(year, month, day, hour, minute, 0));

        internal static GameSession World(long start)
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0;
            session.Maintenance.WearScale = 0;
            session.Calendar.Set(start);
            return session;
        }

        internal static void RunTo(GameSession session, long gameSeconds)
        {
            var guard = 0;
            while (session.Calendar.GameSeconds < gameSeconds && guard++ < 3_000_000)
            {
                session.Step();
            }
        }

        private static uint SeedWhere(Func<float, bool> accept)
        {
            for (uint seed = 1; seed < 1_000_000; seed++)
            {
                var r = new Unity.Mathematics.Random(seed);
                var state = r.state;
                if (accept(r.NextFloat() * 100f))
                {
                    return state;
                }
            }

            throw new InvalidOperationException("no seed");
        }

        /// <summary>A seed whose first inspection draw passes any chance of 5 % or more.</summary>
        internal static readonly uint PassSeed = SeedWhere(v => v < 5f);

        /// <summary>A seed whose first inspection draw fails any chance below 99 %.</summary>
        internal static readonly uint FailSeed = SeedWhere(v => v >= 99f);

        internal static TowLift TBar(GameSession session, float x = 500f) => MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(x, 300f), 600f);

        // ---- 1. certificates and the run gate -----------------------------------------------------------------

        [Test]
        public void EveryBuiltLiftKind_GetsAValidCertificate_InAscendingIdOrder()
        {
            var session = World(At(2026, 11, 3, 10));
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(300f, 300f), 300f);
            var tbar = TBar(session);
            var chair = MaintenanceTestWorld.Chair(session, new float2(800f, 300f));
            var detachable = MaintenanceTestWorld.Detachable(session, new float2(1100f, 300f));
            var gondola = GondolaMaintenanceTests.Gondola(session, new float2(1500f, 400f));

            var ids = new[] { button.Id, tbar.Id, chair.Id, detachable.Id, gondola.Id };
            foreach (var id in ids)
            {
                var c = session.Inspections.CertificateOf(id);
                Assert.IsNotNull(c, "lift " + id + " has a certificate");
                Assert.AreEqual(CertificateState.Valid, c.State);
                Assert.IsFalse(c.HasBooking);
            }

            CollectionAssert.AreEqual(ids.OrderBy(i => i), session.Inspections.Certificates.Select(c => c.LiftId));
            Assert.IsNull(session.Inspections.CertificateOf(999));
        }

        [Test]
        public void ForgettingALift_DropsItsCertificate_AndTheNextSyncCertifiesItAgain()
        {
            var session = World(At(2026, 11, 3, 10));
            var lift = TBar(session);
            session.Inspections.RunInspection(session.Inspections.CertificateOf(lift.Id), InspectionKind.Yearly, session.Calendar.GameSeconds);
            Assert.AreEqual(2, session.Inspections.CertificateOf(lift.Id).History.Count);

            session.Inspections.Forget(lift.Id);

            Assert.AreEqual(1, session.Inspections.CertificateOf(lift.Id).History.Count, "a fresh acceptance record only");
            Assert.AreEqual(InspectionKind.Acceptance, session.Inspections.CertificateOf(lift.Id).History[0].Kind);
        }

        [Test]
        public void ButtonLiftBuiltInWinter_IsValidUntil31October_WithAFreeAcceptanceInTheHistory()
        {
            var session = World(At(2026, 11, 3, 10));
            var booked = 0L;
            session.Ledger.Booked += (_, amount) => booked += amount == 1_500 ? 1 : 0;

            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(300f, 300f), 300f);

            var c = session.Inspections.CertificateOf(lift.Id);
            Assert.AreEqual(CertificateState.Valid, c.State);
            Assert.AreEqual(At(2027, 11, 1), c.ExpiresAt, "valid until 31 October 2027 24:00");
            Assert.AreEqual(1, c.History.Count);
            Assert.AreEqual(InspectionKind.Acceptance, c.History[0].Kind);
            Assert.IsTrue(c.History[0].Passed);
            Assert.AreEqual(0L, c.History[0].FeeTaler);
            Assert.AreEqual(0L, booked, "no fee is taken");
        }

        [Test]
        public void TBarBuiltInOctober_IsValidUntilTheNextYear_AndGetsNoYearlyInspection()
        {
            var session = World(At(2027, 10, 12, 10));
            var lift = TBar(session);

            Assert.AreEqual(At(2028, 11, 1), session.Inspections.CertificateOf(lift.Id).ExpiresAt);

            RunTo(session, At(2027, 10, 22));
            Assert.AreEqual(1, session.Inspections.CertificateOf(lift.Id).History.Count, "no yearly inspection in October 2027");
        }

        [Test]
        public void ExpiryRule_FollowsTheSeasonYear()
        {
            Assert.AreEqual(At(2027, 11, 1), InspectionSystem.ExpiryAfterPass(At(2027, 1, 14, 9)));
            Assert.AreEqual(At(2028, 11, 1), InspectionSystem.ExpiryAfterPass(At(2027, 10, 22, 7)));
            Assert.AreEqual(At(2028, 11, 1), InspectionSystem.ExpiryAfterPass(At(2027, 12, 1, 7)));
            Assert.AreEqual(At(2027, 11, 1), InspectionSystem.ExpiryEndingSeasonYear(At(2027, 1, 10)));
            Assert.AreEqual(At(2027, 11, 1), InspectionSystem.ExpiryEndingSeasonYear(At(2027, 10, 5)));
            Assert.AreEqual(At(2028, 11, 1), InspectionSystem.ExpiryEndingSeasonYear(At(2027, 11, 5)));
        }

        [Test]
        public void ALiftWithoutAValidCertificate_StopsSmoothly_DoesNotWear_RollsNoBreakdownsAndCostsNothingToRun()
        {
            var session = World(At(2026, 11, 3, 10));
            session.Maintenance.WearScale = 1.0;
            session.Maintenance.BreakdownScale = 0;
            var tow = TBar(session);
            var chair = MaintenanceTestWorld.Chair(session, new float2(800f, 300f));
            var gondola = GondolaMaintenanceTests.Gondola(session, new float2(1500f, 400f));
            var ids = new[] { tow.Id, chair.Id, gondola.Id };
            RunToStable(session, 60);
            foreach (var id in ids)
            {
                Assert.IsTrue(session.Maintenance.ConditionOf(id).Lift.IsDriveOn, "lift " + id + " runs with a valid certificate");
            }

            foreach (var id in ids)
            {
                Assert.IsTrue(session.Inspections.WithdrawAndBook(id));
                Assert.IsFalse(session.Maintenance.ConditionOf(id).Lift.IsDriveOn, "the drive is switched off: the smooth stop starts");
            }

            RunToStable(session, 120); // the coasting is over
            session.Maintenance.BreakdownScale = 1000.0; // would break every running lift
            RunToStable(session, 600);
            foreach (var id in ids)
            {
                var c = session.Maintenance.ConditionOf(id);
                Assert.IsFalse(c.Lift.IsCableMoving, "lift " + id + " came to a stop");
                Assert.AreEqual(LiftStatus.Running, c.Status, "a stopped lift rolls no breakdown");
            }

            var before = ids.Select(id => session.Maintenance.ConditionOf(id).Percent).ToArray();
            RunToStable(session, 600);
            CollectionAssert.AreEqual(before, ids.Select(id => session.Maintenance.ConditionOf(id).Percent), "it does not wear");
            Assert.AreEqual(0.0, session.RunningCostPerHourTaler(), "no running cost is booked");
        }

        internal static void RunToStable(GameSession session, int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                session.Step();
            }
        }

        // ---- 2. pass chance and results -----------------------------------------------------------------------

        [Test]
        public void WellKeptYoungLift_HasA93PercentChance()
        {
            var now = At(2028, 1, 10, 10);
            var session = World(now);
            var lift = TBar(session);
            session.BuildDates.Record(new StructureRef(StructureKind.Lift, lift.Id), At(2026, 11, 10, 10)); // 1 year and 2 months
            session.Maintenance.SetLastServiced(lift.Id, now - 10 * 86_400L);
            session.Inspections.RecordBreakdown(lift.Id, now - 20 * 86_400L);

            var a = session.Inspections.Assess(lift.Id);

            Assert.AreEqual(93.0, a.Chance, 1e-9);
            Assert.IsFalse(a.AutoFail);
            CollectionAssert.AreEquivalent(new[] { "Lift is 1 year old", "1 breakdown in 90 days" }, a.Findings);
        }

        [Test]
        public void NeglectedOldLift_HasA10PercentChance_AndEveryDeductionIsAFinding()
        {
            var now = At(2039, 1, 10, 10);
            var session = World(now);
            var lift = MaintenanceTestWorld.Chair(session, new float2(800f, 300f));
            session.BuildDates.Record(new StructureRef(StructureKind.Lift, lift.Id), At(2026, 11, 10, 10)); // 12 years
            session.Maintenance.SetCondition(lift.Id, 40.0);
            for (var i = 0; i < 6; i++)
            {
                session.Inspections.RecordBreakdown(lift.Id, now - (10 + i) * 86_400L);
            }

            var a = session.Inspections.Assess(lift.Id);

            Assert.AreEqual(10.0, a.Chance, 1e-9);
            CollectionAssert.AreEqual(
                new[] { "Condition 40 % (Poor)", "Lift is 12 years old", "Not serviced in 60 days", "6 breakdowns in 90 days" }, a.Findings);
        }

        [Test]
        public void CriticalBrokenDownOrClosedLift_FailsWithoutARoll()
        {
            var session = World(At(2027, 3, 1, 10));
            var critical = MaintenanceTestWorld.Chair(session, new float2(300f, 300f), 400f);
            var broken = MaintenanceTestWorld.Chair(session, new float2(700f, 300f), 400f);
            var closed = MaintenanceTestWorld.Chair(session, new float2(1100f, 300f), 400f);
            session.Maintenance.SetCondition(critical.Id, 10.0);
            session.Maintenance.BreakDown(broken.Id);
            session.Maintenance.SetCondition(closed.Id, 10.0);
            session.Maintenance.Tick(); // closes it for safety
            Assert.AreEqual(LiftStatus.ClosedForSafety, session.Maintenance.ConditionOf(closed.Id).Status);
            session.Inspections.StreamState = 12345;

            foreach (var id in new[] { critical.Id, broken.Id, closed.Id })
            {
                var a = session.Inspections.Assess(id);
                Assert.IsTrue(a.AutoFail, "lift " + id);
                Assert.IsFalse(session.Inspections.RunInspection(session.Inspections.CertificateOf(id), InspectionKind.Yearly, session.Calendar.GameSeconds));
            }

            Assert.AreEqual(12345u, session.Inspections.StreamState, "no draw was consumed");
            Assert.AreEqual(RequiredWork.Repair, session.Inspections.CertificateOf(broken.Id).Work);
            Assert.AreEqual(RequiredWork.FullService, session.Inspections.CertificateOf(critical.Id).Work);
        }

        [Test]
        public void InspectionRolls_DoNotShiftTheBreakdownStream()
        {
            var session = World(At(2027, 3, 1, 10));
            var lift = TBar(session);
            var before = session.Maintenance.State.BreakdownStreamState;

            session.Inspections.RunInspection(session.Inspections.CertificateOf(lift.Id), InspectionKind.Yearly, session.Calendar.GameSeconds);

            Assert.AreEqual(before, session.Maintenance.State.BreakdownStreamState);
            Assert.AreNotEqual(InspectionSystem.InspectionSeed, session.Inspections.StreamState, "the inspection stream moved on");
        }

        private static string Outcome(GameSession session) => string.Join(";", session.Inspections.Certificates.Select(c =>
            c.LiftId + ":" + c.State + ":" + c.ExpiresAt + ":" + string.Join(",", c.History.Select(h => h.Kind + "/" + h.Passed + "/" + h.At))));

        private static GameSession OctoberWorld(out int[] ids)
        {
            var session = World(At(2027, 9, 30, 12));
            var list = new List<int>();
            for (var i = 0; i < 6; i++)
            {
                var lift = MaintenanceTestWorld.Chair(session, new float2(300f + 250f * i, 300f), 400f);
                session.Maintenance.SetCondition(lift.Id, 60.0); // Worn: 85 % before the no-service deduction (75 %)
                list.Add(lift.Id);
            }

            ids = list.ToArray();
            session.Inspections.Sync(); // certify now, so the acceptance time does not depend on the first step
            return session;
        }

        [Test]
        public void SameSeedAndInputs_GiveTheSameResults_AtEveryStepSize()
        {
            var a = OctoberWorld(out _);
            var b = OctoberWorld(out _);
            var c = OctoberWorld(out _);

            RunTo(a, At(2027, 10, 21, 9));
            RunTo(b, At(2027, 10, 21, 9));
            for (var t = c.Calendar.GameSeconds; t < At(2027, 10, 21, 9); t += 3600) // coarse steps: an hour at a time
            {
                c.Calendar.Set(t + 3600);
                c.Inspections.Step(t, t + 3600);
            }

            Assert.AreEqual(Outcome(a), Outcome(b), "the same save twice");
            Assert.AreEqual(Outcome(a), Outcome(c), "the same at any step size");
            Assert.IsTrue(a.Inspections.Certificates.Any(x => x.History.Any(h => h.Kind == InspectionKind.Yearly)), "yearly inspections ran");
        }

        [Test]
        public void YearlyRound_Id7IsInspectedOn8October_AndAPassRenewsUntilTheNext31October()
        {
            var session = World(At(2027, 3, 1, 10));
            for (var i = 0; i < 6; i++)
            {
                MaintenanceTestWorld.Chair(session, new float2(300f + 250f * i, 300f), 400f);
            }

            var lift = TBar(session, 1900f);
            Assert.AreEqual(7, lift.Id);
            session.Maintenance.SetLastServiced(lift.Id, At(2027, 10, 1));
            var fees = new List<long>();
            session.Ledger.Booked += (_, amount) => { if (amount == 2_500) fees.Add(amount); };
            session.Calendar.Set(At(2027, 10, 8, 6, 59));
            session.Inspections.StreamState = PassSeed;
            var c = session.Inspections.CertificateOf(lift.Id);


            RunTo(session, At(2027, 10, 8, 9));

            Assert.AreEqual(2, c.History.Count);
            Assert.AreEqual(InspectionKind.Yearly, c.History[1].Kind);
            Assert.IsTrue(c.History[1].Passed);
            Assert.AreEqual(At(2027, 10, 8, 7), c.History[1].At);
            Assert.AreEqual(CertificateState.Valid, c.State);
            Assert.AreEqual(At(2028, 11, 1), c.ExpiresAt);
            Assert.AreEqual(1, fees.Count);
        }

        [Test]
        public void AWithdrawnLift_GetsNoYearlyInspection()
        {
            var session = World(At(2027, 3, 1, 10));
            var lift = TBar(session);
            session.Calendar.Set(At(2027, 10, 2, 6, 59));
            session.Inspections.WithdrawAndBook(lift.Id);

            RunTo(session, At(2027, 10, 2, 9));

            Assert.IsFalse(session.Inspections.CertificateOf(lift.Id).History.Any(h => h.Kind == InspectionKind.Yearly));
            Assert.AreEqual(CertificateState.Withdrawn, session.Inspections.CertificateOf(lift.Id).State);
            Assert.IsTrue(session.Inspections.CertificateOf(lift.Id).HasBooking, "its re-inspection takes the place");
        }

        [Test]
        public void AnUnrenewedLift_IsExpiredAt1November_AndStops_WithOneNotification()
        {
            var session = World(At(2027, 3, 1, 10));
            var lift = TBar(session);
            var expired = new List<int>();
            session.Inspections.CertificateExpired += expired.Add;
            session.Calendar.Set(At(2027, 10, 2, 6, 59));
            session.Inspections.StreamState = FailSeed;

            RunTo(session, At(2027, 10, 2, 9));
            var c = session.Inspections.CertificateOf(lift.Id);
            Assert.AreEqual(CertificateState.Withdrawn, c.State, "the yearly inspection failed");

            session.Calendar.Set(At(2027, 10, 31, 23, 59));
            Assert.AreEqual(0, expired.Count);
            RunTo(session, At(2027, 11, 1, 9));

            Assert.AreEqual(CertificateState.Expired, c.State);
            CollectionAssert.AreEqual(new[] { lift.Id }, expired);
            Assert.IsFalse(session.Maintenance.ConditionOf(lift.Id).Lift.IsDriveOn);
        }

        [Test]
        public void FailedYearlyInspection_WithdrawsStopsAndRecordsFindingsAndRequiredWork()
        {
            var session = World(At(2027, 3, 1, 10));
            var lift = TBar(session);
            session.Maintenance.SetCondition(lift.Id, 62.0);
            var failed = new List<(int, RequiredWork)>();
            session.Inspections.InspectionFailed += (id, work) => failed.Add((id, work));
            session.Calendar.Set(At(2027, 10, 2, 6, 59));
            session.Inspections.StreamState = FailSeed;

            RunTo(session, At(2027, 10, 2, 9));

            var c = session.Inspections.CertificateOf(lift.Id);
            Assert.AreEqual(CertificateState.Withdrawn, c.State);
            Assert.IsFalse(session.Maintenance.ConditionOf(lift.Id).Lift.IsDriveOn, "it stops");
            Assert.Contains("Condition 62 % (Worn)", c.Findings);
            Assert.AreEqual(RequiredWork.FullService, c.Work);
            Assert.IsFalse(c.WorkDone);
            CollectionAssert.AreEqual(new[] { (lift.Id, RequiredWork.FullService) }, failed);
            Assert.IsTrue(session.Maintenance.ConditionOf(lift.Id).InspectionWorkOutstanding);
        }

        internal static GameSession FailedWorld(out int liftId, out Mechanic mechanic) => FailedWorld(out liftId, out mechanic, out _, true);

        internal static GameSession FailedWorld(out int liftId, out Mechanic mechanic, out int garageId, bool hire)
        {
            var session = World(At(2027, 3, 1, 10));
            var garage = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var lift = TBar(session);
            liftId = lift.Id;
            session.Maintenance.SetCondition(lift.Id, 91.0);
            session.Calendar.Set(At(2027, 10, 2, 6, 59));
            session.Inspections.StreamState = FailSeed;
            RunTo(session, At(2027, 10, 2, 9));
            Assert.AreEqual(CertificateState.Withdrawn, session.Inspections.CertificateOf(lift.Id).State);
            garageId = garage.Id;
            mechanic = hire ? new HireMechanicCommand(garage.Id).Execute(session) : null;
            return session;
        }

        [Test]
        public void ALiftAt91PercentThatFailed_IsClaimedByAnIdleMechanic()
        {
            var session = FailedWorld(out var liftId, out var mechanic);

            session.Maintenance.FindWorkForIdleMechanics();

            Assert.AreEqual(liftId, mechanic.ClaimedLiftId);
            Assert.AreEqual(MechanicJob.Service, mechanic.Job);
        }

        [Test]
        public void FinishedServiceAt1430_BooksTheReinspectionFor0700NextDay_AndAPassRestartsTheLift()
        {
            var session = FailedWorld(out var liftId, out var mechanic);
            var back = new List<int>();
            session.Maintenance.LiftBackInService += back.Add;
            session.Maintenance.FindWorkForIdleMechanics();
            session.Calendar.Set(At(2027, 10, 2, 14, 30));

            session.Maintenance.AdvanceMechanics(1_000_000);

            var c = session.Inspections.CertificateOf(liftId);
            Assert.IsTrue(c.WorkDone, "the required work is done");
            Assert.IsTrue(c.HasBooking);
            Assert.AreEqual(InspectionKind.Reinspection, c.BookedKind);
            Assert.AreEqual(At(2027, 10, 3, 7), c.BookedAt);
            Assert.AreEqual(100.0, session.Maintenance.ConditionOf(liftId).Percent);
            Assert.IsFalse(session.Maintenance.ConditionOf(liftId).Lift.IsDriveOn, "stays stopped until the re-inspection passes");
            Assert.IsFalse(session.Maintenance.ConditionOf(liftId).InspectionWorkOutstanding);
            Assert.AreEqual(0, back.Count, "no running-again notification yet");

            session.Inspections.StreamState = PassSeed;
            RunTo(session, At(2027, 10, 3, 9));

            Assert.AreEqual(CertificateState.Valid, c.State);
            Assert.AreEqual(At(2028, 11, 1), c.ExpiresAt);
            Assert.IsTrue(session.Maintenance.ConditionOf(liftId).Lift.IsDriveOn, "the lift starts again");
            CollectionAssert.AreEqual(new[] { liftId }, back, "running again, raised when it starts");
        }

        [Test]
        public void AFailedReinspection_WithdrawsTheLiftAgain()
        {
            var session = FailedWorld(out var liftId, out _);
            session.Maintenance.FindWorkForIdleMechanics();
            session.Calendar.Set(At(2027, 10, 2, 14, 30));
            session.Maintenance.AdvanceMechanics(1_000_000);
            session.Inspections.StreamState = FailSeed;

            RunTo(session, At(2027, 10, 3, 9));

            var c = session.Inspections.CertificateOf(liftId);
            Assert.AreEqual(CertificateState.Withdrawn, c.State);
            Assert.IsFalse(c.HasBooking);
            Assert.IsFalse(c.WorkDone);
            Assert.IsFalse(session.Maintenance.ConditionOf(liftId).Lift.IsDriveOn);
            Assert.AreEqual(InspectionKind.Reinspection, c.History.Last().Kind);
        }

        [Test]
        public void BookingRule_IsTheFirst0700AtLeastAnHourLater()
        {
            Assert.AreEqual(At(2027, 10, 5, 7), InspectionSystem.NextBookingTime(At(2027, 10, 4, 14, 30)));
            Assert.AreEqual(At(2027, 10, 5, 7), InspectionSystem.NextBookingTime(At(2027, 10, 4, 6, 30)));
            Assert.AreEqual(At(2027, 10, 4, 7), InspectionSystem.NextBookingTime(At(2027, 10, 4, 5, 59)));
            Assert.AreEqual(At(2027, 10, 4, 7), InspectionSystem.NextBookingTime(At(2027, 10, 4, 6, 0)));
        }

        [Test]
        public void ReinspectionAfterExpiry_RenewsUntilTheNext31October()
        {
            var session = FailedWorld(out var liftId, out _, out var garageId, false);
            session.Calendar.Set(At(2027, 10, 31, 23, 59));
            RunTo(session, At(2027, 11, 2, 9));
            var c = session.Inspections.CertificateOf(liftId);
            Assert.AreEqual(CertificateState.Expired, c.State);
            new HireMechanicCommand(garageId).Execute(session);

            session.Maintenance.FindWorkForIdleMechanics();
            session.Calendar.Set(At(2027, 11, 3, 14));
            session.Maintenance.AdvanceMechanics(1_000_000);
            Assert.AreEqual(At(2027, 11, 4, 7), c.BookedAt);
            session.Inspections.StreamState = PassSeed;
            session.Calendar.Set(At(2027, 11, 4, 6, 59));

            RunTo(session, At(2027, 11, 4, 9));

            Assert.AreEqual(CertificateState.Valid, c.State);
            Assert.AreEqual(At(2028, 11, 1), c.ExpiresAt);
        }

        [Test]
        public void EveryNonAcceptanceInspection_TakesTheKindsFee_PassOrFail_AndTheBalanceMayGoNegative()
        {
            var fees = new Dictionary<LiftKind, long>
            {
                [LiftKind.ButtonLift] = 1_500, [LiftKind.TBar] = 2_500, [LiftKind.FixedGripChair] = 5_000,
                [LiftKind.Detachable] = 8_000, [LiftKind.Gondola] = 10_000, [LiftKind.CableCar] = 12_000,
            };
            foreach (var pair in fees)
            {
                Assert.AreEqual(pair.Value, InspectionTable.Fee(pair.Key));
            }

            foreach (var seed in new[] { PassSeed, FailSeed })
            {
                var session = World(At(2027, 3, 1, 10));
                var lift = TBar(session);
                session.Ledger.Set(100);
                var taken = new List<long>();
                session.Ledger.Booked += (_, amount) => { if (amount == 2_500) taken.Add(amount); };
                session.Calendar.Set(At(2027, 10, 2, 6, 59));
                session.Inspections.StreamState = seed;

                RunTo(session, At(2027, 10, 2, 9));

                Assert.AreEqual(1, taken.Count, "the fee is taken once, seed " + seed);
                Assert.AreEqual(2_500L, session.Inspections.CertificateOf(lift.Id).History.Last().FeeTaler);
                Assert.Less(session.BalanceTaler, 0, "the balance went negative");
            }
        }

        [Test]
        public void TheReminder_IsRaisedOnce_On24September_WhenALiftExists()
        {
            var session = World(At(2027, 9, 20, 10));
            var reminders = 0;
            session.Inspections.ReminderDue += () => reminders++;
            TBar(session);
            TBar(session, 900f);
            session.Calendar.Set(At(2027, 9, 24, 7, 59));

            RunTo(session, At(2027, 9, 24, 10));
            RunTo(session, At(2027, 9, 26, 10));

            Assert.AreEqual(1, reminders);
        }

        // ---- 4. major incidents and reputation ----------------------------------------------------------------

        [Test]
        public void StrandedRiders_RaiseAMajorIncidentOnce_AfterFourHours_WithTheReputationPenalty()
        {
            var session = World(At(2027, 1, 12, 10));
            var lift = TBar(session);
            session.Inspections.RidersOnLine = _ => 12;
            var incidents = new List<int>();
            session.Inspections.MajorIncident += incidents.Add;
            var reputation = session.ResortValue.Reputation.Value;

            session.Maintenance.BreakDown(lift.Id);
            RunTo(session, At(2027, 1, 12, 13, 59));
            Assert.AreEqual(0, incidents.Count, "not before 4 hours");
            RunTo(session, At(2027, 1, 12, 14, 5));
            RunTo(session, At(2027, 1, 12, 18));

            CollectionAssert.AreEqual(new[] { lift.Id }, incidents);
            Assert.AreEqual(reputation - 3.0, session.ResortValue.Reputation.Value, 1e-9);
            Assert.IsTrue(session.Inspections.CertificateOf(lift.Id).IncidentRaised);
            Assert.IsFalse(session.Inspections.MayRun(lift.Id));
        }

        [Test]
        public void AnEmptyLine_NeverRaisesAMajorIncident()
        {
            var session = World(At(2027, 1, 12, 10));
            var lift = TBar(session);
            session.Inspections.RidersOnLine = _ => 0;
            var incidents = 0;
            session.Inspections.MajorIncident += _ => incidents++;

            session.Maintenance.BreakDown(lift.Id);
            RunTo(session, At(2027, 1, 12, 16, 30));

            Assert.AreEqual(0, incidents);
            Assert.IsTrue(session.Inspections.MayRun(lift.Id));
        }

        [Test]
        public void AfterTheRepairOfAMajorIncident_TheLiftStaysStopped_UntilTheIncidentInspectionPasses()
        {
            var session = World(At(2027, 1, 12, 10));
            var garage = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var lift = TBar(session);
            session.Inspections.RidersOnLine = _ => 12;
            session.Maintenance.BreakDown(lift.Id);
            RunTo(session, At(2027, 1, 12, 14, 5));
            var mechanic = new HireMechanicCommand(garage.Id).Execute(session);
            session.Maintenance.FindWorkForIdleMechanics();
            Assert.AreEqual(lift.Id, mechanic.ClaimedLiftId);
            var back = new List<int>();
            session.Maintenance.LiftBackInService += back.Add;
            session.Calendar.Set(At(2027, 1, 12, 16));

            session.Maintenance.AdvanceMechanics(1_000_000);

            var c = session.Inspections.CertificateOf(lift.Id);
            var condition = session.Maintenance.ConditionOf(lift.Id);
            Assert.AreEqual(100.0, condition.Percent);
            Assert.AreEqual(LiftStatus.Running, condition.Status);
            Assert.IsFalse(condition.Lift.IsDriveOn, "it does not start");
            Assert.IsTrue(c.HasBooking);
            Assert.AreEqual(InspectionKind.Incident, c.BookedKind);
            Assert.AreEqual(At(2027, 1, 13, 7), c.BookedAt);
            Assert.AreEqual(0, back.Count);

            session.Inspections.StreamState = PassSeed;
            session.Calendar.Set(At(2027, 1, 13, 6, 59));
            RunTo(session, At(2027, 1, 13, 9));

            Assert.AreEqual(CertificateState.Valid, c.State);
            Assert.AreEqual(At(2027, 11, 1), c.ExpiresAt);
            Assert.IsFalse(c.IncidentRaised);
            Assert.IsTrue(condition.Lift.IsDriveOn);
            CollectionAssert.AreEqual(new[] { lift.Id }, back);
        }

        [Test]
        public void Penalty_TakesThreePointsAtOnce_AndTheNightlyUpdateStartsFromThere()
        {
            var session = World(At(2027, 1, 12, 10));
            var reputation = session.ResortValue.Reputation;
            reputation.Restore(47.3, new double[0]);

            reputation.ApplyPenalty(3.0);

            Assert.AreEqual(44.3, reputation.Value, 1e-9);
            reputation.Night(0.0);
            CollectionAssert.AreEqual(new[] { 44.3 }, reputation.History().Select(v => Math.Round(v, 6)));
        }

        [Test]
        public void Penalty_IsClampedAtZero()
        {
            var session = World(At(2027, 1, 12, 10));
            var reputation = session.ResortValue.Reputation;
            reputation.Restore(2.0, new double[0]);

            reputation.ApplyPenalty(3.0);

            Assert.AreEqual(0.0, reputation.Value);
        }
    }
}
