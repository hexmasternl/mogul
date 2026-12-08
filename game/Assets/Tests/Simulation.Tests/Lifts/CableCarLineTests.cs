using System;
using Mogul.Simulation.Lifts.CableCar;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The cable car line and its sagging cabin path (cable car task 2.1, specs/cable-car-line).</summary>
    public sealed class CableCarLineTests
    {
        private static readonly float2 Base = new float2(1000f, 200f);

        private static Func<float, float, float> Slope(float degrees) => (x, z) => 1500f + (z - 200f) * math.tan(math.radians(degrees));

        [Test]
        public void TwoThousandMetreSpan_SagsEightyMetresAtMidSpan()
        {
            var line = new CableCarLine(CableCarCatalogue.CableCar100Id, Base, Base + new float2(0f, 2000f), null);
            var path = CableCarPath.Build(line, Slope(20f));
            var a = path.Supports[0].Saddle;
            var b = path.Supports[1].Saddle;
            var chord = (a + b) * 0.5f;
            Assert.AreEqual(80f, chord - path.RopeAt(1000f), 1e-2f);
            Assert.AreEqual(80f, CableCarLayout.SagFraction * 2000f, 1e-4f);
        }

        [Test]
        public void Path_MeetsThePlatformsAndTheSaddles()
        {
            var towers = new[] { new CableCarTower(900f, 40), new CableCarTower(1700f, 25) };
            var line = new CableCarLine(CableCarCatalogue.CableCar80Id, Base, Base + new float2(0f, 2500f), towers);
            var ground = Slope(25f);
            var path = CableCarPath.Build(line, ground);
            Assert.AreEqual(4, path.Supports.Count);
            Assert.AreEqual(ground(Base.x, Base.y) + CableCarLayout.PlatformHeight, path.FloorAt(0f), 1e-3f, "floor level with the base platform");
            Assert.AreEqual(ground(Base.x, Base.y + 2500f) + CableCarLayout.PlatformHeight, path.FloorAt(2500f), 1e-3f, "floor level with the top platform");
            Assert.AreEqual(path.BasePlatformAltitude, path.Position(0.0, -1f).y, 1e-3f);
            Assert.AreEqual(path.TopPlatformAltitude, path.Position(path.Length, 1f).y, 1e-3f);
            for (var i = 0; i < towers.Length; i++)
            {
                var saddle = ground(Base.x, Base.y + towers[i].Along) + towers[i].Height;
                Assert.AreEqual(saddle, path.Supports[i + 1].Saddle, 1e-3f);
                Assert.AreEqual(saddle, path.RopeAt(towers[i].Along), 1e-3f, "the rope passes over the saddle");
                Assert.AreEqual(saddle - CableCarLayout.Hanger, path.FloorAt(towers[i].Along), 1e-3f);
            }

            // The path is continuous through the saddles.
            foreach (var t in towers)
            {
                Assert.AreEqual(path.FloorAt(t.Along - 0.01f), path.FloorAt(t.Along + 0.01f), 0.05f);
            }

            Assert.Greater(path.Length, 2500.0, "the path is longer than the horizontal line");
            Assert.AreEqual(2500f, path.AlongAt(path.Length), 1e-3f);
            Assert.AreEqual(1234f, path.AlongAt(path.ArcAt(1234f)), 0.01f);
        }

        [Test]
        public void Tracks_Are12mApart()
        {
            var line = new CableCarLine(CableCarCatalogue.CableCar150Id, Base, Base + new float2(1500f, 1500f), null);
            var path = CableCarPath.Build(line, Slope(15f));
            foreach (var s in new[] { 0.0, 300.0, path.Length * 0.5, path.Length })
            {
                var a = path.Position(s, CableCarLine.TrackSide(0));
                var b = path.Position(s, CableCarLine.TrackSide(1));
                Assert.AreEqual(12f, math.distance(new float2(a.x, a.z), new float2(b.x, b.z)), 1e-3f);
                Assert.AreEqual(a.y, b.y, 1e-4f, "both tracks share the profile");
            }

            Assert.AreEqual(12f, CableCarLayout.TrackSpacing);
        }

        [Test]
        public void Figures_FromABuiltLine_AreRepeatable()
        {
            var line = new CableCarLine(CableCarCatalogue.CableCar100Id, Base, Base + new float2(0f, 2400f), new[] { new CableCarTower(1200f, 30) });
            var path = CableCarPath.Build(line, Slope(20f));
            var a = path.Figures(12f);
            var b = CableCarPath.Build(line, Slope(20f)).Figures(12f);
            Assert.AreEqual(a, b);
            Assert.AreEqual(1, a.Towers);
            Assert.AreEqual(1200f, a.LongestSpan, 1e-3f);
            Assert.AreEqual((float)path.Length, a.Length);
            Assert.Greater(a.SteepestGradientDeg, a.AverageGradientDeg);
        }

        [Test]
        public void NoFourthTower_InALine()
        {
            var towers = new[] { new CableCarTower(500f, 20), new CableCarTower(1000f, 20), new CableCarTower(1500f, 20), new CableCarTower(2000f, 20) };
            Assert.Throws<ArgumentException>(() => new CableCarLine(CableCarCatalogue.CableCar100Id, Base, Base + new float2(0f, 2500f), towers));
        }
    }
}
