using Mogul.Simulation.Lifts.Tow;
using Mogul.UI.Build.TowLift;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>Each issue kind formats to its exact spec text (tow lift task 2.4).</summary>
    public sealed class TowLineIssueTextTests
    {
        private static string Text(TowLineIssueKind kind, float actual = 0f, float limit = 0f, TowLiftType? type = null) =>
            TowLineIssueText.Format(new TowLineIssue(kind, float2.zero, 0f, actual, limit), type ?? TowLiftCatalogue.Button);

        [Test]
        public void ValueTexts_ShowTheActualAndAllowedValues()
        {
            Assert.AreEqual("Too long: 620 m, max 500 m for a Button lift.", Text(TowLineIssueKind.TooLong, 620.2f, 500f));
            Assert.AreEqual("Too long: 1620 m, max 1500 m for a T-bar.", Text(TowLineIssueKind.TooLong, 1620f, 1500f, TowLiftCatalogue.TBar));
            Assert.AreEqual("Too short: 40 m, min 50 m for a Button lift.", Text(TowLineIssueKind.TooShort, 39.8f, 50f));
            Assert.AreEqual("Too short: 250 m, min 300 m for a T-bar.", Text(TowLineIssueKind.TooShort, 250f, 300f, TowLiftCatalogue.TBar));
            Assert.AreEqual("Too steep: 34°, max 30° for a tow lift.", Text(TowLineIssueKind.TooSteep, 33.9f, 30f));
        }

        [Test]
        public void ValuesThatWouldRoundToTheLimit_KeepOneDecimal()
        {
            Assert.AreEqual("Too long: 500.4 m, max 500 m for a Button lift.", Text(TowLineIssueKind.TooLong, 500.4f, 500f));
            Assert.AreEqual("Too steep: 30.2°, max 30° for a tow lift.", Text(TowLineIssueKind.TooSteep, 30.2f, 30f));
        }

        [TestCase(TowLineIssueKind.OutsideMap, "Outside the map.")]
        [TestCase(TowLineIssueKind.NotUphill, "The top station must be higher than the base station.")]
        [TestCase(TowLineIssueKind.Downhill, "The track goes downhill here.")]
        [TestCase(TowLineIssueKind.BaseGround, "Ground too steep for the base station.")]
        [TestCase(TowLineIssueKind.TopGround, "Ground too steep for the top station.")]
        [TestCase(TowLineIssueKind.CableClearance, "The ground is too uneven for the cable.")]
        [TestCase(TowLineIssueKind.Shack, "A shack is in the way.")]
        [TestCase(TowLineIssueKind.Rocks, "Rocks are in the way.")]
        [TestCase(TowLineIssueKind.Road, "The road is in the way.")]
        [TestCase(TowLineIssueKind.OtherLift, "Another lift is in the way.")]
        public void FixedTexts(TowLineIssueKind kind, string expected) => Assert.AreEqual(expected, Text(kind, 5f, 3f));

        [Test]
        public void EveryKindHasAText()
        {
            foreach (TowLineIssueKind kind in System.Enum.GetValues(typeof(TowLineIssueKind)))
            {
                StringAssert.EndsWith(".", Text(kind, 1f, 2f), kind.ToString());
            }
        }
    }
}
