using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Simulation.Visitors.Reviews;
using Mogul.Tests.Saving;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>Saving ratings, tallies and reviews (game-play-guest-reviews 3.1; visitor-ratings, guest-reviews, resort-reputation).</summary>
    public sealed class ReviewSaveTests
    {
        private static GameSession RoundTrip(GameSession session, Mogul.Simulation.Terrain.HeightField baseField, Mogul.Simulation.Terrain.Generation.MapCover cover) =>
            GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);

        private static Review ReviewNo(int i) => new Review
        {
            WriterName = "Guest " + i, Skill = (VisitorSkill)(i % 5), Budget = (Mogul.Simulation.Economy.ResortValue.VisitorBudget)(i % 4),
            Kind = i % 2 == 0 ? VisitorKind.StayGuest : VisitorKind.DayVisitor, Days = 1 + i % 7, Stars = 1 + i % 5, Rating = i,
            Text = "Review " + i, HasTopic = i % 3 != 0, Topic = (ReviewTopic)(i % ReviewTopics.Count),
            PlaceKind = i % 2 == 0 ? ThoughtSubjectKind.Lift : ThoughtSubjectKind.None, PlaceId = i, PlaceName = i % 2 == 0 ? "Lift " + i : "", Time = 1000 + i,
        };

        [Test]
        public void ARoundTrip_Keeps57ReviewsInOrder_AndAMidStayGuestsRatingsAndTally()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var group = VisitorSaveTests.AddVisitors(session);
            var guest = session.Visitors.Registry.Find(group.Members[0]);
            guest.DayRatings.AddRange(new[] { 70f, 55f });
            guest.LastRatedDay = 1234;
            guest.Tally.Add(ThoughtKind.GoodRun, 4f, ThoughtSubjectKind.Slope, 3);
            guest.Tally.Add(ThoughtKind.HardRun, -2f, ThoughtSubjectKind.Slope, 4);
            for (var i = 0; i < 57; i++)
            {
                session.Visitors.Reviews.Add(ReviewNo(i));
            }

            var restored = RoundTrip(session, baseField, cover);
            var reviews = restored.Visitors.Reviews;
            Assert.AreEqual(57, reviews.Count);
            for (var i = 0; i < 57; i++)
            {
                var a = ReviewNo(i);
                var b = reviews[i];
                Assert.AreEqual(a.WriterName, b.WriterName);
                Assert.AreEqual(a.Skill, b.Skill);
                Assert.AreEqual(a.Budget, b.Budget);
                Assert.AreEqual(a.Kind, b.Kind);
                Assert.AreEqual(a.Days, b.Days);
                Assert.AreEqual(a.Stars, b.Stars);
                Assert.AreEqual(a.Text, b.Text);
                Assert.AreEqual(a.HasTopic, b.HasTopic);
                Assert.AreEqual(a.Topic, b.Topic);
                Assert.AreEqual(a.PlaceKind, b.PlaceKind);
                Assert.AreEqual(a.PlaceId, b.PlaceId);
                Assert.AreEqual(a.PlaceName, b.PlaceName);
                Assert.AreEqual(a.Time, b.Time);
            }

            var back = restored.Visitors.Registry.Find(guest.Id);
            CollectionAssert.AreEqual(new[] { 70f, 55f }, back.DayRatings);
            Assert.AreEqual(1234, back.LastRatedDay);
            Assert.AreEqual(guest.VisitRating, back.VisitRating);
            var pistes = back.Tally[ReviewTopic.Pistes];
            Assert.AreEqual(4f, pistes.PosSum);
            Assert.AreEqual(-2f, pistes.NegSum);
            Assert.AreEqual(2, pistes.Count);
            Assert.AreEqual(ThoughtSubjectKind.Slope, pistes.PlaceKind);
            Assert.AreEqual(3, pistes.PlaceId);
            Assert.IsTrue(back.Tally[ReviewTopic.LiftsAndQueues].Count == 0);
            Assert.AreEqual(SaveFormat.ToJson(session.Capture()), SaveFormat.ToJson(restored.Capture()), "resaving gives the same save");
        }

        [Test]
        public void ASaveDuringTheDay_GivesTheSameReputationAfterTheNight()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var now = session.Calendar.GameSeconds;
            for (var i = 0; i < 30; i++)
            {
                session.Visitors.EndDay(new Visitor { Mood = 40f + i }, now);
            }

            Assert.AreEqual(30, session.ResortValue.PendingRatedVisitors);
            var restored = RoundTrip(session, baseField, cover);
            Assert.AreEqual(30, restored.ResortValue.PendingRatedVisitors);
            Assert.AreEqual(session.ResortValue.PendingRatingSum, restored.ResortValue.PendingRatingSum, 1e-9);
            session.ResortValue.Night();
            restored.ResortValue.Night();
            Assert.AreEqual(session.ResortValue.Reputation.Value, restored.ResortValue.Reputation.Value, 1e-9);
        }

        [Test]
        public void AnOlderSave_LoadsWithAnEmptyFeed_NoRatings_AndEmptyTallies()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var group = VisitorSaveTests.AddVisitors(session);
            var guest = session.Visitors.Registry.Find(group.Members[0]);
            guest.DayRatings.Add(60f);
            guest.Tally.Add(ThoughtKind.LongWait, -5f, ThoughtSubjectKind.Lift, 1);
            session.Visitors.Reviews.Add(ReviewNo(1));
            session.ResortValue.RecordDayRating(50);
            var body = Newtonsoft.Json.Linq.JObject.Parse(SaveFormat.ToJson(session.Capture()));
            ((Newtonsoft.Json.Linq.JObject)body["Visitors"]).Remove("Reviews");
            ((Newtonsoft.Json.Linq.JObject)body["ResortValue"]).Remove("RatingSum");
            ((Newtonsoft.Json.Linq.JObject)body["ResortValue"]).Remove("RatedVisitors");
            foreach (Newtonsoft.Json.Linq.JObject v in (Newtonsoft.Json.Linq.JArray)body["Visitors"]["Visitors"])
            {
                v.Remove("DayRatings");
                v.Remove("LastRatedDay");
                v.Remove("Tally");
            }

            var migrated = Migrations.Run(body, 27);
            var restored = GameSession.Restore(migrated.ToObject<SaveSnapshot>(Newtonsoft.Json.JsonSerializer.Create(SaveFormat.Settings)), baseField, cover);
            Assert.AreEqual(0, restored.Visitors.Reviews.Count);
            Assert.AreEqual(0, restored.ResortValue.PendingRatedVisitors);
            var back = restored.Visitors.Registry.Find(guest.Id);
            Assert.AreEqual(0, back.DayRatings.Count);
            Assert.AreEqual(-1, back.LastRatedDay);
            Assert.IsTrue(back.Tally.IsEmpty);
        }

        [Test]
        public void NormalAndFastestSpeed_WriteTheSameReviews()
        {
            // Game speeds only change how many fixed steps run per frame (FixedStepClock), so the same commands at Play and at Fastest
            // speed must write the same reviews, at the same game time.
            GameSession Resort()
            {
                var session = SaveTestWorld.Rich(out _, out _);
                session.SetOpenToPublic(true);
                Mogul.Tests.Slopes.SlopeSaveTests.AddTwoSlopes(session);
                session.AddHotel(Mogul.Simulation.Accommodation.Hotels.HotelCatalogue.IdOf(
                    Mogul.Simulation.Accommodation.Hotels.HotelSize.Small, Mogul.Simulation.Accommodation.Hotels.HotelVariant.Regular), 18, VisitorSaveTests.HotelAt);
                VisitorSaveTests.BuildALot(session);
                var day = VisitorSim.DayOf(2027, 1, 12);
                session.Calendar.Set(VisitorSystem.At(day, 7.0));
                var world = session.VisitorWorld;
                var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel);
                for (var i = 0; i < 4; i++)
                {
                    session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 3, 1, session.Calendar.GameSeconds);
                }

                return session;
            }

            string Run(GameSpeed speed, double[] frames)
            {
                var session = Resort();
                session.Speed.Select(speed);
                const long target = 34_000; // 07:00 to about 09:00 the next day at 1.5 game seconds a step: through the evening and the night into the next morning
                while (session.Clock.Steps < target)
                {
                    var due = (target - session.Clock.Steps) * (double)session.Clock.StepSeconds;
                    var frame = frames[(int)(session.Clock.Steps % frames.Length)] * session.Speed.Factor;
                    session.Advance(frame < due ? frame : due);
                }

                return string.Join("\n", session.Visitors.Reviews.Items.Select(r => r.WriterName + "|" + r.Stars + "|" + r.Text + "|" + r.Time));
            }

            var normal = Run(GameSpeed.Play, new[] { 1.0 / 60.0, 1.0 / 30.0, 1.0 / 144.0 });
            var fastest = Run(GameSpeed.Fastest, new[] { 1.0 / 144.0, 1.0 / 20.0, 1.0 / 75.0, 0.2 });
            Assert.IsNotEmpty(normal, "the departing groups wrote reviews");
            Assert.AreEqual(normal, fastest);
        }
    }
}
