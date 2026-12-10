using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>visitor-movement "Blue slope with moguls" (task 3.1).</summary>
    public sealed class MogulVisitorTests
    {
        [Test]
        public void BlueSkillVisitor_AvoidsALiftWhoseOnlyWayDownIsBlueWithMoguls_AndUsesItAgainAfterGrooming()
        {
            var moguls = VisitorTestWorld.Loop(GroomingRules.CurrentColour(PisteColour.Blue, 1));
            Assert.That(moguls.LiftAllowed(1, VisitorSkill.Novice), Is.False, "the blue slope skis as red at mogul level 1");
            Assert.That(moguls.LiftAllowed(1, VisitorSkill.Intermediate), Is.True);

            var groomed = VisitorTestWorld.Loop(GroomingRules.CurrentColour(PisteColour.Blue, 0));
            Assert.That(groomed.LiftAllowed(1, VisitorSkill.Novice), Is.True);
        }

        [Test]
        public void TheSessionsSlopeSource_UsesTheCurrentColour()
        {
            var session = Session(At(11, 20, 10));
            var slope = BuildSlope(session);
            session.Calendar.Set(At(11, 26, 9)); // 6 mornings later: mogul level 1
            var source = new SlopeNetworkSource(session.SlopeNetwork, session.Grooming.CurrentColour);

            Assert.That(session.Grooming.MogulLevel(slope.Id), Is.EqualTo(1));
            Assert.That(source.Slopes.Single().Colour, Is.EqualTo(GroomingRules.CurrentColour(slope.Colour, 1)));
            session.Grooming.Of(slope.Id).LastGroomedDay = Day(11, 25);
            Assert.That(new SlopeNetworkSource(session.SlopeNetwork, session.Grooming.CurrentColour).Slopes.Single().Colour, Is.EqualTo(slope.Colour));
        }
    }
}
