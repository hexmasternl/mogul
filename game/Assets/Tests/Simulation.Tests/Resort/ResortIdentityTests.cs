using System.Collections.Generic;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;

namespace Mogul.Tests.Resort
{
    /// <summary>Every scenario of the resort-identity spec (game-hud-resort-menu tasks 1.1 and 1.2).</summary>
    public sealed class ResortIdentityTests
    {
        private static readonly string[] None = new string[0];

        [TestCase("  Hotel   Alpenrose ", "Hotel Alpenrose")]
        [TestCase("Tab\there", "Tab here")]
        [TestCase("Bell\u0007Peak", "BellPeak")]
        [TestCase("", "")]
        public void Normalise(string name, string expected) => Assert.That(ResortName.Normalise(name), Is.EqualTo(expected));

        [Test]
        public void FortyCharacters_AreAccepted_FortyOne_AreTooLong()
        {
            Assert.That(ResortName.Validate(new string('a', 40)), Is.EqualTo(ResortNameIssue.Ok));
            Assert.That(ResortName.Validate(new string('a', 41)), Is.EqualTo(ResortNameIssue.TooLong));
            Assert.That(ResortName.Validate("   "), Is.EqualTo(ResortNameIssue.Empty));
        }

        [Test]
        public void Length_CountsUserPerceivedCharacters()
        {
            // 39 letters plus one emoji (two UTF-16 units) and one decomposed accent: 40 and 41 characters.
            Assert.That(ResortName.Validate(new string('a', 39) + "\U0001F3D4"), Is.EqualTo(ResortNameIssue.Ok));
            Assert.That(ResortName.Length("é"), Is.EqualTo(1));
        }

        [TestCase("Zürs am Arlberg", "zurs-am-arlberg")]
        [TestCase("Mogul's Peak -- 2026!", "mogul-s-peak-2026")]
        [TestCase("Großglockner Ærø", "grossglockner-aero")]
        [TestCase("Œuvre Łódź Đakovo Þing", "oeuvre-lodz-dakovo-thing")]
        [TestCase("★★★", "resort")]
        [TestCase("", "resort")]
        [TestCase("CON", "con-resort")]
        [TestCase("lpt9", "lpt9-resort")]
        [TestCase("com10", "com10")]
        [TestCase("New Resort", "new-resort")]
        public void From(string name, string slug) => Assert.That(ResortSlug.From(name), Is.EqualTo(slug));

        [Test]
        public void From_IsDeterministic() => Assert.That(ResortSlug.From("Hôtel des Alpes"), Is.EqualTo(ResortSlug.From("Hôtel des Alpes")));

        [Test]
        public void LongSlug_IsCutAtAHyphen()
        {
            // "the-quick-brown-fox-jumps-over-the-lazy-dog-again" is 49 characters; the last hyphen at or before 40 is at 39.
            var slug = ResortSlug.From("The quick brown fox jumps over the lazy dog again");
            Assert.That(slug, Is.EqualTo("the-quick-brown-fox-jumps-over-the-lazy"));
            Assert.That(slug.Length, Is.LessThanOrEqualTo(40));
            Assert.That(slug.EndsWith("-"), Is.False);
        }

        [Test]
        public void LongSlug_WithoutAHyphenNearTheEnd_IsCutHard()
        {
            var slug = ResortSlug.From("ab " + new string('c', 60));
            Assert.That(slug, Is.EqualTo("ab-" + new string('c', 37)));
            Assert.That(slug.Length, Is.EqualTo(40));
        }

        [Test]
        public void MakeUnique_AddsTheFirstFreeSuffix()
        {
            Assert.That(ResortSlug.MakeUnique("alpenrose", new[] { "alpenrose", "alpenrose-2" }, null), Is.EqualTo("alpenrose-3"));
            Assert.That(ResortSlug.MakeUnique("alpenrose", None, null), Is.EqualTo("alpenrose"));
        }

        [Test]
        public void MakeUnique_IgnoresCase() =>
            Assert.That(ResortSlug.MakeUnique("alpenrose", new[] { "Alpenrose" }, null), Is.EqualTo("alpenrose-2"));

        [Test]
        public void MakeUnique_KeepsTheOwnSlug() =>
            Assert.That(ResortSlug.MakeUnique("alpenrose", new[] { "alpenrose" }, "alpenrose"), Is.EqualTo("alpenrose"));

        [Test]
        public void MakeUnique_SuffixStaysWithinTheLimit()
        {
            var forty = ResortSlug.From(new string('x', 40));
            Assert.That(forty.Length, Is.EqualTo(40));
            var unique = ResortSlug.MakeUnique(forty, new[] { forty }, null);
            Assert.That(unique.EndsWith("-2"), Is.True, unique);
            Assert.That(unique.Length, Is.LessThanOrEqualTo(40));
        }

        [Test]
        public void NewGame_IsNewResort_OrTheNextFreeSlug()
        {
            var fresh = ResortIdentity.NewGame(None);
            Assert.That(fresh.Name, Is.EqualTo("New Resort"));
            Assert.That(fresh.Slug, Is.EqualTo("new-resort"));
            Assert.That(ResortIdentity.NewGame(new[] { "new-resort" }).Slug, Is.EqualTo("new-resort-2"));
        }

        private static GameSession Session() => GameSession.FromMap(new HeightField(17, 17, 4f), new MapCover());

        [Test]
        public void Rename_RaisesTheEventWithOldAndNewSlug()
        {
            var session = Session();
            var raised = new List<ResortRenamed>();
            session.ResortRenamed += raised.Add;

            var result = session.Rename("Alpenrose", None);

            Assert.That(result.Outcome, Is.EqualTo(ResortRenameOutcome.Renamed));
            Assert.That(session.Resort, Is.EqualTo(new ResortIdentity("Alpenrose", "alpenrose")));
            Assert.That(raised.Count, Is.EqualTo(1));
            Assert.That(raised[0].Previous.Slug, Is.EqualTo("new-resort"));
            Assert.That(raised[0].Current.Slug, Is.EqualTo("alpenrose"));
        }

        [Test]
        public void Rename_Unchanged_RaisesNothing()
        {
            var session = Session();
            session.Rename("Alpenrose", None);
            var raised = 0;
            session.ResortRenamed += _ => raised++;

            Assert.That(session.Rename(" Alpenrose ", new[] { "alpenrose" }).Outcome, Is.EqualTo(ResortRenameOutcome.Unchanged));
            Assert.That(raised, Is.Zero);
        }

        [Test]
        public void Rename_KeepsTheOwnSlug_WhenOnlyTheCaseChanges()
        {
            var session = Session();
            session.Rename("Alpenrose", None);
            Assert.That(session.Rename("ALPENROSE", new[] { "alpenrose" }).Outcome, Is.EqualTo(ResortRenameOutcome.Renamed));
            Assert.That(session.Resort.Slug, Is.EqualTo("alpenrose"));
            Assert.That(session.Resort.Name, Is.EqualTo("ALPENROSE"));
        }

        [Test]
        public void Rename_Invalid_ChangesNothing()
        {
            var session = Session();
            var raised = 0;
            session.ResortRenamed += _ => raised++;
            var before = session.Resort;

            var result = session.Rename("   ", None);

            Assert.That(result.Outcome, Is.EqualTo(ResortRenameOutcome.Invalid));
            Assert.That(result.Issue, Is.EqualTo(ResortNameIssue.Empty));
            Assert.That(session.Resort, Is.SameAs(before));
            Assert.That(raised, Is.Zero);
            Assert.That(session.Rename(new string('a', 41), None).Issue, Is.EqualTo(ResortNameIssue.TooLong));
        }
    }
}
