using System.IO;
using Unity.Mathematics;
using Mogul.Simulation.Viewing;
using NUnit.Framework;

namespace Mogul.Tests.Viewing
{
    /// <summary>The roads overlay's legend and palette (game-ui-roads-overlay 2.1).</summary>
    public sealed class RoadsOverlayLegendTests
    {
        [Test]
        public void TheRoadsLegend_HasARoadAndAServiceRoadBand_WithDistinctIconsAndLabels()
        {
            var legend = OverlayLegends.Roads;
            Assert.AreEqual(2, legend.Count);

            Assert.AreEqual("Road", legend[0].Label);
            Assert.AreEqual("Drivable, 6 m", legend[0].Range);
            Assert.AreEqual("road", legend[0].ColourToken);
            Assert.AreEqual(OverlayLegends.IconRoad, legend[0].IconClass);
            Assert.IsFalse(legend[0].Hatch);

            Assert.AreEqual("Service road", legend[1].Label);
            Assert.AreEqual("Groomers only", legend[1].Range);
            Assert.AreEqual("service-road", legend[1].ColourToken);
            Assert.AreEqual(OverlayLegends.IconServiceRoad, legend[1].IconClass);
            Assert.IsTrue(legend[1].Hatch, "the service road is hatched");

            Assert.AreNotEqual(legend[0].IconClass, legend[1].IconClass, "the bands never depend on colour alone");
            Assert.AreNotEqual(legend[0].Text, legend[1].Text);
        }

        [Test]
        public void ThePalette_PutsTheDimEntryFirst_ThenTheLegendBands()
        {
            var palette = OverlayLegends.RoadsPalette;
            Assert.AreEqual(3, palette.Count);
            Assert.AreEqual("overlay-dim", palette[0].ColourToken, "class 1 is Dimmed");
            Assert.AreEqual(OverlayLegends.RoadsDimOpacity, palette[0].Day.w, 1e-6f);
            Assert.AreEqual(OverlayLegends.RoadsDimOpacity, palette[0].Night.w, 1e-6f);
            Assert.AreEqual(OverlayLegends.Roads[0].ColourToken, palette[1].ColourToken, "class 2 is Road");
            Assert.AreEqual(OverlayLegends.Roads[1].ColourToken, palette[2].ColourToken, "class 3 is Service road");
            Assert.AreNotEqual(palette[1].Day, palette[1].Night, "the road tint switches with the theme");
        }

        [Test]
        public void TheRoadIcons_HaveTheirUssClassesAndFiles()
        {
            var uss = File.ReadAllText(Path.Combine(ProjectPaths.MogulAssets, "UI", "Hud", "HudIcons.uss"));
            foreach (var (icon, file) in new[] { (OverlayLegends.IconRoad, "road.svg"), (OverlayLegends.IconServiceRoad, "service-road.svg") })
            {
                StringAssert.Contains("." + icon + " {", uss, icon);
                Assert.IsTrue(File.Exists(Path.Combine(ProjectPaths.MogulAssets, "Content", "UI", "Icons", file)), file);
            }
        }

        [Test]
        public void TheRoadsId_IsRoads() => Assert.AreEqual("roads", MapOverlayIds.Roads);
    }

    /// <summary>The road cells of a polyline (game-ui-roads-overlay 2.2, map-overlays spec "Road cells").</summary>
    public sealed class RoadRasterTests
    {
        private const float Cell = 2f;
        private const int Cells = 64;

        private static byte[] Mark(float width, params float2[] line)
        {
            var target = new byte[Cells * Cells];
            RoadRaster.Mark(line, width, float2.zero, Cell, Cells, Cells, target, 1);
            return target;
        }

        /// <summary>A sample right on a cell edge belongs to either cell; such samples are skipped.</summary>
        private static bool OnEdge(float2 p)
        {
            var f = math.frac(p / Cell);
            return math.any(f < 1e-3f) || math.any(f > 1f - 1e-3f);
        }

        private static bool CellOf(float2 p, out int x, out int z)
        {
            x = (int)math.floor(p.x / Cell);
            z = (int)math.floor(p.y / Cell);
            return x >= 0 && z >= 0 && x < Cells && z < Cells;
        }

        [Test]
        public void AStraightSixMetreRoad_MarksExactlyTheCellsWithinThreeMetres()
        {
            var a = new float2(10f, 101f);
            var b = new float2(90f, 101f);
            var target = Mark(6f, a, b);
            for (var z = 0; z < Cells; z++)
            {
                for (var x = 0; x < Cells; x++)
                {
                    var centre = (new float2(x, z) + 0.5f) * Cell;
                    var onCentreLine = z == 50 && x >= 5 && x <= 44;
                    var expected = RoadRaster.Within(a, b, centre, 3f) || onCentreLine;
                    Assert.AreEqual(expected, target[z * Cells + x] == 1, $"cell ({x}, {z})");
                }
            }

            // Three rows (centres 99, 101 and 103 m) and nothing beyond.
            Assert.AreEqual(1, target[49 * Cells + 20]);
            Assert.AreEqual(1, target[50 * Cells + 20]);
            Assert.AreEqual(1, target[51 * Cells + 20]);
            Assert.AreEqual(0, target[48 * Cells + 20]);
            Assert.AreEqual(0, target[52 * Cells + 20]);
        }

        [Test]
        public void ADiagonal_LeavesNoGapAlongItsCentreLine()
        {
            var a = new float2(1f, 1f);
            var b = new float2(121f, 121f);
            var target = Mark(6f, a, b);
            for (var i = 0; i <= 2000; i++)
            {
                var p = math.lerp(a, b, i / 2000f);
                if (OnEdge(p))
                {
                    continue;
                }

                Assert.IsTrue(CellOf(p, out var x, out var z));
                Assert.AreEqual(1, target[z * Cells + x], $"centre line at {p}");
            }
        }

        [Test]
        public void AOneMetrePolyline_StillMarksEveryCellItsCentreLineCrosses()
        {
            var line = new[] { new float2(3.3f, 5.1f), new float2(60.7f, 22.9f), new float2(20.2f, 70.4f), new float2(100.9f, 99.3f) };
            var target = Mark(1f, line);
            for (var s = 0; s + 1 < line.Length; s++)
            {
                for (var i = 0; i <= 4000; i++)
                {
                    var p = math.lerp(line[s], line[s + 1], i / 4000f);
                    if (OnEdge(p))
                    {
                        continue;
                    }

                    Assert.IsTrue(CellOf(p, out var x, out var z));
                    Assert.AreEqual(1, target[z * Cells + x], $"segment {s} at {p}");
                }
            }

            // Thin: the cells marked are only those the line crosses or whose centre is within half a metre of it.
            for (var z = 0; z < Cells; z++)
            {
                for (var x = 0; x < Cells; x++)
                {
                    if (target[z * Cells + x] == 0)
                    {
                        continue;
                    }

                    var centre = (new float2(x, z) + 0.5f) * Cell;
                    var near = false;
                    for (var s = 0; s + 1 < line.Length; s++)
                    {
                        near |= RoadRaster.Within(line[s], line[s + 1], centre, Cell * 0.75f);
                    }

                    Assert.IsTrue(near, $"cell ({x}, {z}) is not on the line");
                }
            }
        }

        [Test]
        public void NothingOutsideTheGrid_IsWritten()
        {
            const int cells = 16;
            var target = new byte[cells * cells + 64];
            var lines = new[]
            {
                new[] { new float2(-40f, 15f), new float2(70f, 15f) },
                new[] { new float2(15f, -40f), new float2(15f, 70f) },
                new[] { new float2(-30f, -30f), new float2(60f, 60f) },
                new[] { new float2(-20f, 3f), new float2(-4f, 3f) },
            };
            foreach (var line in lines)
            {
                RoadRaster.Mark(line, 6f, float2.zero, Cell, cells, cells, target, 1);
            }

            for (var i = cells * cells; i < target.Length; i++)
            {
                Assert.AreEqual(0, target[i], "past the grid");
            }

            // The road left of the grid wraps into no row: the right column stays clear except where other roads cross.
            for (var z = 0; z < cells; z++)
            {
                var centre = (new float2(cells - 1, z) + 0.5f) * Cell;
                var expected = false;
                for (var l = 0; l < 3; l++)
                {
                    expected |= RoadRaster.Within(lines[l][0], lines[l][1], centre, 3f);
                }

                expected |= z == 7 || z == 15; // the horizontal road's and the diagonal's centre lines
                Assert.AreEqual(expected, target[z * cells + cells - 1] == 1, $"right column, row {z}");
            }
        }
    }
}
