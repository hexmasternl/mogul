using System.Collections.Generic;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using Mogul.UI.Game;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Viewing
{
    /// <summary>
    /// The overlays' classes on synthetic data (game-ui-map-overlays 3.1 steepness, 4.1 and 4.2 snow depth, 5.1 guest
    /// density): the same measure and limits as the slope creator, the natural depth by height, and the ground count.
    /// </summary>
    public sealed class MapOverlayClassTests
    {
        // --- 3.1 Steepness ---------------------------------------------------------------------------------------

        private const float Spacing = 8f;
        private const int Samples = 129; // 1,024 m
        private const float MapSize = (Samples - 1) * Spacing;
        private const float BandDepth = MapSize / 5f;

        /// <summary>Five bands across Z, each a plane falling along X at 8°, 16°, 24°, 33° and 42°.</summary>
        private static readonly float[] BandDegrees = { 8f, 16f, 24f, 33f, 42f };

        private static HeightField Bands()
        {
            var field = new HeightField(Samples, Samples, Spacing);
            for (var z = 0; z < Samples; z++)
            {
                var band = math.min(BandDegrees.Length - 1, (int)(z * Spacing / BandDepth));
                var tan = math.tan(math.radians(BandDegrees[band]));
                for (var x = 0; x < Samples; x++)
                {
                    field.Heights[z * Samples + x] = 1500f + (MapSize - x * Spacing) * tan;
                }
            }

            return field;
        }

        private static int CellOf(float metres) => (int)(metres / SteepnessClasses.CellSize);

        [TestCase(0, SteepnessClasses.Green)]
        [TestCase(1, SteepnessClasses.Blue)]
        [TestCase(2, SteepnessClasses.Red)]
        [TestCase(3, SteepnessClasses.Black)]
        [TestCase(4, SteepnessClasses.TooSteep)]
        public void TheSteepnessOfABand_GivesItsClass(int band, byte expected)
        {
            var classes = new SteepnessClasses(Bands(), MapSize);
            var grid = new OverlayClassGrid(float2.zero, SteepnessClasses.CellSize, classes.CellsX, classes.CellsZ);
            classes.Complete(grid, null);
            var x = CellOf(MapSize * 0.5f);
            var z = CellOf((band + 0.5f) * BandDepth);
            Assert.AreEqual(BandDegrees[band], classes.SteepnessOfCell(x, z), 0.5f, "the slope creator's measure");
            Assert.AreEqual(expected, grid[x, z]);
            Assert.AreEqual(expected, classes.Raw[z * classes.CellsX + x]);
        }

        [Test]
        public void TheClasses_UseTheSlopeCreatorsLimits()
        {
            Assert.AreEqual(SteepnessClasses.Green, SteepnessClasses.Classify(12f));
            Assert.AreEqual(SteepnessClasses.Blue, SteepnessClasses.Classify(12.1f));
            Assert.AreEqual(SteepnessClasses.Red, SteepnessClasses.Classify(28f));
            Assert.AreEqual(SteepnessClasses.Black, SteepnessClasses.Classify(38f));
            Assert.AreEqual(SteepnessClasses.TooSteep, SteepnessClasses.Classify(38.1f));
            Assert.AreEqual(OverlayLegends.Steepness.Count, SteepnessClasses.TooSteep, "one legend band per class");
        }

        [Test]
        public void ACellOutsideThePlayArea_HasNoClass_AndIsNotWorkedOut()
        {
            var classes = new SteepnessClasses(Bands(), MapSize);
            var grid = new OverlayClassGrid(float2.zero, SteepnessClasses.CellSize, classes.CellsX, classes.CellsZ);
            var mask = new byte[classes.CellsX * classes.CellsZ];
            var inside = (CellOf(MapSize * 0.5f), CellOf(0.5f * BandDepth));
            var outside = (CellOf(MapSize * 0.5f), CellOf(2.5f * BandDepth));
            mask[inside.Item2 * classes.CellsX + inside.Item1] = 1;
            classes.Complete(grid, mask);
            Assert.AreEqual(SteepnessClasses.Green, grid[inside.Item1, inside.Item2]);
            Assert.AreEqual(0, grid[outside.Item1, outside.Item2], "no tint outside the play area");
            Assert.AreEqual(1, classes.Computed, "only the play area is worked out");
        }

        [Test]
        public void AFlattenInOneRectangle_ReclassifiesOnlyThatRectangle()
        {
            var field = Bands();
            var classes = new SteepnessClasses(field, MapSize);
            var grid = new OverlayClassGrid(float2.zero, SteepnessClasses.CellSize, classes.CellsX, classes.CellsZ);
            classes.Complete(grid, null);
            grid.TakeDirty();
            var before = classes.Computed;

            // Flatten 10 × 10 samples (80 m) in the red band.
            var x0 = 50;
            var z0 = (int)(2.5f * BandDepth / Spacing) - 5;
            var level = field.Heights[(z0 + 5) * Samples + x0 + 5];
            for (var z = z0; z < z0 + 10; z++)
            {
                for (var x = x0; x < x0 + 10; x++)
                {
                    field.Heights[z * Samples + x] = level;
                }
            }

            var edit = new SampleRect(x0, z0, 10, 10);
            var cells = classes.CellsOf(edit);
            classes.Invalidate(cells);
            classes.Complete(grid, null);
            Assert.AreEqual(cells.Width * cells.Height, classes.Computed - before, "only the edited rectangle (plus the window) is worked out");
            var dirty = grid.TakeDirty();
            Assert.IsFalse(dirty.IsEmpty);
            Assert.IsTrue(dirty.XMin >= cells.XMin && dirty.XMax <= cells.XMax && dirty.ZMin >= cells.ZMin && dirty.ZMax <= cells.ZMax,
                $"only cells in {cells} changed, not {dirty}");
            Assert.AreEqual(SteepnessClasses.Green, grid[CellOf((x0 + 5) * Spacing), CellOf((z0 + 5) * Spacing)], "the flattened middle is green now");
        }

        [Test]
        public void TheAreaRaster_FillsCellsWhoseCentreIsInside()
        {
            var target = new byte[10 * 10];
            var square = new[] { new float2(20f, 20f), new float2(60f, 20f), new float2(60f, 40f), new float2(20f, 40f) };
            AreaRaster.Fill(square, float2.zero, 10f, 10, 10, target, 3, new List<float>());
            for (var z = 0; z < 10; z++)
            {
                for (var x = 0; x < 10; x++)
                {
                    var inside = x >= 2 && x <= 5 && z >= 2 && z <= 3;
                    Assert.AreEqual(inside ? 3 : 0, target[z * 10 + x], $"cell {x},{z}");
                }
            }
        }

        // --- 4.1 / 4.2 Snow depth -----------------------------------------------------------------------------------

        [TestCase(1200f, 64f)]
        [TestCase(2400f, 114f)]
        [TestCase(1800f, 89f)]
        [TestCase(2900f, 114f)]
        [TestCase(900f, 64f)]
        public void TheNaturalDepth_IsLinearBetweenValleyAndTop_AndClamped(float height, float expected)
        {
            Assert.AreEqual(expected, SnowDepthAtHeight.Depth(height, 1200f, 64f, 2400f, 114f), 1e-3f);
        }

        [Test]
        public void DeeperOnTop_TheVillageIsInThe60To100Band_AndTheTopInThe100To150Band()
        {
            Assert.AreEqual(2, SnowDepthAtHeight.BandOf(SnowDepthAtHeight.Depth(1200f, 1200f, 64f, 2400f, 114f)), "60–100 cm");
            Assert.AreEqual(3, SnowDepthAtHeight.BandOf(SnowDepthAtHeight.Depth(2400f, 1200f, 64f, 2400f, 114f)), "100–150 cm");
            Assert.AreEqual("60–100 cm", OverlayLegends.SnowDepth[2].Range);
            Assert.AreEqual("100–150 cm", OverlayLegends.SnowDepth[3].Range);
        }

        [Test]
        public void FreshSnow_MovesTheVillageFloorFromThe30To60BandToThe60To100Band()
        {
            Assert.AreEqual(1, SnowDepthAtHeight.BandOf(SnowDepthAtHeight.Depth(1200f, 1200f, 58f, 2400f, 114f)));
            Assert.AreEqual(2, SnowDepthAtHeight.BandOf(SnowDepthAtHeight.Depth(1200f, 1200f, 62f, 2400f, 114f)));
        }

        [TestCase(0f, 0)]
        [TestCase(29.9f, 0)]
        [TestCase(30f, 1)]
        [TestCase(99.9f, 2)]
        [TestCase(100f, 3)]
        [TestCase(150f, 4)]
        public void TheBands_AreUnder30_30To60_60To100_100To150_And150OrMore(float cm, int band)
        {
            Assert.AreEqual(band, SnowDepthAtHeight.BandOf(cm));
        }

        [Test]
        public void AThinSlope_ReadsItsWholeCentimetres_WithTheThinSnowIcon()
        {
            var thin = SnowDepthLabels.Describe(22.2f);
            Assert.AreEqual("22 cm", thin.Text);
            Assert.AreEqual(OverlayLegends.IconWarning, thin.IconClass, "the thin-snow icon");
            var fine = SnowDepthLabels.Describe(75f);
            Assert.AreEqual("75 cm", fine.Text);
            Assert.AreNotEqual(OverlayLegends.IconWarning, fine.IconClass);
            Assert.AreSame(SnowDepthLabels.Describe(22.4f).Text, thin.Text, "texts are cached: no allocation per refresh");
        }

        // --- 5.1 Guest density --------------------------------------------------------------------------------------

        private static VisitorRegistry Registry(out VisitorGroup group)
        {
            var registry = new VisitorRegistry();
            group = registry.AddGroup(new VisitorGroup());
            return registry;
        }

        private static Visitor Add(VisitorRegistry registry, VisitorGroup group, VisitorState state, float2 at)
        {
            var v = registry.AddMember(group, new Visitor());
            v.State = state;
            v.Position = at;
            return v;
        }

        [Test]
        public void FortyQueuedVisitorsAtOneBaseStation_LandInThatCell_AndAreMostCrowdedAroundIt()
        {
            var registry = Registry(out var group);
            var station = new float2(1010f, 2010f);
            for (var i = 0; i < 40; i++)
            {
                Add(registry, group, VisitorState.Queueing, station + new float2(i % 5, i / 5) * 0.5f);
            }

            var grid = new GuestDensityGrid();
            grid.Recount(registry);
            Assert.IsTrue(grid.CellOf(station, out var x, out var z));
            Assert.AreEqual(40, grid[x, z]);
            Assert.AreEqual(40, grid.Total);
            Assert.AreEqual(4, GuestDensityGrid.BandOf(grid.SmoothedAt(x, z)), "the most crowded band");
            Assert.AreEqual(4, GuestDensityGrid.BandOf(grid.SmoothedAt(x + 1, z + 1)), "and around it");
            Assert.AreEqual(0, GuestDensityGrid.BandOf(grid.SmoothedAt(x + 3, z)), "empty slopes stay untinted");
        }

        [Test]
        public void RidersAndVisitorsInBuildings_CountZero_AndSkiersWalkersCount()
        {
            var registry = Registry(out var group);
            var at = new float2(500f, 500f);
            Add(registry, group, VisitorState.Riding, at);
            Add(registry, group, VisitorState.InVenue, at);
            Add(registry, group, VisitorState.InAccommodation, at);
            Add(registry, group, VisitorState.Expected, at);
            var grid = new GuestDensityGrid();
            grid.Recount(registry);
            Assert.AreEqual(0, grid.Total);
            Add(registry, group, VisitorState.Skiing, at);
            Add(registry, group, VisitorState.Walking, at);
            grid.Recount(registry);
            Assert.AreEqual(2, grid.Total);
        }

        [Test]
        public void ARecountAfterVisitorsMove_UpdatesTheCells()
        {
            var registry = Registry(out var group);
            var v = Add(registry, group, VisitorState.Skiing, new float2(100f, 100f));
            var grid = new GuestDensityGrid();
            grid.Recount(registry);
            grid.CellOf(new float2(100f, 100f), out var x0, out var z0);
            Assert.AreEqual(1, grid[x0, z0]);
            v.Position = new float2(900f, 900f);
            grid.Recount(registry);
            grid.CellOf(v.Position, out var x1, out var z1);
            Assert.AreEqual(0, grid[x0, z0]);
            Assert.AreEqual(1, grid[x1, z1]);
            Assert.IsTrue(grid.ChangedAt(z0 * grid.CellsX + x0));
            Assert.IsTrue(grid.ChangedAt(z1 * grid.CellsX + x1));
        }
    }
}
