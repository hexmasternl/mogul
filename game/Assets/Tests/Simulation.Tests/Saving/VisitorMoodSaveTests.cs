using System.IO;
using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>Saving patience, mood, thoughts and spending, format 25 (game-play-visitor-inspect 2.5).</summary>
    public sealed class VisitorMoodSaveTests
    {
        private static GameSession RoundTrip(GameSession session) =>
            GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), SaveTestWorld.BaseField(), SaveTestWorld.Cover());

        [Test]
        public void ARoundTrip_KeepsMood42_ThreeThoughts_PatienceAndSpending()
        {
            var session = SaveTestWorld.RichWithSkiSchool(out _, out _);
            var group = VisitorSaveTests.AddVisitors(session);
            var v = session.Visitors.Registry.Find(group.Members[0]);
            v.Mood = 42f;
            v.Patience = 61;
            v.SpentStay = 500;
            v.SpentToday = 200;
            v.Thoughts.Add(new Thought(100, ThoughtKind.LongWait, ThoughtSubjectKind.Lift, 1, 18, false));
            v.Thoughts.Add(new Thought(200, ThoughtKind.GoodRun, ThoughtSubjectKind.Slope, 2, 0, true));
            v.Thoughts.Add(new Thought(300, ThoughtKind.Venue, ThoughtSubjectKind.Venue, 3, 0, true));
            var before = v.Thoughts.Items.ToList();

            var back = RoundTrip(session).Visitors.Registry.Find(v.Id);
            Assert.AreEqual(42f, back.Mood);
            Assert.AreEqual(61, back.Patience);
            Assert.AreEqual(500, back.SpentStay);
            Assert.AreEqual(200, back.SpentToday);
            CollectionAssert.AreEqual(before, back.Thoughts.Items.ToList());
            Assert.AreEqual(v.Name, back.Name);
        }

        [Test]
        public void ATooDifficultThought_RoundTrips()
        {
            var session = SaveTestWorld.RichWithSkiSchool(out _, out _);
            var group = VisitorSaveTests.AddVisitors(session);
            var v = session.Visitors.Registry.Find(group.Members[0]);
            v.Thoughts.Add(new Thought(400, ThoughtKind.TooDifficult, ThoughtSubjectKind.Slope, 2, 0, false));
            var before = v.Thoughts.Items.ToList();

            var back = RoundTrip(session).Visitors.Registry.Find(v.Id);
            CollectionAssert.AreEqual(before, back.Thoughts.Items.ToList(), "saved by name (game-play-visitor-stuck-routing 6.1)");
        }

        [Test]
        public void TheFeed_IsRebuiltFromLoadedThoughts()
        {
            var session = SaveTestWorld.RichWithSkiSchool(out _, out _);
            var group = VisitorSaveTests.AddVisitors(session);
            var v = session.Visitors.Registry.Find(group.Members[0]);
            var now = session.Calendar.GameSeconds;
            session.Visitors.Think(v, now, ThoughtKind.LongWait, ThoughtSubjectKind.Lift, 1, 18, false, -5f);
            var restored = RoundTrip(session);
            var top = restored.Visitors.Feed.Top(now, false);
            top = top.Where(e => e.Kind == ThoughtKind.LongWait).ToList();
            Assert.AreEqual(1, top.Count);
            Assert.AreEqual(18f, top[0].AverageValue);
        }

        [Test]
        public void AnOlderSave_LoadsTwiceWithTheSamePatience_TheStartMood_AndNoThoughts()
        {
            var (_, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v24.mgl")));
            var first = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            var second = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.IsNotEmpty(first.Visitors.Registry.All.ToList());
            foreach (var v in first.Visitors.Registry.All)
            {
                var other = second.Visitors.Registry.Find(v.Id);
                Assert.AreEqual(other.Patience, v.Patience);
                Assert.That(v.Patience, Is.InRange(20, 90));
                Assert.AreEqual(VisitorMood.Start(v.Kind), v.Mood);
                Assert.AreEqual(0, v.Thoughts.Count);
                Assert.AreEqual(0, v.SpentStay);
            }
        }

        [Test]
        public void TheCurrentFixture_KeepsItsMoodAndThoughts()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v25.mgl")));
            Assert.AreEqual(25, header.FormatVersion);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            var moody = session.Visitors.Registry.All.First(v => v.Mood == 42f);
            Assert.AreEqual(3, moody.Thoughts.Count);
            Assert.AreEqual(42f, moody.Mood);
        }
    }
}
