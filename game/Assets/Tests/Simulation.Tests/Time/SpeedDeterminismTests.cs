using System.Linq;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using Mogul.Tests.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Time
{
    /// <summary>
    /// The same resort and actions give the same game whatever the speed and frame rate (game-hud-time-controls task 1.4,
    /// time-controls spec "Same outcome at every speed").
    /// </summary>
    public sealed class SpeedDeterminismTests
    {
        /// <summary>Ten game hours by day: 2 400 simulation seconds at 15 game seconds each, 24 000 steps.</summary>
        private const long TenGameHourSteps = 24_000;

        /// <summary>Runs frames of the given real lengths in turn, at <paramref name="speed"/>, until the step target is reached.</summary>
        private static void Run(GameSession session, GameSpeed speed, double[] frames, long target, System.Action each = null)
        {
            session.Speed.Select(speed);
            var start = session.Clock.Steps;
            var i = 0;
            while (session.Clock.Steps - start < target)
            {
                var due = (target - (session.Clock.Steps - start)) * (double)session.Clock.StepSeconds;
                var frame = frames[i++ % frames.Length] * session.Speed.Factor;
                // The last frame stops on the target, the way the player would press Pause at that moment.
                session.Advance(frame < due ? frame : due);
                each?.Invoke();
            }
        }

        [Test]
        public void TenGameHours_AtPlayAndAtFastest_EndInTheSameGame()
        {
            var play = SaveTestWorld.Rich(out _, out _);
            var fastest = SaveTestWorld.Rich(out _, out _);
            var playFrames = new[] { 1.0 / 60.0, 1.0 / 30.0, 1.0 / 144.0 };
            var fastestFrames = new[] { 1.0 / 144.0, 1.0 / 20.0, 1.0 / 75.0, 0.2 };

            Run(play, GameSpeed.Play, playFrames, TenGameHourSteps);
            Run(fastest, GameSpeed.Fastest, fastestFrames, TenGameHourSteps);

            Assert.AreEqual(play.Clock.Steps, fastest.Clock.Steps, "the same steps ran");
            Assert.AreEqual(play.Calendar.GameSeconds, fastest.Calendar.GameSeconds, "game time");
            Assert.AreEqual(play.BalanceTaler, fastest.BalanceTaler, "balance");
            Assert.AreEqual(play.Visitors.Registry.Count, fastest.Visitors.Registry.Count, "visitor count");
            for (var i = 0; i < play.Lifts.TowLifts.Count; i++)
            {
                Assert.AreEqual(play.Lifts.TowLifts[i].State.CableOffset, fastest.Lifts.TowLifts[i].State.CableOffset, "tow lift " + i);
            }

            var a = play.Capture();
            var b = fastest.Capture();
            b.Clock = a.Clock; // only the leftover partial step may differ with the frame split
            CollectionAssert.AreEqual(
                SaveFormat.Encode(SaveTestWorld.Header(play), a, SaveFormat.Deflate),
                SaveFormat.Encode(SaveTestWorld.Header(play), b, SaveFormat.Deflate),
                "the whole game state, lift states included");
        }

        /// <summary>
        /// The rich world with its T-bar loop open to the public, a hotel and a parking lot, and 16 guests who arrived
        /// at 07:00 (game-play-real-time-motion 1.2).
        /// </summary>
        private static GameSession VisitorResort()
        {
            var session = SaveTestWorld.Rich(out _, out _);
            session.SetOpenToPublic(true);
            Mogul.Tests.Slopes.SlopeSaveTests.AddTwoSlopes(session);
            session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, VisitorSaveTests.HotelAt);
            VisitorSaveTests.BuildALot(session);
            var day = VisitorSim.DayOf(2027, 1, 12);
            session.Calendar.Set(VisitorSystem.At(day, 7.0));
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

            return session;
        }

        [Test]
        public void TenGameHoursWithVisitors_AtPlayAndAtFastest_EndInTheSameGame()
        {
            var play = VisitorResort();
            var fastest = VisitorResort();
            var playCounts = CountRidesAndRuns(play);
            var fastestCounts = CountRidesAndRuns(fastest);
            var walked = false;
            var skied = false;
            var rode = false;
            Run(play, GameSpeed.Play, new[] { 1.0 / 60.0, 1.0 / 30.0, 1.0 / 144.0 }, TenGameHourSteps, () =>
            {
                foreach (var v in play.Visitors.Registry.All)
                {
                    walked |= v.State == VisitorState.Walking;
                    skied |= v.State == VisitorState.Skiing;
                    rode |= v.State == VisitorState.Riding;
                }
            });
            Run(fastest, GameSpeed.Fastest, new[] { 1.0 / 144.0, 1.0 / 20.0, 1.0 / 75.0, 0.2 }, TenGameHourSteps);

            Assert.IsTrue(walked && skied && rode, $"visitors walked ({walked}), skied ({skied}) and rode ({rode})");
            Assert.AreEqual(play.Calendar.GameSeconds, fastest.Calendar.GameSeconds, "game time");
            Assert.AreEqual(play.BalanceTaler, fastest.BalanceTaler, "balance");
            Assert.AreEqual(play.Visitors.SeasonPassState.Sold, fastest.Visitors.SeasonPassState.Sold, "season passes sold");
            Assert.AreEqual(play.Visitors.SeasonPassState.SaleDay, fastest.Visitors.SeasonPassState.SaleDay, "season pass sale day");
            CollectionAssert.AreEqual(play.Visitors.PassCounts.SeasonById, fastest.Visitors.PassCounts.SeasonById, "passes sold per type");
            var hv = fastest.Visitors.Registry.All.ToList();
            var k = 0;
            foreach (var v in play.Visitors.Registry.All)
            {
                Assert.AreEqual(v.State, hv[k].State, "visitor state " + v.Id);
                Assert.AreEqual(v.Position, hv[k].Position, "visitor position " + v.Id);
                k++;
            }

            Assert.AreEqual(k, hv.Count, "visitor count");
            Assert.Greater(playCounts.Values.Sum(c => c.Runs), 0, "visitors finished runs");
            CollectionAssert.AreEquivalent(playCounts.Keys, fastestCounts.Keys, "the same visitors rode or skied");
            foreach (var pair in playCounts)
            {
                Assert.AreEqual(pair.Value.Rides, fastestCounts[pair.Key].Rides, "lift rides of visitor " + pair.Key);
                Assert.AreEqual(pair.Value.Runs, fastestCounts[pair.Key].Runs, "runs of visitor " + pair.Key);
            }

            for (var i = 0; i < play.Lifts.TowLifts.Count; i++)
            {
                Assert.AreEqual(play.Lifts.TowLifts[i].State.CableOffset, fastest.Lifts.TowLifts[i].State.CableOffset, "tow lift " + i);
            }

            var a = play.Capture();
            var b = fastest.Capture();
            b.Clock = a.Clock;
            CollectionAssert.AreEqual(
                SaveFormat.Encode(SaveTestWorld.Header(play), a, SaveFormat.Deflate),
                SaveFormat.Encode(SaveTestWorld.Header(play), b, SaveFormat.Deflate),
                "the whole game state, visitors and carriers included");
        }

        /// <summary>Lift rides and finished runs per visitor id, counted from the visitor events (game-play-game-speeds 4.1).</summary>
        private sealed class Counts
        {
            public int Rides;
            public int Runs;
        }

        private static System.Collections.Generic.Dictionary<int, Counts> CountRidesAndRuns(GameSession session)
        {
            var counts = new System.Collections.Generic.Dictionary<int, Counts>();
            Counts Of(int id) => counts.TryGetValue(id, out var c) ? c : counts[id] = new Counts();
            session.Visitors.LiftBoarded += id => Of(id).Rides++;
            session.Visitors.RunFinished += id => Of(id).Runs++;
            return counts;
        }

        [Test]
        public void Paused30RealSeconds_MovesNoVisitorCarrierOrClock()
        {
            var session = VisitorResort();
            Run(session, GameSpeed.Play, new[] { 1.0 / 60.0 }, 18_000); // to 12:00: visitors are out on the lift and slopes
            var before = SaveFormat.Encode(SaveTestWorld.Header(session), session.Capture(), SaveFormat.Deflate);
            session.Speed.Select(GameSpeed.Paused);
            for (var i = 0; i < 30 * 60; i++)
            {
                session.Advance(1.0 / 60.0 * session.Speed.Factor);
            }

            CollectionAssert.AreEqual(before, SaveFormat.Encode(SaveTestWorld.Header(session), session.Capture(), SaveFormat.Deflate), "nothing moved");
        }
    }
}
