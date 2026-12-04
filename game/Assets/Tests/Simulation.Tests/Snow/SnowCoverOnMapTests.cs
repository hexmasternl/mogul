using System.Collections.Generic;
using Mogul.Editor.Maps;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Snow
{
    /// <summary>
    /// The snow formula over the committed map's mask (game-snow-cover-steep-ground task 1.3): steep mountain
    /// ground keeps its standing look, fills in under new snow and is covered up to 55° at 10 cm.
    /// </summary>
    public sealed class SnowCoverOnMapTests
    {
        private static List<(float groundBase, float susceptibility, float steepness)> _mountain;

        /// <summary>Mask pixels on the mountain (full standing cover, G = 1).</summary>
        private static List<(float groundBase, float susceptibility, float steepness)> Mountain
        {
            get
            {
                if (_mountain != null)
                {
                    return _mountain;
                }

                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(BaseMapWriter.SnowMaskPath);
                Assert.That(texture, Is.Not.Null, "the committed snow mask");
                Assert.That(texture.isReadable, Is.True, "the snow mask is readable");
                _mountain = new List<(float, float, float)>();
                foreach (var p in texture.GetPixels32())
                {
                    if (p.g == 255)
                    {
                        _mountain.Add((p.g / 255f, p.r / 255f, SnowCoverage.DecodeSteepness(p.b / 255f)));
                    }
                }

                Assert.That(_mountain.Count, Is.GreaterThan(10000), "mountain pixels");
                return _mountain;
            }
        }

        private static bool Shown((float groundBase, float susceptibility, float steepness) p, float cm) =>
            SnowCoverage.Shown(SnowCoverage.Ground(p.groundBase, p.susceptibility, p.steepness, cm));

        [Test]
        public void AtZeroCentimetres_NoGroundSteeperThanFortyDegreesShowsSnow()
        {
            var steep = 0;
            foreach (var p in Mountain)
            {
                if (p.steepness > SnowCoverage.RockBareStart)
                {
                    steep++;
                    Assert.That(Shown(p, 0f), Is.False, $"{p.steepness:F1}° shows snow at 0 cm");
                }
            }

            Assert.That(steep, Is.GreaterThan(0), "the mountain has rock steeper than 40°");
        }

        [Test]
        public void AtTenCentimetres_NearlyAllGroundFlatterThan55DegreesShowsSnow()
        {
            int flatter = 0, shown = 0;
            foreach (var p in Mountain)
            {
                if (p.steepness < 55f)
                {
                    flatter++;
                    shown += Shown(p, 10f) ? 1 : 0;
                }
            }

            Assert.That(shown / (float)flatter, Is.GreaterThanOrEqualTo(0.98f));
        }

        [Test]
        public void SteepGround_FillsInGradually()
        {
            var band = Mountain.FindAll(p => p.steepness >= 40f && p.steepness <= 55f);
            Assert.That(band.Count, Is.GreaterThan(0), "the mountain has ground between 40° and 55°");
            float Share(float cm) => band.FindAll(p => Shown(p, cm)).Count / (float)band.Count;

            var previous = Share(0f);
            for (var cm = 0.5f; cm <= 10f; cm += 0.5f)
            {
                var share = Share(cm);
                Assert.That(share, Is.GreaterThanOrEqualTo(previous), $"never falls ({cm} cm)");
                Assert.That(share - previous, Is.LessThanOrEqualTo(0.15f), $"rises by at most 15 points ({cm} cm)");
                previous = share;
            }
        }
    }
}
