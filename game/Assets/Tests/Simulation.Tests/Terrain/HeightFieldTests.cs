using System;
using System.IO;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>Spec base-terrain: altitude reference and the altitude/steepness query.</summary>
    public sealed class HeightFieldTests
    {
        /// <summary>A plane rising northwards at <paramref name="degrees"/>, starting at the valley floor.</summary>
        private static HeightField Plane(float degrees, int size = 65, float spacing = 4f)
        {
            var field = new HeightField(size, size, spacing);
            var rise = math.tan(math.radians(degrees));
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    field[x, z] = Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor + z * spacing * rise;
                }
            }

            return field;
        }

        [Test]
        public void AltitudeReferenceMatchesTheMap()
        {
            Assert.AreEqual(1200f, Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor);
            Assert.AreEqual(2800f - 1200f, Mogul.Simulation.Terrain.MapProfile.Base.Summit - Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor, "the mountain rises 1,600 m");
            Assert.AreEqual(1000f, Mogul.Simulation.Terrain.MapProfile.Base.Treeline - Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor, "the treeline is 1,000 m up");
            Assert.AreEqual(1200f, Mogul.Simulation.Terrain.MapProfile.Base.FromWorldY(0f));
            Assert.AreEqual(-50f, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(1150f));
        }

        [TestCase(0f)]
        [TestCase(10f)]
        [TestCase(25f)]
        [TestCase(45f)]
        public void PlaneSteepnessIsMeasuredExactly(float degrees)
        {
            var field = Plane(degrees);
            Assert.AreEqual(degrees, field.SteepnessAt(128f, 128f), 0.2f);
        }

        [Test]
        public void SteepnessOnRotatedPlane()
        {
            var field = new HeightField(65, 65, 4f);
            var rise = math.tan(math.radians(10f));
            var dir = math.normalize(new float2(1f, 1f));
            for (var z = 0; z < 65; z++)
            {
                for (var x = 0; x < 65; x++)
                {
                    field[x, z] = 1200f + math.dot(new float2(x, z) * 4f, dir) * rise;
                }
            }

            Assert.AreEqual(10f, field.SteepnessAt(100f, 140f), 0.2f);
            var fall = field.FallDirectionAt(100f, 140f);
            Assert.AreEqual(-dir.x, fall.x, 1e-3f);
            Assert.AreEqual(-dir.y, fall.y, 1e-3f);
        }

        [Test]
        public void SmallBumpDoesNotCountAsSteep()
        {
            var field = Plane(0f, 65, 2f);
            field[32, 32] += 3f; // a 3 m bump on 2 m cells: locally ~56°, but not over 30 m
            Assert.Less(field.SteepnessAt(64f, 64f), 6f);
        }

        [Test]
        public void AltitudeIsBilinear()
        {
            var field = Plane(10f);
            var expected = 1200f + 10f * math.tan(math.radians(10f));
            Assert.AreEqual(expected, field.AltitudeAt(37f, 10f), 1e-3f);
        }

        [Test]
        public void OutOfBoundsQueriesClampToTheEdge()
        {
            var field = Plane(10f);
            Assert.AreEqual(field[0, 0], field.AltitudeAt(-100f, -100f), 1e-4f);
            Assert.AreEqual(field[64, 64], field.AltitudeAt(1e6f, 1e6f), 1e-4f);
            Assert.AreEqual(10f, field.SteepnessAt(0f, 0f), 0.2f, "steepness at the edge uses the span that exists");
            Assert.AreEqual(field[64, 0], field.Sample(500, -3));
        }

        [Test]
        public void BytesRoundTripWithinTwoCentimetres()
        {
            var field = Plane(30f, 33, 8f);
            field.GeneratorVersion = 7;
            var copy = HeightField.FromBytes(field.ToBytes(Mogul.Simulation.Terrain.MapProfile.Base));
            Assert.AreEqual(field.SizeX, copy.SizeX);
            Assert.AreEqual(field.SizeZ, copy.SizeZ);
            Assert.AreEqual(field.Spacing, copy.Spacing);
            Assert.AreEqual(7, copy.GeneratorVersion);
            for (var i = 0; i < field.Heights.Length; i++)
            {
                Assert.AreEqual(field.Heights[i], copy.Heights[i], 0.02f);
            }
        }

        [Test]
        public void BadBytesAreRejected()
        {
            Assert.Throws<InvalidDataException>(() => HeightField.FromBytes(new byte[40]));
            var bytes = Plane(5f, 9, 4f).ToBytes(Mogul.Simulation.Terrain.MapProfile.Base);
            Array.Resize(ref bytes, bytes.Length - 2);
            Assert.Throws<InvalidDataException>(() => HeightField.FromBytes(bytes));
        }
    }
}
