using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// The knock-on numbers of real-time motion (game-play-real-time-motion 5.1, design §6): a reference resort (the save
    /// world's T-bar with its slope loop, a hotel by its base, the save world's apartment block and a parking lot) runs one
    /// first-season game day at Play and at Fastest. Both give the same numbers; they are written to the test output
    /// and recorded in the task note.
    /// </summary>
    public sealed class ReferenceResortBalanceTests
    {
        private sealed class DayNumbers
        {
            public int Visitors;
            public int Riders;
            public int Rides;
            public SortedDictionary<int, int> RidersPerLift = new SortedDictionary<int, int>();
            public int PeakQueue;
            public int OutsideAt16 = -1;
            public int OutsideBefore21 = -1;
            public int OutsideAfter21 = -1;
            public long LiftPassToday;
            public long AccommodationToday;
            public long ExpectedLiftPass;
            public long ExpectedAccommodation;
            public long Balance;
            public string Waits = "";

            public override string ToString() =>
                $"visitors {Visitors}, riders {Riders}, rides {Rides} ({(Visitors > 0 ? (double)Rides / Visitors : 0):0.00} per visitor, "
                + $"{(Riders > 0 ? (double)Rides / Riders : 0):0.00} per rider), riders per lift [{string.Join(", ", RidersPerLift.Select(p => p.Key + ": " + p.Value))}], "
                + $"peak queue {PeakQueue}, outside at 16:00 {OutsideAt16}, outside just before 21:00 {OutsideBefore21}, after the 21:00 night {OutsideAfter21}, "
                + $"lift passes Tl {LiftPassToday} (expected {ExpectedLiftPass}), accommodation Tl {AccommodationToday} (expected {ExpectedAccommodation}), balance {Balance}, "
                + $"waits {Waits}";
        }

        private static GameSession Resort(long day)
        {
            var session = SaveTestWorld.Rich(out _, out _);
            session.SetOpenToPublic(true);
            SlopeSaveTests.AddTwoSlopes(session);
            var hotel = session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, VisitorSaveTests.HotelAt);
            session.SetNightlyPrice(new StructureRef(StructureKind.Hotel, hotel.Id), 60);
            VisitorSaveTests.BuildALot(session);
            session.Calendar.Set(VisitorSystem.At(day, 5.0));
            return session;
        }

        private static DayNumbers RunDay(GameSpeed speed, double[] frames)
        {
            var day = VisitorSim.DayOf(2027, 1, 12);
            var session = Resort(day);
            Assert.IsTrue(session.VisitorWorld.Network.HasSkiLoop);
            session.Speed.Select(speed);
            var n = new DayNumbers();
            var lastState = new Dictionary<int, VisitorState>();
            var everyone = new HashSet<int>();
            var riders = new HashSet<int>();
            var paidStay = new Dictionary<int, long>();
            var paidPasses = new Dictionary<int, long>();
            var frame = 0;
            const int Segment = 50; // observe every 50 steps (5 real seconds at Play): the same points at every speed
            while (session.Calendar.GameSeconds < VisitorSystem.At(day, 21.1))
            {
                var target = session.Clock.Steps + Segment;
                while (session.Clock.Steps < target)
                {
                    var due = (target - session.Clock.Steps) * (double)session.Clock.StepSeconds;
                    var f = frames[frame++ % frames.Length] * session.Speed.Factor;
                    session.Advance(f < due ? f : due);
                }

                var hour = VisitorSystem.HourOf(session.Calendar.GameSeconds);
                foreach (var v in session.Visitors.Registry.All)
                {
                    if (v.State != VisitorState.Expected)
                    {
                        everyone.Add(v.Id);
                    }

                    lastState.TryGetValue(v.Id, out var was);
                    if (v.State == VisitorState.Riding && was != VisitorState.Riding)
                    {
                        n.Rides++;
                        riders.Add(v.Id);
                        n.RidersPerLift.TryGetValue(v.LiftId, out var c);
                        n.RidersPerLift[v.LiftId] = c + 1;
                    }

                    lastState[v.Id] = v.State;
                }

                n.PeakQueue = System.Math.Max(n.PeakQueue, session.Visitors.Queues.Values.Sum(q => q.Count));
                var outside = session.Visitors.Registry.All.Count(v => v.IsOutside);

                if (n.OutsideAt16 < 0 && hour >= 16.0)
                {
                    n.OutsideAt16 = outside;
                }

                // What today's arrivals paid, kept per group: day visitors who went home early leave the registry.
                foreach (var g in session.Visitors.Registry.Groups.Where(g => g.HasArrived && g.StayStartDay == day))
                {
                    paidStay[g.Id] = g.Kind == VisitorKind.StayGuest ? (long)g.NightlyPriceTaler * g.Members.Count * g.StayDays : 0L;
                    paidPasses[g.Id] = g.Members.Sum(id => session.Visitors.Registry.Find(id).PassesPaidTaler);
                }

                if (hour >= 20.9 && hour < 21.0)
                {
                    n.OutsideBefore21 = outside;
                }

                if (n.OutsideAfter21 < 0 && hour >= 21.0)
                {
                    n.OutsideAfter21 = outside;
                }
            }

            n.ExpectedAccommodation = paidStay.Values.Sum();
            n.ExpectedLiftPass = paidPasses.Values.Sum();
            n.Visitors = everyone.Count;
            n.Riders = riders.Count;
            var income = session.Visitors.Income;
            n.LiftPassToday = income.LiftPassToday;
            n.AccommodationToday = income.AccommodationToday;
            n.Balance = session.BalanceTaler;
            var stats = session.Visitors.QueueStats;
            n.Waits = "peaks [" + string.Join(", ", stats.Lifts.Select(p => p.Key + ": " + p.Value.PeakToday + " min")) + "], "
                + $"average {stats.AverageWaitYesterday:0.000} min over {stats.YesterdayBoardings} boardings";
            return n;

        }

        [Test]
        public void AReferenceDay_GivesTheSameNumbersAtPlayAndFastest_AndIncomeMatchesTheArrivals()
        {
            var play = RunDay(GameSpeed.Play, new[] { 1.0 / 60.0, 1.0 / 30.0, 1.0 / 144.0 });
            var fastest = RunDay(GameSpeed.Fastest, new[] { 1.0 / 144.0, 1.0 / 20.0, 1.0 / 75.0, 0.2 });
            TestContext.WriteLine("Play:  " + play);
            TestContext.WriteLine("Fastest: " + fastest);
            Assert.AreEqual(play.ToString(), fastest.ToString(), "the same day at both speeds");
            Assert.Greater(play.Visitors, 0, "visitors came");
            Assert.Greater(play.Rides, 0, "and rode: " + play);
            Assert.AreEqual(play.ExpectedAccommodation, play.AccommodationToday, "accommodation income matches the arrivals");
            Assert.AreEqual(play.ExpectedLiftPass, play.LiftPassToday, "lift-pass income matches the arrivals");
            Assert.AreEqual(0, play.OutsideAfter21, "the night sends everyone home");
        }
    }
}
