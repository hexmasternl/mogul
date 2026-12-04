using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Services.FoodAndDrink;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Services.FoodAndDrink.VenuePlacementTests;

namespace Mogul.Tests.Services.FoodAndDrink
{
    /// <summary>The mountain pole grid and bracing (assets-restaurants-and-bars design §3, task 2.2).</summary>
    public sealed class VenuePoleTests
    {
        private const string Lodge = "venue.restaurant.mountain-lodge";
        private const string Hut = "venue.restaurant.alpine-hut";

        [Test]
        public void Lodge_HasAPoleAtEveryBuildingAndTerraceCorner()
        {
            var d = VenueCatalogue.Get(Lodge);
            var r = Check(Lodge, Slope(20f), AllMountain);
            Assert.IsTrue(r.IsValid, r.Issue.ToString());
            var inset = VenuePlacement.PoleInsetM;
            foreach (var (c, s, part) in new[] { (d.BuildingCentre, d.BuildingSize, "building"), (d.TerraceCentre, d.TerraceSize, "terrace") })
            {
                foreach (var sign in new[] { new float2(-1f, -1f), new float2(1f, -1f), new float2(1f, 1f), new float2(-1f, 1f) })
                {
                    var corner = c + sign * (s * 0.5f - inset);
                    Assert.IsTrue(r.Poles.Any(p => math.distance(p.LocalPosition, corner) < 1e-3f), $"{part} corner {sign}");
                }
            }
        }

        [Test]
        public void Lodge_NeighbouringPolesAreAtMost4mApart()
        {
            var d = VenueCatalogue.Get(Lodge);
            var r = Check(Lodge, Slope(20f), AllMountain);
            var boundary = d.BuildingCentre.y + d.BuildingSize.y * 0.5f;
            foreach (var part in new[] { r.Poles.Where(p => p.LocalPosition.y < boundary), r.Poles.Where(p => p.LocalPosition.y > boundary) })
            {
                var poles = part.ToArray();
                Assert.Greater(poles.Length, 4);
                AssertSpacing(poles.Select(p => p.LocalPosition.x));
                AssertSpacing(poles.Select(p => p.LocalPosition.y));

                // The grid is complete: every row has a pole in every column.
                var xs = poles.Select(p => Round(p.LocalPosition.x)).Distinct().Count();
                var zs = poles.Select(p => Round(p.LocalPosition.y)).Distinct().Count();
                Assert.AreEqual(xs * zs, poles.Length);
            }
        }

        [Test]
        public void On30Degrees_FeetAreAtOrBelowTheTerrain_DownhillPolesAreLonger()
        {
            var field = Slope(30f);
            var r = Check(Hut, field, AllMountain);
            Assert.IsTrue(r.IsValid, r.Issue.ToString());
            foreach (var p in r.Poles)
            {
                Assert.LessOrEqual(p.FootAltitude, field.AltitudeAt(p.Position.x, p.Position.y) + 1e-3f);
                Assert.AreEqual(r.FloorAltitude, p.TopAltitude, 1e-4f);
            }

            var uphill = r.Poles.OrderBy(p => p.LocalPosition.y).First();
            var downhill = r.Poles.OrderBy(p => p.LocalPosition.y).Last();
            Assert.Greater(downhill.Length, uphill.Length + 5f);
            Assert.IsFalse(downhill.Hidden);
        }

        [Test]
        public void PolesLongerThan4m_AreBracedToADownhillNeighbour()
        {
            var d = VenueCatalogue.Get(Hut);
            var boundary = d.BuildingCentre.y + d.BuildingSize.y * 0.5f;
            var r = Check(Hut, Slope(30f), AllMountain);
            var braced = 0;
            for (var i = 0; i < r.Poles.Length; i++)
            {
                var p = r.Poles[i];
                if (p.VisibleLength <= VenuePlacement.BraceAboveM)
                {
                    Assert.AreEqual(-1, p.BraceTo, $"pole {i} is short");
                    continue;
                }

                braced++;
                Assert.GreaterOrEqual(p.BraceTo, 0, $"pole {i}");
                Assert.AreNotEqual(i, p.BraceTo);
                var to = r.Poles[p.BraceTo];
                Assert.LessOrEqual(math.distance(p.LocalPosition, to.LocalPosition), VenuePlacement.PoleMaxSpacingM + 1e-3f, "a neighbour");
                // Downhill along the fall line, or along the row where no neighbour is lower (the downhill edge).
                Assert.LessOrEqual(to.GroundAltitude, p.GroundAltitude + 1e-3f);
                var terrace = p.LocalPosition.y > boundary;
                if (r.Poles.Any(q => (q.LocalPosition.y > boundary) == terrace && q.LocalPosition.y > p.LocalPosition.y + 1e-3f
                        && math.distance(q.LocalPosition, p.LocalPosition) <= VenuePlacement.PoleMaxSpacingM))
                {
                    Assert.Less(to.GroundAltitude, p.GroundAltitude, $"pole {i} braces downhill");
                }
            }

            Assert.Greater(braced, 0, "a 30° hut has long poles");
        }

        [Test]
        public void OnFlatGround_EveryPoleIsHidden()
        {
            var r = Check("venue.restaurant.panorama", Field((x, z) => Floor), AllValley);
            Assert.Greater(r.Poles.Length, 0);
            Assert.IsTrue(r.Poles.All(p => p.Hidden && p.BraceTo == -1));
        }

        [Test]
        public void ApresSkiDancing_TerraceGridIsWiderThanTheBuildingGrid()
        {
            var d = VenueCatalogue.Get("venue.dancing.apres-ski");
            var r = Check(d.Id, Slope(15f), AllMountain);
            Assert.IsTrue(r.IsValid, r.Issue.ToString());
            var maxX = r.Poles.Max(p => p.LocalPosition.x);
            Assert.AreEqual(d.TerraceWidth * 0.5f - VenuePlacement.PoleInsetM, maxX, 1e-3f);
        }

        private static float Round(float v) => math.round(v * 1000f) / 1000f;

        private static void AssertSpacing(IEnumerable<float> values)
        {
            var sorted = values.Select(Round).Distinct().OrderBy(v => v).ToArray();
            for (var i = 1; i < sorted.Length; i++)
            {
                Assert.LessOrEqual(sorted[i] - sorted[i - 1], VenuePlacement.PoleMaxSpacingM + 1e-3f);
            }
        }
    }
}
