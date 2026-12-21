using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Rescue;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Rescue.RescueTestWorld;

namespace Mogul.Tests.Rescue
{
    /// <summary>ski-patrol spec (game-play-ski-patrol-rescue tasks 2.1–2.5).</summary>
    public sealed class PatrolTests
    {
        private static readonly float2 StationAt = new float2(1200f, 150f);

        // --- 2.1 hiring, wage, dismissing ---------------------------------------------------------------------------

        [Test]
        public void FirstHire_IsIdleAtTheStation_InTheSledSpot_AndPaysTheFirstWage()
        {
            var s = Session();
            var station = Station(s, StationAt);
            var balance = s.BalanceTaler;
            var p = s.Rescue.Hire(station.Id);
            Assert.IsNotNull(p);
            Assert.AreEqual(1, s.Rescue.PatrollersAt(station.Id));
            Assert.AreEqual(PatrollerActivity.Idle, p.Activity);
            Assert.AreEqual(1, p.Spot, "the included sled's spot first");
            Assert.IsTrue(station.Footprint.Contains(p.Position.xz), "parked at the station");
            Assert.AreEqual(balance - 200, s.BalanceTaler);
            Assert.AreEqual(0, s.Rescue.Hire(station.Id).Spot, "then the snowmobile's spot");
        }

        [Test]
        public void FullStation_HiresNobody_AndChargesNothing()
        {
            var s = Session();
            var station = Station(s, StationAt);
            s.Rescue.Hire(station.Id);
            s.Rescue.Hire(station.Id);
            var balance = s.BalanceTaler;
            Assert.IsNull(s.Rescue.Hire(station.Id));
            Assert.AreEqual(2, s.Rescue.PatrollersAt(station.Id));
            Assert.AreEqual(balance, s.BalanceTaler);
        }

        [Test]
        public void Wage_IsTakenAtHiring_AndAtEveryNewDay()
        {
            var s = Session();
            var station = Station(s, StationAt);
            var clock = (Mogul.Tests.Maintenance.MechanicHiringTests.FakeDay)s.Rescue.DayClock;
            s.Rescue.Step(At(10.0), At(10.0) + 6);
            var balance = s.BalanceTaler;
            s.Rescue.Hire(station.Id);
            clock.DayIndex++;
            s.Rescue.Step(At(10.0) + 6, At(10.0) + 12);
            Assert.AreEqual(balance - 400, s.BalanceTaler, "Tl 10,000 → Tl 9,600");
        }

        [Test]
        public void DismissDuringARescue_ReopensIt_WithTheSameAlarmTime()
        {
            var s = Session();
            var station = Station(s, StationAt);
            var p = s.Rescue.Hire(station.Id);
            var v = Injured(s, StationAt + new float2(0f, 100f), At(11.0));
            var r = s.Rescue.Rescues[0];
            Assert.AreEqual(p.Id, r.ClaimedBy);
            Run(s, At(11.0), At(11.0) + 6);
            Assert.AreEqual(PatrollerActivity.RidingToVictim, p.Activity);
            Assert.IsTrue(s.Rescue.Dismiss(p.Id));
            Assert.AreEqual(0, s.Rescue.Patrollers.Count);
            Assert.AreEqual(0, r.ClaimedBy, "open again");
            Assert.AreEqual(At(11.0), r.AlarmTime, "with its alarm time");
            Assert.AreEqual(VisitorState.Injured, v.State);
        }

        [Test]
        public void DismissWithAPatientOnTheSled_PutsThemDownWhereThePatrollerIs()
        {
            var s = Session();
            var station = Station(s, StationAt);
            var p = s.Rescue.Hire(station.Id);
            var v = Injured(s, StationAt + new float2(0f, 100f), At(11.0));
            RunUntil(s, At(11.0), () => p.Activity == PatrollerActivity.RidingDown && p.RemainingSeconds < 3.0, At(12.0));
            Assert.AreEqual(VisitorState.Carried, v.State);
            var at = p.Position.xz;
            s.Rescue.Dismiss(p.Id);
            Assert.AreEqual(VisitorState.Injured, v.State, "lying again");
            Assert.AreEqual(at, v.Position);
            Assert.AreEqual(0, s.Rescue.Rescues[0].ClaimedBy);
        }

        // --- 2.2 claiming and the round -----------------------------------------------------------------------------

        [Test]
        public void TheNearestOfTwoPatrollers_ClaimsTheRescue()
        {
            var s = Session();
            var near = s.Rescue.Hire(Station(s, new float2(1200f, 150f)).Id);
            var far = s.Rescue.Hire(Station(s, new float2(2100f, 150f)).Id);
            Injured(s, new float2(1200f, 450f), At(11.0));
            Assert.AreEqual(near.Id, s.Rescue.Rescues[0].ClaimedBy);
            Assert.AreEqual(PatrollerActivity.RidingToVictim, near.Activity);
            Assert.AreEqual(PatrollerActivity.Idle, far.Activity);
        }

        [Test]
        public void A1000mRide_Takes2GameMinutes()
        {
            var s = Session();
            var p = s.Rescue.Hire(Station(s, StationAt).Id);
            Injured(s, p.Position.xz + new float2(1000f, 0f), At(11.0));
            Assert.AreEqual(120.0, p.RemainingSeconds, 0.5, "1,000 m flat at 30 km/h");
            var t = RunUntil(s, At(11.0), () => p.Activity != PatrollerActivity.RidingToVictim, At(12.0));
            Assert.AreEqual(At(11.0) + 120, t, 1);
            Assert.AreEqual(2, (int)System.Math.Round(s.Rescue.Rescues[0].ResponseSeconds / 60.0), "a 2-minute response");
        }

        [Test]
        public void Treatment_Ends10Minutes20SecondsAfterArrival()
        {
            var s = Session();
            var p = s.Rescue.Hire(Station(s, StationAt).Id);
            var v = Injured(s, StationAt + new float2(0f, 200f), At(11.0));
            var arrived = RunUntil(s, At(11.0), () => p.Activity == PatrollerActivity.SteppingOff, At(12.0));
            Assert.AreEqual(VisitorState.Injured, v.State, "lying until loaded");
            var off = RunUntil(s, arrived, () => p.Activity == PatrollerActivity.RidingDown, At(12.0));
            Assert.AreEqual(620, off - arrived, 1, "10 min 20 s");
            Assert.AreEqual(VisitorState.Carried, v.State, "on the sled");
        }

        [Test]
        public void WithARescueWaiting_ThePatrollerGoesStraightOn()
        {
            var s = Session();
            var p = s.Rescue.Hire(Station(s, StationAt).Id);
            Injured(s, StationAt + new float2(0f, 200f), At(11.0));
            var second = Injured(s, StationAt + new float2(150f, 250f), At(11.0) + 30);
            Assert.AreEqual(0, s.Rescue.Rescues[1].ClaimedBy, "waits");
            var seen = new HashSet<PatrollerActivity>();
            RunUntil(s, At(11.0), () =>
            {
                seen.Add(p.Activity);
                return s.Rescue.Rescues.Count == 1 && p.RescueId == s.Rescue.Rescues[0].Id;
            }, At(13.0));
            Assert.AreEqual(PatrollerActivity.RidingToVictim, p.Activity, "straight on to the second");
            Assert.IsFalse(seen.Contains(PatrollerActivity.Returning) || seen.Contains(PatrollerActivity.Idle), "never back at the station");
            Assert.AreEqual(second.Id, s.Rescue.Rescues[0].VisitorId);
        }

        [Test]
        public void WithoutAMedicalCentre_ThePatientLeavesAfterTheHandOverAtTheStation()
        {
            var s = Session();
            var p = s.Rescue.Hire(Station(s, StationAt).Id);
            var v = Injured(s, StationAt + new float2(0f, 200f), At(11.0));
            var down = RunUntil(s, At(11.0), () => p.Activity == PatrollerActivity.HandingOver, At(12.0));
            Assert.Less(math.distance(p.Position.xz, p.Home.xz), 1f, "at the own station");
            var done = RunUntil(s, down, () => p.Activity != PatrollerActivity.HandingOver, At(12.0));
            Assert.AreEqual(300, done - down, 1, "5 minutes");
            Assert.AreEqual(VisitorState.InAccommodation, v.State, "left the resort");
            Assert.IsTrue(s.Visitors.Registry.FindGroup(v.GroupId).EndsStayEarly);
            RunUntil(s, done, () => p.Activity == PatrollerActivity.Idle, At(12.0));
        }

        [Test]
        public void ARescueOpenAt1630_IsCompletedAfterClosing()
        {
            var s = Session();
            var p = s.Rescue.Hire(Station(s, StationAt).Id);
            var v = Injured(s, StationAt + new float2(0f, 250f), At(16.5));
            Run(s, At(16.5), At(16.5) + 600, 6);
            Run(s, At(16.5) + 600, At(23.0), 3960); // the night's large steps
            Assert.AreEqual(0, s.Rescue.Rescues.Count, "completed");
            Assert.AreEqual(VisitorState.InAccommodation, v.State);
            Assert.AreEqual(PatrollerActivity.Idle, p.Activity);
        }

        // --- 2.3 valley rescue --------------------------------------------------------------------------------------

        [Test]
        public void WithoutPatrol_TheValleyRescueTakesTheVisitorAfter60Minutes()
        {
            var s = Session();
            var station = Station(s, StationAt);
            var v = Injured(s, StationAt + new float2(0f, 200f), At(11.0));
            Assert.IsTrue(s.Rescue.Rescues[0].Valley);
            Run(s, At(11.0), At(11.0) + 600);
            s.Rescue.Hire(station.Id); // hired at 11:10: does not take it
            Run(s, At(11.0) + 600, At(12.0) - 6);
            Assert.AreEqual(VisitorState.Injured, v.State, "still waiting at 11:59");
            Assert.AreEqual(0, s.Rescue.Rescues[0].ClaimedBy, "no patroller claims a valley rescue");
            Run(s, At(12.0) - 6, At(12.0) + 6);
            Assert.AreEqual(VisitorState.InAccommodation, v.State, "taken away at 12:00");
            Assert.AreEqual(1, s.Rescue.RescuesToday);
            Assert.AreEqual(60, s.Rescue.AverageResponseMinutesToday);
        }

        // --- 2.4 statistics and reputation --------------------------------------------------------------------------

        [Test]
        public void AverageResponse_OfSixAndFourteenMinutes_IsTen()
        {
            var s = Session();
            s.Rescue.Step(At(10.0), At(10.0) + 6);
            Assert.IsNull(s.Rescue.AverageResponseMinutesToday, "a dash before any rescue");
            s.Rescue.State.RescuesToday = 2;
            s.Rescue.State.ResponseSecondsToday = 6 * 60 + 14 * 60;
            Assert.AreEqual(10, s.Rescue.AverageResponseMinutesToday);
        }

        [Test]
        public void Penalty_CountsSlowVerySlowAndValleyRescues_CappedAtFive()
        {
            Assert.AreEqual(2.0, RescuePenalty.For(new[] { new PendingRescue(8, false), new PendingRescue(25, false), new PendingRescue(45, false) }), 1e-9);
            Assert.AreEqual(5.0, RescuePenalty.For(Enumerable.Repeat(new PendingRescue(60, true), 4)), 1e-9);
            Assert.AreEqual(0.0, RescuePenalty.For(new[] { new PendingRescue(19.9, false) }), 1e-9);
        }

        [Test]
        public void TheNight_LowersReputationByTheDaysPenalty_AfterItsMove()
        {
            var a = Session();
            var b = Session();
            _ = a.Rescue;
            b.Rescue.State.Pending.AddRange(new[] { new PendingRescue(8, false), new PendingRescue(25, false), new PendingRescue(45, false) });
            a.ResortValue.Night();
            b.ResortValue.Night();
            Assert.AreEqual(a.ResortValue.Reputation.Value - 2.0, b.ResortValue.Reputation.Value, 1e-9);
            Assert.IsEmpty(b.Rescue.State.Pending, "counted once");

            b.ResortValue.Reputation.Restore(1.0, null);
            b.Rescue.State.Pending.AddRange(Enumerable.Repeat(new PendingRescue(60, true), 4));
            b.ResortValue.Night();
            Assert.GreaterOrEqual(b.ResortValue.Reputation.Value, 0.0, "never below 0");
        }

        // --- 2.5 the waiting warning --------------------------------------------------------------------------------

        private static List<Notification> Notifications(Mogul.Simulation.Session.GameSession s)
        {
            var list = new List<Notification>();
            s.Visitors.Raised += list.Add;
            return list;
        }

        [Test]
        public void ABusySinglePatroller_GivesOneWarningForTheSecondRescue()
        {
            var s = Session();
            var p = s.Rescue.Hire(Station(s, StationAt).Id);
            var seen = Notifications(s);
            Injured(s, StationAt + new float2(0f, 1750f), At(11.0)); // about 22 minutes away and back with the hand-over
            Injured(s, StationAt + new float2(100f, 280f), At(11.0) + 6);
            Run(s, At(11.0), At(11.0) + 25 * 60);
            var warnings = seen.Where(n => n.Title == RescueSystem.WaitingTitle).ToList();
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(NotificationSeverity.Warning, warnings[0].Severity);
            Assert.IsTrue(warnings[0].WorldFocus.HasValue, "Show me");
            Assert.AreEqual(2, seen.Count(n => n.Severity == NotificationSeverity.Info && n.Title.StartsWith("Skier injured on")), "two Info alarms");
        }

        [Test]
        public void ValleyRescues_AndRescuesReachedInTime_RaiseNoWaitingWarning()
        {
            var s = Session();
            var station = Station(s, StationAt);
            var seen = Notifications(s);
            Injured(s, StationAt + new float2(0f, 200f), At(11.0));
            Assert.AreEqual(NotificationSeverity.Warning, seen.Last().Severity, "the no-patrol alarm is a warning");
            StringAssert.Contains("No ski patrol", seen.Last().Message);
            Run(s, At(11.0), At(11.0) + 30 * 60);
            Assert.IsFalse(seen.Any(n => n.Title == RescueSystem.WaitingTitle), "no warning for a valley rescue");

            s.Rescue.Hire(station.Id);
            Injured(s, StationAt + new float2(0f, 220f), At(11.5));
            Run(s, At(11.5), At(11.5) + 40 * 60);
            Assert.IsFalse(seen.Any(n => n.Title == RescueSystem.WaitingTitle), "reached within 20 minutes");
        }
    }
}
