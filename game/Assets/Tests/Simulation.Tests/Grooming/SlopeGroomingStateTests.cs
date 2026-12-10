using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Slopes record their build date", "Grooming switch per slope", "Last groomed date" (task 1.1).</summary>
    public sealed class SlopeGroomingStateTests
    {
        [Test]
        public void SlopeBuiltOn3December_HasThatBuildDate_GroomingOn_AndLastGroomedThatDay()
        {
            var session = Session(At(12, 3, 11));
            var slope = BuildSlope(session);

            Assert.That(slope.BuiltOnDay, Is.EqualTo(Day(12, 3)));
            var g = session.Grooming.Of(slope.Id);
            Assert.That(g, Is.Not.Null);
            Assert.That(g.BuiltOnDay, Is.EqualTo(Day(12, 3)));
            Assert.That(g.GroomingOn, Is.True);
            Assert.That(g.LastGroomedDay, Is.EqualTo(Day(12, 3)));
            Assert.That(g.EverGroomed, Is.False);
        }

        [Test]
        public void BuildDate_DoesNotChange_WhenDaysPass()
        {
            var session = Session(At(12, 3, 11));
            var slope = BuildSlope(session);
            session.Calendar.Set(At(12, 9, 10));
            slope.RecordBuiltOn(Day(12, 9));

            Assert.That(slope.BuiltOnDay, Is.EqualTo(Day(12, 3)));
            Assert.That(session.Grooming.Of(slope.Id).BuiltOnDay, Is.EqualTo(Day(12, 3)));
        }
    }
}
