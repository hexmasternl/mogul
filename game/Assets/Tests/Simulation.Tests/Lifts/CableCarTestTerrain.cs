using System;
using Mogul.Simulation.Lifts.CableCar;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// Test terrain for cable car lines: profiles along +Z (x ignored), with the base platform at (1000, 200) on flat
    /// valley ground at 1,500 m and the line running north.
    /// </summary>
    public static class CableCarTestTerrain
    {
        public static readonly float2 Base = new float2(1000f, 200f);

        public const float Valley = 1500f;

        public static float2 TopAt(float along) => Base + new float2(0f, along);

        /// <summary>Terrain from an altitude profile <paramref name="f"/>(distance along the line from the base platform).</summary>
        public static SyntheticTowTerrain Profile(Func<float, float> f, float size = 4096f) =>
            new SyntheticTowTerrain((x, z) => f(z - Base.y), size, 2f);

        /// <summary>
        /// A valley run up to a summit crest: flat to 40 m past the base, a parabola rising through the valley, a 50°
        /// face over the 140 m below the top ledge and a flat ledge for the top station from 10 m before the top platform
        /// at <paramref name="length"/>, <paramref name="rise"/> m above the base. A free span hangs well clear of it.
        /// </summary>
        public static Func<float, float> ValleyProfile(float length, float rise) => a =>
        {
            const float faceLength = 140f;
            var faceSlope = math.tan(math.radians(50f));
            var face = faceLength * faceSlope;
            var faceFoot = length - 150f;
            if (a <= 40f)
            {
                return Valley;
            }

            if (a <= faceFoot)
            {
                var u = (a - 40f) / (faceFoot - 40f);
                return Valley + (rise - face) * u * u;
            }

            return Valley + rise - face + math.min(a - faceFoot, faceLength) * faceSlope;
        };

        /// <summary>An even slope of <paramref name="degrees"/> from 40 m past the base.</summary>
        public static Func<float, float> RampProfile(float degrees) => a => Valley + math.max(0f, a - 40f) * math.tan(math.radians(degrees));

        /// <summary>A convex slope: steep low down, flattening towards the top (a bulge a free span would cut through).</summary>
        public static Func<float, float> ConvexProfile(float length, float rise) => a =>
        {
            if (a <= 40f)
            {
                return Valley;
            }

            var u = math.saturate((a - 40f) / (length - 40f));
            return Valley + rise * (1f - (1f - u) * (1f - u));
        };

        public static CableCarType Car100 => CableCarCatalogue.CableCar100;
    }
}
