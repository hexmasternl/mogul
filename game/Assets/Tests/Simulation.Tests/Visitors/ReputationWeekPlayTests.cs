using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// The automated stand-in for the week-long play test of game-play-guest-reviews task 5.2: the same small resort (the
    /// rich test world's T-bar with its two slopes, a hotel and a parking lot) run for seven game days, once crowded on a
    /// T-bar slowed to 1.2 m/s (long queues) and once quiet on the T-bar at full speed. Logs reputation each night
    /// and checks that it never swings more than 10 points in one night.
    /// </summary>
    [Category("PlayTest")]
    public sealed class ReputationWeekPlayTests
    {
        private const int Nights = 7;

        private sealed class NightRow
        {
            public string Date;
            public double Reputation;
            public double Value;
            public int Rated;
            public double MeanRating;
            public int LongWaits;
            public int Reviews;
            public double Stars;
            public int Visitors;
            public string Kinds = string.Empty;
            public string Noon = string.Empty;
            public int NoonQueueing;
        }

        private static GameSession Resort(bool longQueues)
        {
            var session = SaveTestWorld.Rich(out _, out _);
            session.SetOpenToPublic(true);
            Mogul.Tests.Slopes.SlopeSaveTests.AddTwoSlopes(session);
            session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, VisitorSaveTests.HotelAt);
            VisitorSaveTests.BuildALot(session);
            session.Lifts.TowLifts[0].SetTargetSpeed(longQueues ? 1.2f : 99f); // slow enough for long waits that still end in boarding; full speed (clamped)
            var day = VisitorSim.DayOf(2027, 1, 12);
            session.Calendar.Set(VisitorSystem.At(day, 7.0));
            var world = session.VisitorWorld;
            var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel);
            var groups = longQueues ? 30 : 5;
            for (var i = 0; i < groups; i++)
            {
                session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 4, 2 + i % 4, session.Calendar.GameSeconds); // 2–5 nights: reviews within the week
            }

            foreach (var v in session.Visitors.Registry.All)
            {
                v.Skill = VisitorSkill.Intermediate;
            }

            return session;
        }

        private static List<NightRow> RunWeek(GameSession session, out double startReputation)
        {
            var rows = new List<NightRow>();
            var rated = 0;
            var ratingSum = 0.0;
            session.Visitors.DayRated += r =>
            {
                rated++;
                ratingSum += r;
            };
            var longWaits = 0;
            var kinds = new SortedDictionary<string, int>();
            var noon = string.Empty;
            var noonDay = -1L;
            var noonQueueing = 0;
            var seen = new HashSet<(int, long)>();
            startReputation = session.ResortValue.Reputation.Value;
            var date = GameCalendar.LocalDateTimeAt(session.Calendar.GameSeconds).Date;
            session.Speed.Select(GameSpeed.Fastest);
            var guard = 0;
            while (rows.Count < Nights && guard++ < 2_000_000)
            {
                session.Advance(0.2 * session.Speed.Factor);
                foreach (var v in session.Visitors.Registry.All)
                {
                    foreach (var t in v.Thoughts.NewestFirst())
                    {
                        if (seen.Add((v.Id, t.Time)))
                        {
                            kinds.TryGetValue(t.Kind.ToString(), out var n);
                            kinds[t.Kind.ToString()] = n + 1;
                            if (t.Kind == ThoughtKind.LongWait)
                            {
                                longWaits++;
                            }
                        }
                    }
                }

                var today = VisitorSystem.DayOf(session.Calendar.GameSeconds);
                if (today != noonDay && VisitorSystem.HourOf(session.Calendar.GameSeconds) >= 12.0)
                {
                    noonDay = today;
                    noon = string.Join(" ", session.Visitors.Registry.All.GroupBy(v => v.State).OrderBy(g => g.Key).Select(g => g.Key + "=" + g.Count()));
                    noonQueueing = session.Visitors.Registry.All.Count(v => v.State == VisitorState.Queueing);
                }

                var now = GameCalendar.LocalDateTimeAt(session.Calendar.GameSeconds).Date;
                if (now != date)
                {
                    var reviews = session.Visitors.Reviews.Items;
                    rows.Add(new NightRow
                    {
                        Date = date.ToString("d MMM", CultureInfo.InvariantCulture),
                        Reputation = session.ResortValue.Reputation.Value,
                        Value = session.ResortValue.Result.Value,
                        Rated = rated,
                        MeanRating = rated > 0 ? ratingSum / rated : 0.0,
                        LongWaits = longWaits,
                        Reviews = reviews.Count,
                        Stars = reviews.Count > 0 ? reviews.Average(r => r.Stars) : 0.0,
                        Visitors = session.Visitors.Registry.Count,
                        Kinds = string.Join(" ", kinds.Select(k => k.Key + "=" + k.Value)),
                        Noon = noon,
                        NoonQueueing = noonQueueing,
                    });
                    rated = 0;
                    ratingSum = 0.0;
                    longWaits = 0;
                    kinds.Clear();
                    date = now;
                }
            }

            Assert.AreEqual(Nights, rows.Count, "seven nights ran");
            return rows;
        }

        private static string Table(string name, double start, List<NightRow> rows)
        {
            var text = new StringBuilder();
            text.AppendLine($"[play-test 5.2] {name}: reputation at start {start:0.00}");
            text.AppendLine("[play-test 5.2] day | rep after night | change | value | day ratings (n, mean) | long waits | reviews (total, avg stars) | visitors");
            var previous = start;
            foreach (var r in rows)
            {
                text.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "[play-test 5.2] {0} | {1:0.00} | {2:+0.00;-0.00} | {3:0.0} | {4}, {5:0.0} | {6} | {7}, {8:0.0} | {9}",
                    r.Date, r.Reputation, r.Reputation - previous, r.Value, r.Rated, r.MeanRating, r.LongWaits, r.Reviews, r.Stars, r.Visitors));
                text.AppendLine("[play-test 5.2]     noon: " + r.Noon + " | thoughts: " + r.Kinds);
                previous = r.Reputation;
            }

            return text.ToString();
        }

        [Test]
        public void AWeek_WithLongQueues_AndWithout_ReputationNeverSwingsMoreThan10PointsInANight()
        {
            var crowded = Resort(true);
            var quiet = Resort(false);
            var crowdedRows = RunWeek(crowded, out var crowdedStart);
            var quietRows = RunWeek(quiet, out var quietStart);
            Debug.Log(Table("long queues (T-bar at 1.2 m/s, 120 guests + arrivals)", crowdedStart, crowdedRows));
            Debug.Log(Table("no queues (full-speed T-bar, 20 guests + arrivals)", quietStart, quietRows));

            foreach (var (start, rows, name) in new[] { (crowdedStart, crowdedRows, "long queues"), (quietStart, quietRows, "no queues") })
            {
                var previous = start;
                foreach (var r in rows)
                {
                    Assert.LessOrEqual(System.Math.Abs(r.Reputation - previous), 10.0, $"{name}: the night to {r.Date} moved reputation by more than 10");
                    previous = r.Reputation;
                }
            }

            Assert.Greater(crowdedRows.Max(r => r.NoonQueueing), 40, "the crowded resort has long lift queues at noon");
            // At 15 game seconds per simulation second visitors make about four times as many runs a game day, so even the
            // full-speed T-bar has a few people waiting for the next bar at noon; what it must not have is a long wait.
            Assert.AreEqual(0, quietRows.Sum(r => r.LongWaits), "the quiet resort has no long waits");
            Assert.Greater(crowdedRows.Sum(r => r.Rated), 0, "visitors rated their days");
        }
    }
}
