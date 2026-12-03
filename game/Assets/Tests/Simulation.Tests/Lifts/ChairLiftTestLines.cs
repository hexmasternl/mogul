using System;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>Synthetic terrain and hand-made chairlift lines for the chairlift tests.</summary>
    public static class ChairLiftTestLines
    {
        public const float Spacing = 4f;

        /// <summary>A 2.4 × 2.4 km field whose altitude is <paramref name="altitude"/>(x, z).</summary>
        public static HeightField Field(Func<float, float, float> altitude)
        {
            const int size = 601;
            var field = new HeightField(size, size, Spacing);
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    field[x, z] = altitude(x * Spacing, z * Spacing);
                }
            }

            return field;
        }

        public static HeightField Flat() => Field((x, z) => 1500f);

        /// <summary>A slope rising northwards at <paramref name="degrees"/>.</summary>
        public static HeightField Slope(float degrees) => Field((x, z) => 1400f + z * math.tan(math.radians(degrees)));

        /// <summary>A straight line north from (1200, 200) of <paramref name="length"/> m with towers every ~<paramref name="towerSpacing"/> m.</summary>
        public static ChairLiftLine Line(string typeId, float length, float towerSpacing = 200f, int height = 10)
        {
            var count = math.max(0, (int)math.ceil(length / towerSpacing) - 1);
            var towers = new ChairTower[count];
            for (var i = 0; i < count; i++)
            {
                towers[i] = new ChairTower(length * (i + 1) / (count + 1), height);
            }

            return new ChairLiftLine(typeId, new float2(1200f, 200f), new float2(1200f, 200f + length), towers);
        }

        public static ChairLift Lift(string typeId, float length, HeightField field = null) =>
            new ChairLift(1, ChairCablePath.Build(Line(typeId, length), field ?? Flat()));
    }
}
