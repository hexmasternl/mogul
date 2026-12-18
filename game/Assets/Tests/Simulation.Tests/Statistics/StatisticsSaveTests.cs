using System;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Statistics;
using Mogul.Simulation.Time;
using Mogul.Tests.Saving;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Mogul.Tests.Statistics
{
    /// <summary>Saving the statistics history in format 38 (game-play-statistics-panel task 3.1).</summary>
    public sealed class StatisticsSaveTests
    {
        private static void SetLocal(GameSession session, DateTime local) =>
            session.Calendar.Set((long)(local - GameClockSettings.Epoch).TotalSeconds);

        private static string Json(ResortStatistics stats) => JsonConvert.SerializeObject(StatisticsSaving.Capture(stats), SaveFormat.Settings);

        [Test]
        public void RoundTrip_Keeps40Days_TwoEarlierSeasons_AndTodaySoFar()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            SetLocal(session, new DateTime(2028, 12, 11, 10, 0, 0));
            var stats = session.Statistics;
            stats.Restore(new DayEntry { Date = new DateTime(2026, 11, 1) }, null, null);
            SeasonRollOverTests.RunDays(stats, new DateTime(2026, 11, 1), new DateTime(2028, 12, 10), (s, d) =>
            {
                s.RecordRide(1);
                s.RecordBoarding(1, 1_000 + d.Day);
                s.RecordRun(3);
                s.Complain(ComplaintKind.LiftStopped, StatPlace.Lift(1), d.Day % 3);
            });
            stats.RecordArrival(true, 4);
            stats.RecordRide(1);
            Assert.AreEqual(40, stats.Days.Count);
            Assert.AreEqual(2, stats.Seasons.Count);

            var (_, decoded) = SaveFormat.Decode(SaveFormat.Encode(SaveTestWorld.Header(session), session.Capture(), SaveFormat.Deflate));
            var restored = GameSession.Restore(decoded, baseField, cover);

            Assert.AreEqual(40, restored.Statistics.Days.Count);
            Assert.AreEqual(2, restored.Statistics.Seasons.Count);
            Assert.AreEqual(1, restored.Statistics.Today.StayArrivals);
            Assert.AreEqual(1, restored.Statistics.Today.Rides);
            Assert.AreEqual(Json(stats), Json(restored.Statistics));
        }

        [Test]
        public void OlderSave_LoadsWithEmptyHistory_AndTheNextNightAddsTheFirstEntry()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            SetLocal(session, new DateTime(2027, 1, 14, 20, 0, 0));
            var snapshot = session.Capture();
            snapshot.Statistics = null;
            var restored = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(snapshot)), baseField, cover);

            Assert.AreEqual(0, restored.Statistics.Days.Count);
            Assert.AreEqual(0, restored.Statistics.Seasons.Count);
            Assert.AreEqual(new DateTime(2027, 1, 14), restored.Statistics.Today.Date);
            ResortStatisticsTests.RunUntil(restored, new DateTime(2027, 1, 15, 0, 10, 0));
            Assert.AreEqual(1, restored.Statistics.Days.Count);
            Assert.AreEqual(new DateTime(2027, 1, 14), restored.Statistics.Days[0].Date);
        }

        [Test]
        public void SameResultAfterReload_BothGamesGetIdenticalDayEntries()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            SetLocal(session, new DateTime(2027, 1, 14, 7, 0, 0));
            session.Statistics.RecordRide(1);
            var restored = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);

            ResortStatisticsTests.RunUntil(session, new DateTime(2027, 1, 15, 0, 10, 0));
            ResortStatisticsTests.RunUntil(restored, new DateTime(2027, 1, 15, 0, 10, 0));

            Assert.AreEqual(1, session.Statistics.Days.Count);
            Assert.AreEqual(Json(session.Statistics), Json(restored.Statistics));
        }

        [Test]
        public void UnknownComplaintKinds_AreSkipped_KnownOnesKeepTheirName()
        {
            var stats = new ResortStatistics(new DateTime(2027, 1, 14));
            stats.Complain(ComplaintKind.LiftStopped, StatPlace.Lift(2), 5);
            var snapshot = StatisticsSaving.Capture(stats);
            snapshot.ComplaintKinds[(int)ComplaintKind.LiftStopped] = "SomethingNew";
            snapshot.ComplaintKinds.Add("LiftStopped");
            snapshot.Today.Complaints = new[] { (int)ComplaintKind.LiftStopped, 0, 2, 5, snapshot.ComplaintKinds.Count - 1, 0, 2, 7 };

            var restored = new ResortStatistics(new DateTime(2027, 1, 14));
            StatisticsSaving.Restore(restored, snapshot, new DateTime(2027, 1, 14));
            Assert.AreEqual(7, restored.Today.ComplaintsOf(ComplaintKind.LiftStopped, StatPlace.Lift(2)));
        }
    }
}
