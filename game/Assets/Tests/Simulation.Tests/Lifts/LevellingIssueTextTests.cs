using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain.Editing;
using Mogul.UI.Build.CableCar;
using Mogul.UI.Build.Gondola;
using Mogul.UI.Build.TowLift;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The levelling reasons in the tow lift, cable car and gondola texts (game-play-lift-station-levelling task 2.4).</summary>
    public sealed class LevellingIssueTextTests
    {
        [TestCase(TowLineIssueKind.BaseTooSteepToLevel, 0f, 0f, "Ground too steep to level for the base station.")]
        [TestCase(TowLineIssueKind.TopTooSteepToLevel, 0f, 0f, "Ground too steep to level for the top station.")]
        [TestCase(TowLineIssueKind.Levelling, (float)LevellingIssue.LiftInTheWay, 0f, "A lift is in the way.")]
        [TestCase(TowLineIssueKind.Levelling, (float)LevellingIssue.BuildingInTheWay, 1f, "A building is in the way.")]
        [TestCase(TowLineIssueKind.Levelling, (float)LevellingIssue.RoadInTheWay, 0f, "The road is in the way.")]
        [TestCase(TowLineIssueKind.Levelling, (float)LevellingIssue.SlopeInTheWay, 0f, "A slope is in the way.")]
        [TestCase(TowLineIssueKind.Levelling, (float)LevellingIssue.OutsideArea, 1f, "Outside the area you can build in.")]
        public void TowLift(TowLineIssueKind kind, float actual, float limit, string expected)
        {
            Assert.AreEqual(expected, TowLineIssueText.Format(new TowLineIssue(kind, float2.zero, 0f, actual, limit), TowLiftCatalogue.Button));
        }

        [Test]
        public void CableCar()
        {
            Assert.AreEqual("Ground too steep to level for the base station.",
                CableCarLineIssueText.Format(new CableCarLineIssue(CableCarIssueKind.BaseTooSteepToLevel, float2.zero, 0f, 11f, 8f)));
            Assert.AreEqual("A slope is in the way.",
                CableCarLineIssueText.Format(new CableCarLineIssue(CableCarIssueKind.Levelling, float2.zero, 0f, (float)LevellingIssue.SlopeInTheWay)));
        }

        [TestCase(0, "Ground too steep to level for the base station.")]
        [TestCase(1, "Ground too steep to level for the mid-station.")]
        [TestCase(2, "Ground too steep to level for the top station.")]
        public void Gondola(int station, string expected)
        {
            var issue = new GondolaLineIssue(GondolaIssueKind.StationTooSteepToLevel, float2.zero, 0f, 11f, 8f, station);
            Assert.AreEqual(expected, GondolaLineIssueText.Format(issue, GondolaLiftCatalogue.Gondola8));
            var road = new GondolaLineIssue(GondolaIssueKind.Levelling, float2.zero, 0f, (float)LevellingIssue.RoadInTheWay, 0f, station);
            Assert.AreEqual("The road is in the way.", GondolaLineIssueText.Format(road, GondolaLiftCatalogue.Gondola8));
        }
    }
}
