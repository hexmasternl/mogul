using System.Globalization;
using System.IO;
using Mogul.Simulation.Terrain.Editing;
using Mogul.UI.Build.Terrain;
using NUnit.Framework;

namespace Mogul.Tests.Terrain
{
    /// <summary>docs/engine.md and docs/slopes.md describe the terrain editor as built (game-play-terrain-editor task 4.5).</summary>
    public sealed class TerrainEditorDocsTests
    {
        private static string Engine => File.ReadAllText(Path.Combine(ProjectPaths.Repository, "docs", "engine.md"));

        private static string Metres(float value) => value.ToString("0.#", CultureInfo.InvariantCulture) + " m";

        [Test]
        public void EngineMd_StatesEveryFlattenLimit_AsTheCodeHasIt()
        {
            var limits = FlattenLimits.Default;
            var doc = Engine;
            StringAssert.Contains($"| `DefaultSide` | {Metres(limits.DefaultSide)} |", doc);
            StringAssert.Contains($"| `BandMin` | {Metres(limits.BandMin)} |", doc);
            StringAssert.Contains($"| `BandMax` | {Metres(limits.BandMax)} |", doc);
            StringAssert.Contains($"| `MaxDepth` | {Metres(limits.MaxDepth)} |", doc);
            StringAssert.Contains($"| `BandPerDepth` | {limits.BandPerDepth.ToString("0.#", CultureInfo.InvariantCulture)} |", doc);
            StringAssert.Contains($"| `MaxBandSteepnessDegrees` | {limits.MaxBandSteepnessDegrees:0}° |", doc);

            var sizes = FlattenLimits.Sizes;
            Assert.AreEqual(4f, sizes[0]);
            Assert.AreEqual(80f, sizes[sizes.Length - 1]);
            StringAssert.Contains($"4–20 m in 2 m steps, then 24–80 m in 4 m steps ({sizes.Length} sizes)", doc);
        }

        [Test]
        public void EngineMd_HasTheReasonTexts()
        {
            var doc = Engine;
            foreach (var text in new[] { TerrainEditText.OutsideArea, TerrainEditText.LiftInTheWay, TerrainEditText.BuildingInTheWay, TerrainEditText.TooDeep })
            {
                StringAssert.Contains($"\"{text}\"", doc);
            }
        }

        [Test]
        public void SlopesMd_SaysFlattenSurfaceExists_IsFree_AndWillUseTheRegradePrice()
        {
            var doc = File.ReadAllText(Path.Combine(ProjectPaths.Repository, "docs", "slopes.md"));
            StringAssert.Contains("**Flatten surface** already exists", doc);
            StringAssert.Contains("**free for now**", doc);
            StringAssert.Contains("Regrade price", doc);
        }
    }
}
