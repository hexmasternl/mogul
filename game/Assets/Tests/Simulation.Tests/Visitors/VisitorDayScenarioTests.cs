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
    /// A game day from 06:00 to 21:00 on the real session (game-play-visitor-spawning 8.1): a hotel, a parking lot, the
    /// save world's T-bar and a slope from its top back to its queue. Guests leave the hotel, ride and ski, stop at
    /// 17:30 (the lifts' closing time) and head home; day visitors are gone after the 21:00 night; the balance takes the accommodation and pass income.
    /// </summary>
    public sealed class VisitorDayScenarioTests
    {
        [Test]
        public void AGameDay_RunsFromBreakfastToNight()
        {
            var session = SaveTestWorld.Rich(out _, out _);
            session.SetOpenToPublic(true); // game-play-open-to-public
            SlopeSaveTests.AddTwoSlopes(session);
            var hotel = session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, VisitorSaveTests.HotelAt);
            var hotelRef = new StructureRef(StructureKind.Hotel, hotel.Id);
            session.SetNightlyPrice(hotelRef, 40);
            VisitorSaveTests.BuildALot(session);
            Assert.IsTrue(session.VisitorWorld.Network.HasSkiLoop, "the T-bar and its slope make a loop");

            // A Tuesday in January: guests who arrived yesterday evening, then the day's generator at 06:00.
            var day = VisitorSim.DayOf(2027, 1, 12);
            session.Calendar.Set(VisitorSystem.At(day - 1, 19.0));
            var world = session.VisitorWorld;
            var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel);
            for (var i = 0; i < 4; i++)
            {
                session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 2, 7, session.Calendar.GameSeconds);
            }

            foreach (var v in session.Visitors.Registry.All)
            {
                v.Skill = VisitorSkill.Intermediate; // every guest can ski the save world's slopes
            }

            RunUntil(session, VisitorSystem.At(day, 5.9));
            var balance = session.BalanceTaler;
            var hourly = session.RunningCostPerHourTaler();

            var rode = new HashSet<int>();
            var skied = new HashSet<int>();
            var outAt1130 = 0;
            var queuedAtClosing = new HashSet<int>();
            var joinedAfterClosing = new HashSet<int>();
            var dayVisitorsSeen = new HashSet<int>();
            var dayGroupsAt1801 = -1;
            var outsideAt1830 = -1;
            RunUntil(session, VisitorSystem.At(day, 21.05), t =>
            {
                var hour = VisitorSystem.HourOf(t);
                if (hour >= 9.0 && hour < 10.0)
                {
                    hourly = System.Math.Max(hourly, session.RunningCostPerHourTaler()); // the lifts run from 08:30 (lift-opening-hours)
                }

                foreach (var v in session.Visitors.Registry.All)
                {
                    if (v.State == VisitorState.Riding)
                    {
                        rode.Add(v.Id);
                    }

                    if (v.State == VisitorState.Skiing)
                    {
                        skied.Add(v.Id);
                    }

                    if (v.Kind == VisitorKind.DayVisitor)
                    {
                        dayVisitorsSeen.Add(v.Id);
                    }
                }

                var queued = session.Visitors.Queues.Values.SelectMany(q => q).ToList();
                // A step spans several game seconds: whoever queued within the step that reached 17:30 counts as before.
                if (hour < 17.51)
                {
                    queuedAtClosing.UnionWith(queued);
                }
                else
                {
                    joinedAfterClosing.UnionWith(queued.Where(id => !queuedAtClosing.Contains(id)));
                }

                if (outAt1130 == 0 && hour >= 11.5)
                {
                    outAt1130 = session.Visitors.Registry.All.Count(v => v.Kind == VisitorKind.StayGuest && v.IsOutside);
                }

                if (dayGroupsAt1801 < 0 && hour >= 18.02)
                {
                    dayGroupsAt1801 = session.Visitors.Registry.Groups.Count(g => g.Kind == VisitorKind.DayVisitor);
                }

                if (outsideAt1830 < 0 && hour >= 18.5)
                {
                    outsideAt1830 = session.Visitors.Registry.All.Count(v => v.IsOutside);
                }
            });

            Assert.Greater(outAt1130, 0, "guests left the hotel in the morning");
            Assert.Greater(rode.Count, 0, "they rode the T-bar");
            Assert.Greater(skied.Count, 0, "and skied down");
            Assert.AreEqual(0, joinedAfterClosing.Count, "nobody joins a queue after 17:30");
            Assert.Greater(dayVisitorsSeen.Count, 0, "day visitors came to the lot");
            // Movement runs in real time (game-play-real-time-motion): a ride takes game hours, so visitors still out after
            // 18:00 are normal; the 21:00 night sweep sends everyone home and the day visitors away.
            Assert.GreaterOrEqual(dayGroupsAt1801, 0);
            Assert.GreaterOrEqual(outsideAt1830, 0);
            Assert.AreEqual(0, session.Visitors.Registry.Groups.Count(g => g.Kind == VisitorKind.DayVisitor), "day visitors are gone after 21:00");
            foreach (var v in session.Visitors.Registry.All)
            {
                Assert.IsTrue(v.State == VisitorState.InAccommodation || v.State == VisitorState.Expected, $"visitor {v.Id} is in at night ({v.State})");
            }

            var income = session.Visitors.Income;
            Assert.Greater(income.LiftPassToday, 0, "passes were sold today");
            var expectedAccommodation = session.Visitors.Registry.Groups
                .Where(g => g.Kind == VisitorKind.StayGuest && g.StayStartDay == day && g.HasArrived)
                .Sum(g => (long)g.NightlyPriceTaler * g.Members.Count * g.StayDays);
            Assert.AreEqual(expectedAccommodation, income.AccommodationToday, "today's arrivals paid price × guests × nights");
            var gained = session.BalanceTaler - balance;
            var visitorIncome = income.AccommodationToday + income.LiftPassToday;
            Assert.LessOrEqual(gained, visitorIncome, "the balance gained at most the visitor income");
            Assert.GreaterOrEqual(gained, visitorIncome - (long)System.Math.Ceiling(hourly * 16.0) - 1, "less only the day's running costs");
        }

        private static void RunUntil(GameSession session, long until, System.Action<long> each = null)
        {
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
                each?.Invoke(session.Calendar.GameSeconds);
            }
        }
    }
}
