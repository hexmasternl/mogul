using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using Mogul.Simulation.Visitors.Reviews;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>guest-reviews templates, writing and the feed (game-play-guest-reviews 2.1, 2.2).</summary>
    public sealed class GuestReviewTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = 0) => VisitorSystem.At(Day + day, hour);

        private static (VisitorSystem, FixedVisitorWorld) StayInWorld()
        {
            var world = new FixedVisitorWorld();
            world.AccommodationList.Add(new VisitorHome(VisitorHomeKind.Hotel, 1, VisitorSim.HotelAt, 40, 75.0, "Hotel 1"));
            world.ParkingLotList.Add(new VisitorHome(VisitorHomeKind.ParkingLot, 1, VisitorSim.LotAt, 150, 0.0, "Lot 1"));
            var system = new VisitorSystem();
            system.SetOpenToPublic(true);
            return (system, world);
        }

        private static string PlaceName(ThoughtSubjectKind kind, long id) =>
            kind == ThoughtSubjectKind.Lift ? (id == 1 ? "Dorfbahn" : "Bergbahn") : kind == ThoughtSubjectKind.Slope ? "Wiese" : "Somewhere";

        private static Visitor Writer(ulong seed, params float[] ratings)
        {
            var v = new Visitor { AppearanceSeed = seed, Sex = VisitorSex.Female, Skill = VisitorSkill.Intermediate, Kind = VisitorKind.StayGuest };
            v.DayRatings.AddRange(ratings);
            return v;
        }

        private static Review Write(Visitor v, ReviewTemplates templates = null) =>
            ReviewWriter.Write(new VisitorGroup { Kind = v.Kind, Budget = VisitorBudget.Standard }, new[] { v }, templates ?? ReviewTemplates.CreateDefault(), PlaceName, At(18));

        // --- 2.1 templates -----------------------------------------------------------------------------------------

        [Test]
        public void EveryTopicAndPolarity_HasAtLeastThreeTemplates_WithAndWithoutAPlace_AndEveryStarBandThreeNeutral()
        {
            var t = ReviewTemplates.CreateDefault();
            foreach (var topic in ReviewTopics.All)
            {
                foreach (var positive in new[] { false, true })
                {
                    var withPlace = t.For(topic, positive, true);
                    var general = t.For(topic, positive, false);
                    Assert.GreaterOrEqual(withPlace.Count, 3, topic + " " + positive);
                    Assert.GreaterOrEqual(general.Count, 3, topic + " " + positive);
                    Assert.IsTrue(withPlace.All(s => s.Contains(ReviewTemplates.Place)), topic + ": every place sentence names the place");
                    Assert.IsTrue(general.All(s => !s.Contains(ReviewTemplates.Place)), topic + ": no general sentence names a place");
                }
            }

            for (var stars = 1; stars <= 5; stars++)
            {
                Assert.GreaterOrEqual(t.NeutralFor(stars).Count, 3, stars + " stars");
                Assert.IsTrue(t.NeutralFor(stars).All(s => !s.Contains(ReviewTemplates.Place)));
            }
        }

        [Test]
        public void EveryTemplatesPlaceholders_Resolve()
        {
            var t = ReviewTemplates.CreateDefault();
            var all = t.Groups.SelectMany(g => g.WithPlace.Concat(g.General)).Concat(t.Neutral.SelectMany(b => b.Sentences)).ToList();
            Assert.Greater(all.Count, 80);
            foreach (var s in all)
            {
                foreach (var days in new[] { 1, 4 })
                {
                    var text = ReviewTemplates.Fill(s, "Dorfbahn", 3, days);
                    Assert.IsFalse(text.Contains("{") || text.Contains("}"), s + " -> " + text);
                    Assert.IsNotEmpty(text);
                }
            }

            Assert.AreEqual("Waited ages at Dorfbahn, 3 times. Not coming back.", ReviewTemplates.Fill("Waited ages at {place}, {count}. Not coming back.", "Dorfbahn", 3, 2));
            Assert.AreEqual("once twice 1 day", ReviewTemplates.Fill("{count} ", null, 1, 1).Trim() + " " + ReviewTemplates.CountText(2) + " 1 day");
        }

        [Test]
        public void TheDesignerAsset_HoldsTheTemplates()
        {
            var asset = UnityEngine.Resources.Load<UnityEngine.ScriptableObject>("ReviewTemplates");
            Assert.IsNotNull(asset, "Content/Resources/ReviewTemplates.asset");
            var templates = (ReviewTemplates)asset.GetType().GetField("Templates").GetValue(asset);
            Assert.GreaterOrEqual(templates.For(ReviewTopic.Pistes, true, true).Count, 3);
            Assert.GreaterOrEqual(templates.NeutralFor(5).Count, 3);
        }

        // --- 2.2 writing -------------------------------------------------------------------------------------------

        [Test]
        public void ADepartingDayGroupOfThree_WritesOneReview_ByOneOfThem()
        {
            var (system, world) = StayInWorld();
            var group = system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], 3, 1, At(10));
            var names = group.Members.Select(id => system.Registry.Find(id).Name).ToList();
            VisitorSim.Run(system, world, At(10), At(20), 60); // day visitors leave between 17:30 and 19:00
            var mine = system.Reviews.Items.Where(r => names.Contains(r.WriterName)).ToList();
            Assert.AreEqual(1, mine.Count);
            Assert.AreEqual(VisitorKind.DayVisitor, mine[0].Kind);
            Assert.AreEqual(1, mine[0].Days);
            Assert.AreEqual(VisitorBudget.Standard, mine[0].Budget);
        }

        [Test]
        public void AStayGroupWithinItsStay_WritesNone_AndWritesOneWhenItLeaves()
        {
            var (system, world) = StayInWorld();
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 2, 4, At(10));
            var names = group.Members.Select(id => system.Registry.Find(id).Name).ToList();
            VisitorSim.Run(system, world, At(10), At(22, 1), 300);
            Assert.IsFalse(system.Reviews.Items.Any(r => names.Contains(r.WriterName)), "no review on the second night of the stay");
            VisitorSim.Run(system, world, At(22, 1), At(8, 4), 300);
            var mine = system.Reviews.Items.Where(r => names.Contains(r.WriterName)).ToList();
            Assert.AreEqual(1, mine.Count, "one review at the end of the stay");
            Assert.AreEqual(VisitorKind.StayGuest, mine[0].Kind);
            Assert.AreEqual("Stay guest", mine[0].KindText);
            Assert.AreEqual(4, mine[0].Days);
            Assert.AreEqual(At(7, 4), mine[0].Time);
        }

        [Test]
        public void Rating34_GivesTwoStars_And86_GivesFive()
        {
            Assert.AreEqual(2, Write(Writer(11, 34f)).Stars);
            Assert.AreEqual(5, Write(Writer(11, 86f)).Stars);
            Assert.AreEqual(1, VisitorRatings.StarsOf(19.9));
            Assert.AreEqual(2, VisitorRatings.StarsOf(20));
            Assert.AreEqual(3, VisitorRatings.StarsOf(40));
            Assert.AreEqual(4, VisitorRatings.StarsOf(60));
            Assert.AreEqual(4, VisitorRatings.StarsOf(79.9));
            Assert.AreEqual(5, VisitorRatings.StarsOf(80));
        }

        [Test]
        public void AQueueHeavyWriter_WithRating30_NamesTheDorfbahn()
        {
            var v = Writer(42, 30f);
            v.Tally.Add(ThoughtKind.LongWait, -8f, ThoughtSubjectKind.Lift, 1);
            v.Tally.Add(ThoughtKind.LongWait, -6f, ThoughtSubjectKind.Lift, 1);
            v.Tally.Add(ThoughtKind.LongWait, -3f, ThoughtSubjectKind.Lift, 2);
            v.Tally.Add(ThoughtKind.GoodRun, 4f, ThoughtSubjectKind.Slope, 5);
            var review = Write(v);
            Assert.AreEqual(2, review.Stars);
            Assert.IsTrue(review.HasTopic);
            Assert.AreEqual(ReviewTopic.LiftsAndQueues, review.Topic);
            StringAssert.Contains("Dorfbahn", review.Text);
            Assert.AreEqual("Dorfbahn", review.PlaceName);
            Assert.AreEqual(ThoughtSubjectKind.Lift, review.PlaceKind);
            Assert.AreEqual(1, review.PlaceId);
        }

        [Test]
        public void GreatRuns_WithRating84_NameTheWiese()
        {
            var v = Writer(43, 84f);
            v.Tally.Add(ThoughtKind.GoodRun, 4f, ThoughtSubjectKind.Slope, 5);
            v.Tally.Add(ThoughtKind.LongWait, -6f, ThoughtSubjectKind.Lift, 1);
            var review = Write(v);
            Assert.AreEqual(5, review.Stars);
            Assert.AreEqual(ReviewTopic.Pistes, review.Topic);
            StringAssert.Contains("Wiese", review.Text);
        }

        [Test]
        public void AnEmptyTally_GivesANeutralSentence_AndNoPlace()
        {
            var review = Write(Writer(44, 55f));
            Assert.AreEqual(3, review.Stars);
            Assert.IsFalse(review.HasTopic);
            Assert.IsFalse(review.HasPlace);
            CollectionAssert.Contains(ReviewTemplates.CreateDefault().NeutralFor(3).Select(s => ReviewTemplates.Fill(s, null, 0, 1)).ToList(), review.Text);
        }

        [Test]
        public void ATopicWhosePlaceIsGone_UsesASentenceWithoutAPlace()
        {
            var v = Writer(45, 30f);
            v.Tally.Add(ThoughtKind.LongWait, -8f, ThoughtSubjectKind.Lift, 1);
            v.Tally.RemovePlace(ThoughtSubjectKind.Lift, 1);
            var review = Write(v);
            Assert.AreEqual(ReviewTopic.LiftsAndQueues, review.Topic);
            Assert.IsFalse(review.HasPlace);
            CollectionAssert.Contains(ReviewTemplates.CreateDefault().For(ReviewTopic.LiftsAndQueues, false, false).ToList(), review.Text);
        }

        [Test]
        public void AGroupWithoutDayRatings_WritesNoReview()
        {
            Assert.IsNull(ReviewWriter.Write(new VisitorGroup(), new[] { Writer(1), Writer(2) }, ReviewTemplates.CreateDefault(), PlaceName, 0));
        }

        [Test]
        public void TheSameSeeds_GiveTheSameWriterAndText()
        {
            Review Run(ulong salt)
            {
                var members = new[] { Writer(100 + salt, 70f), Writer(200 + salt, 30f), Writer(300 + salt, 50f) };
                foreach (var m in members)
                {
                    m.Tally.Add(ThoughtKind.LongWait, -5f, ThoughtSubjectKind.Lift, 1);
                    m.Tally.Add(ThoughtKind.GoodRun, 6f, ThoughtSubjectKind.Slope, 3);
                }

                return ReviewWriter.Write(new VisitorGroup { Kind = VisitorKind.StayGuest }, members, ReviewTemplates.CreateDefault(), PlaceName, 1000);
            }

            var a = Run(0);
            var b = Run(0);
            Assert.AreEqual(a.WriterName, b.WriterName);
            Assert.AreEqual(a.Text, b.Text);
            Assert.AreEqual(a.Stars, b.Stars);
            var writers = new HashSet<double>();
            for (ulong s = 0; s < 40; s++)
            {
                writers.Add(Run(s * 7).Rating);
            }

            Assert.Greater(writers.Count, 1, "different groups pick different members");
        }

        // --- 2.2 feed ----------------------------------------------------------------------------------------------

        [Test]
        public void The201stReview_DropsTheOldest()
        {
            var feed = new ReviewFeed();
            var changes = 0;
            feed.Changed += () => changes++;
            for (var i = 0; i < 201; i++)
            {
                feed.Add(new Review { Time = i, Text = "r" + i });
            }

            Assert.AreEqual(ReviewFeed.Capacity, feed.Count);
            Assert.AreEqual("r1", feed[0].Text, "r0 is gone");
            Assert.AreEqual("r200", feed.NewestFirst().First().Text);
            Assert.AreEqual(201, changes);
        }
    }
}
