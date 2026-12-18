using System.Collections.Generic;
using System.Linq;
using System.Text;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// A busy day from 08:00 to 21:00 under the lift hours (game-play-lift-opening-hours 6.1): the queues close at 17:30,
    /// the lifts carry everyone still waiting or riding, and by the evening no visitor is in any queue or on any lift
    /// line. The day ends the same at Play and at the fastest game speed.
    /// </summary>
    public sealed class LiftHoursBusyDayTests
    {
        private const double PlayFrame = 1.0 / 60.0; // 60 fps at 1×
        private const double FastestFrame = 20.0 / 60.0; // 60 fps at 20× (GameSpeed.Fastest)

        [Test]
        public void ABusyDay_EndsWithEveryQueueAndLineEmpty_AtPlayAndFastestSpeed()
        {
            var play = BusyMorning(out var day);
            var fastest = BusyMorning(out _);
            Assert.AreEqual(play.Calendar.GameSeconds, fastest.Calendar.GameSeconds);
            Assert.AreEqual(VisitorSystem.At(day, 8.0), play.Calendar.GameSeconds, 1.5, "the day starts at 08:00");

            var playDay = Run(play, day, PlayFrame, -1);
            var fastestDay = Run(fastest, day, FastestFrame, play.Clock.Steps);

            foreach (var (session, seen) in new[] { (play, playDay), (fastest, fastestDay) })
            {
                Assert.Greater(seen.MostQueued, 0, "the lift had a queue during the day");
                Assert.Greater(seen.Rode, 0, "visitors rode the lift");
                Assert.AreEqual(0, seen.JoinedAfterClosing, "nobody joins a queue after 17:30");
                Assert.AreEqual(0, seen.AtLiftBeforeNight, "every queue and line is empty before the 21:00 night");
                Assert.AreEqual(0, AtLifts(session), "and at 21:00");
                CollectionAssert.IsEmpty(session.EmptyingLifts, "no lift is still emptying");
                foreach (var tow in session.Lifts.TowLifts)
                {
                    Assert.IsFalse(tow.State.Running, $"lift {tow.Id} stands still for the night");
                }
            }

            Assert.AreEqual(play.Clock.Steps, fastest.Clock.Steps);
            Assert.AreEqual(play.Calendar.GameSeconds, fastest.Calendar.GameSeconds);
            Assert.AreEqual(playDay.MostQueued, fastestDay.MostQueued);
            Assert.AreEqual(playDay.Rode, fastestDay.Rode);
            Assert.AreEqual(playDay.LastAtLift, fastestDay.LastAtLift, 4 * 1.5, "the last visitor left the lift at the same time (seen once a frame; a fastest frame is up to four steps)");
            Assert.AreEqual(play.BalanceTaler, fastest.BalanceTaler);
            Assert.AreEqual(Fingerprint(play), Fingerprint(fastest), "every visitor ends the day the same");
        }

        private sealed class DaySeen
        {
            public int MostQueued;
            public int Rode;
            public int JoinedAfterClosing;
            public int AtLiftBeforeNight = -1;
            public long LastAtLift;
        }

        /// <summary>The save world's T-bar, slopes, a full hotel and a car park, open to the public, at 08:00.</summary>
        private static GameSession BusyMorning(out long day)
        {
            var session = SaveTestWorld.Rich(out _, out _);
            session.SetOpenToPublic(true);
            session.Maintenance.BreakdownScale = 0.0; // without a mechanic a breakdown would keep the queue full: this day is about the hours
            SlopeSaveTests.AddTwoSlopes(session);
            var hotel = session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, VisitorSaveTests.HotelAt);
            session.SetNightlyPrice(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Hotel, hotel.Id), 40);
            VisitorSaveTests.BuildALot(session);

            day = VisitorSim.DayOf(2027, 1, 12);
            session.Calendar.Set(VisitorSystem.At(day - 1, 19.0));
            var world = session.VisitorWorld;
            var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel);
            for (var i = 0; i < 4; i++)
            {
                session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 4, 7, session.Calendar.GameSeconds);
            }

            foreach (var v in session.Visitors.Registry.All)
            {
                v.Skill = VisitorSkill.Intermediate;
            }

            var eight = VisitorSystem.At(day, 8.0);
            while (session.Calendar.GameSeconds < eight)
            {
                session.Step();
            }

            return session;
        }

        /// <summary>Runs in frames of <paramref name="frame"/> until 21:00, or to exactly <paramref name="steps"/> steps.</summary>
        private static DaySeen Run(GameSession session, long day, double frame, long steps)
        {
            var seen = new DaySeen();
            var rode = new HashSet<int>();
            var queuedAtClosing = new HashSet<int>();
            var closing = VisitorSystem.At(day, 17.51); // a step spans game seconds: who queued in the 17:30 step counts as before
            var night = VisitorSystem.At(day, 21.0);
            bool Done() => steps >= 0 ? session.Clock.Steps >= steps : session.Calendar.GameSeconds >= night;
            while (!Done())
            {
                var frameSeconds = steps >= 0 ? System.Math.Min(frame, (steps - session.Clock.Steps) * session.Clock.StepSeconds) : frame;
                if (session.Advance(frameSeconds) == 0)
                {
                    continue;
                }

                // Look at the end of each frame, as the HUD does.
                var t = session.Calendar.GameSeconds;
                var queued = session.Visitors.Queues.Values.SelectMany(q => q).ToList();
                seen.MostQueued = System.Math.Max(seen.MostQueued, queued.Count);
                if (t < closing)
                {
                    queuedAtClosing.UnionWith(queued);
                }
                else
                {
                    seen.JoinedAfterClosing += queued.Count(id => !queuedAtClosing.Contains(id));
                }

                foreach (var v in session.Visitors.Registry.All.Where(v => v.State == VisitorState.Riding))
                {
                    rode.Add(v.Id);
                }

                var atLifts = AtLifts(session);
                if (atLifts > 0)
                {
                    seen.LastAtLift = t;
                }

                if (t < night)
                {
                    seen.AtLiftBeforeNight = atLifts;
                }
            }

            seen.Rode = rode.Count;
            return seen;
        }

        /// <summary>Visitors in a lift queue or on a lift line, by queue and by state.</summary>
        private static int AtLifts(GameSession session) =>
            session.Visitors.Queues.Values.Sum(q => q.Count)
            + session.Visitors.Registry.All.Count(v => v.State == VisitorState.Queueing || v.State == VisitorState.Riding)
            + session.Lifts.TowLifts.Sum(l => session.VisitorsAtLift(l.Id));

        private static string Fingerprint(GameSession session)
        {
            var text = new StringBuilder();
            foreach (var v in session.Visitors.Registry.All.OrderBy(v => v.Id))
            {
                text.Append(v.Id).Append(':').Append(v.State).Append(';');
            }

            return text.ToString();
        }
    }
}
