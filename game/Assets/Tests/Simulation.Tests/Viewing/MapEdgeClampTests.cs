using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Viewing
{
    /// <summary>The camera focus stays on the map, inset by the map-edge margin (camera-navigation "The focus stays on the map").</summary>
    public sealed class MapEdgeClampTests
    {
        private static readonly float2 Map = new float2(MapAltitude.MapSize, MapAltitude.MapSize);
        private const float Margin = 100f;

        [TestCase(1980f, 1000f)]
        [TestCase(100f, 100f)]
        [TestCase(3996f, 3996f)]
        [TestCase(2048f, 3500f)]
        public void APointInside_IsUnchanged(float x, float z)
        {
            Assert.That(CameraRigMath.ClampToMap(new float2(x, z), Map, Margin), Is.EqualTo(new float2(x, z)));
        }

        [TestCase(1980f, 40f)]
        [TestCase(1980f, -500f)]
        [TestCase(3000f, 0f)]
        public void APointSouthOfTheMargin_MovesToTheMargin_AndKeepsItsX(float x, float z)
        {
            var clamped = CameraRigMath.ClampToMap(new float2(x, z), Map, Margin);
            Assert.That(clamped.y, Is.EqualTo(Margin).Within(1e-3f), "stops at z = margin");
            Assert.That(clamped.x, Is.EqualTo(x).Within(1e-3f), "slides along the edge");
        }

        [TestCase(-50f, -50f, 100f, 100f)]
        [TestCase(5000f, -50f, 3996f, 100f)]
        [TestCase(5000f, 5000f, 3996f, 3996f)]
        [TestCase(-50f, 5000f, 100f, 3996f)]
        public void ACornerPoint_MovesToTheInsetCorner(float x, float z, float expectedX, float expectedZ)
        {
            var clamped = CameraRigMath.ClampToMap(new float2(x, z), Map, Margin);
            Assert.That(clamped.x, Is.EqualTo(expectedX).Within(1e-3f));
            Assert.That(clamped.y, Is.EqualTo(expectedZ).Within(1e-3f));
        }

        [Test]
        public void MarginZero_ClampsToTheMapRectangleItself()
        {
            Assert.That(CameraRigMath.ClampToMap(new float2(-10f, -20f), Map, 0f), Is.EqualTo(new float2(0f, 0f)));
            Assert.That(CameraRigMath.ClampToMap(new float2(5000f, 4100f), Map, 0f), Is.EqualTo(Map));
            Assert.That(CameraRigMath.ClampToMap(new float2(5f, 4090f), Map, 0f), Is.EqualTo(new float2(5f, 4090f)));
        }

        [Test]
        public void AMarginWiderThanHalfTheMap_ClampsToTheCentre()
        {
            Assert.That(CameraRigMath.ClampToMap(new float2(0f, 4096f), Map, 3000f), Is.EqualTo(Map * 0.5f));
        }
    }
}
