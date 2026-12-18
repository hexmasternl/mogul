using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>visitor-ratings day ratings, visit rating and visit tally; resort-reputation ratings (game-play-guest-reviews 1.1, 1.2).</summary>
    public sealed class VisitorRatingsTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = 0) => VisitorSystem.At(Day + day, hour);

        /// <summary>A hotel and a parking lot with no lifts or slopes: visitors stay in, so only the test moves their mood.</summary>
        private static (VisitorSystem, FixedVisitorWorld) StayInWorld()
        {
            var world = new FixedVisitorWorld();
            world.AccommodationList.Add(new VisitorHome(VisitorHomeKind.Hotel, 1, VisitorSim.HotelAt, 40, 75.0, "Hotel 1"));
            world.ParkingLotList.Add(new VisitorHome(VisitorHomeKind.ParkingLot, 1, VisitorSim.LotAt, 150, 0.0, "Lot 1"));
            var system = new VisitorSystem();
            system.SetOpenToPublic(true);
            return (system, world);
        }

        // --- 1.1 day and visit ratings -----------------------------------------------------------------------------

        [Test]
        public void ADayVisitorGoingHome_WithMood72_GetsOneRatingOf72()
        {
            var (system, world) = StayInWorld();
            var ratings = new List<double>();
            system.DayRated += ratings.Add;
            var group = system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], 1, 1, At(10));
            var v = system.Registry.Find(group.Members[0]);
            v.Mood = 72f;
            VisitorSim.Run(system, world, At(10), At(20), 60); // day visitors leave between 17:30 and 19:00
            Assert.IsNull(system.Registry.FindGroup(group.Id), "the day visitors went home");
            CollectionAssert.AreEqual(new[] { 72.0 }, ratings);
            CollectionAssert.AreEqual(new[] { 72f }, v.DayRatings);
            Assert.AreEqual(72.0, v.VisitRating, 1e-6);
        }

        [Test]
        public void AStayGuest_IsRatedEachNight_AndTheStayContinues()
        {
            var (system, world) = StayInWorld();
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 4, At(10));
            var v = system.Registry.Find(group.Members[0]);
            VisitorSim.Run(system, world, At(10), At(20.5, 1), 300);
            v.Mood = 41f;
            VisitorSim.Run(system, world, At(20.5, 1), At(22, 1), 300);
            Assert.AreEqual(2, v.DayRatings.Count, "the arrival day and the second day");
            Assert.AreEqual(41f, v.DayRatings[1]);
            Assert.IsNotNull(system.Registry.FindGroup(group.Id), "the stay continues");
        }

        [Test]
        public void LeavingEarlyAt18_ThenTheEveningSweep_GivesOneRating()
        {
            var (system, world) = StayInWorld();
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, At(10));
            var v = system.Registry.Find(group.Members[0]);
            v.Mood = 18f;
            Assert.IsTrue(system.EndDay(v, At(11)), "leaving early ends the day");
            v.Mood = 50f; // an evening out
            VisitorSim.Run(system, world, At(11), At(22), 300);
            CollectionAssert.AreEqual(new[] { 18f }, v.DayRatings, "other arrivals may rate too; this guest rated once");
            Assert.IsFalse(system.EndDay(v, At(21.5)), "at most one rating a day");
        }

        [Test]
        public void AThreeDayStay_With80_60_40_HasVisitRating60_AndLeavesWithThreeRatings()
        {
            var (system, world) = StayInWorld();
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, At(10));
            var v = system.Registry.Find(group.Members[0]);
            var moods = new[] { 80f, 60f, 40f };
            var t = At(10);
            for (var d = 0; d < 3; d++)
            {
                VisitorSim.Run(system, world, t, At(20.5, d), 300);
                v.Mood = moods[d];
                t = At(20.5, d);
            }

            VisitorSim.Run(system, world, t, At(8, 3), 300);
            Assert.IsNull(system.Registry.FindGroup(group.Id), "the stay ended on the departure morning");
            CollectionAssert.AreEqual(moods, v.DayRatings);
            Assert.AreEqual(60.0, v.VisitRating, 1e-6);
            Assert.AreEqual(60.0, VisitorRatings.VisitRating(new List<float> { 80f, 60f, 40f }), 1e-6);
        }

        [Test]
        public void ADayRating_IsTheMoodRoundedToATenth()
        {
            Assert.AreEqual(72.4f, VisitorRatings.DayRating(72.43f));
            Assert.AreEqual(0f, VisitorRatings.DayRating(-3f));
            Assert.AreEqual(100f, VisitorRatings.DayRating(140f));
        }

        [Test]
        public void SixtyRatingsAveraging80_WithValue50_GiveTarget68()
        {
            var tuning = ResortValueTuning.CreateDefault();
            Assert.AreEqual(68.0, new Reputation(tuning).Target(50.0, 80.0, 60), 1e-5);

            var session = GameSession.FromMap(Mogul.Tests.Accommodation.ApartmentPlacementTests.Field((x, z) => 1500f, 121), new MapCover());
            var now = session.Calendar.GameSeconds;
            for (var i = 0; i < 60; i++)
            {
                var v = new Visitor { Mood = i % 2 == 0 ? 70f : 90f };
                Assert.IsTrue(session.Visitors.EndDay(v, now));
            }

            Assert.AreEqual(60, session.ResortValue.PendingRatedVisitors);
            Assert.AreEqual(80.0, session.ResortValue.PendingRatingSum / 60.0, 1e-9);
            var value = session.ResortValue.Result.Value;
            var before = session.ResortValue.Reputation.Value;
            var target = session.ResortValue.TonightsTarget;
            Assert.AreEqual(0.4 * value + 0.6 * 80.0, target, 1e-5);
            session.ResortValue.Night();
            var rate = target >= before ? tuning.RiseRate : tuning.FallRate;
            Assert.AreEqual(before + rate * (target - before), session.ResortValue.Reputation.Value, 1e-6);
            Assert.AreEqual(0, session.ResortValue.PendingRatedVisitors, "cleared after the night");
        }

        // --- 1.2 visit tally ---------------------------------------------------------------------------------------

        [Test]
        public void WaitsAtTwoLifts_SumPerTopic_AndNameTheLiftWithTheLargestChange()
        {
            var (system, world) = StayInWorld();
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, At(10));
            var v = system.Registry.Find(group.Members[0]);
            system.Think(v, At(10.5), ThoughtKind.LongWait, ThoughtSubjectKind.Lift, 1, 18, false, -8f);
            system.Think(v, At(12.5), ThoughtKind.LongWait, ThoughtSubjectKind.Lift, 1, 15, false, -6f);
            system.Think(v, At(14.5), ThoughtKind.LongWait, ThoughtSubjectKind.Lift, 2, 9, false, -3f);
            var lifts = v.Tally[ReviewTopic.LiftsAndQueues];
            Assert.AreEqual(-17f, lifts.NegSum, 1e-5f);
            Assert.AreEqual(0f, lifts.PosSum);
            Assert.AreEqual(3, lifts.Count);
            Assert.AreEqual(ThoughtSubjectKind.Lift, lifts.PlaceKind);
            Assert.AreEqual(1, lifts.PlaceId, "the Dorfbahn (lift 1)");

            system.RemovePlace(ThoughtSubjectKind.Lift, 1); // the Dorfbahn is demolished
            lifts = v.Tally[ReviewTopic.LiftsAndQueues];
            Assert.AreEqual(-17f, lifts.NegSum, 1e-5f, "the sums stay");
            Assert.AreEqual(3, lifts.Count);
            Assert.IsFalse(lifts.HasPlace, "no place is named any more");
        }

        [Test]
        public void EveryThoughtKind_IsMappedToATopic_OrListedAsIgnored()
        {
            foreach (ThoughtKind kind in Enum.GetValues(typeof(ThoughtKind)))
            {
                var mapped = ReviewTopics.TryTopicOf(kind, out _);
                var ignored = new List<ThoughtKind>(ReviewTopics.Ignored).Contains(kind);
                Assert.IsTrue(mapped ^ ignored, kind + " must be mapped or ignored, not both");
            }

            ReviewTopics.TryTopicOf(ThoughtKind.LongWait, out var wait);
            ReviewTopics.TryTopicOf(ThoughtKind.GoodRun, out var run);
            ReviewTopics.TryTopicOf(ThoughtKind.Venue, out var venue);
            ReviewTopics.TryTopicOf(ThoughtKind.ArrivalNice, out var arrival);
            Assert.AreEqual(ReviewTopic.LiftsAndQueues, wait);
            Assert.AreEqual(ReviewTopic.Pistes, run);
            Assert.AreEqual(ReviewTopic.FoodAndDrink, venue);
            Assert.AreEqual(ReviewTopic.Lodging, arrival);
        }

        [Test]
        public void AnEmptyTally_IsEmpty_AndAPositiveMomentCountsAsGain()
        {
            var tally = new VisitTally();
            Assert.IsTrue(tally.IsEmpty);
            tally.Add(ThoughtKind.GoodRun, 4f, ThoughtSubjectKind.Slope, 7);
            Assert.IsFalse(tally.IsEmpty);
            Assert.AreEqual(4f, tally[ReviewTopic.Pistes].PosSum);
            Assert.AreEqual(7, tally[ReviewTopic.Pistes].PlaceId);
        }
    }
}
