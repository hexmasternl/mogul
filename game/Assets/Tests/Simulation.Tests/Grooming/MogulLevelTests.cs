using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Grooming;
using NUnit.Framework;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Mogul level from days ungroomed" and "Current colour" (task 1.2).</summary>
    public sealed class MogulLevelTests
    {
        [Test]
        public void FirstMoguls_BuiltOn1December_GroomingOff_Level1At0800On6December()
        {
            var session = Session(At(12, 1, 10));
            var slope = BuildSlope(session);
            session.Grooming.Of(slope.Id).GroomingOn = false;

            session.Calendar.Set(At(12, 6, 7, 59));
            Assert.That(session.Grooming.DaysUngroomed(slope.Id), Is.EqualTo(4));
            Assert.That(session.Grooming.MogulLevel(slope.Id), Is.EqualTo(0));
            session.Calendar.Set(At(12, 6, 8));
            Assert.That(session.Grooming.DaysUngroomed(slope.Id), Is.EqualTo(5));
            Assert.That(session.Grooming.MogulLevel(slope.Id), Is.EqualTo(1));
        }

        [Test]
        public void BuiltInTheDay_CountsOneDayTheNextMorning()
        {
            var session = Session(At(12, 1, 15));
            var slope = BuildSlope(session);
            Assert.That(session.Grooming.DaysUngroomed(slope.Id), Is.EqualTo(0));
            session.Calendar.Set(At(12, 2, 2));
            Assert.That(session.Grooming.DaysUngroomed(slope.Id), Is.EqualTo(0), "the night still belongs to 1 December");
            session.Calendar.Set(At(12, 2, 8));
            Assert.That(session.Grooming.DaysUngroomed(slope.Id), Is.EqualTo(1));
        }

        [Test]
        public void Level2On9December_Level3On12December()
        {
            var last = Day(12, 1);
            Assert.That(GroomingRules.MogulLevel(GroomingRules.DaysUngroomed(last, At(12, 9, 8))), Is.EqualTo(2));
            Assert.That(GroomingRules.MogulLevel(GroomingRules.DaysUngroomed(last, At(12, 12, 8))), Is.EqualTo(3));
            Assert.That(GroomingRules.MogulLevel(GroomingRules.DaysUngroomed(last, At(12, 30, 8))), Is.EqualTo(3));
        }

        [Test]
        public void GroomingResetsHeavyMoguls()
        {
            var session = Session(At(11, 20, 10));
            var slope = BuildSlope(session);
            session.Calendar.Set(At(12, 5, 20));
            Assert.That(session.Grooming.MogulLevel(slope.Id), Is.EqualTo(3));
            session.Grooming.Of(slope.Id).LastGroomedDay = Day(12, 5);
            session.Calendar.Set(At(12, 6, 8));
            Assert.That(session.Grooming.MogulLevel(slope.Id), Is.EqualTo(0));
        }

        [TestCase(PisteColour.Green, 0, PisteColour.Green)]
        [TestCase(PisteColour.Green, 1, PisteColour.Blue)]
        [TestCase(PisteColour.Blue, 1, PisteColour.Red)]
        [TestCase(PisteColour.Red, 3, PisteColour.Black)]
        [TestCase(PisteColour.Black, 2, PisteColour.Black)]
        public void CurrentColour_OneHarderFromLevel1(PisteColour groomed, int level, PisteColour expected) =>
            Assert.That(GroomingRules.CurrentColour(groomed, level), Is.EqualTo(expected));

        [Test]
        public void BlackWithMoguls_IsNamedBlackMoguls()
        {
            Assert.That(GroomingRules.CurrentColourName(PisteColour.Black, 2), Is.EqualTo("Black (moguls)"));
            Assert.That(GroomingRules.CurrentColourName(PisteColour.Black, 0), Is.EqualTo("Black"));
            Assert.That(GroomingRules.CurrentColourName(PisteColour.Blue, 1), Is.EqualTo("Red"));
        }
    }
}
