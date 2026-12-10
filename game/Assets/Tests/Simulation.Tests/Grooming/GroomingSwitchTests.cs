using System.Linq;

using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Grooming switch per slope" (task 1.3).</summary>
    public sealed class GroomingSwitchTests
    {
        [Test]
        public void Switch_TogglesAtOnce_WhilePaused()
        {
            var session = Session(At(12, 3, 11));
            var slope = BuildSlope(session);
            Assert.That(session.Speed.Current, Is.EqualTo(Mogul.Simulation.Session.GameSpeed.Paused));

            Assert.That(session.SetSlopeGrooming(slope.Id, false), Is.True);
            Assert.That(session.Grooming.Of(slope.Id).GroomingOn, Is.False);
            Assert.That(session.SetSlopeGrooming(slope.Id, true), Is.True);
            Assert.That(session.Grooming.Of(slope.Id).GroomingOn, Is.True);
            Assert.That(session.SetSlopeGrooming(999, false), Is.False, "unknown slope");
        }

        [Test]
        public void SwitchedOffSlope_IsLeftOutOfTheNextRun()
        {
            var session = Session(At(12, 3, 11));
            var a = BuildSlope(session, 400f);
            var b = BuildSlope(session, 800f);

            session.SetSlopeGrooming(a.Id, false);

            CollectionAssert.AreEqual(new[] { b.Id }, session.Grooming.Candidates().Select(c => c.SlopeId));
        }
    }
}
