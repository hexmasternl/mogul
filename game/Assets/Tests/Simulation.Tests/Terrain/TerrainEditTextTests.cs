using System.IO;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using Mogul.UI.Build.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>The terrain editor's texts and stylesheet (game-play-terrain-editor task 4.2).</summary>
    public sealed class TerrainEditTextTests
    {
        [TestCase(16f, "16 × 16 m")]
        [TestCase(4f, "4 × 4 m")]
        [TestCase(80f, "80 × 80 m")]
        public void SizeText_ReadsSideBySide(float side, string expected) => Assert.AreEqual(expected, TerrainEditText.SizeText(side));

        [TestCase(1342.4f, "Flat at 1,342 m")]
        [TestCase(1341.6f, "Flat at 1,342 m")]
        [TestCase(987f, "Flat at 987 m")]
        public void FlatHeight_RoundsToTheMetre_WithEnGbThousands(float altitude, string expected) =>
            Assert.AreEqual(expected, TerrainEditText.FlatHeightText(altitude));

        [TestCase(1240.2f, "Earth moved: 1,240 m³")]
        [TestCase(1234567f, "Earth moved: 1,234,567 m³")]
        [TestCase(0.3f, "Earth moved: 0 m³")]
        public void EarthMoved_RoundsToTheCubicMetre_WithEnGbThousands(float volume, string expected) =>
            Assert.AreEqual(expected, TerrainEditText.EarthMovedText(volume));

        [Test]
        public void TheReasonStrings_AreTheSpecs()
        {
            Assert.AreEqual("A lift is in the way.", TerrainEditText.IssueText(FlattenIssue.LiftInTheWay));
            Assert.AreEqual("A building is in the way.", TerrainEditText.IssueText(FlattenIssue.BuildingInTheWay));
            Assert.AreEqual("Outside the area you can build in.", TerrainEditText.IssueText(FlattenIssue.OutsideArea));
            Assert.AreEqual("Too steep to flatten this much. Try a smaller square.", TerrainEditText.IssueText(FlattenIssue.TooDeep));
        }

        [Test]
        public void TheReason_ShowsOneIssueByPriority()
        {
            Assert.AreEqual(TerrainEditText.Ready, TerrainEditText.ReasonText(new FlattenIssue[0]));
            Assert.AreEqual(TerrainEditText.LiftInTheWay,
                TerrainEditText.ReasonText(new[] { FlattenIssue.TooDeep, FlattenIssue.BuildingInTheWay, FlattenIssue.LiftInTheWay }));
            Assert.AreEqual(TerrainEditText.OutsideArea, TerrainEditText.ReasonText(new[] { FlattenIssue.LiftInTheWay, FlattenIssue.OutsideArea }));
            Assert.AreEqual(TerrainEditText.TooDeep, TerrainEditText.ReasonText(new[] { FlattenIssue.TooDeep }));
        }

        [Test]
        public void TheFigures_JoinSizeHeightAndVolume()
        {
            // A 41 × 41 sample field, 2 m apart, rising 1 m per sample in x: an 8 m flatten in the middle.
            var heights = new float[41 * 41];
            for (var z = 0; z < 41; z++)
            {
                for (var x = 0; x < 41; x++)
                {
                    heights[z * 41 + x] = 1300f + x;
                }
            }

            var field = new HeightField(41, 41, 2f, heights);
            var plan = TerrainFlatten.Plan(field, new float2(40f, 40f), 8f, FlattenLimits.Default);
            var text = TerrainEditText.FiguresText(plan);
            StringAssert.StartsWith("8 × 8 m · Flat at 1,320 m · Earth moved: ", text);
            StringAssert.EndsWith(" m³", text);
        }

        [Test]
        public void TheStylesheet_HasNoColourLiterals()
        {
            var path = Path.Combine(ProjectPaths.MogulAssets, "UI", "Build", "Terrain", "TerrainEditor.uss");
            Assert.IsTrue(File.Exists(path), path);
            CollectionAssert.IsEmpty(UssColourLiteralTests.FindLiterals(File.ReadAllText(path)));
        }
    }
}
