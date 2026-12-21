using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Rescue;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using Mogul.UI.Details;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Rescue.RescueTestWorld;

namespace Mogul.Tests.Rescue
{
    /// <summary>
    /// The whole rescue chain in one session (game-play-ski-patrol-rescue task 7.2, run as an edit-mode scenario): a
    /// rescue station with one patroller and a medical centre, two injuries in quick succession.
    /// </summary>
    public sealed class RescueScenarioTests
    {
        private static readonly float2 StationAt = new float2(1200f, 150f);
        private static readonly float2 ClinicAt = new float2(1000f, 120f);

        [Test]
        public void TwoInjuries_OnePatroller_RescuedInTurn_TreatedAndCountedOvernight()
        {
            var s = Session();
            var clinic = Clinic(s, ClinicAt);
            var station = Station(s, StationAt);
            var patroller = s.Rescue.Hire(station.Id);
            var seen = new List<Notification>();
            s.Visitors.Raised += seen.Add;

            var start = At(11.0);
            var first = Injured(s, StationAt + new float2(0f, 1750f), start); // far up the mountain
            var second = Injured(s, StationAt + new float2(100f, 280f), start + 6); // close by, but the patroller is busy

            var activities = new List<PatrollerActivity> { patroller.Activity };
            var t = start;
            while (s.Rescue.ClinicToday(clinic.Id).Patients < 2 && t < At(17.0))
            {
                s.Rescue.Step(t, t + 6);
                s.Visitors.Step(s.VisitorWorld, t, t + 6);
                t += 6;
                if (activities[activities.Count - 1] != patroller.Activity)
                {
                    activities.Add(patroller.Activity);
                }
            }

            // Two Info alarms with Show me, and the waiting warning for the second.
            var alarms = seen.Where(n => n.Severity == NotificationSeverity.Info && n.Title.StartsWith("Skier injured on")).ToList();
            Assert.AreEqual(2, alarms.Count, "two alarms");
            Assert.IsTrue(alarms.All(n => n.WorldFocus.HasValue), "both with Show me");
            Assert.AreEqual(1, seen.Count(n => n.Title == RescueSystem.WaitingTitle && n.Severity == NotificationSeverity.Warning), "the second waited 20 minutes");

            // The first rescue, then straight on to the second without returning to the station.
            var firstHandOver = activities.IndexOf(PatrollerActivity.HandingOver);
            Assert.GreaterOrEqual(firstHandOver, 0);
            Assert.AreEqual(PatrollerActivity.RidingToVictim, activities[firstHandOver + 1], "on to the second rescue: " + string.Join(", ", activities));
            Assert.IsFalse(activities.Take(activities.LastIndexOf(PatrollerActivity.HandingOver)).Skip(1).Contains(PatrollerActivity.Idle), "never back at the station in between");

            // Both treated, both fees booked.
            Assert.AreEqual((2, 2 * VisitorSystem.ModerateFeeTaler), s.Rescue.ClinicToday(clinic.Id));
            Assert.AreNotEqual(VisitorState.Injured, first.State);
            Assert.AreNotEqual(VisitorState.Injured, second.State);

            // The station panel: 2 rescues and their average response.
            var content = new RescueStationDetailsContent(() => s, station.Id, RescueDetailsContentTests.Dialog());
            content.Refresh();
            Assert.AreEqual("2", content.RescuesLabel.text);
            Assert.AreEqual(s.Rescue.AverageResponseMinutesToday + " min", content.ResponseLabel.text);
            Assert.Greater(s.Rescue.AverageResponseMinutesToday.Value, 10, "one slow rescue pulls the average up");

            // The night: the slow second rescue costs reputation, once.
            var penalty = RescuePenalty.For(s.Rescue.State.Pending);
            Assert.AreEqual(2, s.Rescue.State.Pending.Count);
            Assert.Greater(penalty, 0.0, "a wait of 20 minutes or more");
            var twin = Session();
            Clinic(twin, ClinicAt);
            twin.Rescue.Hire(Station(twin, StationAt).Id);
            twin.ResortValue.Night();
            s.ResortValue.Night();
            Assert.IsEmpty(s.Rescue.State.Pending, "counted once");
            Assert.Less(s.ResortValue.Reputation.Value, twin.ResortValue.Reputation.Value, "lower than the same resort without the slow rescue");
        }
    }
}
