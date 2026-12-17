using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Grooming;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>slope-grooming "Night grooming result per slope" (game-play-grooming-order task 5.1).</summary>
    public sealed class NightResultTests
    {
        [Test]
        public void SkippedForTime_NoGroomerHadTimeLeft()
        {
            var session = NightRunStepTests.Resort(14, out _);
            GroomerDriverTests.Step(session, At(12, 3, 19, 1));

            var skipped = session.Grooming.CurrentRun.SkippedSlopeIds;
            Assert.That(skipped, Is.Not.Empty, "2 groomers can't do 14 slopes");
            Assert.That(skipped.All(id => session.Grooming.Of(id).LastNightResult == GroomingNightResult.NoTimeLeft), Is.True);
        }

        [Test]
        public void SkippedForADriver_NoMechanicToDrive()
        {
            var session = NightRunStepTests.Resort(14, out _, mechanics: 1);
            GroomerDriverTests.Step(session, At(12, 3, 19, 1));

            var skipped = session.Grooming.CurrentRun.SkippedSlopeIds;
            Assert.That(skipped, Is.Not.Empty);
            Assert.That(skipped.All(id => session.Grooming.Of(id).LastNightResult == GroomingNightResult.NoDriver), Is.True);
        }

        [Test]
        public void BlackWithoutWinch_NeedsAWinchGroomer()
        {
            var standard = new List<Groomer> { new Groomer(1, 0, 1, GroomerKind.Standard, float2.zero), new Groomer(1, 1, 2, GroomerKind.Standard, float2.zero) };
            Assert.That(GroomingSystem.SkipReason(PisteColour.Black, standard, new List<Groomer>()), Is.EqualTo(GroomingNightResult.NeedsWinch));
            Assert.That(GroomingSystem.SkipReason(PisteColour.Black, standard, standard), Is.EqualTo(GroomingNightResult.NeedsWinch), "before no driver");
            Assert.That(GroomingSystem.SkipReason(PisteColour.Red, standard, new List<Groomer>()), Is.EqualTo(GroomingNightResult.NoTimeLeft));
            Assert.That(GroomingSystem.SkipReason(PisteColour.Black, new List<Groomer>(), new List<Groomer>()), Is.EqualTo(GroomingNightResult.NoGarage));
        }

        [Test]
        public void NoGarage_SkippedForNoGarage()
        {
            var session = NightRunStepTests.Resort(2, out var slopes, garage: false);
            GroomerDriverTests.Step(session, At(12, 3, 19, 1));
            Assert.That(slopes.All(s => session.Grooming.Of(s.Id).LastNightResult == GroomingNightResult.NoGarage), Is.True);
        }

        [Test]
        public void Groomed_WhenItsGroomingEnds_AndSwitchedOffSlopesSaySo()
        {
            var session = NightRunStepTests.Resort(2, out var slopes);
            session.SetSlopeGrooming(slopes[1].Id, false);
            Assert.That(session.Grooming.Of(slopes[0].Id).LastNightResult, Is.EqualTo(GroomingNightResult.None), "no night run yet");

            GroomerDriverTests.Step(session, At(12, 3, 19, 1));
            Assert.That(session.Grooming.Of(slopes[0].Id).LastNightResult, Is.EqualTo(GroomingNightResult.None), "planned, not yet groomed");
            Assert.That(session.Grooming.Of(slopes[1].Id).LastNightResult, Is.EqualTo(GroomingNightResult.GroomingOff));

            GroomerDriverTests.Step(session, At(12, 4, 8));
            Assert.That(session.Grooming.Of(slopes[0].Id).LastNightResult, Is.EqualTo(GroomingNightResult.Groomed));
        }
    }
}
