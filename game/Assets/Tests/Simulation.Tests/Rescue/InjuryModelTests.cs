using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Rescue
{
    /// <summary>visitor-injuries "Injury chance", "Conditions that raise the injury chance" and "Severity" (game-play-ski-patrol-rescue design §3).</summary>
    public sealed class InjuryModelTests
    {
        private const double Base = 0.00013;

        private sealed class Conditions : IInjuryConditions
        {
            public double SnowfallCmPerHour { get; set; }

            public int? Danger { get; set; }

            public int? EffectiveAvalancheDanger(int slopeId) => Danger;

            public double SurfaceFactor(int slopeId) => 1.0;
        }

        private static double Chance(VisitorSkill skill, PisteColour colour, IInjuryConditions c = null) =>
            InjuryModel.Chance(skill, colour, 1, c ?? CalmInjuryConditions.Instance, new InjuryTuning());

        [Test]
        public void ExpertOnBlack_WithoutSnowfall_Is0Point0325Percent() =>
            Assert.AreEqual(0.000325, Chance(VisitorSkill.Expert, PisteColour.Black), 1e-12);

        [Test]
        public void BeginnerOnGreen_InHeavySnowfall_MultipliesEveryFactor() =>
            Assert.AreEqual(Base * 2.5 * 1.5 * 1.3, Chance(VisitorSkill.Beginner, PisteColour.Green, new Conditions { SnowfallCmPerHour = 3.0 }), 1e-12);

        [Test]
        public void LightSnowfall_AddsNothing() =>
            Assert.AreEqual(Base * 2.5 * 1.5, Chance(VisitorSkill.Beginner, PisteColour.Green, new Conditions { SnowfallCmPerHour = 1.9 }), 1e-12);

        [Test]
        public void AdvancedOnGreen_IsTheMuchEasierFactor() =>
            Assert.AreEqual(Base * 0.6, Chance(VisitorSkill.Advanced, PisteColour.Green), 1e-12);

        [Test]
        public void OneColourEasier_IsTheBaseChance() =>
            Assert.AreEqual(Base, Chance(VisitorSkill.Intermediate, PisteColour.Blue), 1e-12);

        [Test]
        public void AvalancheDanger3_OnAnExposedSlope_Multiplies1Point5()
        {
            Assert.AreEqual(Base * 2.5 * 1.5, Chance(VisitorSkill.Intermediate, PisteColour.Red, new Conditions { Danger = 3 }), 1e-12);
            Assert.AreEqual(Base * 2.5, Chance(VisitorSkill.Intermediate, PisteColour.Red, new Conditions { Danger = 2 }), 1e-12, "below 3 nothing");
        }

        [Test]
        public void NoAvalancheDanger_LeavesTheChanceUnchanged() =>
            Assert.AreEqual(Base * 2.5, Chance(VisitorSkill.Intermediate, PisteColour.Red, new Conditions { Danger = null }), 1e-12);

        [Test]
        public void TenThousandSeverityRolls_AreAbout60PercentMinor()
        {
            var random = new Unity.Mathematics.Random(12345);
            var tuning = new InjuryTuning();
            var minor = 0;
            for (var i = 0; i < 10000; i++)
            {
                minor += InjuryModel.RollSeverity(ref random, tuning) == InjurySeverity.Minor ? 1 : 0;
            }

            Assert.That(minor, Is.InRange(5700, 6300));
        }

        [Test]
        public void Roll_AlwaysDrawsTheSameAmount()
        {
            var a = new Unity.Mathematics.Random(7);
            var b = new Unity.Mathematics.Random(7);
            var tuning = new InjuryTuning();
            InjuryModel.Roll(0.0, ref a, tuning, out _);
            InjuryModel.Roll(1.0, ref b, tuning, out var along);
            Assert.AreEqual(a.NextUInt(), b.NextUInt(), "the stream advanced the same");
            Assert.That(along, Is.InRange(0f, 1f));
        }
    }
}
