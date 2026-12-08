using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>Hand-made gondola lines for the tests: straight north from (1000, 200) on a 6 × 6 km field.</summary>
    public static class GondolaTestLines
    {
        public static readonly float2 Base = new float2(1000f, 200f);

        public static HeightField Field(Func<float, float, float> altitude)
        {
            const int size = 751;
            const float spacing = 8f;
            var field = new HeightField(size, size, spacing);
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    field[x, z] = altitude(x * spacing, z * spacing);
                }
            }

            return field;
        }

        public static HeightField Flat() => Field((x, z) => 1500f);

        /// <summary>A slope rising northwards at <paramref name="degrees"/>.</summary>
        public static HeightField Slope(float degrees) => Field((x, z) => 1000f + z * math.tan(math.radians(degrees)));

        /// <summary>
        /// A line of <paramref name="length"/> m with <paramref name="towers"/> evenly spread towers of
        /// <paramref name="height"/> m, skipping the mid-station hall, and a mid-station at <paramref name="mid"/> (NaN: none).
        /// </summary>
        public static GondolaLiftLine Line(string typeId, float length, int towers, float mid = float.NaN, int height = 14)
        {
            var list = new List<ChairTower>();
            var count = towers;
            var step = length / (count + 1);
            for (var i = 1; i <= count; i++)
            {
                var along = step * i;
                if (!float.IsNaN(mid) && math.abs(along - mid) < GondolaTrackLayout.MidHalfLength + 2f)
                {
                    along = mid + math.sign(along - mid + 0.01f) * (GondolaTrackLayout.MidHalfLength + 2f);
                }

                list.Add(new ChairTower(along, height));
            }

            return new GondolaLiftLine(typeId, Base, Base + new float2(0f, length), list, mid);
        }

        public static GondolaLift Lift(string typeId = GondolaLiftCatalogue.Gondola8Id, float length = 2000f, int towers = 7, float mid = float.NaN, HeightField field = null) =>
            new GondolaLift(1, GondolaCablePath.Build(Line(typeId, length, towers, mid), field ?? Flat()));
    }
}
